using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using PM5320Manager.Data;
using PM5320Manager.Models;
using PM5320Manager.Models.DTOs;
using PM5320Manager.Services;
using Microsoft.AspNetCore.SignalR;
using PM5320Manager.Hubs;
using System.Net.Sockets;

namespace PM5320Manager.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DeviceReadingsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<DeviceReadingsController> _logger;
        private readonly IServiceProvider _serviceProvider;
        private readonly IAlarmService _alarmService;
        private readonly IHubContext<PM5320Hub> _hubContext;

        public DeviceReadingsController(
            ApplicationDbContext context, 
            ILogger<DeviceReadingsController> logger,
            IServiceProvider serviceProvider,
            IAlarmService alarmService,
            IHubContext<PM5320Hub> hubContext)
        {
            _context = context;
            _logger = logger;
            _serviceProvider = serviceProvider;
            _alarmService = alarmService;
            _hubContext = hubContext;
        }

        /// <summary>
        /// Tạo service instance riêng cho mỗi request
        /// </summary>
        /// <returns>PM5320Service instance</returns>
        private IPM5320Service CreateServiceInstance()
        {
            return _serviceProvider.GetRequiredService<IPM5320Service>();
        }

        /// <summary>
        /// Kiểm tra trạng thái kết nối thiết bị
        /// </summary>
        /// <param name="deviceId">ID thiết bị</param>
        /// <returns>Trạng thái kết nối</returns>
        private async Task<(bool isConnected, string? errorMessage)> CheckDeviceConnection(int deviceId)
        {
            try
            {
                var device = await _context.Devices.FindAsync(deviceId);
                if (device == null)
                {
                    return (false, "Thiết bị không tồn tại");
                }

                // Tạo service instance riêng để tránh conflict
                var pm5320Service = CreateServiceInstance();

                // Cập nhật cấu hình từ thiết bị
                var deviceConfig = new ProtocolConfig
                {
                    IpAddress = device.IpAddress,
                    Port = device.Port,
                    SlaveId = device.SlaveId,
                    Timeout = device.Timeout,
                    Protocol = device.Protocol
                };

                pm5320Service.UpdateConfig(deviceConfig);

                // Test kết nối
                var isConnected = await pm5320Service.TestConnectionAsync();
                
                return (isConnected, isConnected ? null : "Không thể kết nối tới thiết bị");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi kiểm tra kết nối thiết bị {deviceId}");
                return (false, ex.Message);
            }
        }

        /// <summary>
        /// Lấy danh sách dữ liệu đọc từ thiết bị với phân trang và kiểm tra kết nối
        /// </summary>
        /// <param name="query">Tham số truy vấn</param>
        /// <returns>Danh sách dữ liệu đọc với trạng thái kết nối</returns>
        [HttpGet]
        public async Task<ActionResult<DeviceReadingListDto>> GetDeviceReadings([FromQuery] DeviceReadingQueryDto query)
        {
            var dbQuery = _context.DeviceReadings
                .Include(r => r.Device)
                .Include(r => r.DeviceParameter)
                .AsQueryable();

            // Filter by device
            if (query.DeviceId.HasValue)
            {
                dbQuery = dbQuery.Where(r => r.DeviceId == query.DeviceId.Value);
                
                // Kiểm tra trạng thái kết nối thiết bị
                var (isConnected, errorMessage) = await CheckDeviceConnection(query.DeviceId.Value);
                if (!isConnected)
                {
                    _logger.LogWarning($"Thiết bị {query.DeviceId.Value} không kết nối: {errorMessage}");
                }
            }

            // Filter by parameter
            if (query.DeviceParameterId.HasValue)
            {
                dbQuery = dbQuery.Where(r => r.DeviceParameterId == query.DeviceParameterId.Value);
            }

            // Filter by time range
            if (query.StartTime.HasValue)
            {
                dbQuery = dbQuery.Where(r => r.ReadingTime >= query.StartTime.Value);
            }

            if (query.EndTime.HasValue)
            {
                dbQuery = dbQuery.Where(r => r.ReadingTime <= query.EndTime.Value);
            }

            // Filter by validity
            if (query.OnlyValid)
            {
                dbQuery = dbQuery.Where(r => r.IsValid);
            }

            // Get total count
            var totalCount = await dbQuery.CountAsync();

            // Apply pagination
            var readings = await dbQuery
                .OrderByDescending(r => r.ReadingTime)
                .Skip((query.PageNumber - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(r => new DeviceReadingDto
                {
                    Id = r.Id,
                    DeviceId = r.DeviceId,
                    DeviceParameterId = r.DeviceParameterId,
                    Value = r.Value,
                    ReadingTime = r.ReadingTime,
                    IsValid = r.IsValid,
                    ErrorMessage = r.ErrorMessage,
                    ReadingStatus = r.ReadingStatus,
                    DeviceName = r.Device.Name,
                    ParameterName = r.DeviceParameter.Name,
                    ParameterCode = r.DeviceParameter.Code,
                    Unit = r.DeviceParameter.Unit,
                    DecimalPlaces = r.DeviceParameter.DecimalPlaces
                })
                .ToListAsync();

            var totalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize);

            var result = new DeviceReadingListDto
            {
                Readings = readings,
                TotalCount = totalCount,
                PageNumber = query.PageNumber,
                PageSize = query.PageSize,
                TotalPages = totalPages,
                HasPreviousPage = query.PageNumber > 1,
                HasNextPage = query.PageNumber < totalPages
            };

            return Ok(result);
        }

        /// <summary>
        /// Lấy dữ liệu đọc theo ID với kiểm tra kết nối
        /// </summary>
        /// <param name="id">ID của dữ liệu đọc</param>
        /// <returns>Thông tin dữ liệu đọc</returns>
        [HttpGet("{id}")]
        public async Task<ActionResult<DeviceReadingDto>> GetDeviceReading(int id)
        {
            var reading = await _context.DeviceReadings
                .Include(r => r.Device)
                .Include(r => r.DeviceParameter)
                .Where(r => r.Id == id)
                .Select(r => new DeviceReadingDto
                {
                    Id = r.Id,
                    DeviceId = r.DeviceId,
                    DeviceParameterId = r.DeviceParameterId,
                    Value = r.Value,
                    ReadingTime = r.ReadingTime,
                    IsValid = r.IsValid,
                    ErrorMessage = r.ErrorMessage,
                    ReadingStatus = r.ReadingStatus,
                    DeviceName = r.Device.Name,
                    ParameterName = r.DeviceParameter.Name,
                    ParameterCode = r.DeviceParameter.Code,
                    Unit = r.DeviceParameter.Unit,
                    DecimalPlaces = r.DeviceParameter.DecimalPlaces
                })
                .FirstOrDefaultAsync();

            if (reading == null)
            {
                return NotFound($"Không tìm thấy dữ liệu đọc với ID: {id}");
            }

            // Kiểm tra trạng thái kết nối thiết bị
            var (isConnected, errorMessage) = await CheckDeviceConnection(reading.DeviceId);
            if (!isConnected)
            {
                _logger.LogWarning($"Thiết bị {reading.DeviceId} không kết nối khi đọc dữ liệu {id}: {errorMessage}");
            }

            return Ok(reading);
        }

        /// <summary>
        /// Lấy giá trị hiện tại của tất cả thiết bị với kiểm tra kết nối
        /// </summary>
        /// <returns>Danh sách giá trị hiện tại của thiết bị</returns>
        [HttpGet("current")]
        public async Task<ActionResult<IEnumerable<DeviceCurrentValuesDto>>> GetCurrentValues()
        {
            var devices = await _context.Devices
                .Where(d => d.IsActive)
                .ToListAsync();

            var result = new List<DeviceCurrentValuesDto>();

            foreach (var device in devices)
            {
                // Kiểm tra trạng thái kết nối thiết bị
                var (isConnected, errorMessage) = await CheckDeviceConnection(device.Id);

                var deviceDto = new DeviceCurrentValuesDto
                {
                    DeviceId = device.Id,
                    DeviceName = device.Name,
                    IpAddress = device.IpAddress,
                    IsConnected = isConnected,
                    LastUpdateTime = device.LastUpdated,
                    ErrorMessage = isConnected ? null : errorMessage,
                                    Parameters = device.DeviceReadings
                    .Where(r => r.ReadingTime > DateTime.Now.AddMinutes(-5))
                    .GroupBy(r => r.DeviceParameterId)
                        .Select(g => g.OrderByDescending(r => r.ReadingTime).First())
                        .Select(r => new ParameterValueDto
                        {
                            ParameterId = r.DeviceParameterId,
                            Name = r.DeviceParameter.Name,
                            Code = r.DeviceParameter.Code,
                            Value = r.Value,
                            Unit = r.DeviceParameter.Unit,
                            DecimalPlaces = r.DeviceParameter.DecimalPlaces,
                            IsValid = r.IsValid,
                            ErrorMessage = r.ErrorMessage,
                            ReadingTime = r.ReadingTime
                        })
                        .ToList()
                };

                result.Add(deviceDto);
            }

            return Ok(result);
        }

        /// <summary>
        /// Lấy giá trị hiện tại của thiết bị theo ID với kiểm tra kết nối
        /// </summary>
        /// <param name="deviceId">ID của thiết bị</param>
        /// <returns>Giá trị hiện tại của thiết bị</returns>
        [HttpGet("current/{deviceId}")]
        public async Task<ActionResult<DeviceCurrentValuesDto>> GetCurrentValuesByDevice(int deviceId)
        {
            var device = await _context.Devices
                .Where(d => d.Id == deviceId && d.IsActive)
                .FirstOrDefaultAsync();

            if (device == null)
            {
                return NotFound($"Không tìm thấy thiết bị với ID: {deviceId}");
            }

            // Kiểm tra trạng thái kết nối thiết bị
            var (isConnected, errorMessage) = await CheckDeviceConnection(deviceId);

            var deviceDto = new DeviceCurrentValuesDto
            {
                DeviceId = device.Id,
                DeviceName = device.Name,
                IpAddress = device.IpAddress,
                IsConnected = isConnected,
                LastUpdateTime = device.LastUpdated,
                ErrorMessage = isConnected ? null : errorMessage,
                Parameters = device.DeviceReadings
                    .Where(r => r.ReadingTime > DateTime.Now.AddMinutes(-5))
                    .GroupBy(r => r.DeviceParameterId)
                    .Select(g => g.OrderByDescending(r => r.ReadingTime).First())
                    .Select(r => new ParameterValueDto
                    {
                        ParameterId = r.DeviceParameterId,
                        Name = r.DeviceParameter.Name,
                        Code = r.DeviceParameter.Code,
                        Value = r.Value,
                        Unit = r.DeviceParameter.Unit,
                        DecimalPlaces = r.DeviceParameter.DecimalPlaces,
                        IsValid = r.IsValid,
                        ErrorMessage = r.ErrorMessage,
                        ReadingTime = r.ReadingTime
                    })
                    .ToList()
            };

            return Ok(deviceDto);
        }

        /// <summary>
        /// Thêm dữ liệu đọc mới với kiểm tra kết nối
        /// </summary>
        /// <param name="readingDto">Thông tin dữ liệu đọc</param>
        /// <returns>Dữ liệu đọc đã tạo</returns>
        [HttpPost]
        public async Task<ActionResult<DeviceReadingDto>> CreateDeviceReading(DeviceReadingCreateDto readingDto)
        {
            // Validate device exists
            var device = await _context.Devices.FindAsync(readingDto.DeviceId);
            if (device == null)
            {
                return BadRequest($"Không tìm thấy thiết bị với ID: {readingDto.DeviceId}");
            }

            // Validate parameter exists
            var parameter = await _context.DeviceParameters.FindAsync(readingDto.DeviceParameterId);
            if (parameter == null)
            {
                return BadRequest($"Không tìm thấy tham số với ID: {readingDto.DeviceParameterId}");
            }

            // Kiểm tra trạng thái kết nối thiết bị
            var (isConnected, errorMessage) = await CheckDeviceConnection(readingDto.DeviceId);
            
            // Nếu không kết nối được, cập nhật thông tin lỗi
            if (!isConnected)
            {
                readingDto.IsValid = false;
                readingDto.ErrorMessage = errorMessage ?? "Không thể kết nối tới thiết bị";
                readingDto.ReadingStatus = "Error";
                _logger.LogWarning($"Thiết bị {readingDto.DeviceId} không kết nối khi tạo dữ liệu đọc: {errorMessage}");
            }

            var reading = new DeviceReading
            {
                DeviceId = readingDto.DeviceId,
                DeviceParameterId = readingDto.DeviceParameterId,
                Value = readingDto.Value,
                ReadingTime = readingDto.ReadingTime ?? DateTime.Now,
                IsValid = readingDto.IsValid,
                ErrorMessage = readingDto.ErrorMessage,
                ReadingStatus = readingDto.ReadingStatus
            };

            _context.DeviceReadings.Add(reading);
            await _context.SaveChangesAsync();

            // Update device last updated time
            device.LastUpdated = DateTime.Now;
            await _context.SaveChangesAsync();

            // Kiểm tra cảnh báo cho TẤT CẢ readings (không chỉ IsValid)
            try
            {
                var alarms = await _alarmService.CheckAlarmsAsync(reading.DeviceId, reading.DeviceParameterId, reading.Value);
                if (alarms.Any())
                {
                    _logger.LogWarning($"Alarms triggered for device {reading.DeviceId}, parameter {reading.DeviceParameterId}: {alarms.Count} alarms");
                    
                    // Gửi notification qua SignalR
                    await _hubContext.Clients.All.SendAsync("AlarmTriggered", alarms);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking alarms for reading {ReadingId}", reading.Id);
            }

            var result = new DeviceReadingDto
            {
                Id = reading.Id,
                DeviceId = reading.DeviceId,
                DeviceParameterId = reading.DeviceParameterId,
                Value = reading.Value,
                ReadingTime = reading.ReadingTime,
                IsValid = reading.IsValid,
                ErrorMessage = reading.ErrorMessage,
                ReadingStatus = reading.ReadingStatus,
                DeviceName = device.Name,
                ParameterName = parameter.Name,
                ParameterCode = parameter.Code,
                Unit = parameter.Unit,
                DecimalPlaces = parameter.DecimalPlaces
            };

            return CreatedAtAction(nameof(GetDeviceReading), new { id = reading.Id }, result);
        }

        /// <summary>
        /// Xóa dữ liệu đọc cũ
        /// </summary>
        /// <param name="olderThanDays">Xóa dữ liệu cũ hơn số ngày</param>
        /// <returns>Số lượng record đã xóa</returns>
        [HttpDelete("cleanup")]
        public async Task<ActionResult<int>> CleanupOldReadings([FromQuery] int olderThanDays = 30)
        {
            var cutoffDate = DateTime.Now.AddDays(-olderThanDays);
            
            var oldReadings = await _context.DeviceReadings
                .Where(r => r.ReadingTime < cutoffDate)
                .ToListAsync();

            if (oldReadings.Any())
            {
                _context.DeviceReadings.RemoveRange(oldReadings);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"Đã xóa {oldReadings.Count} dữ liệu đọc cũ hơn {olderThanDays} ngày");
            }

            return Ok(oldReadings.Count);
        }

        /// <summary>
        /// Lấy dữ liệu hiện tại của một thiết bị theo DeviceID (không bao gồm lịch sử để tối ưu hiệu suất)
        /// </summary>
        /// <param name="deviceId">ID của thiết bị</param>
        /// <returns>Dữ liệu hiện tại của thiết bị bao gồm tất cả parameter</returns>
        [HttpGet("device/{deviceId}/all")]
        public async Task<ActionResult<DeviceAllDataDto>> GetDeviceAllData(int deviceId)
        {
            try
            {
                // Kiểm tra thiết bị tồn tại
                var device = await _context.Devices
                    .Include(d => d.DeviceReadings)
                    .ThenInclude(r => r.DeviceParameter)
                    .Where(d => d.Id == deviceId && d.IsActive)
                    .FirstOrDefaultAsync();

                if (device == null)
                {
                    return NotFound($"Không tìm thấy thiết bị với ID: {deviceId}");
                }

                // Kiểm tra trạng thái kết nối thiết bị
                var (isConnected, errorMessage) = await CheckDeviceConnection(deviceId);

                // Lấy tất cả parameter của thiết bị
                var parameters = await _context.DeviceParameters
                    .Where(p => p.IsActive)
                    .OrderBy(p => p.DisplayOrder)
                    .ToListAsync();

                // Lấy dữ liệu mới nhất cho mỗi parameter
                var latestReadings = new List<ParameterLatestDataDto>();

                foreach (var parameter in parameters)
                {
                    var latestReading = device.DeviceReadings
                        .Where(r => r.DeviceParameterId == parameter.Id)
                        .OrderByDescending(r => r.ReadingTime)
                        .FirstOrDefault();

                    var parameterData = new ParameterLatestDataDto
                    {
                        ParameterId = parameter.Id,
                        ParameterName = parameter.Name,
                        ParameterCode = parameter.Code,
                        Description = parameter.Description,
                        Unit = parameter.Unit,
                        DecimalPlaces = parameter.DecimalPlaces,
                        MinValue = parameter.MinValue,
                        MaxValue = parameter.MaxValue,
                        RegisterAddress = parameter.RegisterAddress,
                        FunctionCode = parameter.FunctionCode,
                        DataType = parameter.DataType,
                        DisplayOrder = parameter.DisplayOrder,
                        IsActive = parameter.IsActive,
                        LatestReading = latestReading != null ? new DeviceReadingDto
                        {
                            Id = latestReading.Id,
                            DeviceId = latestReading.DeviceId,
                            DeviceParameterId = latestReading.DeviceParameterId,
                            Value = latestReading.Value,
                            ReadingTime = latestReading.ReadingTime,
                            IsValid = latestReading.IsValid,
                            ErrorMessage = latestReading.ErrorMessage,
                            ReadingStatus = latestReading.ReadingStatus,
                                                    DeviceName = device.Name ?? "Unknown",
                        ParameterName = parameter.Name ?? "Unknown",
                        ParameterCode = parameter.Code ?? "Unknown",
                        Unit = parameter.Unit ?? "",
                        DecimalPlaces = parameter.DecimalPlaces
                        } : null
                    };

                    latestReadings.Add(parameterData);
                }

                var result = new DeviceAllDataDto
                {
                    DeviceId = device.Id,
                    DeviceName = device.Name,
                    IpAddress = device.IpAddress,
                    Port = device.Port,
                    SlaveId = device.SlaveId,
                    Protocol = device.Protocol.ToString(),
                    Timeout = device.Timeout,
                    IsConnected = isConnected,
                    LastUpdated = device.LastUpdated,
                    ErrorMessage = isConnected ? null : errorMessage,
                    TotalParameters = parameters.Count,
                    ActiveParameters = parameters.Count(p => p.IsActive),
                    TotalReadings = device.DeviceReadings.Count,
                    Parameters = latestReadings,
                    HistoryReadings = new List<DeviceReadingDto>(), // Bỏ phần history để giảm tải
                    Summary = new DeviceDataSummaryDto
                    {
                        ValidReadings = device.DeviceReadings.Count(r => r.IsValid),
                        InvalidReadings = device.DeviceReadings.Count(r => !r.IsValid),
                        ErrorReadings = device.DeviceReadings.Count(r => r.ReadingStatus == "Error"),
                        LastReadingTime = device.DeviceReadings.Any() ? device.DeviceReadings.Max(r => r.ReadingTime) : null,
                        FirstReadingTime = device.DeviceReadings.Any() ? device.DeviceReadings.Min(r => r.ReadingTime) : null
                    }
                };

                _logger.LogInformation($"Lấy dữ liệu hiện tại thiết bị {device.Name} (ID: {deviceId}): {parameters.Count} parameters (không bao gồm lịch sử để tối ưu hiệu suất)");

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi lấy tất cả dữ liệu thiết bị {deviceId}");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Lấy lịch sử dữ liệu của thiết bị (tối đa 100 record gần nhất)
        /// </summary>
        /// <param name="deviceId">ID của thiết bị</param>
        /// <param name="limit">Số lượng record tối đa (mặc định: 100)</param>
        /// <returns>Lịch sử dữ liệu của thiết bị</returns>
        [HttpGet("device/{deviceId}/history")]
        public async Task<ActionResult<List<DeviceReadingDto>>> GetDeviceHistory(int deviceId, [FromQuery] int limit = 100)
        {
            try
            {
                // Kiểm tra thiết bị tồn tại
                var device = await _context.Devices.FindAsync(deviceId);
                if (device == null)
                {
                    return NotFound($"Không tìm thấy thiết bị với ID: {deviceId}");
                }

                // Lấy lịch sử dữ liệu
                var historyReadings = await _context.DeviceReadings
                    .Include(r => r.DeviceParameter)
                    .Where(r => r.DeviceId == deviceId)
                    .OrderByDescending(r => r.ReadingTime)
                    .Take(limit)
                    .Select(r => new DeviceReadingDto
                    {
                        Id = r.Id,
                        DeviceId = r.DeviceId,
                        DeviceParameterId = r.DeviceParameterId,
                        Value = r.Value,
                        ReadingTime = r.ReadingTime,
                        IsValid = r.IsValid,
                        ErrorMessage = r.ErrorMessage,
                        ReadingStatus = r.ReadingStatus,
                        DeviceName = device.Name,
                        ParameterName = r.DeviceParameter.Name,
                        ParameterCode = r.DeviceParameter.Code,
                        Unit = r.DeviceParameter.Unit,
                        DecimalPlaces = r.DeviceParameter.DecimalPlaces
                    })
                    .ToListAsync();

                _logger.LogInformation($"Lấy lịch sử thiết bị {device.Name} (ID: {deviceId}): {historyReadings.Count} records");

                return Ok(historyReadings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi lấy lịch sử thiết bị {deviceId}");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Lấy dữ liệu của một parameter cụ thể của thiết bị
        /// </summary>
        /// <param name="deviceId">ID của thiết bị</param>
        /// <param name="parameterId">ID của parameter</param>
        /// <param name="limit">Số lượng record tối đa (mặc định: 50)</param>
        /// <returns>Dữ liệu của parameter</returns>
        [HttpGet("device/{deviceId}/parameter/{parameterId}")]
        public async Task<ActionResult<ParameterDataDto>> GetParameterData(int deviceId, int parameterId, [FromQuery] int limit = 50)
        {
            try
            {
                // Kiểm tra thiết bị tồn tại
                var device = await _context.Devices.FindAsync(deviceId);
                if (device == null)
                {
                    return NotFound($"Không tìm thấy thiết bị với ID: {deviceId}");
                }

                // Kiểm tra parameter tồn tại
                var parameter = await _context.DeviceParameters.FindAsync(parameterId);
                if (parameter == null)
                {
                    return NotFound($"Không tìm thấy parameter với ID: {parameterId}");
                }

                // Kiểm tra trạng thái kết nối thiết bị
                var (isConnected, errorMessage) = await CheckDeviceConnection(deviceId);

                // Lấy dữ liệu của parameter
                var readings = await _context.DeviceReadings
                    .Where(r => r.DeviceId == deviceId && r.DeviceParameterId == parameterId)
                    .OrderByDescending(r => r.ReadingTime)
                    .Take(limit)
                    .Select(r => new DeviceReadingDto
                    {
                        Id = r.Id,
                        DeviceId = r.DeviceId,
                        DeviceParameterId = r.DeviceParameterId,
                        Value = r.Value,
                        ReadingTime = r.ReadingTime,
                        IsValid = r.IsValid,
                        ErrorMessage = r.ErrorMessage,
                        ReadingStatus = r.ReadingStatus,
                        DeviceName = device.Name,
                        ParameterName = parameter.Name,
                        ParameterCode = parameter.Code,
                        Unit = parameter.Unit,
                        DecimalPlaces = parameter.DecimalPlaces
                    })
                    .ToListAsync();

                var result = new ParameterDataDto
                {
                    DeviceId = deviceId,
                    DeviceName = device.Name ?? "Unknown",
                    ParameterId = parameterId,
                    ParameterName = parameter.Name ?? "Unknown",
                    ParameterCode = parameter.Code ?? "Unknown",
                    Description = parameter.Description ?? "",
                    Unit = parameter.Unit ?? "",
                    DecimalPlaces = parameter.DecimalPlaces,
                    MinValue = parameter.MinValue,
                    MaxValue = parameter.MaxValue,
                    RegisterAddress = parameter.RegisterAddress,
                    FunctionCode = parameter.FunctionCode,
                    IsConnected = isConnected,
                    ErrorMessage = isConnected ? null : errorMessage,
                    TotalReadings = readings.Count,
                    ValidReadings = readings.Count(r => r.IsValid),
                    InvalidReadings = readings.Count(r => !r.IsValid),
                    ErrorReadings = readings.Count(r => r.ReadingStatus == "Error"),
                    LatestReading = readings.FirstOrDefault(),
                    Readings = readings,
                    Summary = new ParameterDataSummaryDto
                    {
                        MinValue = readings.Any() ? readings.Min(r => r.Value) : 0,
                        MaxValue = readings.Any() ? readings.Max(r => r.Value) : 0,
                        AverageValue = readings.Any() ? readings.Average(r => r.Value) : 0,
                        LastReadingTime = readings.Any() ? readings.Max(r => r.ReadingTime) : null,
                        FirstReadingTime = readings.Any() ? readings.Min(r => r.ReadingTime) : null
                    }
                };

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi lấy dữ liệu parameter {parameterId} của thiết bị {deviceId}");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Lấy thống kê dữ liệu của thiết bị
        /// </summary>
        /// <param name="deviceId">ID của thiết bị</param>
        /// <returns>Thống kê dữ liệu</returns>
        [HttpGet("device/{deviceId}/stats")]
        public async Task<ActionResult<DeviceStatsDto>> GetDeviceStats(int deviceId)
        {
            try
            {
                // Kiểm tra thiết bị tồn tại
                var device = await _context.Devices
                    .Include(d => d.DeviceReadings)
                    .Where(d => d.Id == deviceId && d.IsActive)
                    .FirstOrDefaultAsync();

                if (device == null)
                {
                    return NotFound($"Không tìm thấy thiết bị với ID: {deviceId}");
                }

                // Kiểm tra trạng thái kết nối thiết bị
                var (isConnected, errorMessage) = await CheckDeviceConnection(deviceId);

                // Lấy thống kê theo parameter
                var parameterStats = await _context.DeviceReadings
                    .Include(r => r.DeviceParameter)
                    .Where(r => r.DeviceId == deviceId)
                    .GroupBy(r => r.DeviceParameterId)
                    .Select(g => new ParameterStatsDto
                    {
                        ParameterId = g.Key,
                        ParameterName = g.First().DeviceParameter.Name,
                        ParameterCode = g.First().DeviceParameter.Code,
                        TotalReadings = g.Count(),
                        ValidReadings = g.Count(r => r.IsValid),
                        InvalidReadings = g.Count(r => !r.IsValid),
                        ErrorReadings = g.Count(r => r.ReadingStatus == "Error"),
                        MinValue = g.Min(r => r.Value),
                        MaxValue = g.Max(r => r.Value),
                        AverageValue = g.Average(r => r.Value),
                        LastReadingTime = g.Max(r => r.ReadingTime),
                        FirstReadingTime = g.Min(r => r.ReadingTime)
                    })
                    .ToListAsync();

                var result = new DeviceStatsDto
                {
                    DeviceId = deviceId,
                    DeviceName = device.Name,
                    IpAddress = device.IpAddress,
                    IsConnected = isConnected,
                    ErrorMessage = isConnected ? null : errorMessage,
                    TotalReadings = device.DeviceReadings.Count,
                    ValidReadings = device.DeviceReadings.Count(r => r.IsValid),
                    InvalidReadings = device.DeviceReadings.Count(r => !r.IsValid),
                    ErrorReadings = device.DeviceReadings.Count(r => r.ReadingStatus == "Error"),
                    LastReadingTime = device.DeviceReadings.Any() ? device.DeviceReadings.Max(r => r.ReadingTime) : null,
                    FirstReadingTime = device.DeviceReadings.Any() ? device.DeviceReadings.Min(r => r.ReadingTime) : null,
                    ParameterStats = parameterStats,
                    Summary = new DeviceStatsSummaryDto
                    {
                        TotalParameters = parameterStats.Count,
                        ActiveParameters = parameterStats.Count(p => p.TotalReadings > 0),
                        SuccessRate = device.DeviceReadings.Any() ? 
                            (double)device.DeviceReadings.Count(r => r.IsValid) / device.DeviceReadings.Count * 100 : 0,
                        ErrorRate = device.DeviceReadings.Any() ? 
                            (double)device.DeviceReadings.Count(r => r.ReadingStatus == "Error") / device.DeviceReadings.Count * 100 : 0
                    }
                };

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi lấy thống kê thiết bị {deviceId}");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Test đọc register cụ thể
        /// </summary>
        /// <param name="deviceId">ID thiết bị</param>
        /// <param name="registerAddress">Địa chỉ register</param>
        /// <returns>Giá trị register</returns>
        [HttpGet("device/{deviceId}/register/{registerAddress}")]
        public async Task<ActionResult<RegisterTestResult>> TestRegister(int deviceId, ushort registerAddress)
        {
            try
            {
                var device = await _context.Devices.FindAsync(deviceId);
                if (device == null)
                {
                    return NotFound($"Không tìm thấy thiết bị với ID: {deviceId}");
                }

                // Tạo service instance riêng
                var pm5320Service = CreateServiceInstance();

                // Cập nhật cấu hình từ thiết bị
                var deviceConfig = new ProtocolConfig
                {
                    IpAddress = device.IpAddress,
                    Port = device.Port,
                    SlaveId = device.SlaveId,
                    Timeout = device.Timeout,
                    Protocol = device.Protocol
                };

                pm5320Service.UpdateConfig(deviceConfig);

                // Test kết nối trước
                var isConnected = await pm5320Service.TestConnectionAsync();
                if (!isConnected)
                {
                    return BadRequest($"Không thể kết nối tới thiết bị {device.Name} ({device.IpAddress}:{device.Port})");
                }

                // Đọc register cụ thể
                var result = await ReadSpecificRegister(pm5320Service, registerAddress);

                var testResult = new RegisterTestResult
                {
                    DeviceId = deviceId,
                    DeviceName = device.Name,
                    IpAddress = device.IpAddress,
                    RegisterAddress = registerAddress,
                    IsConnected = isConnected,
                    Success = result.success,
                    RawValue1 = result.reg1,
                    RawValue2 = result.reg2,
                    FloatValue = result.success ? ConvertRegistersToFloat(result.reg1, result.reg2) : 0,
                    HexValue1 = $"0x{result.reg1:X4}",
                    HexValue2 = $"0x{result.reg2:X4}",
                    TestTime = DateTime.Now
                };

                _logger.LogInformation($"Test register {registerAddress} từ thiết bị {device.Name}: {(result.success ? "Thành công" : "Thất bại")}");

                return Ok(testResult);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi test register {registerAddress} của thiết bị {deviceId}");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Đọc register cụ thể từ thiết bị
        /// </summary>
        private async Task<(bool success, ushort reg1, ushort reg2)> ReadSpecificRegister(IPM5320Service pm5320Service, ushort registerAddress)
        {
            try
            {
                using var client = new TcpClient();
                client.ReceiveTimeout = 5000;
                client.SendTimeout = 5000;

                var config = pm5320Service.GetCurrentConfig();
                await client.ConnectAsync(config.IpAddress, config.Port);
                
                var stream = client.GetStream();
                return await ReadModbusRegisters(stream, registerAddress, config.SlaveId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi đọc register {registerAddress}");
                return (false, 0, 0);
            }
        }

        /// <summary>
        /// Đọc Modbus registers
        /// </summary>
        private async Task<(bool success, ushort reg1, ushort reg2)> ReadModbusRegisters(NetworkStream stream, ushort address, byte slaveId)
        {
            try
            {
                var request = new byte[12];
                
                // MBAP Header
                request[0] = 0x00;                           // Transaction ID High
                request[1] = 0x01;                           // Transaction ID Low
                request[2] = 0x00;                           // Protocol ID High
                request[3] = 0x00;                           // Protocol ID Low
                request[4] = 0x00;                           // Length High
                request[5] = 0x06;                           // Length Low (6 bytes follow)
                request[6] = slaveId;                        // Unit ID
                
                // PDU
                request[7] = 0x03;                           // Function Code (Holding Registers)
                request[8] = (byte)(address >> 8);           // Starting Address High
                request[9] = (byte)(address & 0xFF);         // Starting Address Low
                request[10] = 0x00;                          // Quantity High
                request[11] = 0x02;                          // Quantity Low (2 registers)
                
                // Gửi request
                await stream.WriteAsync(request, 0, request.Length);
                
                // Đọc response
                var response = new byte[13]; // MBAP + FC + byte_count + 4 data bytes
                int totalRead = 0;
                
                while (totalRead < response.Length)
                {
                    int read = await stream.ReadAsync(response, totalRead, response.Length - totalRead);
                    if (read == 0) break;
                    totalRead += read;
                }
                
                if (totalRead >= 9 && response[7] == 0x03 && response[8] == 4)
                {
                    ushort reg1 = (ushort)((response[9] << 8) | response[10]);
                    ushort reg2 = (ushort)((response[11] << 8) | response[12]);
                    return (true, reg1, reg2);
                }
                
                return (false, 0, 0);
            }
            catch (Exception ex)
            {
                _logger.LogDebug("Lỗi khi đọc registers: {Error}", ex.Message);
                return (false, 0, 0);
            }
        }

        /// <summary>
        /// Chuyển đổi 2 registers thành float
        /// </summary>
        private float ConvertRegistersToFloat(ushort reg1, ushort reg2)
        {
            // Handle special pattern 0x80008000
            if (reg1 == 0x8000 && reg2 == 0x8000)
            {
                return 0.0f; // Interpret as no data/zero
            }
            
            // If both registers are 0, return 0
            if (reg1 == 0 && reg2 == 0)
            {
                return 0.0f;
            }
            
            // Try different byte orders to decode float
            try
            {
                // Big endian (most common for Modbus)
                byte[] bytes_be = { 
                    (byte)(reg1 >> 8), 
                    (byte)(reg1 & 0xFF), 
                    (byte)(reg2 >> 8), 
                    (byte)(reg2 & 0xFF) 
                };
                float value_be = BitConverter.ToSingle(bytes_be, 0);
                
                if (!float.IsNaN(value_be) && !float.IsInfinity(value_be))
                    return value_be;
                
                // Little endian
                byte[] bytes_le = { 
                    (byte)(reg2 & 0xFF), 
                    (byte)(reg2 >> 8), 
                    (byte)(reg1 & 0xFF), 
                    (byte)(reg1 >> 8) 
                };
                float value_le = BitConverter.ToSingle(bytes_le, 0);
                
                if (!float.IsNaN(value_le) && !float.IsInfinity(value_le))
                    return value_le;
                
                // Modbus swapped (register order swapped)
                byte[] bytes_sw = { 
                    (byte)(reg2 >> 8), 
                    (byte)(reg2 & 0xFF), 
                    (byte)(reg1 >> 8), 
                    (byte)(reg1 & 0xFF) 
                };
                float value_sw = BitConverter.ToSingle(bytes_sw, 0);
                
                if (!float.IsNaN(value_sw) && !float.IsInfinity(value_sw))
                    return value_sw;
                
                // If all conversions fail, return 0
                return 0.0f;
            }
            catch
            {
                return 0.0f;
            }
        }
    }
} 