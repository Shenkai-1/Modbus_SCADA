using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace PM5320Manager.Models
{
    public class Area
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? LastUpdated { get; set; }

        // Navigation properties
        public virtual ICollection<Device> Devices { get; set; } = new List<Device>();
    }
}