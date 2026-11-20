using GameServerApi.Models;
using Microsoft.AspNetCore.Mvc;

namespace GameServerApi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class UserController : ControllerBase
{
    private static readonly List<User> _users = new();
    private static int _nextId = 1;

    private static UserPublic ToPublic(User u) => new()
    {
        Id = u.Id,
        Username = u.Username,
        Role = u.Role
    };

    // GET /api/User/{id}
    [HttpGet("{id}")]
    public ActionResult<UserPublic> GetById(int id)
    {
        var user = _users.FirstOrDefault(u => u.Id == id);
        if (user == null) return NotFound();
        return Ok(ToPublic(user));
    }

    // GET /api/User/All
    [HttpGet("All")]
    public ActionResult<IEnumerable<UserPublic>> GetAll()
    {
        return Ok(_users.Select(ToPublic).ToList());
    }

    // POST /api/User/Register
    [HttpPost("Register")]
    public ActionResult<UserPublic> Register([FromBody] UserPass userPass)
    {
        var user = new User
        {
            Id = _nextId,
            Username = userPass.Username,
            Password = userPass.Password,
            Role = UserRole.User
        };
        _nextId++;
        _users.Add(user);
        return Ok(ToPublic(user));
    }

    // POST /api/User/Login
    [HttpPost("Login")]
    public ActionResult<UserPublic> Login([FromBody] UserPass userPass)
    {
        var user = _users.FirstOrDefault(u => u.Username == userPass.Username);
        if (user == null) return NotFound();
        if (user.Password != userPass.Password) return Unauthorized();
        return Ok(ToPublic(user));
    }
}