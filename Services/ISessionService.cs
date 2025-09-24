using PM5320Manager.Models;

namespace PM5320Manager.Services
{
    public interface ISessionService
    {
        Task<bool> LoginAsync(string username, string password, bool rememberMe);
        Task LogoutAsync();
        Task<User?> GetCurrentUserAsync();
        bool IsAuthenticated();
        string? GetCurrentUsername();
        int? GetCurrentUserId();
        bool IsInRole(string role);
        Task<bool> IsAdminAsync();
    }
} 