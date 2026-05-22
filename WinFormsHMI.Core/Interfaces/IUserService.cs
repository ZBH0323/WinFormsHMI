// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

using WinFormsHMI.Core.Models;

namespace WinFormsHMI.Core.Interfaces;

public interface IUserService
{
    Task<OperationResult<UserModel>> LoginAsync(string username, string password);
    Task LogoutAsync(string username);
    Task<OperationResult> CreateUserAsync(UserModel user, string password);
    Task<List<UserModel>> GetAllUsersAsync();
    bool HasPermission(string username, string requiredRole);
}
