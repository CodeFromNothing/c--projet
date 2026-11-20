
using GameServerApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;

namespace GameServerApi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class UserController : ControllerBase
{
    private readonly BDDContext _context;
    private readonly PasswordHasher<User> _hasher;

    public UserController(BDDContext context, PasswordHasher<User> hasher)
    {
        _context = context;
        _hasher = hasher;
    }

    private static UserPublic ToPublic(User u) => new()
    {
        Id = u.Id,
        Username = u.Username,
        Role = u.Role
    };

    // GET /api/User/{id}
    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserPublic>> GetById(int id)
    {
        var objUser = _context.Users
            .AsEnumerable()
            .Where(u => u.Id == id)
            .ToList()
            .FirstOrDefault();

        if (objUser == null)
            return NotFound();

        return Ok(ToPublic(objUser));
    }

    // POST /api/User/Register
    [HttpPost("Register")]
    public async Task<ActionResult<UserPublic>> Register([FromBody] UserPass userPass)
    {
        var objUser = new User
        {
            Username = userPass.Username,
            Role = UserRole.User
        };

        objUser.Password = _hasher.HashPassword(objUser, userPass.Password);

        _context.Users.Add(objUser);
        await _context.SaveChangesAsync();

        return Ok(ToPublic(objUser));
    }

    // POST /api/User/Login
    [HttpPost("Login")]
    public async Task<ActionResult<UserPublic>> Login([FromBody] UserPass userPass)
    {
        var objUser = _context.Users
            .AsEnumerable()
            .Where(u => u.Username == userPass.Username)
            .ToList()
            .FirstOrDefault();

        if (objUser == null)
            return NotFound();

        var result = _hasher.VerifyHashedPassword(
            objUser,
            objUser.Password,
            userPass.Password
        );

        if (result == PasswordVerificationResult.Failed)
            return Unauthorized();

        return Ok(ToPublic(objUser));
    }

    // PUT /api/User/{id}
    [HttpPut("{id:int}")]
    public async Task<ActionResult<UserPublic>> Update(int id, [FromBody] UserUpdate userUpdate)
    {
        var objUser = _context.Users
            .AsEnumerable()
            .Where(u => u.Id == id)
            .ToList()
            .FirstOrDefault();

        if (objUser == null)
            return NotFound();

        objUser.Username = userUpdate.Username;
        objUser.Role = userUpdate.Role;

        if (!string.IsNullOrEmpty(userUpdate.Password))
        {
            objUser.Password = _hasher.HashPassword(
                objUser,
                userUpdate.Password
            );
        }

        await _context.SaveChangesAsync();

        return Ok(ToPublic(objUser));
    }

    // DELETE /api/User/{id}
    [HttpDelete("{id:int}")]
    public async Task<ActionResult<bool>> Delete(int id)
    {
        var objUser = _context.Users
            .AsEnumerable()
            .Where(u => u.Id == id)
            .ToList()
            .FirstOrDefault();

        if (objUser == null)
            return NotFound();

        _context.Users.Remove(objUser);
        await _context.SaveChangesAsync();

        return Ok(true);
    }

    // GET /api/User/All
    [HttpGet("All")]
    public async Task<ActionResult<IEnumerable<UserPublic>>> GetAll()
    {
        var lstUsers = _context.Users
            .AsEnumerable()
            .Select(ToPublic)
            .ToList();

        return Ok(lstUsers);
    }

    // GET /api/User/AllAdmin
    [HttpGet("AllAdmin")]
    public async Task<ActionResult<IEnumerable<UserPublic>>> GetAllAdmin()
    {
        var lstUsers = _context.Users
            .AsEnumerable()
            .Where(u => u.Role == (UserRole)0)
            .Select(ToPublic)
            .ToList();

        return Ok(lstUsers);
    }

    // GET /api/User/Search/{name}
    [HttpGet("Search/{name}")]
    public async Task<ActionResult<IEnumerable<UserPublic>>> Search(string name)
    {
        var lstUsers = _context.Users
            .AsEnumerable()
            .Where(u => u.Username.Contains(name))
            .Select(ToPublic)
            .ToList();

        return Ok(lstUsers);
    }
}
