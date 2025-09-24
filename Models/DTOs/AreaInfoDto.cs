namespace PM5320Manager.Models.DTOs
{
    public class AreaDevicesDto
    {
        public string Area { get; set; } = string.Empty;
        public int TotalDevices { get; set; }
        public int ActiveDevices { get; set; }
        public int InactiveDevices { get; set; }
        public List<DeviceDto> Devices { get; set; } = new List<DeviceDto>();
    }

    public class AreaStatisticsDto
    {
        public string Area { get; set; } = string.Empty;
        public int TotalDevices { get; set; }
        public int ActiveDevices { get; set; }
        public int InactiveDevices { get; set; }
        public DateTime? LastUpdated { get; set; }
        public List<string> DeviceNames { get; set; } = new List<string>();
    }

    public class DeviceAreaUpdateDto
    {
        public int DeviceId { get; set; }
        public int? AreaId { get; set; }
        public string? AreaName { get; set; }
    }
} 