using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;
using PM5320Manager.Data;
using PM5320Manager.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;

namespace PM5320Manager.Pages
{
    public class DeviceChartModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public DeviceChartModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public List<Device> Devices { get; set; } = new List<Device>();
        public int? DefaultDeviceId { get; set; }

        public async Task OnGetAsync(int? deviceId = null)
        {
            try
            {
                // Lấy danh sách thiết bị active
                Devices = await _context.Devices
                    .Where(d => d.IsActive)
                    .OrderBy(d => d.Name)
                    .ToListAsync();

                // Nếu có deviceId từ URL, sử dụng nó làm mặc định
                if (deviceId.HasValue && Devices.Any(d => d.Id == deviceId.Value))
                {
                    DefaultDeviceId = deviceId.Value;
                }
                // Nếu không có deviceId hoặc deviceId không hợp lệ, chọn thiết bị đầu tiên
                else if (Devices.Any())
                {
                    DefaultDeviceId = Devices.First().Id;
                }
            }
            catch (Exception ex)
            {
                // Log error nếu cần
            }
        }
    }
} 