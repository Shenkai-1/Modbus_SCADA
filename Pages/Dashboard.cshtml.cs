using Microsoft.AspNetCore.Mvc.RazorPages;
using PM5320Manager.Services;

namespace PM5320Manager.Pages
{
    [RequireAuthentication]
    public class DashboardModel : PageModel
    {
        private readonly ISessionService _sessionService;
        private readonly ILogger<DashboardModel> _logger;

        public DashboardModel(ISessionService sessionService, ILogger<DashboardModel> logger)
        {
            _sessionService = sessionService;
            _logger = logger;
        }

        public bool IsAuthenticated { get; set; }
        public bool IsAdmin { get; set; }

        public async Task OnGetAsync()
        {
            try
            {
                IsAuthenticated = _sessionService.IsAuthenticated();
                IsAdmin = await _sessionService.IsAdminAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading dashboard page");
            }
        }
    }
}
