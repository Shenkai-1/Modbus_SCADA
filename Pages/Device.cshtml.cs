using Microsoft.AspNetCore.Mvc.RazorPages;
using PM5320Manager.Models.DTOs;
using PM5320Manager.Models;
using PM5320Manager.Services;
using Microsoft.AspNetCore.Mvc;

namespace PM5320Manager.Pages
{
    [RequireAuthentication]
    public class DeviceModel : PageModel
    {
        private readonly ILogger<DeviceModel> _logger;
        private readonly ISessionService _sessionService;

        public DeviceModel(ILogger<DeviceModel> logger, ISessionService sessionService)
        {
            _logger = logger;
            _sessionService = sessionService;
        }

        public List<DeviceDto> Devices { get; set; } = new();
        public List<DeviceReadingDto> RecentReadings { get; set; } = new();
        public User? CurrentUser { get; set; }
        public bool IsAdmin { get; set; }
        public int? SelectedDeviceId { get; set; }

        public async Task OnGetAsync(int? deviceId = null)
        {
            try
            {
                // Get current user info
                CurrentUser = await _sessionService.GetCurrentUserAsync();
                IsAdmin = await _sessionService.IsAdminAsync();
                
                // Store selected device ID from query parameter
                SelectedDeviceId = deviceId;
                
                // Initialize empty data - actual data will be loaded via JavaScript API calls
                _logger.LogInformation("Device page loaded successfully for user: {Username}, deviceId: {DeviceId}", CurrentUser?.Username, deviceId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading device page");
            }
        }
    }
}
