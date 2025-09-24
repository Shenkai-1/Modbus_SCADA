using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using PM5320Manager.Data;
using PM5320Manager.Models;
using PM5320Manager.Models.DTOs;
using PM5320Manager.Services;

namespace PM5320Manager.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DeviceConnectionController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IPM5320Service _pm5320Service;
        private readonly ILogger<DeviceConnectionController> _logger;
        private readonly IServiceProvider _serviceProvider;

        public DeviceConnectionController(
            ApplicationDbContext context,
            IPM5320Service pm5320Service,
            ILogger<DeviceConnectionController> logger,
            IServiceProvider serviceProvider)
        {
            _context = context;
            _pm5320Service = pm5320Service;
            _logger = logger;
            _serviceProvider = serviceProvider;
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
        /// Test kết nối tới thiết bị
        /// </summary>
        /// <param name="deviceId">ID thiết bị</param>
        /// <returns>Kết quả test kết nối</returns>
        [HttpPost("test/{deviceId}")]
        public async Task<ActionResult<DeviceConnectionTestResult>> TestConnection(int deviceId)
        {
            try
            {
                var device = await _context.Devices.FindAsync(deviceId);
                if (device == null)
                {
                    return NotFound($"Thiết bị với ID {deviceId} không tồn tại");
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
                
                var result = new DeviceConnectionTestResult
                {
                    DeviceId = deviceId,
                    DeviceName = device.Name,
                    IpAddress = device.IpAddress,
                    Port = device.Port,
                    SlaveId = device.SlaveId,
                    Protocol = device.Protocol.ToString(),
                    IsConnected = isConnected,
                    TestTime = DateTime.Now,
                    ErrorMessage = isConnected ? null : "Không thể kết nối tới thiết bị"
                };

                _logger.LogInformation($"Test kết nối thiết bị {device.Name} ({device.IpAddress}): {(isConnected ? "Thành công" : "Thất bại")}");

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi test kết nối thiết bị {deviceId}");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Test kết nối với cấu hình tùy chỉnh
        /// </summary>
        /// <param name="request">Thông tin kết nối</param>
        /// <returns>Kết quả test kết nối</returns>
        [HttpPost("test-custom")]
        public async Task<ActionResult<DeviceConnectionTestResult>> TestCustomConnection([FromBody] DeviceConnectionTestRequest request)
        {
            try
            {
                // Validate input
                if (string.IsNullOrEmpty(request.IpAddress))
                {
                    return BadRequest("Địa chỉ IP không được để trống");
                }

                if (request.Port <= 0 || request.Port > 65535)
                {
                    return BadRequest("Port phải từ 1-65535");
                }

                // Tạo service instance riêng để tránh conflict
                var pm5320Service = CreateServiceInstance();

                // Cập nhật cấu hình tạm thời
                var deviceConfig = new ProtocolConfig
                {
                    IpAddress = request.IpAddress,
                    Port = request.Port,
                    SlaveId = request.SlaveId,
                    Timeout = request.Timeout,
                    Protocol = request.Protocol
                };

                pm5320Service.UpdateConfig(deviceConfig);

                // Test kết nối
                var isConnected = await pm5320Service.TestConnectionAsync();
                
                var result = new DeviceConnectionTestResult
                {
                    DeviceId = 0, // Custom test
                    DeviceName = "Custom Test",
                    IpAddress = request.IpAddress,
                    Port = request.Port,
                    SlaveId = request.SlaveId,
                    Protocol = request.Protocol.ToString(),
                    IsConnected = isConnected,
                    TestTime = DateTime.Now,
                    ErrorMessage = isConnected ? null : "Không thể kết nối tới thiết bị"
                };

                _logger.LogInformation($"Test kết nối tùy chỉnh {request.IpAddress}:{request.Port}: {(isConnected ? "Thành công" : "Thất bại")}");

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi test kết nối tùy chỉnh");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Cập nhật cấu hình thiết bị
        /// </summary>
        /// <param name="deviceId">ID thiết bị</param>
        /// <param name="request">Thông tin cấu hình mới</param>
        /// <returns>Kết quả cập nhật</returns>
        [HttpPut("config/{deviceId}")]
        public async Task<ActionResult<DeviceUpdateResult>> UpdateDeviceConfig(int deviceId, [FromBody] DeviceConfigUpdateRequest request)
        {
            try
            {
                var device = await _context.Devices.FindAsync(deviceId);
                if (device == null)
                {
                    return NotFound($"Thiết bị với ID {deviceId} không tồn tại");
                }

                // Validate input
                if (string.IsNullOrEmpty(request.IpAddress))
                {
                    return BadRequest("Địa chỉ IP không được để trống");
                }

                if (request.Port <= 0 || request.Port > 65535)
                {
                    return BadRequest("Port phải từ 1-65535");
                }

                // Cập nhật thông tin thiết bị
                device.IpAddress = request.IpAddress;
                device.Port = request.Port;
                device.SlaveId = request.SlaveId;
                device.Timeout = request.Timeout;
                device.Protocol = request.Protocol;
                device.LastUpdated = DateTime.Now;

                await _context.SaveChangesAsync();

                var result = new DeviceUpdateResult
                {
                    DeviceId = deviceId,
                    DeviceName = device.Name,
                    IpAddress = device.IpAddress,
                    Port = device.Port,
                    SlaveId = device.SlaveId,
                    Protocol = device.Protocol.ToString(),
                    Timeout = device.Timeout,
                    LastUpdated = device.LastUpdated,
                    Message = "Cấu hình thiết bị đã được cập nhật thành công"
                };

                _logger.LogInformation($"Cập nhật cấu hình thiết bị {device.Name}: {device.IpAddress}:{device.Port}");

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi cập nhật cấu hình thiết bị {deviceId}");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Lấy trạng thái kết nối của tất cả thiết bị
        /// </summary>
        /// <returns>Danh sách trạng thái thiết bị</returns>
        [HttpGet("status")]
        public async Task<ActionResult<List<DeviceConnectionStatus>>> GetConnectionStatus()
        {
            try
            {
                var devices = await _context.Devices
                    .Where(d => d.IsActive)
                    .ToListAsync();

                var statusList = new List<DeviceConnectionStatus>();

                foreach (var device in devices)
                {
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

                    var status = new DeviceConnectionStatus
                    {
                        DeviceId = device.Id,
                        DeviceName = device.Name,
                        IpAddress = device.IpAddress,
                        Port = device.Port,
                        SlaveId = device.SlaveId,
                        Protocol = device.Protocol.ToString(),
                        IsConnected = isConnected,
                        LastUpdated = device.LastUpdated,
                        ErrorMessage = isConnected ? null : "Không thể kết nối tới thiết bị"
                    };

                    statusList.Add(status);
                }

                return Ok(statusList);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy trạng thái kết nối thiết bị");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Lấy trạng thái kết nối của thiết bị cụ thể
        /// </summary>
        /// <param name="deviceId">ID thiết bị</param>
        /// <returns>Trạng thái kết nối</returns>
        [HttpGet("status/{deviceId}")]
        public async Task<ActionResult<DeviceConnectionStatus>> GetDeviceConnectionStatus(int deviceId)
        {
            try
            {
                var device = await _context.Devices.FindAsync(deviceId);
                if (device == null)
                {
                    return NotFound($"Thiết bị với ID {deviceId} không tồn tại");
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

                var status = new DeviceConnectionStatus
                {
                    DeviceId = device.Id,
                    DeviceName = device.Name,
                    IpAddress = device.IpAddress,
                    Port = device.Port,
                    SlaveId = device.SlaveId,
                    Protocol = device.Protocol.ToString(),
                    IsConnected = isConnected,
                    LastUpdated = device.LastUpdated,
                    ErrorMessage = isConnected ? null : "Không thể kết nối tới thiết bị"
                };

                return Ok(status);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi lấy trạng thái kết nối thiết bị {deviceId}");
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }

    // DTOs cho DeviceConnectionController
    public class DeviceConnectionTestResult
    {
        public int DeviceId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public int Port { get; set; }
        public byte SlaveId { get; set; }
        public string Protocol { get; set; } = string.Empty;
        public bool IsConnected { get; set; }
        public DateTime TestTime { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class DeviceConnectionTestRequest
    {
        public string IpAddress { get; set; } = string.Empty;
        public int Port { get; set; } = 502;
        public byte SlaveId { get; set; } = 255;
        public int Timeout { get; set; } = 5000;
        public ProtocolType Protocol { get; set; } = ProtocolType.ModbusTcp;
    }

    public class DeviceConfigUpdateRequest
    {
        public string IpAddress { get; set; } = string.Empty;
        public int Port { get; set; } = 502;
        public byte SlaveId { get; set; } = 255;
        public int Timeout { get; set; } = 5000;
        public ProtocolType Protocol { get; set; } = ProtocolType.ModbusTcp;
    }

    public class DeviceUpdateResult
    {
        public int DeviceId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public int Port { get; set; }
        public byte SlaveId { get; set; }
        public string Protocol { get; set; } = string.Empty;
        public int Timeout { get; set; }
        public DateTime? LastUpdated { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class DeviceConnectionStatus
    {
        public int DeviceId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public int Port { get; set; }
        public byte SlaveId { get; set; }
        public string Protocol { get; set; } = string.Empty;
        public bool IsConnected { get; set; }
        public DateTime? LastUpdated { get; set; }
        public string? ErrorMessage { get; set; }
    }
} 