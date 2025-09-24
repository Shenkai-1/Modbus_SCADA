using Microsoft.EntityFrameworkCore;
using PM5320Manager.Data;
using PM5320Manager.Models;
using PM5320Manager.Models.DTOs;

namespace PM5320Manager.Services
{
    public interface IAlarmService
    {
        Task<List<AlarmNotificationDto>> CheckAlarmsAsync(int deviceId, int parameterId, double value);
        Task<List<AlarmDto>> GetActiveAlarmsAsync();
        Task<AlarmDto?> AcknowledgeAlarmAsync(int alarmId, string acknowledgedBy);
        Task<AlarmDto?> ClearAlarmAsync(int alarmId, string clearedBy);
        Task<List<AlarmDto>> GetAlarmHistoryAsync(int? deviceId = null, DateTime? fromDate = null, DateTime? toDate = null);
    }

    public class AlarmService : IAlarmService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AlarmService> _logger;

        public AlarmService(ApplicationDbContext context, ILogger<AlarmService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<List<AlarmNotificationDto>> CheckAlarmsAsync(int deviceId, int parameterId, double value)
        {
            var notifications = new List<AlarmNotificationDto>();

            try
            {
                var parameter = await _context.DeviceParameters
                    .FirstOrDefaultAsync(p => p.Id == parameterId);

                if (parameter == null || !parameter.EnableAlarm)
                {
                    return notifications;
                }

                var device = await _context.Devices
                    .FirstOrDefaultAsync(d => d.Id == deviceId);
                
                if (device == null)
                {
                    return notifications;
                }

                // Kiểm tra cảnh báo thấp
                if (parameter.LowAlarm.HasValue && value < parameter.LowAlarm.Value)
                {
                    var alarm = new Alarm
                    {
                        DeviceId = deviceId,
                        ParameterId = parameterId,
                        CurrentValue = value,
                        LowAlarm = parameter.LowAlarm,
                        HighAlarm = parameter.HighAlarm,
                        AlarmMessage = string.IsNullOrEmpty(parameter.AlarmMessage) 
                            ? $"Giá trị {parameter.Name} ({value:F2}{parameter.Unit}) thấp hơn ngưỡng ({parameter.LowAlarm:F2}{parameter.Unit})"
                            : parameter.AlarmMessage,
                        Type = "Low",
                        Status = "Active"
                    };

                    _context.Alarms.Add(alarm);
                    await _context.SaveChangesAsync();

                    notifications.Add(new AlarmNotificationDto
                    {
                        Id = alarm.Id,
                        DeviceName = device.Name,
                        ParameterName = parameter.Name,
                        ParameterUnit = parameter.Unit ?? "",
                        CurrentValue = value,
                        ThresholdValue = parameter.LowAlarm,
                        AlarmMessage = alarm.AlarmMessage,
                        Type = "Low",
                        CreatedAt = alarm.CreatedAt
                    });

                    _logger.LogWarning($"Low alarm triggered for Device {device.Name}, Parameter {parameter.Name}: {value} < {parameter.LowAlarm}");
                }

                // Kiểm tra cảnh báo cao
                if (parameter.HighAlarm.HasValue && value > parameter.HighAlarm.Value)
                {
                    var alarm = new Alarm
                    {
                        DeviceId = deviceId,
                        ParameterId = parameterId,
                        CurrentValue = value,
                        LowAlarm = parameter.LowAlarm,
                        HighAlarm = parameter.HighAlarm,
                        AlarmMessage = string.IsNullOrEmpty(parameter.AlarmMessage) 
                            ? $"Giá trị {parameter.Name} ({value:F2}{parameter.Unit}) vượt quá ngưỡng ({parameter.HighAlarm:F2}{parameter.Unit})"
                            : parameter.AlarmMessage,
                        Type = "High",
                        Status = "Active"
                    };

                    _context.Alarms.Add(alarm);
                    await _context.SaveChangesAsync();

                    notifications.Add(new AlarmNotificationDto
                    {
                        Id = alarm.Id,
                        DeviceName = device.Name,
                        ParameterName = parameter.Name,
                        ParameterUnit = parameter.Unit ?? "",
                        CurrentValue = value,
                        ThresholdValue = parameter.HighAlarm,
                        AlarmMessage = alarm.AlarmMessage,
                        Type = "High",
                        CreatedAt = alarm.CreatedAt
                    });

                    _logger.LogWarning($"High alarm triggered for Device {device.Name}, Parameter {parameter.Name}: {value} > {parameter.HighAlarm}");
                }

                return notifications;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error checking alarms for device {deviceId}, parameter {parameterId}");
                return notifications;
            }
        }

        public async Task<List<AlarmDto>> GetActiveAlarmsAsync()
        {
            try
            {
                return await _context.Alarms
                    .Include(a => a.Device)
                    .Include(a => a.DeviceParameter)
                    .Where(a => a.Status == "Active")
                    .OrderByDescending(a => a.CreatedAt)
                    .Select(a => new AlarmDto
                    {
                        Id = a.Id,
                        DeviceId = a.DeviceId,
                        DeviceName = a.Device.Name,
                        ParameterId = a.ParameterId,
                        ParameterName = a.DeviceParameter.Name,
                        ParameterUnit = a.DeviceParameter.Unit ?? "",
                        CurrentValue = a.CurrentValue,
                        LowAlarm = a.LowAlarm,
                        HighAlarm = a.HighAlarm,
                        AlarmMessage = a.AlarmMessage,
                        Type = a.Type,
                        Status = a.Status,
                        CreatedAt = a.CreatedAt,
                        AcknowledgedAt = a.AcknowledgedAt,
                        ClearedAt = a.ClearedAt
                    })
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting active alarms");
                return new List<AlarmDto>();
            }
        }

        public async Task<AlarmDto?> AcknowledgeAlarmAsync(int alarmId, string acknowledgedBy)
        {
            try
            {
                var alarm = await _context.Alarms
                    .Include(a => a.Device)
                    .Include(a => a.DeviceParameter)
                    .FirstOrDefaultAsync(a => a.Id == alarmId);

                if (alarm == null || alarm.Status != "Active")
                {
                    return null;
                }

                alarm.Status = "Acknowledged";
                alarm.AcknowledgedAt = DateTime.Now;

                await _context.SaveChangesAsync();

                return new AlarmDto
                {
                    Id = alarm.Id,
                    DeviceId = alarm.DeviceId,
                    DeviceName = alarm.Device.Name,
                    ParameterId = alarm.ParameterId,
                    ParameterName = alarm.DeviceParameter.Name,
                    ParameterUnit = alarm.DeviceParameter.Unit ?? "",
                    CurrentValue = alarm.CurrentValue,
                    LowAlarm = alarm.LowAlarm,
                    HighAlarm = alarm.HighAlarm,
                    AlarmMessage = alarm.AlarmMessage,
                    Type = alarm.Type,
                    Status = alarm.Status,
                    CreatedAt = alarm.CreatedAt,
                    AcknowledgedAt = alarm.AcknowledgedAt,
                    ClearedAt = alarm.ClearedAt
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error acknowledging alarm {alarmId}");
                return null;
            }
        }

        public async Task<AlarmDto?> ClearAlarmAsync(int alarmId, string clearedBy)
        {
            try
            {
                var alarm = await _context.Alarms
                    .Include(a => a.Device)
                    .Include(a => a.DeviceParameter)
                    .FirstOrDefaultAsync(a => a.Id == alarmId);

                if (alarm == null)
                {
                    return null;
                }

                alarm.Status = "Cleared";
                alarm.ClearedAt = DateTime.Now;

                await _context.SaveChangesAsync();

                return new AlarmDto
                {
                    Id = alarm.Id,
                    DeviceId = alarm.DeviceId,
                    DeviceName = alarm.Device.Name,
                    ParameterId = alarm.ParameterId,
                    ParameterName = alarm.DeviceParameter.Name,
                    ParameterUnit = alarm.DeviceParameter.Unit ?? "",
                    CurrentValue = alarm.CurrentValue,
                    LowAlarm = alarm.LowAlarm,
                    HighAlarm = alarm.HighAlarm,
                    AlarmMessage = alarm.AlarmMessage,
                    Type = alarm.Type,
                    Status = alarm.Status,
                    CreatedAt = alarm.CreatedAt,
                    AcknowledgedAt = alarm.AcknowledgedAt,
                    ClearedAt = alarm.ClearedAt
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error clearing alarm {alarmId}");
                return null;
            }
        }

        public async Task<List<AlarmDto>> GetAlarmHistoryAsync(int? deviceId = null, DateTime? fromDate = null, DateTime? toDate = null)
        {
            try
            {
                var query = _context.Alarms
                    .Include(a => a.Device)
                    .Include(a => a.DeviceParameter)
                    .AsQueryable();

                if (deviceId.HasValue)
                {
                    query = query.Where(a => a.DeviceId == deviceId.Value);
                }

                if (fromDate.HasValue)
                {
                    query = query.Where(a => a.CreatedAt >= fromDate.Value);
                }

                if (toDate.HasValue)
                {
                    query = query.Where(a => a.CreatedAt <= toDate.Value);
                }

                return await query
                    .OrderByDescending(a => a.CreatedAt)
                    .Select(a => new AlarmDto
                    {
                        Id = a.Id,
                        DeviceId = a.DeviceId,
                        DeviceName = a.Device.Name,
                        ParameterId = a.ParameterId,
                        ParameterName = a.DeviceParameter.Name,
                        ParameterUnit = a.DeviceParameter.Unit ?? "",
                        CurrentValue = a.CurrentValue,
                        LowAlarm = a.LowAlarm,
                        HighAlarm = a.HighAlarm,
                        AlarmMessage = a.AlarmMessage,
                        Type = a.Type,
                        Status = a.Status,
                        CreatedAt = a.CreatedAt,
                        AcknowledgedAt = a.AcknowledgedAt,
                        ClearedAt = a.ClearedAt
                    })
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting alarm history");
                return new List<AlarmDto>();
            }
        }
    }
}
