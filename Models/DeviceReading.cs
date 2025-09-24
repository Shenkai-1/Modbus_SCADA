using System.ComponentModel.DataAnnotations;

namespace PM5320Manager.Models
{
    public class DeviceReading
    {
        public int Id { get; set; }
        
        public int DeviceId { get; set; }
        
        public int DeviceParameterId { get; set; }
        
        public double Value { get; set; }
        
        public DateTime ReadingTime { get; set; } = DateTime.Now;
        
        public bool IsValid { get; set; } = true;
        
        public string? ErrorMessage { get; set; }
        
        [StringLength(20)]
        public string ReadingStatus { get; set; } = "Success";
        
        // Navigation properties
        public virtual Device Device { get; set; } = null!;
        
        public virtual DeviceParameter DeviceParameter { get; set; } = null!;
    }
} 