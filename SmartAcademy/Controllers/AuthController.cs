using Application.DTO;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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
        private readonly AppDbContext _context;

        public AuthController(IConfiguration config, AppDbContext appDbContext)
        {
            _config = config;
            _context=appDbContext;
        }

        // ------------------------ LOGIN ------------------------

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest("Invalid request body");

            var user = await ValidateUser(dto.Email, dto.Password);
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
        private async Task<User?> ValidateUser(string email, string password)
        {
           
            var user = await _context.Users
                                .FirstOrDefaultAsync(u => u.Email == email);

            if (user == null)
                return null;

            // 🔥 For now plain comparison (because your DB has plain hashes)
           
            Console.WriteLine("Login Email: " + email);
            Console.WriteLine("Found User Email: " + user.Email);
            Console.WriteLine("Entered Password: " + password);
            Console.WriteLine("DB Hash: " + user.PasswordHash);
            Console.WriteLine("Verify Result: " + BCrypt.Net.BCrypt.Verify(password, user.PasswordHash));

            if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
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

        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDTO dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest("Invalid request body");
            }

            var validRoles = new[] { "Admin", "Instructor", "Student" };
            if (!validRoles.Contains(dto.Role))
                return BadRequest("Invalid role. Allowed: Admin, Instructor, Student");
            // check existing email
            if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
                return BadRequest("Email already exists");
            // hash password
            string hashedPassword = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            // create new user
            var user = new User
            {
                Username = dto.Username,
                Email = dto.Email,
                PasswordHash = hashedPassword,
                Role = dto.Role     // important!
            };
            // save to DB
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "User registered successfully",
                user = new
                {
                    user.Id,
                    user.Username,
                    user.Email,
                    user.Role
                }
            });
        }
    }
}
