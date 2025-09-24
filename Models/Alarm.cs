using System.ComponentModel.DataAnnotations;

namespace PM5320Manager.Models
{
    public class Alarm
    {
        public int Id { get; set; }
        
        [Required]
        public int DeviceId { get; set; }
        
        [Required]
        public int ParameterId { get; set; }
        
        [Required]
        public double CurrentValue { get; set; }
        
        public double? LowAlarm { get; set; }
        public double? HighAlarm { get; set; }
        
        [StringLength(255)]
        public string AlarmMessage { get; set; } = string.Empty;
        
        [Required]
        [StringLength(20)]
        public string Type { get; set; } = string.Empty; // "Low" or "High"
        
        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Active"; // "Active", "Acknowledged", "Cleared"
        
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? AcknowledgedAt { get; set; }
        public DateTime? ClearedAt { get; set; }
        
        // Navigation properties
        public virtual Device Device { get; set; } = null!;
        public virtual DeviceParameter DeviceParameter { get; set; } = null!;
    }
} 