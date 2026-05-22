// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using WinFormsHMI.Core.Global;
using WinFormsHMI.Core.Interfaces;
using WinFormsHMI.Core.Models;
using WinFormsHMI.DataAccess.Repositories;

namespace WinFormsHMI.Business.Services;

public class UserService : IUserService
{
    private readonly UserRepository _userRepo;
    private readonly LogRepository _logRepo;
    private readonly ILogger<UserService> _logger;

    // PBKDF2 parameters
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 100000;

    public UserService(UserRepository userRepo, LogRepository logRepo, ILogger<UserService> logger)
    {
        _userRepo = userRepo;
        _logRepo = logRepo;
        _logger = logger;
    }

    public async Task<OperationResult<UserModel>> LoginAsync(string username, string password)
    {
        var user = await _userRepo.GetByUsernameAsync(username);
        if (user == null)
            return OperationResult<UserModel>.Fail("用户名或密码错误");

        if (!VerifyPassword(password, user.PasswordHash))
            return OperationResult<UserModel>.Fail("用户名或密码错误");

        GlobalVariables.CurrentUsername = user.Username;
        GlobalVariables.CurrentUserRole = user.Role;

        await _logRepo.InsertOperationLogAsync(username, "Login", "用户登录成功");
        _logger.LogInformation("User {Username} logged in with role {Role}", username, user.Role);

        return OperationResult<UserModel>.Success(user, "登录成功");
    }

    public async Task LogoutAsync(string username)
    {
        await _logRepo.InsertOperationLogAsync(username, "Logout", "用户注销");
        GlobalVariables.CurrentUsername = null;
        GlobalVariables.CurrentUserRole = null;
        _logger.LogInformation("User {Username} logged out", username);
    }

    public async Task<OperationResult> CreateUserAsync(UserModel user, string password)
    {
        var existing = await _userRepo.GetByUsernameAsync(user.Username);
        if (existing != null)
            return OperationResult.Fail("用户名已存在");

        user.PasswordHash = HashPassword(password);
        user.CreatedAt = DateTime.Now;
        await _userRepo.InsertAsync(user);

        await _logRepo.InsertOperationLogAsync(GlobalVariables.CurrentUsername ?? "system",
            "CreateUser", $"创建用户: {user.Username}, 角色: {user.Role}");
        _logger.LogInformation("User {Username} created with role {Role}", user.Username, user.Role);

        return OperationResult.Success("用户创建成功");
    }

    public async Task<List<UserModel>> GetAllUsersAsync()
    {
        return await _userRepo.GetAllAsync();
    }

    public bool HasPermission(string username, string requiredRole)
    {
        if (string.IsNullOrEmpty(GlobalVariables.CurrentUserRole))
            return false;

        return requiredRole switch
        {
            "Admin" => GlobalVariables.CurrentUserRole == "Admin",
            "Operator" => GlobalVariables.CurrentUserRole is "Admin" or "Operator",
            "Guest" => true,
            _ => false
        };
    }

    // PBKDF2 Implementation
    private static string HashPassword(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            System.Text.Encoding.UTF8.GetBytes(password),
            salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        return Convert.ToBase64String(salt) + "." + Convert.ToBase64String(hash);
    }

    private static bool VerifyPassword(string password, string storedHash)
    {
        var parts = storedHash.Split('.');
        if (parts.Length != 2)
            return false;

        byte[] salt = Convert.FromBase64String(parts[0]);
        byte[] storedHashBytes = Convert.FromBase64String(parts[1]);
        byte[] computedHash = Rfc2898DeriveBytes.Pbkdf2(
            System.Text.Encoding.UTF8.GetBytes(password),
            salt, Iterations, HashAlgorithmName.SHA256, HashSize);

        return CryptographicOperations.FixedTimeEquals(computedHash, storedHashBytes);
    }
}
