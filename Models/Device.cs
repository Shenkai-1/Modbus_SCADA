using System.ComponentModel.DataAnnotations;

namespace PM5320Manager.Models
{
    public class Device
    {
        public int Id { get; set; }
        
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
        
        public ProtocolType Protocol { get; set; } = ProtocolType.ModbusTcp;
        
        public bool IsActive { get; set; } = true;
        
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        
        public DateTime? LastUpdated { get; set; }
        
        public string? Description { get; set; }
        
        public int? AreaId { get; set; } // ID khu vực
        
        // Navigation properties
        public virtual ICollection<DeviceReading> DeviceReadings { get; set; } = new List<DeviceReading>();
        public virtual Area? AreaNavigation { get; set; }
    }
} 