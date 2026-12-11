using GameServerApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameServerApi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class GameController : ControllerBase
{
    private const double RESET_BASE_COST_V3 = 100.0;
    private const double RESET_GROWTH_FACTOR_V3 = 1.5;

    private readonly BDDContext _context;

    public GameController(BDDContext context)
    {
        _context = context;
    }

    private static ErrorResponse NoProgression() => new("No progression for this user", "NO_PROGRESSION");

    private Task<Progression?> FindProgression(int userId) =>
        _context.Progressions.FirstOrDefaultAsync(p => p.UserId == userId);

    private int CalculateResetCost(int multiplier)
    {
        // Coût exponentiel : 100 * 1.5^(multiplier - 1)
        double cost = RESET_BASE_COST_V3 * Math.Pow(RESET_GROWTH_FACTOR_V3, multiplier - 1);
        return (int)Math.Floor(cost);
    }

    // GET /api/Game/Progression/{userId}
    [HttpGet("Progression/{userId:int}")]
    public async Task<ActionResult<Progression>> GetProgression(int userId)
    {
        var progression = await FindProgression(userId);
        if (progression == null)
            return BadRequest(NoProgression());

        return Ok(progression);
    }

    // GET /api/Game/Initialize/{userId}
    [HttpGet("Initialize/{userId:int}")]
    public async Task<ActionResult<Progression>> Initialize(int userId)
    {
        if (await FindProgression(userId) != null)
            return BadRequest(new ErrorResponse("Progression already exists", "PROGRESSION_EXISTS"));

        var progression = new Progression
        {
            UserId = userId,
            Count = 0,
            TotalClickValue = 0,
            Multiplier = 1,
            BestScore = 0
        };

        try
        {
            _context.Progressions.Add(progression);
            await _context.SaveChangesAsync();
        }
        catch (Exception)
        {
            return BadRequest(new ErrorResponse("Initialization failed", "INITIALIZATION_FAILED"));
        }

        return Ok(progression);
    }

    // GET /api/Game/Click/{userId}
    [HttpGet("Click/{userId:int}")]
    public async Task<ActionResult<ClickResponse>> Click(int userId)
    {
        var progression = await FindProgression(userId);
        if (progression == null)
            return BadRequest(NoProgression());

        // Gain d'un clic : (1 + bonus des objets) * multiplicateur
        progression.Count += (1 + progression.TotalClickValue) * progression.Multiplier;
        await _context.SaveChangesAsync();

        return Ok(new ClickResponse(progression.Count, progression.Multiplier, progression.TotalClickValue));
    }

    // GET /api/Game/ResetCost/{userId}
    [HttpGet("ResetCost/{userId:int}")]
    public async Task<ActionResult<ResetCostResponse>> ResetCost(int userId)
    {
        var progression = await FindProgression(userId);
        if (progression == null)
            return BadRequest(NoProgression());

        return Ok(new ResetCostResponse(CalculateResetCost(progression.Multiplier)));
    }

    // POST /api/Game/Reset/{userId}
    [HttpPost("Reset/{userId:int}")]
    public async Task<ActionResult<Progression>> Reset(int userId)
    {
        var progression = await FindProgression(userId);
        if (progression == null)
            return BadRequest(NoProgression());

        if (progression.Count < CalculateResetCost(progression.Multiplier))
            return BadRequest(new ErrorResponse("Not enough clicks to reset", "INSUFFICIENT_CLICKS"));

        if (progression.Count > progression.BestScore)
            progression.BestScore = progression.Count;

        progression.Count = 0;
        progression.Multiplier += 1;

        // Le reset vide l'inventaire et retire le bonus des objets
        var inventory = await _context.Inventories.Where(i => i.UserId == userId).ToListAsync();
        _context.Inventories.RemoveRange(inventory);
        progression.TotalClickValue = 0;

        await _context.SaveChangesAsync();

        return Ok(progression);
    }

    // GET /api/Game/BestScore
    [HttpGet("BestScore")]
    public async Task<ActionResult<BestScoreResponse>> BestScore()
    {
        var best = await _context.Progressions
            .OrderByDescending(p => p.BestScore)
            .FirstOrDefaultAsync();

        if (best == null)
            return NotFound(new ErrorResponse("No progressions found", "NO_PROGRESSIONS"));

        return Ok(new BestScoreResponse(best.UserId, best.BestScore));
    }
}
