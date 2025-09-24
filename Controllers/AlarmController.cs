using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using PM5320Manager.Services;
using PM5320Manager.Models.DTOs;

namespace PM5320Manager.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AlarmController : ControllerBase
    {
        private readonly IAlarmService _alarmService;
        private readonly ILogger<AlarmController> _logger;
        private readonly ISessionService _sessionService;

        public AlarmController(
            IAlarmService alarmService, 
            ILogger<AlarmController> logger,
            ISessionService sessionService)
        {
            _alarmService = alarmService;
            _logger = logger;
            _sessionService = sessionService;
        }

        [HttpGet("active")]
        public async Task<ActionResult<List<AlarmDto>>> GetActiveAlarms()
        {
            try
            {
                var alarms = await _alarmService.GetActiveAlarmsAsync();
                return Ok(alarms);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting active alarms");
                return StatusCode(500, "Lỗi khi tải danh sách cảnh báo");
            }
        }

        [HttpGet("history")]
        public async Task<ActionResult<List<AlarmDto>>> GetAlarmHistory(
            [FromQuery] int? deviceId = null,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            try
            {
                var alarms = await _alarmService.GetAlarmHistoryAsync(deviceId, fromDate, toDate);
                return Ok(alarms);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting alarm history");
                return StatusCode(500, "Lỗi khi tải lịch sử cảnh báo");
            }
        }

        [HttpPost("{id}/acknowledge")]
        public async Task<ActionResult<AlarmDto>> AcknowledgeAlarm(int id)
        {
            try
            {
                var username = _sessionService.GetCurrentUsername();
                if (string.IsNullOrEmpty(username))
                {
                    return Unauthorized("Bạn cần đăng nhập để thực hiện thao tác này");
                }

                var alarm = await _alarmService.AcknowledgeAlarmAsync(id, username);
                if (alarm == null)
                {
                    return NotFound("Không tìm thấy cảnh báo hoặc cảnh báo đã được xử lý");
                }

                return Ok(alarm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error acknowledging alarm {AlarmId}", id);
                return StatusCode(500, "Lỗi khi xác nhận cảnh báo");
            }
        }

        [HttpPost("{id}/clear")]
        public async Task<ActionResult<AlarmDto>> ClearAlarm(int id)
        {
            try
            {
                var username = _sessionService.GetCurrentUsername();
                if (string.IsNullOrEmpty(username))
                {
                    return Unauthorized("Bạn cần đăng nhập để thực hiện thao tác này");
                }

                var alarm = await _alarmService.ClearAlarmAsync(id, username);
                if (alarm == null)
                {
                    return NotFound("Không tìm thấy cảnh báo");
                }

                return Ok(alarm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing alarm {AlarmId}", id);
                return StatusCode(500, "Lỗi khi xóa cảnh báo");
            }
        }

        [HttpPost("test")]
        public async Task<ActionResult> TestAlarm([FromBody] AlarmCheckRequest request)
        {
            try
            {
                var alarms = await _alarmService.CheckAlarmsAsync(request.DeviceId, request.ParameterId, request.Value);
                
                if (alarms.Any())
                {
                    _logger.LogWarning($"TEST: Alarms triggered - {alarms.Count} alarms");
                    return Ok(new { success = true, message = $"Đã tạo {alarms.Count} cảnh báo", alarms = alarms });
                }
                else
                {
                    return Ok(new { success = true, message = "Không có cảnh báo nào được kích hoạt", alarms = new List<AlarmNotificationDto>() });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error testing alarm");
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }

    public class AlarmCheckRequest
    {
        public int DeviceId { get; set; }
        public int ParameterId { get; set; }
        public double Value { get; set; }
    }
}
