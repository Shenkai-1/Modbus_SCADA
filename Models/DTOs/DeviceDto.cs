using System.ComponentModel.DataAnnotations;

namespace PM5320Manager.Models.DTOs
{
    public class DeviceCreateDto
    {
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;
        
        [Required]
        [StringLength(50)]
        public string IpAddress { get; set; } = string.Empty;
        
        [Range(1, 65535)]
        public int Port { get; set; } = 502;
        
        [Range(1, 255)]
        public byte SlaveId { get; set; } = 255;
        
        [Range(1000, 30000)]
        public int Timeout { get; set; } = 5000;
        
        public string? Description { get; set; }
        public int? AreaId { get; set; }
        public string? AreaName { get; set; }
    }

    public class DeviceUpdateDto
    {
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;
        
        [Required]
        [StringLength(50)]
        public string IpAddress { get; set; } = string.Empty;
        
        [Range(1, 65535)]
        public int Port { get; set; } = 502;
        
        [Range(1, 255)]
        public byte SlaveId { get; set; } = 255;
        
        [Range(1000, 30000)]
        public int Timeout { get; set; } = 5000;
        
        public bool IsActive { get; set; } = true;
        
        public string? Description { get; set; }
        public int? AreaId { get; set; }
    }

    public class DeviceDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public int Port { get; set; }
        public byte SlaveId { get; set; }
        public int Timeout { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastUpdated { get; set; }
        public string? Description { get; set; }
        
        public int? AreaId { get; set; }
        public string? AreaName { get; set; }
    }

    public class DeviceWithReadingsDto : DeviceDto
    {
        public List<DeviceReadingDto> LatestReadings { get; set; } = new();
    }
} 