using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Client;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using WikiGuesser.Server.DTOs;



namespace WikiGuesser.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly IConfiguration _configuration;

        public AuthController(UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager, IConfiguration configuration)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _configuration = configuration;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDTO register)
        {
            var existingUser = await _userManager.FindByEmailAsync(register.Email);
            if (existingUser != null)
            {
                return BadRequest(new { Errors = new[] { "This e-mail is already in use." } });
            }
            var user = new IdentityUser
            {
                Email = register.Email,
                UserName = register.Username
            };
            var result = await _userManager.CreateAsync(user, register.Password);
            if (result.Succeeded)
            {
                return Ok(new { Message = "User successfully registered" });
            }
            else
            {
                var errors = result.Errors.Select(e => e.Description).ToList();
                return BadRequest(new { Errors = errors });
            }
        }

        // Lets people play online without an account: a user with no e-mail and no password
        [HttpPost("guest")]
        public async Task<IActionResult> Guest(GuestDTO guest)
        {
            var name = guest.Username?.Trim();
            if (string.IsNullOrEmpty(name)) name = "Guest";
            if (name.Length > 20)
            {
                return BadRequest(new { Errors = new[] { "Nickname can have at most 20 characters." } });
            }

            var username = name;
            for (var attempt = 0; attempt < 5; attempt++)
            {
                if (name == "Guest" || await _userManager.FindByNameAsync(username) != null)
                {
                    username = $"{name}-{Random.Shared.Next(1000, 100000)}";
                }

                var user = new IdentityUser { UserName = username };
                var result = await _userManager.CreateAsync(user);
                if (result.Succeeded)
                {
                    return Ok(new { token = GenerateJwtToken(user), username });
                }
                if (result.Errors.All(e => e.Code != "DuplicateUserName"))
                {
                    return BadRequest(new { Errors = result.Errors.Select(e => e.Description) });
                }
            }

            return Conflict(new { Errors = new[] { "This nickname is taken." } });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDTO login)
        {
            var user = await _userManager.FindByEmailAsync(login.Email);
            if (user != null && await _userManager.CheckPasswordAsync(user, login.Password))
            {
                var token = GenerateJwtToken(user);
                return Ok(new { token, username = user.UserName });
            }
            else
            {
                return Unauthorized(new { Errors = new[] { "Wrong e-mail or password." } });
            }
        }

        private string GenerateJwtToken(IdentityUser user)
        {
            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.UserName),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            };  

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var tokens = new JwtSecurityToken(
                _configuration["Jwt:Issuer"],
                _configuration["Jwt:Audience"],
                claims,
                expires: DateTime.Now.AddDays(30),
                signingCredentials: creds);
        
            return new JwtSecurityTokenHandler().WriteToken(tokens);
        }



    }
}
