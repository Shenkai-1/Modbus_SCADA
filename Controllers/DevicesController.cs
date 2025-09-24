using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using PM5320Manager.Data;
using PM5320Manager.Models;
using PM5320Manager.Models.DTOs;

namespace PM5320Manager.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DevicesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<DevicesController> _logger;

        public DevicesController(ApplicationDbContext context, ILogger<DevicesController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// Lấy danh sách tất cả thiết bị
        /// </summary>
        /// <returns>Danh sách thiết bị</returns>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<DeviceDto>>> GetDevices()
        {
            var devices = await _context.Devices
                .Include(d => d.AreaNavigation)
                .OrderBy(d => d.Name)
                .Select(d => new DeviceDto
                {
                    Id = d.Id,
                    Name = d.Name,
                    IpAddress = d.IpAddress,
                    Port = d.Port,
                    SlaveId = d.SlaveId,
                    Timeout = d.Timeout,
                    IsActive = d.IsActive,
                    CreatedAt = d.CreatedAt,
                    LastUpdated = d.LastUpdated,
                    Description = d.Description,
                    AreaId = d.AreaId,
                    AreaName = d.AreaNavigation != null ? d.AreaNavigation.Name : null
                })
                .ToListAsync();

            return Ok(devices);
        }
        
        /// <summary>
        /// Lấy danh sách thiết bị theo khu vực
        /// </summary>
        /// <param name="areaId">ID của khu vực</param>
        /// <returns>Danh sách thiết bị trong khu vực</returns>
        [HttpGet("ByArea/{areaId}")]
        public async Task<ActionResult<IEnumerable<DeviceDto>>> GetDevicesByArea(int areaId)
        {
            var devices = await _context.Devices
                .Include(d => d.AreaNavigation)
                .Where(d => d.AreaId == areaId)
                .OrderBy(d => d.Name)
                .Select(d => new DeviceDto
                {
                    Id = d.Id,
                    Name = d.Name,
                    IpAddress = d.IpAddress,
                    Port = d.Port,
                    SlaveId = d.SlaveId,
                    Timeout = d.Timeout,
                    IsActive = d.IsActive,
                    CreatedAt = d.CreatedAt,
                    LastUpdated = d.LastUpdated,
                    Description = d.Description,
                    AreaId = d.AreaId,
                    AreaName = d.AreaNavigation != null ? d.AreaNavigation.Name : null
                })
                .ToListAsync();

            return Ok(devices);
        }

        /// <summary>
        /// Lấy thông tin thiết bị theo ID
        /// </summary>
        /// <param name="id">ID của thiết bị</param>
        /// <returns>Thông tin thiết bị</returns>
        [HttpGet("{id}")]
        public async Task<ActionResult<DeviceDto>> GetDevice(int id)
        {
            var device = await _context.Devices
                .Include(d => d.AreaNavigation)
                .Where(d => d.Id == id)
                .Select(d => new DeviceDto
                {
                    Id = d.Id,
                    Name = d.Name,
                    IpAddress = d.IpAddress,
                    Port = d.Port,
                    SlaveId = d.SlaveId,
                    Timeout = d.Timeout,
                    IsActive = d.IsActive,
                    CreatedAt = d.CreatedAt,
                    LastUpdated = d.LastUpdated,
                    Description = d.Description,
                    AreaId = d.AreaId,
                    AreaName = d.AreaNavigation != null ? d.AreaNavigation.Name : null
                })
                .FirstOrDefaultAsync();

            if (device == null)
            {
                return NotFound($"Không tìm thấy thiết bị với ID: {id}");
            }

            return Ok(device);
        }

        /// <summary>
        /// Lấy thông tin thiết bị với dữ liệu đọc mới nhất
        /// </summary>
        /// <param name="id">ID của thiết bị</param>
        /// <returns>Thông tin thiết bị và dữ liệu mới nhất</returns>
        [HttpGet("{id}/with-readings")]
        public async Task<ActionResult<DeviceWithReadingsDto>> GetDeviceWithReadings(int id)
        {
            var device = await _context.Devices
                .Include(d => d.AreaNavigation)
                .Where(d => d.Id == id)
                .Select(d => new DeviceWithReadingsDto
                {
                    Id = d.Id,
                    Name = d.Name,
                    IpAddress = d.IpAddress,
                    Port = d.Port,
                    SlaveId = d.SlaveId,
                    Timeout = d.Timeout,
                    IsActive = d.IsActive,
                    CreatedAt = d.CreatedAt,
                    LastUpdated = d.LastUpdated,
                    Description = d.Description,
                    AreaId = d.AreaId,
                    AreaName = d.AreaNavigation != null ? d.AreaNavigation.Name : null,
                    LatestReadings = d.DeviceReadings
                        .OrderByDescending(r => r.ReadingTime)
                        .Take(10)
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
                            DeviceName = d.Name,
                            ParameterName = r.DeviceParameter.Name,
                            ParameterCode = r.DeviceParameter.Code,
                            Unit = r.DeviceParameter.Unit,
                            DecimalPlaces = r.DeviceParameter.DecimalPlaces
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (device == null)
            {
                return NotFound($"Không tìm thấy thiết bị với ID: {id}");
            }

            return Ok(device);
        }

        /// <summary>
        /// Tạo thiết bị mới
        /// </summary>
        /// <param name="deviceDto">Thông tin thiết bị</param>
        /// <returns>Thông tin thiết bị đã tạo</returns>
        [HttpPost]
        public async Task<ActionResult<DeviceDto>> CreateDevice(DeviceCreateDto deviceDto)
        {
            // Kiểm tra IP address đã tồn tại
            var existingDevice = await _context.Devices
                .FirstOrDefaultAsync(d => d.IpAddress == deviceDto.IpAddress);
            
            if (existingDevice != null)
            {
                return BadRequest($"Thiết bị với IP {deviceDto.IpAddress} đã tồn tại");
            }

            var device = new Device
            {
                Name = deviceDto.Name,
                IpAddress = deviceDto.IpAddress,
                Port = deviceDto.Port,
                SlaveId = deviceDto.SlaveId,
                Timeout = deviceDto.Timeout,
                Description = deviceDto.Description,
                AreaId = deviceDto.AreaId,
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            _context.Devices.Add(device);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"Đã tạo thiết bị mới: {device.Name} ({device.IpAddress})");

            // Reload device với AreaNavigation
            var createdDevice = await _context.Devices
                .Include(d => d.AreaNavigation)
                .FirstOrDefaultAsync(d => d.Id == device.Id);

            var result = new DeviceDto
            {
                Id = createdDevice!.Id,
                Name = createdDevice.Name,
                IpAddress = createdDevice.IpAddress,
                Port = createdDevice.Port,
                SlaveId = createdDevice.SlaveId,
                Timeout = createdDevice.Timeout,
                IsActive = createdDevice.IsActive,
                CreatedAt = createdDevice.CreatedAt,
                LastUpdated = createdDevice.LastUpdated,
                Description = createdDevice.Description,
                AreaId = createdDevice.AreaId,
                AreaName = createdDevice.AreaNavigation != null ? createdDevice.AreaNavigation.Name : null
            };

            return CreatedAtAction(nameof(GetDevice), new { id = device.Id }, result);
        }

        /// <summary>
        /// Cập nhật thông tin thiết bị
        /// </summary>
        /// <param name="id">ID của thiết bị</param>
        /// <param name="deviceDto">Thông tin thiết bị cần cập nhật</param>
        /// <returns>Thông tin thiết bị đã cập nhật</returns>
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateDevice(int id, DeviceUpdateDto deviceDto)
        {
            var device = await _context.Devices.FindAsync(id);
            if (device == null)
            {
                return NotFound($"Không tìm thấy thiết bị với ID: {id}");
            }

            // Kiểm tra IP address đã tồn tại (trừ thiết bị hiện tại)
            var existingDevice = await _context.Devices
                .FirstOrDefaultAsync(d => d.IpAddress == deviceDto.IpAddress && d.Id != id);
            
            if (existingDevice != null)
            {
                return BadRequest($"Thiết bị với IP {deviceDto.IpAddress} đã tồn tại");
            }

            device.Name = deviceDto.Name;
            device.IpAddress = deviceDto.IpAddress;
            device.Port = deviceDto.Port;
            device.SlaveId = deviceDto.SlaveId;
            device.Timeout = deviceDto.Timeout;
            device.IsActive = deviceDto.IsActive;
            device.Description = deviceDto.Description;
            device.AreaId = deviceDto.AreaId;
            device.LastUpdated = DateTime.Now;

            await _context.SaveChangesAsync();

            _logger.LogInformation($"Đã cập nhật thiết bị: {device.Name} ({device.IpAddress})");

            return NoContent();
        }

        // Xóa thiết bị (tạm thời bị vô hiệu hóa)
        // [HttpDelete("{id}")]
        // public async Task<IActionResult> DeleteDevice(int id)
        // {
        //     var device = await _context.Devices.FindAsync(id);
        //     if (device == null)
        //     {
        //         return NotFound($"Không tìm thấy thiết bị với ID: {id}");
        //     }

        //     _context.Devices.Remove(device);
        //     await _context.SaveChangesAsync();

        //     _logger.LogInformation($"Đã xóa thiết bị: {device.Name} ({device.IpAddress})");

        //     return NoContent();
        // }

        /// <summary>
        /// Kích hoạt/vô hiệu hóa thiết bị
        /// </summary>
        /// <param name="id">ID của thiết bị</param>
        /// <param name="isActive">Trạng thái kích hoạt</param>
        /// <returns>Kết quả thay đổi trạng thái</returns>
        [HttpPatch("{id}/toggle-active")]
        public async Task<IActionResult> ToggleDeviceActive(int id, [FromBody] bool isActive)
        {
            var device = await _context.Devices.FindAsync(id);
            if (device == null)
            {
                return NotFound($"Không tìm thấy thiết bị với ID: {id}");
            }

            device.IsActive = isActive;
            device.LastUpdated = DateTime.Now;

            await _context.SaveChangesAsync();

            _logger.LogInformation($"Đã thay đổi trạng thái thiết bị {device.Name}: {(isActive ? "Kích hoạt" : "Vô hiệu hóa")}");

            return NoContent();
        }

        /// <summary>
        /// Xóa thiết bị
        /// </summary>
        /// <param name="id">ID của thiết bị cần xóa</param>
        /// <returns>Kết quả xóa thiết bị</returns>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDevice(int id)
        {
            try
            {
                var device = await _context.Devices.FindAsync(id);
                if (device == null)
                {
                    return NotFound(new { message = $"Không tìm thấy thiết bị với ID: {id}" });
                }

                // Xóa tất cả các readings liên quan đến thiết bị
                var deviceReadings = _context.DeviceReadings.Where(r => r.DeviceId == id);
                _context.DeviceReadings.RemoveRange(deviceReadings);

                // Xóa thiết bị (DeviceParameter không có DeviceId trực tiếp)
                _context.Devices.Remove(device);

                await _context.SaveChangesAsync();

                _logger.LogInformation("Đã xóa thiết bị {DeviceName} (ID: {DeviceId}) và tất cả dữ liệu liên quan", device.Name, id);

                return Ok(new { message = $"Đã xóa thiết bị {device.Name} thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa thiết bị với ID: {DeviceId}", id);
                return StatusCode(500, new { message = "Có lỗi xảy ra khi xóa thiết bị" });
            }
        }

        /// <summary>
        /// Lấy danh sách thiết bị theo khu vực
        /// </summary>
        /// <param name="area">Tên khu vực</param>
        /// <returns>Danh sách thiết bị trong khu vực</returns>
        [HttpGet("area/{area}")]
        public async Task<ActionResult<AreaDevicesDto>> GetDevicesByArea(string area)
        {
            try
            {
                var devices = await _context.Devices
                    .Where(d => d.AreaNavigation != null && d.AreaNavigation.Name == area)
                    .Select(d => new DeviceDto
                    {
                        Id = d.Id,
                        Name = d.Name,
                        IpAddress = d.IpAddress,
                        Port = d.Port,
                        SlaveId = d.SlaveId,
                        Timeout = d.Timeout,
                        IsActive = d.IsActive,
                        CreatedAt = d.CreatedAt,
                        LastUpdated = d.LastUpdated,
                        Description = d.Description,
                        AreaId = d.AreaId,
                        AreaName = d.AreaNavigation != null ? d.AreaNavigation.Name : null
                    })
                    .ToListAsync();

                var result = new AreaDevicesDto
                {
                    Area = area,
                    TotalDevices = devices.Count,
                    ActiveDevices = devices.Count(d => d.IsActive),
                    InactiveDevices = devices.Count(d => !d.IsActive),
                    Devices = devices
                };

                _logger.LogInformation($"Lấy thiết bị theo khu vực {area}: {devices.Count} thiết bị");

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi lấy thiết bị theo khu vực {area}");
                return StatusCode(500, new { error = "Lỗi khi lấy thiết bị theo khu vực" });
            }
        }

        /// <summary>
        /// Lấy thống kê tổng quan về thiết bị theo khu vực
        /// </summary>
        /// <returns>Thống kê thiết bị theo khu vực</returns>
        [HttpGet("area-statistics")]
        public async Task<ActionResult<List<AreaStatisticsDto>>> GetAreaStatistics()
        {
            try
            {
                var areaStats = await _context.Devices
                    .Where(d => d.AreaNavigation != null)
                    .GroupBy(d => d.AreaNavigation!.Name)
                    .Select(g => new AreaStatisticsDto
                    {
                        Area = g.Key!,
                        TotalDevices = g.Count(),
                        ActiveDevices = g.Count(d => d.IsActive),
                        InactiveDevices = g.Count(d => !d.IsActive),
                        LastUpdated = g.Max(d => d.LastUpdated),
                        DeviceNames = g.Select(d => d.Name).ToList()
                    })
                    .OrderBy(s => s.Area)
                    .ToListAsync();

                _logger.LogInformation($"Lấy thống kê khu vực: {areaStats.Count} khu vực");

                return Ok(areaStats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy thống kê khu vực");
                return StatusCode(500, new { error = "Lỗi khi lấy thống kê khu vực" });
            }
        }

        /// <summary>
        /// Lấy danh sách tất cả khu vực
        /// </summary>
        /// <returns>Danh sách khu vực</returns>
        [HttpGet("areas")]
        public async Task<ActionResult<List<string>>> GetAllAreas()
        {
            try
            {
                // Lấy từ trường Area của Devices
                var areasFromDevices = await _context.Devices
                    .Where(d => d.AreaNavigation != null)
                    .Select(d => d.AreaNavigation!.Name)
                    .Distinct()
                    .ToListAsync();

                // Lấy từ bảng Areas
                var areasFromTable = await _context.Areas
                    .Where(a => a.IsActive)
                    .Select(a => a.Name)
                    .ToListAsync();

                // Kết hợp và loại bỏ trùng lặp
                var allAreas = areasFromDevices
                    .Union(areasFromTable)
                    .OrderBy(a => a)
                    .ToList();

                _logger.LogInformation($"Lấy danh sách khu vực: {allAreas.Count} khu vực");

                return Ok(allAreas);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách khu vực");
                return StatusCode(500, new { error = "Lỗi khi lấy danh sách khu vực" });
            }
        }

        /// <summary>
        /// Cập nhật khu vực cho thiết bị
        /// </summary>
        /// <param name="request">Thông tin cập nhật khu vực</param>
        /// <returns>Kết quả cập nhật</returns>
        [HttpPut("update-area")]
        public async Task<IActionResult> UpdateDeviceArea([FromBody] DeviceAreaUpdateDto request)
        {
            try
            {
                var device = await _context.Devices.FindAsync(request.DeviceId);
                if (device == null)
                {
                    return NotFound($"Không tìm thấy thiết bị với ID: {request.DeviceId}");
                }

                // Kiểm tra khu vực tồn tại nếu có AreaId
                string? areaName = null;
                if (request.AreaId.HasValue)
                {
                    var area = await _context.Areas.FindAsync(request.AreaId.Value);
                    if (area == null)
                    {
                        return BadRequest($"Không tìm thấy khu vực với ID: {request.AreaId.Value}");
                    }
                    areaName = area.Name;
                }

                device.AreaId = request.AreaId;
                device.LastUpdated = DateTime.Now;

                await _context.SaveChangesAsync();

                _logger.LogInformation($"Cập nhật khu vực thiết bị {device.Name}: {areaName ?? "Không có khu vực"}");

                return Ok(new { 
                    message = "Cập nhật khu vực thành công",
                    deviceId = request.DeviceId,
                    deviceName = device.Name,
                    areaId = request.AreaId,
                    areaName = areaName
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật khu vực thiết bị");
                return StatusCode(500, new { error = "Lỗi khi cập nhật khu vực thiết bị" });
            }
        }

        /// <summary>
        /// Cập nhật khu vực cho nhiều thiết bị
        /// </summary>
        /// <param name="requests">Danh sách cập nhật khu vực</param>
        /// <returns>Kết quả cập nhật</returns>
        [HttpPut("update-areas-batch")]
        public async Task<IActionResult> UpdateDeviceAreasBatch([FromBody] List<DeviceAreaUpdateDto> requests)
        {
            try
            {
                var results = new List<object>();
                var successCount = 0;
                var errorCount = 0;

                foreach (var request in requests)
                {
                    try
                    {
                        var device = await _context.Devices.FindAsync(request.DeviceId);
                        if (device == null)
                        {
                            results.Add(new { 
                                deviceId = request.DeviceId, 
                                success = false, 
                                error = "Thiết bị không tồn tại" 
                            });
                            errorCount++;
                            continue;
                        }

                        device.AreaId = request.AreaId;
                        device.LastUpdated = DateTime.Now;

                        // Lấy tên khu vực
                        string? areaName = null;
                        if (request.AreaId.HasValue)
                        {
                            var area = await _context.Areas.FindAsync(request.AreaId.Value);
                            areaName = area?.Name;
                        }

                        results.Add(new { 
                            deviceId = request.DeviceId, 
                            deviceName = device.Name,
                            areaId = request.AreaId,
                            areaName = areaName,
                            success = true 
                        });
                        successCount++;
                    }
                    catch (Exception ex)
                    {
                        results.Add(new { 
                            deviceId = request.DeviceId, 
                            success = false, 
                            error = ex.Message 
                        });
                        errorCount++;
                    }
                }

                await _context.SaveChangesAsync();

                _logger.LogInformation($"Cập nhật khu vực hàng loạt: {successCount} thành công, {errorCount} lỗi");

                return Ok(new { 
                    message = "Cập nhật khu vực hàng loạt hoàn tất",
                    totalRequests = requests.Count,
                    successCount,
                    errorCount,
                    results
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật khu vực hàng loạt");
                return StatusCode(500, new { error = "Lỗi khi cập nhật khu vực hàng loạt" });
            }
        }
    }
} 