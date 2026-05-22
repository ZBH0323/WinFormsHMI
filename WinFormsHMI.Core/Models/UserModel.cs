// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

namespace WinFormsHMI.Core.Models;

public class UserModel
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "Guest"; // Admin, Operator, Guest
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
