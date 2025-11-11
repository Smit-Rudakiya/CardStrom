using CardStorm.Data;
using CardStorm.Models;
using CardStorm.Data;
using CardStorm.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace CardStorm.Controllers
{
    // This line creates the "/api/auth" part of the URL
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        // This "injects" your database connection
        public AuthController(ApplicationDbContext context)
        {
            _context = context;
        }

        // This handles the POST request to "/api/auth/register"
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto)
        {
            // Check if user already exists
            var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
            if (existingUser != null)
            {
                return BadRequest(new { message = "Email already in use." });
            }

            // Create new user (using your old logic)
            var user = new User
            {
                Username = dto.Username,
                Email = dto.Email,
                Password = dto.Password // WARNING! See security note below.
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Account created successfully." });
        }

        // This handles the POST request to "/api/auth/login"
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            // Find user
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);

            // Check password (using your old, insecure logic)
            if (user == null || user.Password != dto.Password)
            {
                return Unauthorized(new { message = "Invalid email or password." });
            }

            // If successful
            return Ok(new { message = "Login successful." });
        }
    }

    // --- These are helper classes to read the JSON from JavaScript ---

    public class RegisterDto
    {
        public string Username { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
    }

    public class LoginDto
    {
        public string Email { get; set; }
        public string Password { get; set; }
    }
}