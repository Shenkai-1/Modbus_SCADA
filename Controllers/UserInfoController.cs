using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using PM5320Manager.Services;

namespace PM5320Manager.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserInfoController : ControllerBase
    {
        private readonly ISessionService _sessionService;
        private readonly ILogger<UserInfoController> _logger;

        public UserInfoController(ISessionService sessionService, ILogger<UserInfoController> logger)
        {
            _sessionService = sessionService;
            _logger = logger;
        }

        /// <summary>
        /// Lấy thông tin user hiện tại
        /// </summary>
        /// <returns>Thông tin user</returns>
        [HttpGet("current")]
        public async Task<ActionResult<object>> GetCurrentUser()
        {
            try
            {
                var user = await _sessionService.GetCurrentUserAsync();
                if (user == null)
                {
                    return Unauthorized("User not authenticated");
                }

                var isAdmin = await _sessionService.IsAdminAsync();

                return Ok(new
                {
                    id = user.Id,
                    username = user.Username,
                    email = user.Email,
                    fullName = $"{user.FirstName} {user.LastName}".Trim(),
                    role = user.Role,
                    isAdmin = isAdmin,
                    isAuthenticated = _sessionService.IsAuthenticated()
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current user info");
                return StatusCode(500, new { error = "Internal server error" });
            }
        }

        /// <summary>
        /// Kiểm tra quyền Admin
        /// </summary>
        /// <returns>True nếu là Admin</returns>
        [HttpGet("is-admin")]
        public async Task<ActionResult<bool>> IsAdmin()
        {
            try
            {
                var isAdmin = await _sessionService.IsAdminAsync();
                return Ok(isAdmin);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking admin status");
                return StatusCode(500, new { error = "Internal server error" });
            }
        }

        /// <summary>
        /// Kiểm tra quyền truy cập resource cụ thể
        /// </summary>
        /// <param name="resource">Tên resource (config, admin, etc.)</param>
        /// <returns>True nếu có quyền</returns>
        [HttpGet("can-access/{resource}")]
        public async Task<ActionResult<bool>> CanAccess(string resource)
        {
            try
            {
                switch (resource.ToLower())
                {
                    case "config":
                    case "admin":
                        return Ok(await _sessionService.IsAdminAsync());
                    case "device":
                    case "readings":
                        return Ok(_sessionService.IsAuthenticated());
                    default:
                        return Ok(false);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking access for resource: {Resource}", resource);
                return StatusCode(500, new { error = "Internal server error" });
            }
        }
    }
}
