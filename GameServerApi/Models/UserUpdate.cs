
namespace GameServerApi.Models;

public class UserUpdate
{
    public string Username { get; set; } = "";
    public string? Password { get; set; }
    public UserRole Role { get; set; }
}
