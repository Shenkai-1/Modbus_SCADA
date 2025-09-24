using Microsoft.AspNetCore.Mvc.RazorPages;
using PM5320Manager.Services;

namespace PM5320Manager.Pages
{
    [RequireAuthentication]
    public class AlarmsModel : PageModel
    {
        private readonly ISessionService _sessionService;
        private readonly ILogger<AlarmsModel> _logger;

        public AlarmsModel(ISessionService sessionService, ILogger<AlarmsModel> logger)
        {
            _sessionService = sessionService;
            _logger = logger;
        }

        public void OnGet()
        {
            try
            {
                // Page will be handled by JavaScript
                _logger.LogInformation("Alarms page loaded");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading alarms page");
            }
        }
    }
} 