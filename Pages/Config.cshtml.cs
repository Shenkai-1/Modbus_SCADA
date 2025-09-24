using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PM5320Manager.Models;
using PM5320Manager.Services;

namespace PM5320Manager.Pages
{
    [RequireAdmin]
    public class ConfigModel : PageModel
    {
        private readonly ILogger<ConfigModel> _logger;
        private readonly IPM5320Service _pm5320Service;
        private readonly ISessionService _sessionService;

        [BindProperty]
        public ProtocolConfig Config { get; set; } = new ProtocolConfig();

        public string? Message { get; set; }
        public bool IsSuccess { get; set; }
        public User? CurrentUser { get; set; }

        public ConfigModel(ILogger<ConfigModel> logger, IPM5320Service pm5320Service, ISessionService sessionService)
        {
            _logger = logger;
            _pm5320Service = pm5320Service;
            _sessionService = sessionService;
        }

        public async Task OnGetAsync()
        {
            CurrentUser = await _sessionService.GetCurrentUserAsync();
            Config = _pm5320Service.GetCurrentConfig();
        }

        public async Task<IActionResult> OnPostAsync(string action)
        {
            if (!ModelState.IsValid)
            {
                Message = "Dữ liệu không hợp lệ. Vui lòng kiểm tra lại.";
                IsSuccess = false;
                return Page();
            }

            try
            {
                switch (action)
                {
                    case "save":
                        _pm5320Service.UpdateConfig(Config);
                        Message = "Đã lưu cấu hình thành công!";
                        IsSuccess = true;
                        _logger.LogInformation("Đã cập nhật cấu hình: {Protocol} - {IpAddress}:{Port}", 
                            Config.Protocol, Config.IpAddress, Config.Port);
                        break;

                    case "test":
                        _pm5320Service.UpdateConfig(Config);
                        bool isConnected = await _pm5320Service.TestConnectionAsync();
                        
                        if (isConnected)
                        {
                            Message = "Kết nối thành công!";
                            IsSuccess = true;
                            _logger.LogInformation("Test kết nối thành công với {Protocol} - {IpAddress}:{Port}", 
                                Config.Protocol, Config.IpAddress, Config.Port);
                        }
                        else
                        {
                            Message = "Không thể kết nối đến thiết bị. Vui lòng kiểm tra lại cấu hình.";
                            IsSuccess = false;
                            _logger.LogWarning("Test kết nối thất bại với {Protocol} - {IpAddress}:{Port}", 
                                Config.Protocol, Config.IpAddress, Config.Port);
                        }
                        break;

                    default:
                        Message = "Hành động không hợp lệ.";
                        IsSuccess = false;
                        break;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xử lý cấu hình");
                Message = $"Lỗi: {ex.Message}";
                IsSuccess = false;
            }

            return Page();
        }
    }
} 