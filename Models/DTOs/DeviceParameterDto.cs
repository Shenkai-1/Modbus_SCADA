using System.ComponentModel.DataAnnotations;

namespace PM5320Manager.Models.DTOs
{
    public class DeviceParameterCreateDto
    {
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;
        
        [Required]
        [StringLength(50)]
        public string Code { get; set; } = string.Empty;
        
        [Range(0, 65535)]
        public int RegisterAddress { get; set; }
        
        [Required]
        [StringLength(20)]
        public string DataType { get; set; } = "Float32";
        
        [StringLength(10)]
        public string Unit { get; set; } = string.Empty;
        
        public double MinValue { get; set; }
        
        public double MaxValue { get; set; }
        
        public int DecimalPlaces { get; set; } = 2;
        
        [Required]
        [StringLength(10)]
        public string FunctionCode { get; set; } = "FC03";
        
        public bool IsActive { get; set; } = true;
        
        public int DisplayOrder { get; set; } = 0;
        
        public string? Description { get; set; }
        public bool EnableAlarm { get; set; } = false;
        public double? LowAlarm { get; set; }
        public double? HighAlarm { get; set; }
        public string? AlarmMessage { get; set; }
    }

    public class DeviceParameterUpdateDto
    {
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;
        
        [Required]
        [StringLength(50)]
        public string Code { get; set; } = string.Empty;
        
        [Range(0, 65535)]
        public int RegisterAddress { get; set; }
        
        [Required]
        [StringLength(20)]
        public string DataType { get; set; } = "Float32";
        
        [StringLength(10)]
        public string Unit { get; set; } = string.Empty;
        
        public double MinValue { get; set; }
        
        public double MaxValue { get; set; }
        
        public int DecimalPlaces { get; set; } = 2;
        
        [Required]
        [StringLength(10)]
        public string FunctionCode { get; set; } = "FC03";
        
        public bool IsActive { get; set; } = true;
        
        public int DisplayOrder { get; set; } = 0;
        
        public string? Description { get; set; }
        
        public bool EnableAlarm { get; set; } = false;
        public double? LowAlarm { get; set; }
        public double? HighAlarm { get; set; }
        public string? AlarmMessage { get; set; }
    }

    public class DeviceParameterDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public int RegisterAddress { get; set; }
        public string DataType { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public double MinValue { get; set; }
        public double MaxValue { get; set; }
        public int DecimalPlaces { get; set; }
        public string FunctionCode { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public int DisplayOrder { get; set; }
        public string? Description { get; set; }
        public bool EnableAlarm { get; set; } = false;
        public double? LowAlarm { get; set; }
        public double? HighAlarm { get; set; }
        public string? AlarmMessage { get; set; }
    }
} 