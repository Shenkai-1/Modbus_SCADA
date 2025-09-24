namespace PM5320Manager.Models.DTOs
{
    public class AlarmDto
    {
        public int Id { get; set; }
        public int DeviceId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public int ParameterId { get; set; }
        public string ParameterName { get; set; } = string.Empty;
        public string ParameterUnit { get; set; } = string.Empty;
        public double CurrentValue { get; set; }
        public double? LowAlarm { get; set; }
        public double? HighAlarm { get; set; }
        public string AlarmMessage { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty; // "Low" or "High"
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? AcknowledgedAt { get; set; }
        public DateTime? ClearedAt { get; set; }
        public string? AcknowledgedBy { get; set; }
        public string? ClearedBy { get; set; }
    }

    public class AlarmNotificationDto
    {
        public int Id { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string ParameterName { get; set; } = string.Empty;
        public string ParameterUnit { get; set; } = string.Empty;
        public double CurrentValue { get; set; }
        public double? ThresholdValue { get; set; }
        public string AlarmMessage { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty; // "Low" or "High"
        public DateTime CreatedAt { get; set; }
    }

    public class AlarmActionDto
    {
        public int AlarmId { get; set; }
        public string Action { get; set; } = string.Empty; // "Acknowledge" or "Clear"
        public string? ActionBy { get; set; }
    }
}
