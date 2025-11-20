using Application.DTO;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace SmartAcademy.Controllers
{
    [Route("api/auth")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IConfiguration _config;
        private readonly AppDbContext _context;

        public AuthController(IConfiguration config, AppDbContext appDbContext)
        {
            _config = config;
            _context=appDbContext;
        }

        // ------------------------ LOGIN ------------------------
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest("Invalid request body");

            var user = await ValidateUser(dto.Username, dto.Password);
            if (user == null)
                return Unauthorized("Invalid username or password");

            var token =  GenerateToken(user);

            return Ok(new
            {
                token,
                user.Id,
                user.Username,
                user.Email,
                user.Role
            });
        }

        // ------------------------ USER VALIDATION ------------------------
        private async Task<User?> ValidateUser(string username, string password)
        {
            var user = await _context.Users
                                .FirstOrDefaultAsync(u => u.Username == username);

            if (user == null)
                return null;

            // 🔥 For now plain comparison (because your DB has plain hashes)
            if (user.PasswordHash != password)
                return null;

            return user;
        }

        // ------------------------ TOKEN GENERATION ------------------------
        private string GenerateToken(User user)
        {
            var jwt = _config.GetSection("Jwt");

            var securityKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwt["Key"]!)
            );
            var creds = new SigningCredentials(
                securityKey,
                SecurityAlgorithms.HmacSha256
            );

            var claims = new List<Claim>
            {
                new Claim("UserId", user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role)     // IMPORTANT
            };

            var token = new JwtSecurityToken(
                issuer: jwt["Issuer"],
                audience: jwt["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(int.Parse(jwt["ExpiresInMinutes"]!)),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
