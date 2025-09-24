using Microsoft.AspNetCore.Mvc;
using PM5320Manager.Models;
using PM5320Manager.Services;
using PM5320Manager.Data;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace PM5320Manager.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DeviceChartController : ControllerBase
    {
        private readonly IPM5320Service _pm5320Service;
        private readonly ApplicationDbContext _context;
        private readonly ILogger<DeviceChartController> _logger;

        public DeviceChartController(IPM5320Service pm5320Service, ApplicationDbContext context, ILogger<DeviceChartController> logger)
        {
            _pm5320Service = pm5320Service;
            _context = context;
            _logger = logger;
        }

        [HttpGet("devices")]
        public async Task<IActionResult> GetDevices()
        {
            try
            {
                // Lấy danh sách thiết bị thật từ database
                var devices = await _context.Devices
                    .Select(d => new {
                        id = d.Id,
                        name = d.Name,
                        status = d.IsActive ? "online" : "offline",
                        isActive = d.IsActive,
                        ipAddress = d.IpAddress,
                        area = d.AreaId != null ? "N/A" : "N/A" // Tạm thời fix lỗi Area
                    })
                    .ToListAsync();

                return Ok(devices);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("device/{deviceId}/data")]
        public async Task<IActionResult> GetDeviceData(int deviceId, [FromQuery] string parameter = "Voltage", [FromQuery] int limit = 100)
        {
            try
            {
                // Lấy dữ liệu thật từ DB, filter theo DeviceParameter.Code
                var readings = await _context.DeviceReadings
                    .Where(r => r.DeviceId == deviceId && r.DeviceParameter.Code == parameter)
                    .OrderByDescending(r => r.ReadingTime)
                    .Take(limit)
                    .Select(r => new {
                        readingTime = r.ReadingTime,
                        value = r.Value,
                        unit = r.DeviceParameter.Unit
                    })
                    .ToListAsync();

                var labels = readings.Select(r => r.readingTime.ToString("HH:mm:ss")).ToList();
                var data = readings.Select(r => r.value).ToList();

                var chartData = new
                {
                    labels = labels,
                    datasets = new[]
                    {
                        new
                        {
                            label = parameter,
                            data = data,
                            borderColor = "rgb(75, 192, 192)",
                            backgroundColor = "rgba(75, 192, 192, 0.2)"
                        }
                    }
                };

                return Ok(chartData);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("device/{deviceId}/latest")]
        public async Task<IActionResult> GetLatestDeviceData(int deviceId)
        {
            try
            {
                // Lấy dữ liệu mới nhất từ database
                var latestReadings = await _context.DeviceReadings
                    .Where(r => r.DeviceId == deviceId)
                    .GroupBy(r => r.DeviceParameter.Code)
                    .Select(g => g.OrderByDescending(x => x.ReadingTime).FirstOrDefault())
                    .Where(r => r != null)
                    .Select(r => new {
                        code = r.DeviceParameter.Code,
                        value = r.Value,
                        unit = r.DeviceParameter.Unit,
                        readingTime = r.ReadingTime
                    })
                    .ToListAsync();

                // Tạo object với các giá trị chính
                var data = new
                {
                    voltage = latestReadings.FirstOrDefault(r => r.code.StartsWith("VOLTAGE"))?.value ?? 0,
                    current = latestReadings.FirstOrDefault(r => r.code.StartsWith("CURRENT"))?.value ?? 0,
                    power = latestReadings.FirstOrDefault(r => r.code.StartsWith("ACTIVE_POWER"))?.value ?? 0,
                    frequency = latestReadings.FirstOrDefault(r => r.code.StartsWith("FREQUENCY"))?.value ?? 0,
                    powerFactor = latestReadings.FirstOrDefault(r => r.code.StartsWith("POWER_FACTOR"))?.value ?? 0,
                    timestamp = DateTime.Now,
                    readings = latestReadings
                };

                return Ok(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("device/{deviceId}/statistics")]
        public async Task<IActionResult> GetDeviceStatistics(int deviceId, [FromQuery] DateTime? startDate = null, [FromQuery] DateTime? endDate = null)
        {
            try
            {
                var query = _context.DeviceReadings.Where(r => r.DeviceId == deviceId);
                
                if (startDate.HasValue)
                    query = query.Where(r => r.ReadingTime >= startDate.Value);
                if (endDate.HasValue)
                    query = query.Where(r => r.ReadingTime <= endDate.Value);

                var statistics = await query
                    .GroupBy(r => r.DeviceParameter.Code)
                    .Select(g => new {
                        parameter = g.Key,
                        min = g.Min(r => r.Value),
                        max = g.Max(r => r.Value),
                        avg = g.Average(r => r.Value),
                        count = g.Count(),
                        unit = g.First().DeviceParameter.Unit
                    })
                    .ToListAsync();

                var totalReadings = await query.CountAsync();
                var timeRange = new
                {
                    start = startDate ?? DateTime.Now.AddDays(-7),
                    end = endDate ?? DateTime.Now
                };

                return Ok(new
                {
                    statistics = statistics,
                    totalReadings = totalReadings,
                    timeRange = timeRange
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPost("device/{deviceId}/export")]
        public async Task<IActionResult> ExportDeviceData(int deviceId, [FromQuery] DateTime? startDate = null, [FromQuery] DateTime? endDate = null, [FromQuery] string format = "csv")
        {
            try
            {
                var query = _context.DeviceReadings.Where(r => r.DeviceId == deviceId);
                
                if (startDate.HasValue)
                    query = query.Where(r => r.ReadingTime >= startDate.Value);
                if (endDate.HasValue)
                    query = query.Where(r => r.ReadingTime <= endDate.Value);

                var exportData = await query
                    .OrderByDescending(r => r.ReadingTime)
                    .Select(r => new
                    {
                        timestamp = r.ReadingTime,
                        parameterCode = r.DeviceParameter.Code,
                        parameterName = r.DeviceParameter.Name,
                        value = r.Value,
                        unit = r.DeviceParameter.Unit,
                        deviceName = r.Device.Name
                    })
                    .ToListAsync();

                if (format.ToLower() == "json")
                {
                    return Ok(new
                    {
                        deviceId = deviceId,
                        totalRecords = exportData.Count,
                        data = exportData
                    });
                }
                else
                {
                    // CSV format
                    return Ok(new
                    {
                        deviceId = deviceId,
                        totalRecords = exportData.Count,
                        data = exportData
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("dashboard/statistics")]
        public async Task<IActionResult> GetDashboardStatistics()
        {
            try
            {
                var totalDevices = await _context.Devices.CountAsync();
                var activeDevices = await _context.Devices.CountAsync(d => d.IsActive);
                var totalReadings = await _context.DeviceReadings.CountAsync();
                var alarmCount = await _context.Alarms.CountAsync(a => a.Status == "Active");

                var statistics = new
                {
                    totalDevices = totalDevices,
                    activeDevices = activeDevices,
                    totalReadings = totalReadings,
                    alarmCount = alarmCount,
                    lastUpdate = DateTime.Now
                };

                return Ok(statistics);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("device/{deviceId}/grouped-parameters")]
        public async Task<IActionResult> GetGroupedParameters(int deviceId, [FromQuery] string groups = "voltage,current,power,frequency,energy", [FromQuery] int limit = 100, [FromQuery] DateTime? startDate = null, [FromQuery] DateTime? endDate = null)
        {
            try
            {
                var groupList = groups.Split(',').Select(g => g.Trim().ToLower()).ToList();
                var parameterQuery = _context.DeviceParameters.AsQueryable();

                var codes = new List<string>();
                if (groupList.Contains("voltage"))
                    codes.AddRange(parameterQuery.Where(p => p.Code.StartsWith("VOLTAGE_")).Select(p => p.Code));
                if (groupList.Contains("current"))
                    codes.AddRange(parameterQuery.Where(p => p.Code.StartsWith("CURRENT_")).Select(p => p.Code));
                if (groupList.Contains("power"))
                    codes.AddRange(parameterQuery.Where(p => p.Code.StartsWith("ACTIVE_POWER_") || p.Code.StartsWith("REACTIVE_POWER_") || p.Code.StartsWith("APPARENT_POWER_")).Select(p => p.Code));
                if (groupList.Contains("frequency"))
                    codes.AddRange(parameterQuery.Where(p => p.Code.StartsWith("FREQUENCY")).Select(p => p.Code));
                if (groupList.Contains("energy"))
                    codes.AddRange(parameterQuery.Where(p => p.Code.Contains("ENERGY")).Select(p => p.Code));

                codes = codes.Distinct().ToList();

                var query = _context.DeviceReadings
                    .Where(r => r.DeviceId == deviceId && codes.Contains(r.DeviceParameter.Code));

                // Thêm filter theo thời gian nếu có
                if (startDate.HasValue)
                    query = query.Where(r => r.ReadingTime >= startDate.Value);
                if (endDate.HasValue)
                    query = query.Where(r => r.ReadingTime <= endDate.Value);

                var readings = await query
                    .OrderByDescending(r => r.ReadingTime)
                    .Take(limit * codes.Count)
                    .Select(r => new {
                        r.DeviceParameter.Code,
                        r.Value,
                        r.ReadingTime,
                        r.DeviceParameter.Unit,
                        r.DeviceParameter.Name
                    })
                    .ToListAsync();

                // Group by parameter code, lấy limit readings mới nhất cho mỗi code
                var grouped = readings
                    .GroupBy(r => r.Code)
                    .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.ReadingTime).Take(limit).ToList());

                return Ok(grouped);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("device/{deviceId}/latest-grouped-parameters")]
        public async Task<IActionResult> GetLatestGroupedParameters(int deviceId, [FromQuery] string groups = "voltage,current,power,frequency,energy")
        {
            try
            {
                var groupList = groups.Split(',').Select(g => g.Trim().ToLower()).ToList();
                var parameterQuery = _context.DeviceParameters.AsQueryable();

                var codes = new List<string>();
                if (groupList.Contains("voltage"))
                    codes.AddRange(parameterQuery.Where(p => p.Code.StartsWith("VOLTAGE_")).Select(p => p.Code));
                if (groupList.Contains("current"))
                    codes.AddRange(parameterQuery.Where(p => p.Code.StartsWith("CURRENT_")).Select(p => p.Code));
                if (groupList.Contains("power"))
                    codes.AddRange(parameterQuery.Where(p => p.Code.StartsWith("ACTIVE_POWER_") || p.Code.StartsWith("REACTIVE_POWER_") || p.Code.StartsWith("APPARENT_POWER_")).Select(p => p.Code));
                if (groupList.Contains("frequency"))
                    codes.AddRange(parameterQuery.Where(p => p.Code.StartsWith("FREQUENCY")).Select(p => p.Code));
                if (groupList.Contains("energy"))
                    codes.AddRange(parameterQuery.Where(p => p.Code.Contains("ENERGY")).Select(p => p.Code));

                codes = codes.Distinct().ToList();

                // Lấy reading mới nhất cho mỗi parameter code
                var latestReadings = await _context.DeviceReadings
                    .Where(r => r.DeviceId == deviceId && codes.Contains(r.DeviceParameter.Code))
                    .GroupBy(r => r.DeviceParameter.Code)
                    .Select(g => g.OrderByDescending(x => x.ReadingTime).FirstOrDefault())
                    .Where(r => r != null)
                    .Select(r => new {
                        r.DeviceParameter.Code,
                        r.Value,
                        r.ReadingTime,
                        r.DeviceParameter.Unit,
                        r.DeviceParameter.Name
                    })
                    .ToListAsync();

                return Ok(latestReadings);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("device/{deviceId}/time-range")]
        public async Task<IActionResult> GetDeviceDataByTimeRange(int deviceId, [FromQuery] string timeRange = "24h")
        {
            try
            {
                var endTime = DateTime.Now;
                var startTime = timeRange switch
                {
                    "1h" => endTime.AddHours(-1),
                    "6h" => endTime.AddHours(-6),
                    "24h" => endTime.AddHours(-24),
                    "7d" => endTime.AddDays(-7),
                    "30d" => endTime.AddDays(-30),
                    _ => endTime.AddHours(-24)
                };

                var readings = await _context.DeviceReadings
                    .Where(r => r.DeviceId == deviceId && r.ReadingTime >= startTime && r.ReadingTime <= endTime)
                    .OrderByDescending(r => r.ReadingTime)
                    .Take(1000)
                    .Select(r => new {
                        r.DeviceParameter.Code,
                        r.Value,
                        r.ReadingTime,
                        r.DeviceParameter.Unit,
                        r.DeviceParameter.Name
                    })
                    .ToListAsync();

                return Ok(new { 
                    startTime, 
                    endTime, 
                    count = readings.Count,
                    readings = readings.Take(10).ToList() // Chỉ trả về 10 items đầu để debug
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("debug/device/{deviceId}")]
        public async Task<IActionResult> DebugDeviceData(int deviceId)
        {
            try
            {
                // Kiểm tra thiết bị có tồn tại không
                var device = await _context.Devices.FindAsync(deviceId);
                if (device == null)
                    return NotFound(new { error = "Thiết bị không tồn tại" });
                
                // Kiểm tra số lượng readings
                var readingsCount = await _context.DeviceReadings
                    .Where(r => r.DeviceId == deviceId)
                    .CountAsync();
                
                // Kiểm tra số lượng parameters
                var parametersCount = await _context.DeviceParameters
                    .Where(p => p.IsActive)
                    .CountAsync();
                
                // Lấy 5 readings mới nhất
                var latestReadings = await _context.DeviceReadings
                    .Where(r => r.DeviceId == deviceId)
                    .OrderByDescending(r => r.ReadingTime)
                    .Take(5)
                    .Select(r => new {
                        r.DeviceParameter.Code,
                        r.Value,
                        r.ReadingTime,
                        r.DeviceParameter.Unit,
                        r.DeviceParameter.Name
                    })
                    .ToListAsync();
                
                // Lấy danh sách parameters
                var parameters = await _context.DeviceParameters
                    .Where(p => p.IsActive)
                    .Select(p => new { p.Code, p.Name, p.Unit })
                    .ToListAsync();
                
                return Ok(new {
                    device = new { device.Id, device.Name, device.IpAddress, device.IsActive },
                    readingsCount,
                    parametersCount,
                    latestReadings,
                    parameters
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("device/{deviceId}/parameter/{parameterCode}")]
        public async Task<IActionResult> GetDeviceParameterData(int deviceId, string parameterCode, [FromQuery] int limit = 100)
        {
            try
            {
                // Kiểm tra thiết bị có tồn tại không
                var device = await _context.Devices.FindAsync(deviceId);
                if (device == null)
                    return NotFound(new { error = "Thiết bị không tồn tại" });

                // Lấy parameter
                var parameter = await _context.DeviceParameters
                    .FirstOrDefaultAsync(p => p.Code == parameterCode && p.IsActive);
                
                if (parameter == null)
                    return NotFound(new { error = $"Parameter {parameterCode} không tồn tại" });

                // Lấy dữ liệu readings với timestamp gần nhất
                var readings = await _context.DeviceReadings
                    .Where(r => r.DeviceId == deviceId && r.DeviceParameter.Code == parameterCode)
                    .OrderByDescending(r => r.ReadingTime)
                    .Take(limit)
                    .Select(r => new {
                        r.Value,
                        r.ReadingTime,
                        r.DeviceParameter.Name,
                        r.DeviceParameter.Unit
                    })
                    .ToListAsync();

                // Sắp xếp theo thời gian tăng dần để hiển thị đúng trên chart
                var orderedReadings = readings.OrderBy(r => r.ReadingTime).ToList();

                return Ok(new {
                    device = new { device.Id, device.Name, device.IpAddress },
                    parameter = new { parameter.Code, parameter.Name, parameter.Unit },
                    data = orderedReadings,
                    totalCount = orderedReadings.Count,
                    lastUpdate = DateTime.Now,
                    isRealTime = true
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting device parameter data for device {DeviceId}, parameter {ParameterCode}", deviceId, parameterCode);
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("device/{deviceId}/parameter/{parameterCode}/latest")]
        public async Task<IActionResult> GetLatestDeviceParameterData(int deviceId, string parameterCode)
        {
            try
            {
                // Kiểm tra thiết bị có tồn tại không
                var device = await _context.Devices.FindAsync(deviceId);
                if (device == null)
                    return NotFound(new { error = "Thiết bị không tồn tại" });

                // Lấy parameter
                var parameter = await _context.DeviceParameters
                    .FirstOrDefaultAsync(p => p.Code == parameterCode && p.IsActive);
                
                if (parameter == null)
                    return NotFound(new { error = $"Parameter {parameterCode} không tồn tại" });

                // Lấy dữ liệu reading mới nhất
                var latestReading = await _context.DeviceReadings
                    .Where(r => r.DeviceId == deviceId && r.DeviceParameter.Code == parameterCode)
                    .OrderByDescending(r => r.ReadingTime)
                    .FirstOrDefaultAsync();

                if (latestReading == null)
                    return NotFound(new { error = "Không có dữ liệu cho parameter này" });

                return Ok(new {
                    device = new { device.Id, device.Name, device.IpAddress },
                    parameter = new { parameter.Code, parameter.Name, parameter.Unit },
                    data = new[] {
                        new {
                            latestReading.Value,
                            latestReading.ReadingTime,
                            parameter.Name,
                            parameter.Unit
                        }
                    },
                    totalCount = 1,
                    lastUpdate = DateTime.Now,
                    isRealTime = true
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting latest device parameter data for device {DeviceId}, parameter {ParameterCode}", deviceId, parameterCode);
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("device/{deviceId}/parameters")]
        public async Task<IActionResult> GetDeviceParameters(int deviceId)
        {
            try
            {
                // Kiểm tra thiết bị có tồn tại không
                var device = await _context.Devices.FindAsync(deviceId);
                if (device == null)
                    return NotFound(new { error = "Thiết bị không tồn tại" });

                // Lấy tất cả parameters active
                var allParameters = await _context.DeviceParameters
                    .Where(p => p.IsActive)
                    .Select(p => new {
                        p.Code,
                        p.Name,
                        p.Unit
                    })
                    .ToListAsync();

                // Lấy danh sách parameters có dữ liệu cho device này
                var parametersWithData = await _context.DeviceReadings
                    .Where(r => r.DeviceId == deviceId)
                    .Select(r => new {
                        r.DeviceParameter.Code,
                        r.DeviceParameter.Name,
                        r.DeviceParameter.Unit
                    })
                    .Distinct()
                    .ToListAsync();

                // Kết hợp cả hai danh sách, ưu tiên parameters có dữ liệu
                var parameters = allParameters.Select(p => new {
                    p.Code,
                    p.Name,
                    p.Unit,
                    HasData = parametersWithData.Any(pwd => pwd.Code == p.Code)
                }).ToList();

                return Ok(new {
                    device = new { device.Id, device.Name, device.IpAddress },
                    parameters = parameters,
                    totalParameters = allParameters.Count,
                    parametersWithData = parametersWithData.Count
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("test-realtime")]
        public async Task<IActionResult> TestRealTimeData()
        {
            try
            {
                var now = DateTime.Now;
                var deviceId = 3; // PM5320 Trụ chính
                
                // Lấy parameter VOLTAGE_L1L2_1S
                var parameter = await _context.DeviceParameters
                    .FirstOrDefaultAsync(p => p.Code == "VOLTAGE_L1L2_1S" && p.IsActive);
                
                if (parameter == null)
                    return NotFound(new { error = "Parameter VOLTAGE_L1L2_1S không tồn tại" });

                // Tạo dữ liệu mẫu cho 20 điểm gần nhất (mỗi 10 giây)
                var random = new Random();
                var readings = new List<DeviceReading>();
                
                for (int i = 39; i >= 0; i--)
                {
                    var readingTime = now.AddSeconds(-10 * i);
                    var value = 380 + random.NextDouble() * 20; // 380-400V
                    
                    readings.Add(new DeviceReading
                    {
                        DeviceId = deviceId,
                        DeviceParameterId = parameter.Id,
                        Value = value,
                        ReadingTime = readingTime
                    });
                }
                
                // Xóa dữ liệu cũ cho parameter này
                var existingReadings = await _context.DeviceReadings
                    .Where(r => r.DeviceId == deviceId && r.DeviceParameterId == parameter.Id)
                    .ToListAsync();
                _context.DeviceReadings.RemoveRange(existingReadings);
                
                // Thêm dữ liệu mới
                await _context.DeviceReadings.AddRangeAsync(readings);
                await _context.SaveChangesAsync();
                
                _logger.LogInformation("Đã tạo {ReadingCount} điểm dữ liệu test real-time cho {ParameterCode}", readings.Count, parameter.Code);
                
                return Ok(new { 
                    message = $"Đã tạo {readings.Count} điểm dữ liệu test real-time",
                    deviceId = deviceId,
                    parameterCode = parameter.Code,
                    parameterName = parameter.Name,
                    readingsCount = readings.Count,
                    timeRange = "10 giây interval",
                    lastUpdate = DateTime.Now,
                    sampleData = readings.Take(3).Select(r => new { r.Value, r.ReadingTime })
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo dữ liệu test real-time");
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
} 