using System.ComponentModel.DataAnnotations;

namespace PM5320Manager.Models.DTOs
{
    public class DeviceReadingDto
    {
        public int Id { get; set; }
        public int DeviceId { get; set; }
        public int DeviceParameterId { get; set; }
        public double Value { get; set; }
        public DateTime ReadingTime { get; set; }
        public bool IsValid { get; set; }
        public string? ErrorMessage { get; set; }
        public string ReadingStatus { get; set; } = string.Empty;
        public string DeviceName { get; set; } = string.Empty;
        public string ParameterName { get; set; } = string.Empty;
        public string ParameterCode { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public int DecimalPlaces { get; set; }
    }

    public class DeviceReadingCreateDto
    {
        [Required]
        public int DeviceId { get; set; }
        
        [Required]
        public int DeviceParameterId { get; set; }
        
        [Required]
        public double Value { get; set; }
        
        public DateTime? ReadingTime { get; set; }
        
        public bool IsValid { get; set; } = true;
        
        public string? ErrorMessage { get; set; }
        
        public string ReadingStatus { get; set; } = "Success";
    }

    public class DeviceReadingQueryDto
    {
        public int? DeviceId { get; set; }
        public int? DeviceParameterId { get; set; }
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public bool OnlyValid { get; set; } = false;
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class DeviceReadingListDto
    {
        public List<DeviceReadingDto> Readings { get; set; } = new();
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
        public bool HasPreviousPage { get; set; }
        public bool HasNextPage { get; set; }
    }

    public class DeviceCurrentValuesDto
    {
        public int DeviceId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public bool IsConnected { get; set; }
        public DateTime? LastUpdateTime { get; set; }
        public string? ErrorMessage { get; set; }
        public List<ParameterValueDto> Parameters { get; set; } = new();
    }

    public class ParameterValueDto
    {
        public int ParameterId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public double Value { get; set; }
        public string Unit { get; set; } = string.Empty;
        public int DecimalPlaces { get; set; }
        public bool IsValid { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTime ReadingTime { get; set; }
    }

    // DTOs cho API mới
    public class DeviceAllDataDto
    {
        public int DeviceId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public int Port { get; set; }
        public byte SlaveId { get; set; }
        public string Protocol { get; set; } = string.Empty;
        public int Timeout { get; set; }
        public bool IsConnected { get; set; }
        public DateTime? LastUpdated { get; set; }
        public string? ErrorMessage { get; set; }
        public int TotalParameters { get; set; }
        public int ActiveParameters { get; set; }
        public int TotalReadings { get; set; }
        public List<ParameterLatestDataDto> Parameters { get; set; } = new();
        public List<DeviceReadingDto> HistoryReadings { get; set; } = new();
        public DeviceDataSummaryDto Summary { get; set; } = new();
    }

    public class ParameterLatestDataDto
    {
        public int ParameterId { get; set; }
        public string ParameterName { get; set; } = string.Empty;
        public string ParameterCode { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public int DecimalPlaces { get; set; }
        public double? MinValue { get; set; }
        public double? MaxValue { get; set; }
        public int RegisterAddress { get; set; }
        public string FunctionCode { get; set; } = string.Empty;
        public string DataType { get; set; } = string.Empty;
        public int DisplayOrder { get; set; }
        public bool IsActive { get; set; }
        public DeviceReadingDto? LatestReading { get; set; }
    }

    public class DeviceDataSummaryDto
    {
        public int ValidReadings { get; set; }
        public int InvalidReadings { get; set; }
        public int ErrorReadings { get; set; }
        public DateTime? LastReadingTime { get; set; }
        public DateTime? FirstReadingTime { get; set; }
    }

    public class ParameterDataDto
    {
        public int DeviceId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public int ParameterId { get; set; }
        public string ParameterName { get; set; } = string.Empty;
        public string ParameterCode { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public int DecimalPlaces { get; set; }
        public double? MinValue { get; set; }
        public double? MaxValue { get; set; }
        public int RegisterAddress { get; set; }
        public string FunctionCode { get; set; } = string.Empty;
        public bool IsConnected { get; set; }
        public string? ErrorMessage { get; set; }
        public int TotalReadings { get; set; }
        public int ValidReadings { get; set; }
        public int InvalidReadings { get; set; }
        public int ErrorReadings { get; set; }
        public DeviceReadingDto? LatestReading { get; set; }
        public List<DeviceReadingDto> Readings { get; set; } = new();
        public ParameterDataSummaryDto Summary { get; set; } = new();
    }

    public class ParameterDataSummaryDto
    {
        public double MinValue { get; set; }
        public double MaxValue { get; set; }
        public double AverageValue { get; set; }
        public DateTime? LastReadingTime { get; set; }
        public DateTime? FirstReadingTime { get; set; }
    }

    public class DeviceStatsDto
    {
        public int DeviceId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public bool IsConnected { get; set; }
        public string? ErrorMessage { get; set; }
        public int TotalReadings { get; set; }
        public int ValidReadings { get; set; }
        public int InvalidReadings { get; set; }
        public int ErrorReadings { get; set; }
        public DateTime? LastReadingTime { get; set; }
        public DateTime? FirstReadingTime { get; set; }
        public List<ParameterStatsDto> ParameterStats { get; set; } = new();
        public DeviceStatsSummaryDto Summary { get; set; } = new();
    }

    public class ParameterStatsDto
    {
        public int ParameterId { get; set; }
        public string ParameterName { get; set; } = string.Empty;
        public string ParameterCode { get; set; } = string.Empty;
        public int TotalReadings { get; set; }
        public int ValidReadings { get; set; }
        public int InvalidReadings { get; set; }
        public int ErrorReadings { get; set; }
        public double MinValue { get; set; }
        public double MaxValue { get; set; }
        public double AverageValue { get; set; }
        public DateTime? LastReadingTime { get; set; }
        public DateTime? FirstReadingTime { get; set; }
    }

    public class DeviceStatsSummaryDto
    {
        public int TotalParameters { get; set; }
        public int ActiveParameters { get; set; }
        public double SuccessRate { get; set; }
        public double ErrorRate { get; set; }
    }

    public class RegisterTestResult
    {
        public int DeviceId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public ushort RegisterAddress { get; set; }
        public bool IsConnected { get; set; }
        public bool Success { get; set; }
        public ushort RawValue1 { get; set; }
        public ushort RawValue2 { get; set; }
        public float FloatValue { get; set; }
        public string HexValue1 { get; set; } = string.Empty;
        public string HexValue2 { get; set; } = string.Empty;
        public DateTime TestTime { get; set; }
    }
} 