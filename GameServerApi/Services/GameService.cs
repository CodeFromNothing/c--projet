using GameServerApi.Exceptions;
using GameServerApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GameServerApi.Services;

public class GameService
{
    private const double RESET_BASE_COST_V3 = 100.0;
    private const double RESET_GROWTH_FACTOR_V3 = 1.5;

    private readonly BDDContext _context;

    public GameService(BDDContext context)
    {
        _context = context;
    }

    private int CalculateResetCost(int multiplier)
    {
        // Coût exponentiel : 100 * 1.5^(multiplier - 1)
        double cost = RESET_BASE_COST_V3 * Math.Pow(RESET_GROWTH_FACTOR_V3, multiplier - 1);
        return (int)Math.Floor(cost);
    }

    // Progression de l'utilisateur, ou 400 NO_PROGRESSION
    private async Task<Progression> FindProgressionAsync(int userId) =>
        await _context.Progressions.FirstOrDefaultAsync(p => p.UserId == userId)
        ?? throw new GameException("No progression for this user", "NO_PROGRESSION", StatusCodes.Status400BadRequest);

    public Task<Progression> GetProgressionAsync(int userId) => FindProgressionAsync(userId);

    public async Task<Progression> InitializeAsync(int userId)
    {
        if (await _context.Progressions.AnyAsync(p => p.UserId == userId))
            throw new GameException("Progression already exists", "PROGRESSION_EXISTS", StatusCodes.Status400BadRequest);

        var progression = new Progression
        {
            UserId = userId,
            Count = 0,
            TotalClickValue = 0,
            Multiplier = 1,
            BestScore = 0
        };

        _context.Progressions.Add(progression);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            throw new GameException("Initialization failed", "INITIALIZATION_FAILED", StatusCodes.Status400BadRequest);
        }

        return progression;
    }

    public async Task<ClickResponse> ClickAsync(int userId)
    {
        var progression = await FindProgressionAsync(userId);

        // Gain d'un clic : (1 + bonus des objets) * multiplicateur
        progression.Count += (1 + progression.TotalClickValue) * progression.Multiplier;
        await _context.SaveChangesAsync();

        return new ClickResponse(progression.Count, progression.Multiplier, progression.TotalClickValue);
    }

    public async Task<ResetCostResponse> GetResetCostAsync(int userId)
    {
        var progression = await FindProgressionAsync(userId);
        return new ResetCostResponse(CalculateResetCost(progression.Multiplier));
    }

    public async Task<Progression> ResetAsync(int userId)
    {
        var progression = await FindProgressionAsync(userId);

        if (progression.Count < CalculateResetCost(progression.Multiplier))
            throw new GameException("Not enough clicks to reset", "INSUFFICIENT_CLICKS", StatusCodes.Status400BadRequest);

        if (progression.Count > progression.BestScore)
            progression.BestScore = progression.Count;

        progression.Count = 0;
        progression.Multiplier += 1;

        // Le reset vide l'inventaire et retire le bonus des objets
        var inventory = await _context.Inventories.Where(i => i.UserId == userId).ToListAsync();
        _context.Inventories.RemoveRange(inventory);
        progression.TotalClickValue = 0;

        await _context.SaveChangesAsync();
        return progression;
    }

    public async Task<BestScoreResponse> GetBestScoreAsync()
    {
        var best = await _context.Progressions
            .OrderByDescending(p => p.BestScore)
            .FirstOrDefaultAsync()
            ?? throw new GameException("No progressions found", "NO_PROGRESSIONS", StatusCodes.Status404NotFound);

        return new BestScoreResponse(best.UserId, best.BestScore);
    }
}
