using Application.DTO;
using Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace SmartAcademy.Controllers
{
    [Route("api/auth")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IConfiguration _config;

        public AuthController(IConfiguration config)
        {
            _config = config;
        }

        // ------------------------ LOGIN ------------------------
        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest("Invalid request body");

            var user = ValidateUser(dto.Username, dto.Password);
            if (user == null)
                return Unauthorized("Invalid username or password");

            var token = GenerateToken(user);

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
        private User? ValidateUser(string username, string password)
        {
            // TODO: Replace this with DB + hashed password check
            if (username == "admin" && password == "123")
            {
                return new User
                {
                    Id = 1,
                    Username = "admin",
                    Email = "admin@gmail.com",
                    Role = "Admin"
                };
            }

            return null;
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
