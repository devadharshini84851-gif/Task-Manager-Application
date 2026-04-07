using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using task_manager_api_backend.Data;
using task_manager_api_backend.DTOs.Auth;

namespace task_manager_api_backend.Services.Auth
{
    public class AuthService : IAuthService
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _config;

        public AuthService(ApplicationDbContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }

        public async Task<LoginResponseDto?> LoginAsync(LoginRequestDto request)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == request.Email && u.IsActive);

            if (user == null)
                return null;

            if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
                return null;

            var token = GenerateToken(user);

            return new LoginResponseDto
            {
                Token = token,
                UserId = user.Id,
                Email = user.Email,
                Role = user.Role.ToString(),
                FirstTimeLogin = user.FirstTimeLogin
            };
        }
        public async Task<bool> ChangePasswordAsync(int userId,string newPassword)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return false;
            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 8) throw new Exception("Password must be atleast 8 characters");
            var hashedPassword = BCrypt.Net.BCrypt.HashPassword(newPassword);
            user.PasswordHash = hashedPassword;
            user.FirstTimeLogin = false;
            await _context.SaveChangesAsync();
            return true;
        }

        private string GenerateToken(Models.User user)
        {
            var jwt = _config.GetSection("Jwt");

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwt["Key"]!)
            );

            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role.ToString())
            };

            var token = new JwtSecurityToken(
                issuer: jwt["Issuer"],
                audience: jwt["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(
                    double.Parse(jwt["DurationInMinutes"]!)
                ),
                signingCredentials: creds
            );
            Console.WriteLine("User found: " + (user != null));
            Console.WriteLine("PasswordHash from DB: " + user?.PasswordHash);
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
