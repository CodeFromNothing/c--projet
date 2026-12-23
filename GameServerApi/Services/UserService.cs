using GameServerApi.Exceptions;
using GameServerApi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GameServerApi.Services;

public class UserService
{
    private readonly BDDContext _context;
    private readonly PasswordHasher<User> _passwordHasher;
    private readonly JwtService _jwtService;

    public UserService(BDDContext context, PasswordHasher<User> passwordHasher, JwtService jwtService)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _jwtService = jwtService;
    }

    private static UserPublic ToPublic(User u) => new(u.Id, u.Username, u.Role);

    private static GameException UserNotFound() =>
        new("User not found", "USER_NOT_FOUND", StatusCodes.Status404NotFound);

    private async Task<User> FindUserAsync(int id) =>
        await _context.Users.FirstOrDefaultAsync(u => u.Id == id) ?? throw UserNotFound();

    public async Task<UserPublic> GetByIdAsync(int id)
    {
        return ToPublic(await FindUserAsync(id));
    }

    public async Task<AuthResponse> RegisterAsync(UserPass userPass)
    {
        // Pseudo unique
        if (await _context.Users.AnyAsync(u => u.Username == userPass.Username))
            throw new GameException("Username already exists", "USERNAME_EXISTS", StatusCodes.Status400BadRequest);

        // Premier administrateur : Admin si aucun Admin n'existe en BDD
        bool adminExists = await _context.Users.AnyAsync(u => u.Role == UserRole.Admin);

        var user = new User
        {
            Username = userPass.Username,
            Role = adminExists ? UserRole.User : UserRole.Admin
        };
        user.Password = _passwordHasher.HashPassword(user, userPass.Password);

        _context.Users.Add(user);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            throw new GameException("Registration failed", "REGISTRATION_FAILED", StatusCodes.Status400BadRequest);
        }

        return new AuthResponse(_jwtService.GenerateToken(user), ToPublic(user));
    }

    public async Task<AuthResponse> LoginAsync(UserPass userPass)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == userPass.Username)
            ?? throw UserNotFound();

        var result = _passwordHasher.VerifyHashedPassword(user, user.Password, userPass.Password);
        if (result == PasswordVerificationResult.Failed)
            throw new GameException("Invalid password", "INVALID_PASSWORD", StatusCodes.Status401Unauthorized);

        return new AuthResponse(_jwtService.GenerateToken(user), ToPublic(user));
    }

    public async Task<UserPublic> UpdateAsync(int id, UserUpdate userUpdate)
    {
        var user = await FindUserAsync(id);

        user.Username = userUpdate.Username;
        user.Role = userUpdate.Role;

        // Mot de passe absent ou vide : on garde l'ancien
        if (!string.IsNullOrEmpty(userUpdate.Password))
            user.Password = _passwordHasher.HashPassword(user, userUpdate.Password);

        await _context.SaveChangesAsync();
        return ToPublic(user);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var user = await FindUserAsync(id);

        // Supprime aussi la progression et l'inventaire de l'utilisateur
        var progression = await _context.Progressions.FirstOrDefaultAsync(p => p.UserId == id);
        if (progression != null)
            _context.Progressions.Remove(progression);

        var inventory = await _context.Inventories.Where(i => i.UserId == id).ToListAsync();
        _context.Inventories.RemoveRange(inventory);

        _context.Users.Remove(user);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<List<UserPublic>> GetAllAsync()
    {
        var users = await _context.Users.ToListAsync();
        return users.Select(ToPublic).ToList();
    }

    public async Task<List<UserPublic>> GetAllAdminAsync()
    {
        var users = await _context.Users.Where(u => u.Role == UserRole.Admin).ToListAsync();
        return users.Select(ToPublic).ToList();
    }

    public async Task<List<UserPublic>> SearchAsync(string name)
    {
        // Filtrage côté C# : string.Contains respecte les majuscules et minuscules
        var users = await _context.Users.ToListAsync();
        return users
            .Where(u => u.Username.Contains(name, StringComparison.Ordinal))
            .Select(ToPublic)
            .ToList();
    }
}
