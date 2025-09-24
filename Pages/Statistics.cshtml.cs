using Microsoft.AspNetCore.Mvc.RazorPages;
using PM5320Manager.Services;

namespace PM5320Manager.Pages
{
    [RequireAuthentication]
    public class StatisticsModel : PageModel
    {
        private readonly ISessionService _sessionService;
        private readonly ILogger<StatisticsModel> _logger;

        public StatisticsModel(ISessionService sessionService, ILogger<StatisticsModel> logger)
        {
            _sessionService = sessionService;
            _logger = logger;
        }

        public bool IsAuthenticated { get; set; }
        public bool IsAdmin { get; set; }
        public string Username { get; set; } = string.Empty;

        public async Task OnGetAsync()
        {
            try
            {
                IsAuthenticated = _sessionService.IsAuthenticated();
                IsAdmin = await _sessionService.IsAdminAsync();
                Username = _sessionService.GetCurrentUsername() ?? "Unknown";

                _logger.LogInformation("Statistics page loaded for user: {Username}", Username);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading statistics page");
            }
        }
    }
}
