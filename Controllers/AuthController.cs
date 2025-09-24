using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using PM5320Manager.Models.DTOs;
using PM5320Manager.Services;
using PM5320Manager.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace PM5320Manager.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly ILogger<AuthController> _logger;
        private readonly IConfiguration _config;

        public AuthController(IAuthService authService, ILogger<AuthController> logger, IConfiguration config)
        {
            _authService = authService;
            _logger = logger;
            _config = config;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto loginDto)
        {
            if (string.IsNullOrEmpty(loginDto.Username) || string.IsNullOrEmpty(loginDto.Password))
                return BadRequest("Username và password không được để trống");

            var isValid = await _authService.ValidateUserAsync(loginDto.Username, loginDto.Password);
            if (!isValid)
                return Unauthorized("Sai tài khoản hoặc mật khẩu");

            var user = await _authService.GetUserByUsernameAsync(loginDto.Username);
            if (user == null)
                return Unauthorized("Tài khoản không tồn tại");

            // Tạo JWT token
            var token = GenerateJwtToken(user);
            return Ok(new { token });
        }

        [HttpPost("logout")]
        public IActionResult Logout()
        {
            try {
                // Lấy thông tin user trước khi xóa session
                var username = HttpContext.Session.GetString("Username") ?? "Unknown";
                
                // Xóa tất cả session data
                HttpContext.Session.Clear();
                
                // Xóa authentication cookies nếu có
                foreach (var cookie in HttpContext.Request.Cookies.Keys)
                {
                    HttpContext.Response.Cookies.Delete(cookie);
                }
                
                // Log thời gian logout với múi giờ Vietnam
                var logoutTime = DateTime.Now; // Sử dụng DateTime.Now thay vì DateTime.UtcNow
                _logger.LogInformation("User {Username} logged out at {LogoutTime} (Vietnam Time)", username, logoutTime.ToString("yyyy-MM-dd HH:mm:ss"));
                
                return Ok(new { 
                    message = "Đăng xuất thành công",
                    username = username,
                    logoutTime = logoutTime.ToString("yyyy-MM-dd HH:mm:ss"),
                    timezone = "Vietnam (+7)"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đăng xuất qua API");
                
                // Force clear session even if error occurs
                HttpContext.Session.Clear();
                
                return StatusCode(500, new { message = "Lỗi khi đăng xuất, nhưng session đã được xóa" });
            }
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto registerDto)
        {
            if (string.IsNullOrEmpty(registerDto.Username) || string.IsNullOrEmpty(registerDto.Password) || string.IsNullOrEmpty(registerDto.Email))
                return BadRequest("Thiếu thông tin đăng ký");

            var model = new RegisterViewModel
            {
                Username = registerDto.Username,
                Password = registerDto.Password,
                Email = registerDto.Email,
                FirstName = registerDto.FirstName,
                LastName = registerDto.LastName
            };
            var result = await _authService.CreateUserAsync(model);
            if (!result)
                return BadRequest("Tài khoản hoặc email đã tồn tại");
            return Ok(new { message = "Đăng ký thành công" });
        }

        /// <summary>
        /// Kiểm tra xem có Admin nào trong hệ thống không
        /// </summary>
        /// <returns>True nếu có Admin</returns>
        [HttpGet("has-admin")]
        public async Task<ActionResult<bool>> HasAdmin()
        {
            try
            {
                var users = await _authService.GetAllUsersAsync();
                var hasAdmin = users.Any(u => u.Role == "Admin");
                return Ok(hasAdmin);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking admin existence");
                return StatusCode(500, new { error = "Internal server error" });
            }
        }

        /// <summary>
        /// Tạo Admin đầu tiên (chỉ khi không có Admin nào)
        /// </summary>
        /// <param name="registerDto">Thông tin đăng ký</param>
        /// <returns>Kết quả tạo Admin</returns>
        [HttpPost("create-first-admin")]
        public async Task<IActionResult> CreateFirstAdmin([FromBody] RegisterDto registerDto)
        {
            try
            {
                // Check if there are any admin users
                var users = await _authService.GetAllUsersAsync();
                var hasAdmin = users.Any(u => u.Role == "Admin");

                if (hasAdmin)
                {
                    return BadRequest("Hệ thống đã có Admin. Không thể tạo Admin đầu tiên.");
                }

                var model = new RegisterViewModel
                {
                    Username = registerDto.Username,
                    Email = registerDto.Email,
                    FirstName = registerDto.FirstName ?? "",
                    LastName = registerDto.LastName ?? "",
                    Password = registerDto.Password,
                    ConfirmPassword = registerDto.Password,
                    Role = "Admin" // Force role to Admin
                };

                var success = await _authService.CreateUserAsync(model);
                if (success)
                {
                    _logger.LogInformation("First admin created via API: {Username}", registerDto.Username);
                    return Ok(new { message = "Tạo Admin thành công" });
                }
                else
                {
                    return BadRequest("Không thể tạo Admin. Tên đăng nhập hoặc email đã tồn tại.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating first admin via API");
                return StatusCode(500, new { error = "Internal server error" });
            }
        }

        private string GenerateJwtToken(User user)
        {
            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Username),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Email, user.Email ?? ""),
                new Claim(ClaimTypes.Role, user.Role ?? "User")
            };
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"] ?? "supersecretkey"));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var expires = DateTime.Now.AddHours(12); // Sử dụng DateTime.Now thay vì DateTime.UtcNow
            var token = new JwtSecurityToken(
                _config["Jwt:Issuer"] ?? "pm5320",
                _config["Jwt:Issuer"] ?? "pm5320",
                claims,
                expires: expires,
                signingCredentials: creds
            );
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
} 