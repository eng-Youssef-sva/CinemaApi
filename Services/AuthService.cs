using CinemaApi.DataAccess;
using CinemaApi.Models;
using Microsoft.EntityFrameworkCore;

namespace CinemaApi.Services
{
    public interface IAuthService
    {
        Task<(bool success, string message, User? user)> RegisterAsync(string email, string password, string firstName, string lastName);
        Task<(bool success, string message, User? user)> LoginAsync(string email, string password);
        Task<List<string>> GetUserRolesAsync(int userId);
        Task<bool> AssignRoleToUserAsync(int userId, int roleId);
    }

    public class AuthService : IAuthService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AuthService> _logger;

        public AuthService(ApplicationDbContext context, ILogger<AuthService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<(bool success, string message, User? user)> RegisterAsync(string email, string password, string firstName, string lastName)
        {
            try
            {
                // Check if user already exists
                var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
                if (existingUser != null)
                {
                    return (false, "Email already registered", null);
                }

                // Hash password
                var passwordHash = BCrypt.Net.BCrypt.HashPassword(password);

                var user = new User
                {
                    Email = email,
                    PasswordHash = passwordHash,
                    FirstName = firstName,
                    LastName = lastName,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                // Assign default "User" role
                var defaultRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "User");
                if (defaultRole != null)
                {
                    var userRole = new UserRole
                    {
                        UserId = user.Id,
                        RoleId = defaultRole.Id
                    };
                    _context.UserRoles.Add(userRole);
                    await _context.SaveChangesAsync();
                }

                _logger.LogInformation($"User registered successfully: {email}");
                return (true, "Registration successful", user);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Registration failed: {ex.Message}");
                return (false, $"Registration failed: {ex.Message}", null);
            }
        }

        public async Task<(bool success, string message, User? user)> LoginAsync(string email, string password)
        {
            try
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
                if (user == null || !user.IsActive)
                {
                    return (false, "Invalid email or password", null);
                }

                // Verify password
                var isPasswordValid = BCrypt.Net.BCrypt.Verify(password, user.PasswordHash);
                if (!isPasswordValid)
                {
                    return (false, "Invalid email or password", null);
                }

                // Update last login
                user.LastLogin = DateTime.UtcNow;
                _context.Users.Update(user);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"User logged in successfully: {email}");
                return (true, "Login successful", user);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Login failed: {ex.Message}");
                return (false, $"Login failed: {ex.Message}", null);
            }
        }

        public async Task<List<string>> GetUserRolesAsync(int userId)
        {
            try
            {
                var roles = await _context.UserRoles
                    .Where(ur => ur.UserId == userId)
                    .Include(ur => ur.Role)
                    .Select(ur => ur.Role.Name)
                    .ToListAsync();

                return roles;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to get user roles: {ex.Message}");
                return new List<string>();
            }
        }

        public async Task<bool> AssignRoleToUserAsync(int userId, int roleId)
        {
            try
            {
                var userRole = new UserRole
                {
                    UserId = userId,
                    RoleId = roleId
                };

                _context.UserRoles.Add(userRole);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"Role {roleId} assigned to user {userId}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to assign role: {ex.Message}");
                return false;
            }
        }
    }
}
