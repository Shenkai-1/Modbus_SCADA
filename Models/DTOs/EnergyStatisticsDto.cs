using System.ComponentModel.DataAnnotations;

namespace PM5320Manager.Models.DTOs
{
    public class EnergyStatisticsDto
    {
        public int DeviceId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string Area { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string TimeUnit { get; set; } = string.Empty; // Hour, Day, Month, Year
        public double TotalEnergy { get; set; } // kWh
        public double AveragePower { get; set; } // kW
        public double PeakPower { get; set; } // kW
        public double MinPower { get; set; } // kW
        public int DataPoints { get; set; }
        public bool IsValid { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class AreaComparisonDto
    {
        public string Area1 { get; set; } = string.Empty;
        public string Area2 { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public double EnergyArea1 { get; set; }
        public double EnergyArea2 { get; set; }
        public double Difference { get; set; }
        public double PercentageDifference { get; set; }
        public string ComparisonUnit { get; set; } = string.Empty; // kWh, %
        public string? ErrorMessage { get; set; }
    }

    public class TimeSeriesEnergyDto
    {
        public DateTime TimePoint { get; set; }
        public double Energy { get; set; } // kWh
        public double Power { get; set; } // kW
        public int DeviceId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string Area { get; set; } = string.Empty;
    }

    public class EnergyStatisticsRequest
    {
        [Required]
        public DateTime StartTime { get; set; }
        
        [Required]
        public DateTime EndTime { get; set; }
        
        public string? TimeUnit { get; set; } = "Hour"; // Hour, Day, Month, Year
        
        public int? DeviceId { get; set; }
        
        public string? Area { get; set; }
        
        public bool IncludeInactiveDevices { get; set; } = false;
    }

    public class AreaComparisonRequest
    {
        [Required]
        public string Area1 { get; set; } = string.Empty;
        
        [Required]
        public string Area2 { get; set; } = string.Empty;
        
        [Required]
        public DateTime StartTime { get; set; }
        
        [Required]
        public DateTime EndTime { get; set; }
        
        public string? TimeUnit { get; set; } = "Day";
    }

    public class TimeSeriesRequest
    {
        [Required]
        public DateTime StartTime { get; set; }
        
        [Required]
        public DateTime EndTime { get; set; }
        
        [Required]
        public string TimeUnit { get; set; } = "Hour"; // Hour, Day, Month, Year
        
        public int? DeviceId { get; set; }
        
        public string? Area { get; set; }
        
        public int? Limit { get; set; } = 100;
    }

    public class AllAreasComparisonDto
    {
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string TimeUnit { get; set; } = string.Empty;
        public int TotalAreas { get; set; }
        public List<AreaEnergyStatisticsDto> AreaStatistics { get; set; } = new List<AreaEnergyStatisticsDto>();
        public List<AreaComparisonDto> AreaComparisons { get; set; } = new List<AreaComparisonDto>();
        public string? HighestEnergyArea { get; set; }
        public string? LowestEnergyArea { get; set; }
        public double TotalEnergyAllAreas { get; set; }
        public double AverageEnergyPerArea { get; set; }
    }

    public class AreaEnergyStatisticsDto
    {
        public string Area { get; set; } = string.Empty;
        public double TotalEnergy { get; set; }
        public double AveragePower { get; set; }
        public double PeakPower { get; set; }
        public int DeviceCount { get; set; }
        public List<EnergyStatisticsDto> Statistics { get; set; } = new List<EnergyStatisticsDto>();
    }

    public class AreaRankingDto
    {
        public int Rank { get; set; }
        public string Area { get; set; } = string.Empty;
        public double TotalEnergy { get; set; }
        public double AveragePower { get; set; }
        public double PeakPower { get; set; }
        public int DeviceCount { get; set; }
        public double EnergyPerDevice { get; set; }
    }

    public class AreaEnergyDetailsDto
    {
        public string Area { get; set; } = string.Empty;
        public double TotalEnergy { get; set; }
        public double AveragePower { get; set; }
        public double PeakPower { get; set; }
        public double MinPower { get; set; }
        public int DeviceCount { get; set; }
        public int ActiveDevices { get; set; }
        public int InactiveDevices { get; set; }
        public double EnergyPerDevice { get; set; }
        public List<DeviceEnergyDetailDto> DeviceDetails { get; set; } = new List<DeviceEnergyDetailDto>();
    }

    public class DeviceEnergyDetailDto
    {
        public int DeviceId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public double TotalEnergy { get; set; }
        public double AveragePower { get; set; }
        public double PeakPower { get; set; }
        public double MinPower { get; set; }
        public bool IsValid { get; set; }
        public int DataPoints { get; set; }
    }
} 