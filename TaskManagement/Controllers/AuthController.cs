using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Data;
using TaskManagement.DTOs.Auth;
using TaskManagement.Models;
using Microsoft.AspNetCore.Authorization;

namespace TaskManagement.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly JwtService _jwt;

        public AuthController (AppDbContext context, JwtService jwt)
        {
            _context = context;
            _jwt = jwt;
        }

        //POST: api/auth/register
        [HttpPost("register")]
        public async Task<IActionResult> Register (RegisterRequest request)
        {
            var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
            if (existingUser != null)
            {
                return BadRequest(new { message = "Email already in use!!!" });
            }
            var user = new User
            {
                Id = Guid.NewGuid(),
                Name = request.Name,
                Email = request.Email,
                Password = PasswordHasher.Hash(request.Password),
                SystemRole = "user",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(user);
        }

        //POST: api/auth/login
        [HttpPost("login")]
        public async Task<IActionResult> Login (LoginRequest request)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
            if (user == null)
                return Unauthorized();

            if (!PasswordHasher.Verify(request.Password, user.Password))
                return Unauthorized();

            var token = _jwt.GenerateToken(user);
            return Ok(new { token });
        }

        //POST: api/auth/change-password
        [Authorize]
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword (ChangePasswordRequest request)
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdClaim, out var userId)) return Unauthorized();

            var user = await _context.Users.FindAsync(userId);
            if (user == null) return NotFound();

            // kiểm tra mật khẩu cũ
            if (!PasswordHasher.Verify(request.OldPassword, user.Password))
                return BadRequest("Old password incorrect");

            // hash mật khẩu mới
            user.Password = PasswordHasher.Hash(request.NewPassword);

            user.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok("Password changed successfully");
        }

    }
}
