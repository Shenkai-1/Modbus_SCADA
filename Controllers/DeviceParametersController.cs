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
    public class DeviceParametersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<DeviceParametersController> _logger;

        public DeviceParametersController(ApplicationDbContext context, ILogger<DeviceParametersController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// Lấy danh sách tất cả tham số thiết bị
        /// </summary>
        /// <returns>Danh sách tham số thiết bị</returns>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<DeviceParameterDto>>> GetDeviceParameters()
        {
            var parameters = await _context.DeviceParameters
                .OrderBy(p => p.DisplayOrder)
                .ThenBy(p => p.Name)
                .Select(p => new DeviceParameterDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Code = p.Code,
                    RegisterAddress = p.RegisterAddress,
                    DataType = p.DataType,
                    Unit = p.Unit,
                    MinValue = p.MinValue,
                    MaxValue = p.MaxValue,
                    DecimalPlaces = p.DecimalPlaces,
                    FunctionCode = p.FunctionCode,
                    IsActive = p.IsActive,
                    DisplayOrder = p.DisplayOrder,
                    Description = p.Description,
                    EnableAlarm = p.EnableAlarm,
                    LowAlarm = p.LowAlarm,
                    HighAlarm = p.HighAlarm,
                    AlarmMessage = p.AlarmMessage
                })
                .ToListAsync();

            return Ok(parameters);
        }

        /// <summary>
        /// Lấy thông tin tham số thiết bị theo ID
        /// </summary>
        /// <param name="id">ID của tham số</param>
        /// <returns>Thông tin tham số</returns>
        [HttpGet("{id}")]
        public async Task<ActionResult<DeviceParameterDto>> GetDeviceParameter(int id)
        {
            var parameter = await _context.DeviceParameters
                .Where(p => p.Id == id)
                .Select(p => new DeviceParameterDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Code = p.Code,
                    RegisterAddress = p.RegisterAddress,
                    DataType = p.DataType,
                    Unit = p.Unit,
                    MinValue = p.MinValue,
                    MaxValue = p.MaxValue,
                    DecimalPlaces = p.DecimalPlaces,
                    FunctionCode = p.FunctionCode,
                    IsActive = p.IsActive,
                    DisplayOrder = p.DisplayOrder,
                    Description = p.Description,
                    EnableAlarm = p.EnableAlarm,
                    LowAlarm = p.LowAlarm,
                    HighAlarm = p.HighAlarm,
                    AlarmMessage = p.AlarmMessage
                })
                .FirstOrDefaultAsync();

            if (parameter == null)
            {
                return NotFound($"Không tìm thấy tham số với ID: {id}");
            }

            return Ok(parameter);
        }

        /// <summary>
        /// Lấy danh sách tham số active
        /// </summary>
        /// <returns>Danh sách tham số đang hoạt động</returns>
        [HttpGet("active")]
        public async Task<ActionResult<IEnumerable<DeviceParameterDto>>> GetActiveParameters()
        {
            var parameters = await _context.DeviceParameters
                .Where(p => p.IsActive)
                .OrderBy(p => p.DisplayOrder)
                .ThenBy(p => p.Name)
                .Select(p => new DeviceParameterDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Code = p.Code,
                    RegisterAddress = p.RegisterAddress,
                    DataType = p.DataType,
                    Unit = p.Unit,
                    MinValue = p.MinValue,
                    MaxValue = p.MaxValue,
                    DecimalPlaces = p.DecimalPlaces,
                    FunctionCode = p.FunctionCode,
                    IsActive = p.IsActive,
                    DisplayOrder = p.DisplayOrder,
                    Description = p.Description,
                    EnableAlarm = p.EnableAlarm,
                    LowAlarm = p.LowAlarm,
                    HighAlarm = p.HighAlarm,
                    AlarmMessage = p.AlarmMessage
                })
                .ToListAsync();

            return Ok(parameters);
        }

        /// <summary>
        /// Tạo tham số thiết bị mới
        /// </summary>
        /// <param name="parameterDto">Thông tin tham số</param>
        /// <returns>Thông tin tham số đã tạo</returns>
        [HttpPost]
        public async Task<ActionResult<DeviceParameterDto>> CreateDeviceParameter(DeviceParameterCreateDto parameterDto)
        {
            // Kiểm tra mã code đã tồn tại
            var existingParameter = await _context.DeviceParameters
                .FirstOrDefaultAsync(p => p.Code == parameterDto.Code);
            
            if (existingParameter != null)
            {
                return BadRequest($"Tham số với mã {parameterDto.Code} đã tồn tại");
            }

            var parameter = new DeviceParameter
            {
                Name = parameterDto.Name,
                Code = parameterDto.Code,
                RegisterAddress = parameterDto.RegisterAddress,
                DataType = parameterDto.DataType,
                Unit = parameterDto.Unit,
                MinValue = parameterDto.MinValue,
                MaxValue = parameterDto.MaxValue,
                DecimalPlaces = parameterDto.DecimalPlaces,
                FunctionCode = parameterDto.FunctionCode,
                DisplayOrder = parameterDto.DisplayOrder,
                Description = parameterDto.Description,
                IsActive = true,
                EnableAlarm = parameterDto.EnableAlarm,
                LowAlarm = parameterDto.LowAlarm,
                HighAlarm = parameterDto.HighAlarm,
                AlarmMessage = parameterDto.AlarmMessage
            };

            _context.DeviceParameters.Add(parameter);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"Đã tạo tham số mới: {parameter.Name} ({parameter.Code})");

            var result = new DeviceParameterDto
            {
                Id = parameter.Id,
                Name = parameter.Name,
                Code = parameter.Code,
                RegisterAddress = parameter.RegisterAddress,
                DataType = parameter.DataType,
                Unit = parameter.Unit,
                MinValue = parameter.MinValue,
                MaxValue = parameter.MaxValue,
                DecimalPlaces = parameter.DecimalPlaces,
                FunctionCode = parameter.FunctionCode,
                IsActive = parameter.IsActive,
                DisplayOrder = parameter.DisplayOrder,
                Description = parameter.Description,
                EnableAlarm = parameter.EnableAlarm,
                LowAlarm = parameter.LowAlarm,
                HighAlarm = parameter.HighAlarm,
                AlarmMessage = parameter.AlarmMessage
            };

            return CreatedAtAction(nameof(GetDeviceParameter), new { id = parameter.Id }, result);
        }

        /// <summary>
        /// Cập nhật thông tin tham số thiết bị
        /// </summary>
        /// <param name="id">ID của tham số</param>
        /// <param name="parameterDto">Thông tin tham số cần cập nhật</param>
        /// <returns>Kết quả cập nhật</returns>
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateDeviceParameter(int id, DeviceParameterUpdateDto parameterDto)
        {
            var parameter = await _context.DeviceParameters.FindAsync(id);
            if (parameter == null)
            {
                return NotFound($"Không tìm thấy tham số với ID: {id}");
            }

            // Kiểm tra mã code đã tồn tại (trừ tham số hiện tại)
            var existingParameter = await _context.DeviceParameters
                .FirstOrDefaultAsync(p => p.Code == parameterDto.Code && p.Id != id);
            
            if (existingParameter != null)
            {
                return BadRequest($"Tham số với mã {parameterDto.Code} đã tồn tại");
            }

            parameter.Name = parameterDto.Name;
            parameter.Code = parameterDto.Code;
            parameter.RegisterAddress = parameterDto.RegisterAddress;
            parameter.DataType = parameterDto.DataType;
            parameter.Unit = parameterDto.Unit;
            parameter.MinValue = parameterDto.MinValue;
            parameter.MaxValue = parameterDto.MaxValue;
            parameter.DecimalPlaces = parameterDto.DecimalPlaces;
            parameter.FunctionCode = parameterDto.FunctionCode;
            parameter.IsActive = parameterDto.IsActive;
            parameter.DisplayOrder = parameterDto.DisplayOrder;
            parameter.Description = parameterDto.Description;
            parameter.EnableAlarm = parameterDto.EnableAlarm;
            parameter.LowAlarm = parameterDto.LowAlarm;
            parameter.HighAlarm = parameterDto.HighAlarm;
            parameter.AlarmMessage = parameterDto.AlarmMessage;

            await _context.SaveChangesAsync();

            _logger.LogInformation($"Đã cập nhật tham số: {parameter.Name} ({parameter.Code})");

            return NoContent();
        }

        /// <summary>
        /// Xóa tham số thiết bị
        /// </summary>
        /// <param name="id">ID của tham số</param>
        /// <returns>Kết quả xóa</returns>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDeviceParameter(int id)
        {
            var parameter = await _context.DeviceParameters.FindAsync(id);
            if (parameter == null)
            {
                return NotFound($"Không tìm thấy tham số với ID: {id}");
            }

            _context.DeviceParameters.Remove(parameter);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"Đã xóa tham số: {parameter.Name} ({parameter.Code})");

            return NoContent();
        }

        /// <summary>
        /// Kích hoạt/vô hiệu hóa tham số
        /// </summary>
        /// <param name="id">ID của tham số</param>
        /// <param name="isActive">Trạng thái kích hoạt</param>
        /// <returns>Kết quả thay đổi trạng thái</returns>
        [HttpPatch("{id}/toggle-active")]
        public async Task<IActionResult> ToggleParameterActive(int id, [FromBody] bool isActive)
        {
            var parameter = await _context.DeviceParameters.FindAsync(id);
            if (parameter == null)
            {
                return NotFound($"Không tìm thấy tham số với ID: {id}");
            }

            parameter.IsActive = isActive;
            await _context.SaveChangesAsync();

            _logger.LogInformation($"Đã thay đổi trạng thái tham số {parameter.Name}: {(isActive ? "Kích hoạt" : "Vô hiệu hóa")}");

            return NoContent();
        }
    }
} 