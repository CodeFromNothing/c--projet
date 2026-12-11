using GameServerApi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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

    private static UserPublic ToPublic(User u) => new(u.Id, u.Username, u.Role);

    private static ErrorResponse UserNotFound() => new("User not found", "USER_NOT_FOUND");

    // GET /api/User/{id}
    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserPublic>> GetById(int id)
    {
        var objUser = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);

        if (objUser == null)
            return NotFound(UserNotFound());

        return Ok(ToPublic(objUser));
    }

    // POST /api/User/Register
    [HttpPost("Register")]
    public async Task<ActionResult<UserPublic>> Register([FromBody] UserPass userPass)
    {
        // Pseudo unique
        bool usernameExists = await _context.Users.AnyAsync(u => u.Username == userPass.Username);
        if (usernameExists)
            return BadRequest(new ErrorResponse("Username already exists", "USERNAME_EXISTS"));

        // Premier administrateur : Admin si aucun Admin n'existe en BDD
        bool adminExists = await _context.Users.AnyAsync(u => u.Role == UserRole.Admin);

        var objUser = new User
        {
            Username = userPass.Username,
            Role = adminExists ? UserRole.User : UserRole.Admin
        };

        objUser.Password = _hasher.HashPassword(objUser, userPass.Password);

        try
        {
            _context.Users.Add(objUser);
            await _context.SaveChangesAsync();
        }
        catch (Exception)
        {
            return BadRequest(new ErrorResponse("Registration failed", "REGISTRATION_FAILED"));
        }

        return Ok(ToPublic(objUser));
    }

    // POST /api/User/Login
    [HttpPost("Login")]
    public async Task<ActionResult<UserPublic>> Login([FromBody] UserPass userPass)
    {
        var objUser = await _context.Users.FirstOrDefaultAsync(u => u.Username == userPass.Username);

        if (objUser == null)
            return NotFound(UserNotFound());

        var result = _hasher.VerifyHashedPassword(objUser, objUser.Password, userPass.Password);

        if (result == PasswordVerificationResult.Failed)
            return Unauthorized(new ErrorResponse("Invalid password", "INVALID_PASSWORD"));

        return Ok(ToPublic(objUser));
    }

    // PUT /api/User/{id}
    [HttpPut("{id:int}")]
    public async Task<ActionResult<UserPublic>> Update(int id, [FromBody] UserUpdate userUpdate)
    {
        var objUser = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);

        if (objUser == null)
            return NotFound(UserNotFound());

        objUser.Username = userUpdate.Username;
        objUser.Role = userUpdate.Role;

        if (!string.IsNullOrEmpty(userUpdate.Password))
            objUser.Password = _hasher.HashPassword(objUser, userUpdate.Password);

        await _context.SaveChangesAsync();

        return Ok(ToPublic(objUser));
    }

    // DELETE /api/User/{id}
    [HttpDelete("{id:int}")]
    public async Task<ActionResult<bool>> Delete(int id)
    {
        var objUser = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);

        if (objUser == null)
            return NotFound(UserNotFound());

        // Supprime aussi la progression de l'utilisateur, si elle existe
        var progression = await _context.Progressions.FirstOrDefaultAsync(p => p.UserId == id);
        if (progression != null)
            _context.Progressions.Remove(progression);

        // Supprime aussi l'inventaire de l'utilisateur
        var inventory = await _context.Inventories.Where(i => i.UserId == id).ToListAsync();
        _context.Inventories.RemoveRange(inventory);

        _context.Users.Remove(objUser);
        await _context.SaveChangesAsync();

        return Ok(true);
    }

    // GET /api/User/All
    [HttpGet("All")]
    public async Task<ActionResult<IEnumerable<UserPublic>>> GetAll()
    {
        var lstUsers = await _context.Users.ToListAsync();
        return Ok(lstUsers.Select(ToPublic).ToList());
    }

    // GET /api/User/AllAdmin
    [HttpGet("AllAdmin")]
    public async Task<ActionResult<IEnumerable<UserPublic>>> GetAllAdmin()
    {
        var lstUsers = await _context.Users.Where(u => u.Role == UserRole.Admin).ToListAsync();
        return Ok(lstUsers.Select(ToPublic).ToList());
    }

    // GET /api/User/Search/{name}
    [HttpGet("Search/{name}")]
    public async Task<ActionResult<IEnumerable<UserPublic>>> Search(string name)
    {
        // Filtrage côté C# : string.Contains respecte les majuscules et minuscules
        var lstUsers = await _context.Users.ToListAsync();
        return Ok(lstUsers
            .Where(u => u.Username.Contains(name, StringComparison.Ordinal))
            .Select(ToPublic)
            .ToList());
    }
}
