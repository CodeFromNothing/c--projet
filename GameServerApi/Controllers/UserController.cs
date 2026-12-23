using GameServerApi.Models;
using GameServerApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameServerApi.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class UserController : ControllerBase
{
    private readonly UserService _userService;

    public UserController(UserService userService)
    {
        _userService = userService;
    }

    // GET /api/User/{id}
    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserPublic>> GetById(int id)
    {
        return Ok(await _userService.GetByIdAsync(id));
    }

    // POST /api/User/Register
    [HttpPost("Register")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] UserPass userPass)
    {
        return Ok(await _userService.RegisterAsync(userPass));
    }

    // POST /api/User/Login
    [HttpPost("Login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] UserPass userPass)
    {
        return Ok(await _userService.LoginAsync(userPass));
    }

    // PUT /api/User/{id}
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<UserPublic>> Update(int id, [FromBody] UserUpdate userUpdate)
    {
        return Ok(await _userService.UpdateAsync(id, userUpdate));
    }

    // DELETE /api/User/{id}
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<bool>> Delete(int id)
    {
        return Ok(await _userService.DeleteAsync(id));
    }

    // GET /api/User/All
    [HttpGet("All")]
    public async Task<ActionResult<List<UserPublic>>> GetAll()
    {
        return Ok(await _userService.GetAllAsync());
    }

    // GET /api/User/AllAdmin
    [HttpGet("AllAdmin")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<UserPublic>>> GetAllAdmin()
    {
        return Ok(await _userService.GetAllAdminAsync());
    }

    // GET /api/User/Search/{name}
    [HttpGet("Search/{name}")]
    public async Task<ActionResult<List<UserPublic>>> Search(string name)
    {
        return Ok(await _userService.SearchAsync(name));
    }
}
