using Microsoft.AspNetCore.Http;
using PM5320Manager.Models;

namespace PM5320Manager.Services
{
    public class SessionService : ISessionService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IAuthService _authService;
        private readonly ILogger<SessionService> _logger;

        public SessionService(
            IHttpContextAccessor httpContextAccessor,
            IAuthService authService,
            ILogger<SessionService> logger)
        {
            _httpContextAccessor = httpContextAccessor;
            _authService = authService;
            _logger = logger;
        }

        public async Task<bool> LoginAsync(string username, string password, bool rememberMe)
        {
            try
            {
                var isValid = await _authService.ValidateUserAsync(username, password);
                if (!isValid)
                    return false;

                var user = await _authService.GetUserByUsernameAsync(username);
                if (user == null)
                    return false;

                // Set session variables
                var session = _httpContextAccessor.HttpContext?.Session;
                if (session != null)
                {
                    session.SetString("UserId", user.Id.ToString());
                    session.SetString("Username", user.Username);
                    session.SetString("UserRole", user.Role);
                    session.SetString("UserFullName", $"{user.FirstName} {user.LastName}".Trim());

                    if (rememberMe)
                    {
                        session.SetString("RememberMe", "true");
                    }
                }

                // Update last login
                await _authService.UpdateLastLoginAsync(user.Id);

                _logger.LogInformation("User logged in successfully: {Username}", username);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during login for user: {Username}", username);
                return false;
            }
        }

        public async Task LogoutAsync()
        {
            try
            {
                var session = _httpContextAccessor.HttpContext?.Session;
                if (session != null)
                {
                    var username = session.GetString("Username");
                    session.Clear();
                    _logger.LogInformation("User logged out: {Username}", username);
                }
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during logout");
            }
        }

        public async Task<User?> GetCurrentUserAsync()
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == null)
                    return null;

                return await _authService.GetUserByIdAsync(userId.Value);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current user");
                return null;
            }
        }

        public bool IsAuthenticated()
        {
            try
            {
                var session = _httpContextAccessor.HttpContext?.Session;
                if (session == null)
                    return false;

                var userId = session.GetString("UserId");
                return !string.IsNullOrEmpty(userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking authentication status");
                return false;
            }
        }

        public string? GetCurrentUsername()
        {
            try
            {
                var session = _httpContextAccessor.HttpContext?.Session;
                return session?.GetString("Username");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current username");
                return null;
            }
        }

        public int? GetCurrentUserId()
        {
            try
            {
                var session = _httpContextAccessor.HttpContext?.Session;
                var userIdStr = session?.GetString("UserId");
                
                if (int.TryParse(userIdStr, out int userId))
                    return userId;
                
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current user ID");
                return null;
            }
        }

        public bool IsInRole(string role)
        {
            try
            {
                var session = _httpContextAccessor.HttpContext?.Session;
                var userRole = session?.GetString("UserRole");
                return userRole == role;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking user role");
                return false;
            }
        }

        public async Task<bool> IsAdminAsync()
        {
            try
            {
                var user = await GetCurrentUserAsync();
                return user?.Role == "Admin";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking admin status");
                return false;
            }
        }
    }
} 