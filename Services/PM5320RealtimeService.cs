using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using PM5320Manager.Data;
using PM5320Manager.Hubs;
using PM5320Manager.Models;
using PM5320Manager.Models.DTOs;
using PM5320Manager.Services;
using System.Diagnostics;

namespace PM5320Manager.Services
{
    public class PM5320RealtimeService : BackgroundService
    {
        private readonly ILogger<PM5320RealtimeService> _logger;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IHubContext<PM5320Hub> _hubContext;
        private readonly TimeSpan _updateInterval = TimeSpan.FromMinutes(0.5); // Tăng lên 2 phút để giảm CPU
        
        // Thêm memory management và CPU throttling
        private readonly SemaphoreSlim _semaphore = new(1, 1);
        private long _memoryUsageThreshold = 500 * 1024 * 1024; // 500MB limit
        private DateTime _lastMemoryCheck = DateTime.Now;
        private DateTime _lastSuccessfulRun = DateTime.Now;
        private int _consecutiveErrors = 0;
        private readonly int _maxDevicesPerCycle = 20; // Giới hạn chỉ 10 devices mỗi cycle

        public PM5320RealtimeService(
            ILogger<PM5320RealtimeService> logger,
            IServiceScopeFactory scopeFactory,
            IHubContext<PM5320Hub> hubContext)
        {
            _logger = logger;
            _scopeFactory = scopeFactory;
            _hubContext = hubContext;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("PM5320 Realtime Service started");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    // Kiểm tra memory và CPU pressure trước khi thực hiện
                    if (await ShouldSkipDueToPressure())
                    {
                        _logger.LogWarning("Skipping update cycle due to high system pressure");
                        await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
                        continue;
                    }

                    // Adaptive delay dựa trên consecutive errors
                    var adaptiveDelay = CalculateAdaptiveDelay();
                    if (adaptiveDelay > TimeSpan.Zero)
                    {
                        _logger.LogInformation($"Applying adaptive delay: {adaptiveDelay.TotalSeconds}s");
                        await Task.Delay(adaptiveDelay, stoppingToken);
                    }

                    await _semaphore.WaitAsync(stoppingToken);
                    try
                    {
                        await UpdateDevicesDataThrottled();
                        _consecutiveErrors = 0; // Reset error counter on success
                        _lastSuccessfulRun = DateTime.Now;
                    }
                    finally
                    {
                        _semaphore.Release();
                    }
                    
                    await Task.Delay(_updateInterval, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    _logger.LogInformation("PM5320 Realtime Service is stopping");
                    break;
                }
                catch (Exception ex)
                {
                    _consecutiveErrors++;
                    _logger.LogError(ex, "Error in PM5320 Realtime Service (consecutive errors: {ConsecutiveErrors})", _consecutiveErrors);
                    
                    // Force garbage collection sau lỗi (nhưng không quá thường xuyên)
                    if (_consecutiveErrors % 3 == 0)
                    {
                        GC.Collect();
                        GC.WaitForPendingFinalizers();
                    }
                    
                    // Exponential backoff khi có lỗi liên tiếp
                    var errorDelay = TimeSpan.FromMinutes(Math.Min(_consecutiveErrors * 2, 10));
                    await Task.Delay(errorDelay, stoppingToken);
                }
            }

            _logger.LogInformation("PM5320 Realtime Service stopped");
        }

        private async Task UpdateDevicesDataThrottled()
        {
            using var scope = _scopeFactory.CreateScope();
            using var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var pm5320Service = scope.ServiceProvider.GetRequiredService<IPM5320Service>();

            try
            {
                // Lấy danh sách thiết bị active với limit rất nhỏ để tránh CPU spike
                var activeDevices = await context.Devices
                    .Where(d => d.IsActive)
                    .Take(_maxDevicesPerCycle) // Chỉ 10 devices mỗi cycle
                    .AsNoTracking() // Không track để tiết kiệm memory
                    .OrderBy(d => d.LastUpdated) // Ưu tiên devices chưa update lâu
                    .ToListAsync();

                if (!activeDevices.Any())
                {
                    _logger.LogDebug("No active devices found");
                    return;
                }

                _logger.LogInformation($"Processing {activeDevices.Count} devices (throttled mode)");

                // Xử lý từng thiết bị một cách CHẬM để tránh CPU spike
                foreach (var device in activeDevices)
                {
                    try
                    {
                        // CPU throttling: delay dài hơn giữa devices
                        await Task.Delay(2000); // 2 giây giữa mỗi device
                        
                        var deviceData = await ReadDeviceData(context, pm5320Service, device.Id);
                        if (deviceData != null)
                        {
                            // Chỉ broadcast cho clients quan tâm (không broadcast all)
                            await _hubContext.Clients.Group($"Device_{device.Id}")
                                .SendAsync("DeviceDataUpdated", deviceData);
                            
                            // Lưu dữ liệu vào database với batch nhỏ
                            await SaveDeviceReadingsOptimized(context, deviceData);
                        }
                        
                        // Clear device data ngay sau khi xử lý
                        deviceData = null;
                        
                        // Yield CPU để other processes có cơ hội chạy
                        await Task.Yield();
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Error reading data from device {device.Name} ({device.IpAddress})");
                        
                        // Đơn giản hóa error handling
                        await _hubContext.Clients.Group($"Device_{device.Id}")
                            .SendAsync("DeviceConnectionError", device.Id, ex.Message);
                    }
                }
                
                // Chỉ GC khi thực sự cần
                if (DateTime.Now - _lastMemoryCheck > TimeSpan.FromMinutes(10))
                {
                    var beforeMemory = GC.GetTotalMemory(false);
                    if (beforeMemory > _memoryUsageThreshold / 2) // Chỉ GC khi > 50% threshold
                    {
                        GC.Collect(0, GCCollectionMode.Optimized); // Gentle GC
                        _lastMemoryCheck = DateTime.Now;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating devices data (throttled)");
                throw; // Re-throw để trigger error handling
            }
        }

        private async Task<DeviceCurrentValuesDto?> ReadDeviceData(ApplicationDbContext context, IPM5320Service pm5320Service, int deviceId)
        {
            var device = await context.Devices
                .Include(d => d.DeviceReadings)
                .FirstOrDefaultAsync(d => d.Id == deviceId);

            if (device == null)
                return null;

            var activeParameters = await context.DeviceParameters
                .Where(p => p.IsActive)
                .OrderBy(p => p.DisplayOrder)
                .ToListAsync();

            var deviceData = new DeviceCurrentValuesDto
            {
                DeviceId = device.Id,
                DeviceName = device.Name,
                IpAddress = device.IpAddress,
                IsConnected = false,
                LastUpdateTime = DateTime.Now,
                Parameters = new List<ParameterValueDto>()
            };

            try
            {
                // Cập nhật cấu hình từ thiết bị trong database
                var deviceConfig = new ProtocolConfig
                {
                    IpAddress = device.IpAddress,
                    Port = device.Port,
                    SlaveId = device.SlaveId,
                    Timeout = device.Timeout,
                    Protocol = device.Protocol
                };
                
                // Cập nhật cấu hình tạm thời cho service
                pm5320Service.UpdateConfig(deviceConfig);
                
                // Test kết nối thực tế trước khi đọc dữ liệu
                var isConnected = await pm5320Service.TestConnectionAsync();
                
                if (isConnected)
                {
                    // Đọc dữ liệu thực từ PM5320 service
                    var pm5320Data = await pm5320Service.ReadDataAsync();
                    
                    if (pm5320Data != null && pm5320Data.IsConnected)
                    {
                        deviceData.IsConnected = true;
                        deviceData.LastUpdateTime = pm5320Data.LastUpdate;

                        // Map dữ liệu từ PM5320 sang ParameterValueDto
                        foreach (var parameter in activeParameters)
                        {
                            var parameterValue = new ParameterValueDto
                            {
                                ParameterId = parameter.Id,
                                Name = parameter.Name,
                                Code = parameter.Code,
                                Unit = parameter.Unit,
                                DecimalPlaces = parameter.DecimalPlaces,
                                IsValid = true,
                                ReadingTime = DateTime.Now
                            };

                            // Map giá trị dựa trên parameter code từ documentation
                            switch (parameter.Code)
                            {
                                // Voltage parameters
                                case "VOLTAGE_L1N":
                                    parameterValue.Value = pm5320Data.VoltageL1N;
                                    break;
                                case "VOLTAGE_L2N":
                                    parameterValue.Value = pm5320Data.VoltageL2N;
                                    break;
                                case "VOLTAGE_L3N":
                                    parameterValue.Value = pm5320Data.VoltageL3N;
                                    break;
                                case "VOLTAGE_L1L2":
                                    parameterValue.Value = pm5320Data.VoltageL1L2;
                                    break;
                                case "VOLTAGE_L2L3":
                                    parameterValue.Value = pm5320Data.VoltageL2L3;
                                    break;
                                case "VOLTAGE_L3L1":
                                    parameterValue.Value = pm5320Data.VoltageL3L1;
                                    break;
                                case "VOLTAGE_LL_AVG":
                                    parameterValue.Value = pm5320Data.VoltageLLAvg;
                                    break;
                                case "VOLTAGE_LN_AVG":
                                    parameterValue.Value = pm5320Data.VoltageLNAvg;
                                    break;
                                case "VOLTAGE_L1N_1S":
                                    parameterValue.Value = pm5320Data.VoltageL1N1s;
                                    break;
                                case "VOLTAGE_L2N_1S":
                                    parameterValue.Value = pm5320Data.VoltageL2N1s;
                                    break;
                                case "VOLTAGE_L3N_1S":
                                    parameterValue.Value = pm5320Data.VoltageL3N1s;
                                    break;
                                case "VOLTAGE_LN_AVG_1S":
                                    parameterValue.Value = pm5320Data.VoltageLNAvg1s;
                                    break;
                                case "VOLTAGE_L1L2_1S":
                                    parameterValue.Value = pm5320Data.VoltageL1L2_1s;
                                    break;
                                case "VOLTAGE_L2L3_1S":
                                    parameterValue.Value = pm5320Data.VoltageL2L3_1s;
                                    break;
                                case "VOLTAGE_L3L1_1S":
                                    parameterValue.Value = pm5320Data.VoltageL3L1_1s;
                                    break;
                                    
                                // Current parameters
                                case "CURRENT_A":
                                    parameterValue.Value = pm5320Data.CurrentA;
                                    break;
                                case "CURRENT_B":
                                    parameterValue.Value = pm5320Data.CurrentB;
                                    break;
                                case "CURRENT_C":
                                    parameterValue.Value = pm5320Data.CurrentC;
                                    break;
                                case "CURRENT_N":
                                    parameterValue.Value = pm5320Data.CurrentN;
                                    break;
                                case "CURRENT_AVG":
                                    parameterValue.Value = pm5320Data.CurrentAvg;
                                    break;
                                case "CURRENT_A_1S":
                                    parameterValue.Value = pm5320Data.CurrentA1s;
                                    break;
                                case "CURRENT_B_1S":
                                    parameterValue.Value = pm5320Data.CurrentB1s;
                                    break;
                                case "CURRENT_C_1S":
                                    parameterValue.Value = pm5320Data.CurrentC1s;
                                    break;
                                case "CURRENT_G":
                                    parameterValue.Value = pm5320Data.CurrentG;
                                    break;
                                    
                                // Active Power parameters
                                case "ACTIVE_POWER_A":
                                    parameterValue.Value = pm5320Data.ActivePowerA;
                                    break;
                                case "ACTIVE_POWER_B":
                                    parameterValue.Value = pm5320Data.ActivePowerB;
                                    break;
                                case "ACTIVE_POWER_C":
                                    parameterValue.Value = pm5320Data.ActivePowerC;
                                    break;
                                case "ACTIVE_POWER_TOTAL":
                                case "TOTAL_ACTIVE_POWER":
                                    parameterValue.Value = pm5320Data.ActivePowerTotal;
                                    break;
                                case "ACTIVE_ENERGY_TOTAL":
                                    parameterValue.Value = pm5320Data.ActiveEnergyTotal;
                                    break;
                                    
                                // Reactive Power parameters
                                case "REACTIVE_POWER_A":
                                    parameterValue.Value = pm5320Data.ReactivePowerA;
                                    break;
                                case "REACTIVE_POWER_B":
                                    parameterValue.Value = pm5320Data.ReactivePowerB;
                                    break;
                                case "REACTIVE_POWER_C":
                                    parameterValue.Value = pm5320Data.ReactivePowerC;
                                    break;
                                case "REACTIVE_POWER_TOTAL":
                                    parameterValue.Value = pm5320Data.ReactivePowerTotal;
                                    break;
                                case "REACTIVE_ENERGY_DELIVERED":
                                    parameterValue.Value = pm5320Data.ReactiveEnergyDelivered;
                                    break;
                                    
                                // Apparent Power parameters
                                case "APPARENT_POWER_A":
                                    parameterValue.Value = pm5320Data.ApparentPowerA;
                                    break;
                                case "APPARENT_POWER_B":
                                    parameterValue.Value = pm5320Data.ApparentPowerB;
                                    break;
                                case "APPARENT_POWER_C":
                                    parameterValue.Value = pm5320Data.ApparentPowerC;
                                    break;
                                case "APPARENT_POWER_TOTAL":
                                    parameterValue.Value = pm5320Data.ApparentPowerTotal;
                                    break;
                                case "APPARENT_ENERGY_DELIVERED":
                                    parameterValue.Value = pm5320Data.ApparentEnergyDelivered;
                                    break;
                                    
                                // Power Factor parameters
                                case "POWER_FACTOR_A":
                                    parameterValue.Value = pm5320Data.PowerFactorA;
                                    break;
                                case "POWER_FACTOR_B":
                                    parameterValue.Value = pm5320Data.PowerFactorB;
                                    break;
                                case "POWER_FACTOR_C":
                                    parameterValue.Value = pm5320Data.PowerFactorC;
                                    break;
                                case "POWER_FACTOR_TOTAL":
                                    parameterValue.Value = pm5320Data.PowerFactorTotal;
                                    break;
                                    
                                // Frequency parameters
                                case "FREQUENCY":
                                    parameterValue.Value = pm5320Data.Frequency;
                                    break;
                                case "FREQUENCY_1S":
                                    parameterValue.Value = pm5320Data.Frequency1s;
                                    break;
                                    
                                // Energy parameters
                                case "ACTIVE_ENERGY_IMPORT":
                                    parameterValue.Value = pm5320Data.ActiveEnergyImport;
                                    break;
                                case "ACTIVE_ENERGY_EXPORT":
                                    parameterValue.Value = pm5320Data.ActiveEnergyExport;
                                    break;
                                case "REACTIVE_ENERGY_IMPORT":
                                    parameterValue.Value = pm5320Data.ReactiveEnergyImport;
                                    break;
                                case "REACTIVE_ENERGY_EXPORT":
                                    parameterValue.Value = pm5320Data.ReactiveEnergyExport;
                                    break;
                                    
                                default:
                                    // Kiểm tra trong ExtendedData trước khi set mặc định
                                    if (pm5320Data.ExtendedData.ContainsKey(parameter.Code))
                                    {
                                        parameterValue.Value = pm5320Data.ExtendedData[parameter.Code];
                                        parameterValue.IsValid = true;
                                    }
                                    else
                                    {
                                        // Dữ liệu mặc định hoặc từ database
                                        parameterValue.Value = 0;
                                        parameterValue.IsValid = false;
                                        parameterValue.ErrorMessage = $"Parameter {parameter.Code} chưa được map trong PM5320Service";
                                    }
                                    break;
                            }

                            // Validate dữ liệu
                            if (parameterValue.Value < parameter.MinValue || parameterValue.Value > parameter.MaxValue)
                            {
                                parameterValue.IsValid = false;
                                parameterValue.ErrorMessage = $"Giá trị {parameterValue.Value} nằm ngoài phạm vi [{parameter.MinValue}, {parameter.MaxValue}]";
                            }

                            deviceData.Parameters.Add(parameterValue);
                        }
                    }
                    else
                    {
                        deviceData.IsConnected = false;
                        deviceData.ErrorMessage = pm5320Data?.ErrorMessage ?? "Không thể đọc dữ liệu từ thiết bị";
                        
                        // Tạo tham số với giá trị mặc định khi không đọc được dữ liệu
                        foreach (var parameter in activeParameters)
                        {
                            deviceData.Parameters.Add(new ParameterValueDto
                            {
                                ParameterId = parameter.Id,
                                Name = parameter.Name,
                                Code = parameter.Code,
                                Value = 0,
                                Unit = parameter.Unit,
                                DecimalPlaces = parameter.DecimalPlaces,
                                IsValid = false,
                                ErrorMessage = pm5320Data?.ErrorMessage ?? "Không thể đọc dữ liệu từ thiết bị",
                                ReadingTime = DateTime.Now
                            });
                        }
                    }
                }
                else
                {
                    deviceData.IsConnected = false;
                    deviceData.ErrorMessage = "Không thể kết nối tới thiết bị";
                    
                    // Tạo tham số với giá trị mặc định khi không kết nối được
                    foreach (var parameter in activeParameters)
                    {
                        deviceData.Parameters.Add(new ParameterValueDto
                        {
                            ParameterId = parameter.Id,
                            Name = parameter.Name,
                            Code = parameter.Code,
                            Value = 0,
                            Unit = parameter.Unit,
                            DecimalPlaces = parameter.DecimalPlaces,
                            IsValid = false,
                            ErrorMessage = "Không thể kết nối tới thiết bị",
                            ReadingTime = DateTime.Now
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error reading data from device {device.Name}");
                deviceData.IsConnected = false;
                deviceData.ErrorMessage = ex.Message;
                
                // Tạo tham số với giá trị mặc định khi có lỗi
                foreach (var parameter in activeParameters)
                {
                    deviceData.Parameters.Add(new ParameterValueDto
                    {
                        ParameterId = parameter.Id,
                        Name = parameter.Name,
                        Code = parameter.Code,
                        Value = 0,
                        Unit = parameter.Unit,
                        DecimalPlaces = parameter.DecimalPlaces,
                        IsValid = false,
                        ErrorMessage = ex.Message,
                        ReadingTime = DateTime.Now
                    });
                }
            }

            return deviceData;
        }

        private async Task SaveDeviceReadings(ApplicationDbContext context, DeviceCurrentValuesDto deviceData)
        {
            try
            {
                // Giới hạn số lượng parameters để tránh quá tải
                var limitedParameters = deviceData.Parameters.Take(20).ToList();
                
                var readings = limitedParameters.Select(p => new Models.DeviceReading
                {
                    DeviceId = deviceData.DeviceId,
                    DeviceParameterId = p.ParameterId,
                    Value = p.Value,
                    ReadingTime = p.ReadingTime,
                    IsValid = p.IsValid,
                    ErrorMessage = p.ErrorMessage,
                    ReadingStatus = p.IsValid ? "Success" : "Error"
                }).ToList();

                await context.DeviceReadings.AddRangeAsync(readings);
                await context.SaveChangesAsync();

                // Kiểm tra cảnh báo chỉ cho readings quan trọng (IsValid = true)
                using var alarmScope = _scopeFactory.CreateScope();
                var alarmService = alarmScope.ServiceProvider.GetRequiredService<IAlarmService>();
                
                var validReadings = readings.Where(r => r.IsValid).Take(10).ToList(); // Giới hạn 10 readings
                
                foreach (var reading in validReadings)
                {
                    try
                    {
                        var alarms = await alarmService.CheckAlarmsAsync(reading.DeviceId, reading.DeviceParameterId, reading.Value);
                        if (alarms.Any())
                        {
                            _logger.LogWarning($"Alarms triggered for device {reading.DeviceId}, parameter {reading.DeviceParameterId}: {alarms.Count} alarms");
                            
                            // Gửi notification qua SignalR (với timeout)
                            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                            await _hubContext.Clients.All.SendAsync("AlarmTriggered", alarms, cts.Token);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error checking alarms for reading DeviceId={DeviceId}, ParameterId={ParameterId}", 
                            reading.DeviceId, reading.DeviceParameterId);
                    }
                }

                // Cập nhật thời gian LastUpdated của device (batch update)
                var device = await context.Devices
                    .Where(d => d.Id == deviceData.DeviceId)
                    .FirstOrDefaultAsync();
                    
                if (device != null)
                {
                    device.LastUpdated = DateTime.Now;
                    await context.SaveChangesAsync();
                }
                
                // Clear collections để giải phóng memory
                readings.Clear();
                limitedParameters.Clear();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error saving device readings for device {deviceData.DeviceId}");
            }
        }

        // Thêm method kiểm tra system pressure (memory + CPU)
        private async Task<bool> ShouldSkipDueToPressure()
        {
            try
            {
                // Kiểm tra memory pressure
                var currentMemory = GC.GetTotalMemory(false);
                if (currentMemory > _memoryUsageThreshold)
                {
                    _logger.LogWarning($"High memory usage detected: {currentMemory / 1024 / 1024}MB");
                    return true;
                }

                // Kiểm tra CPU pressure thông qua Process
                using var currentProcess = Process.GetCurrentProcess();
                var cpuStartTime = currentProcess.TotalProcessorTime;
                var startTime = DateTime.UtcNow;
                
                await Task.Delay(1000); // Wait 1s to measure CPU
                
                var cpuEndTime = currentProcess.TotalProcessorTime;
                var endTime = DateTime.UtcNow;
                
                var cpuUsedMs = (cpuEndTime - cpuStartTime).TotalMilliseconds;
                var totalMsPassed = (endTime - startTime).TotalMilliseconds;
                var cpuUsageTotal = cpuUsedMs / (Environment.ProcessorCount * totalMsPassed);
                
                if (cpuUsageTotal > 0.8) // 80% CPU usage
                {
                    _logger.LogWarning($"High CPU usage detected: {cpuUsageTotal:P1}");
                    return true;
                }

                // Kiểm tra consecutive errors
                if (_consecutiveErrors > 5)
                {
                    _logger.LogWarning($"Too many consecutive errors: {_consecutiveErrors}");
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking system pressure");
                return false;
            }
        }
        
        // Adaptive delay dựa trên errors và performance
        private TimeSpan CalculateAdaptiveDelay()
        {
            // Base delay tăng theo số lỗi liên tiếp
            var baseDelay = TimeSpan.FromSeconds(_consecutiveErrors * 10);
            
            // Thêm delay nếu chưa có successful run gần đây
            var timeSinceLastSuccess = DateTime.Now - _lastSuccessfulRun;
            if (timeSinceLastSuccess > TimeSpan.FromMinutes(10))
            {
                baseDelay = baseDelay.Add(TimeSpan.FromMinutes(2));
            }
            
            // Cap tối đa 5 phút
            return baseDelay > TimeSpan.FromMinutes(5) ? TimeSpan.FromMinutes(5) : baseDelay;
        }

        // Optimized version của SaveDeviceReadings
        private async Task SaveDeviceReadingsOptimized(ApplicationDbContext context, DeviceCurrentValuesDto deviceData)
        {
            try
            {
                // Chỉ lưu readings valid và quan trọng
                var importantParameters = deviceData.Parameters
                    .Where(p => p.IsValid && IsImportantParameter(p.Code))
                    .Take(5) // Chỉ 5 parameters quan trọng nhất
                    .ToList();
                
                if (!importantParameters.Any())
                {
                    return; // Không có data quan trọng thì skip
                }

                var readings = importantParameters.Select(p => new Models.DeviceReading
                {
                    DeviceId = deviceData.DeviceId,
                    DeviceParameterId = p.ParameterId,
                    Value = p.Value,
                    ReadingTime = p.ReadingTime,
                    IsValid = p.IsValid,
                    ErrorMessage = p.ErrorMessage,
                    ReadingStatus = "Success"
                }).ToList();

                // Batch insert với timeout ngắn
                await context.DeviceReadings.AddRangeAsync(readings);
                
                // SaveChanges với timeout
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await context.SaveChangesAsync(cts.Token);

                // Chỉ check alarms cho parameter quan trọng nhất
                var mostImportantReading = readings.FirstOrDefault();
                if (mostImportantReading != null)
                {
                    try
                    {
                        using var alarmScope = _scopeFactory.CreateScope();
                        var alarmService = alarmScope.ServiceProvider.GetRequiredService<IAlarmService>();
                        
                        var alarms = await alarmService.CheckAlarmsAsync(
                            mostImportantReading.DeviceId, 
                            mostImportantReading.DeviceParameterId, 
                            mostImportantReading.Value);
                            
                        if (alarms.Any())
                        {
                            // Gửi alarm với timeout ngắn
                            using var alarmCts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                            await _hubContext.Clients.Group($"Device_{deviceData.DeviceId}")
                                .SendAsync("AlarmTriggered", alarms, alarmCts.Token);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error checking alarms (optimized)");
                        // Không throw, tiếp tục xử lý
                    }
                }

                // Update device LastUpdated với batch
                await context.Database.ExecuteSqlRawAsync(
                    "UPDATE Devices SET LastUpdated = {0} WHERE Id = {1}",
                    DateTime.Now, deviceData.DeviceId);
                
                // Clear collections
                readings.Clear();
                importantParameters.Clear();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error saving optimized device readings for device {deviceData.DeviceId}");
                // Không throw để không crash service
            }
        }

        // Helper method để xác định parameters quan trọng
        private bool IsImportantParameter(string parameterCode)
        {
            var importantParams = new HashSet<string>
            {
                "ACTIVE_POWER_TOTAL",
                "VOLTAGE_LN_AVG", 
                "CURRENT_AVG",
                "FREQUENCY",
                "POWER_FACTOR_TOTAL"
            };
            
            return importantParams.Contains(parameterCode);
        }

        // Dispose resources properly
        public override void Dispose()
        {
            _semaphore?.Dispose();
            base.Dispose();
        }
    }
} 