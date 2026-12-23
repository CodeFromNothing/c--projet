using System.Security.Claims;
using GameServerApi.Exceptions;
using GameServerApi.Models;
using GameServerApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameServerApi.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class GameController : ControllerBase
{
    private readonly GameService _gameService;

    public GameController(GameService gameService)
    {
        _gameService = gameService;
    }

    // Identifiant de l'utilisateur lu dans le token (claim NameIdentifier)
    // Ici, User désigne l'utilisateur de la requête (ClaimsPrincipal), pas le modèle User.
    private int GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
        {
            throw new GameException("Invalid token", "INVALID_TOKEN", StatusCodes.Status401Unauthorized);
        }
        return userId;
    }

    // GET /api/Game/Progression
    [HttpGet("Progression")]
    public async Task<ActionResult<Progression>> GetProgression()
    {
        return Ok(await _gameService.GetProgressionAsync(GetUserId()));
    }

    // GET /api/Game/Initialize
    [HttpGet("Initialize")]
    public async Task<ActionResult<Progression>> Initialize()
    {
        return Ok(await _gameService.InitializeAsync(GetUserId()));
    }

    // GET /api/Game/Click
    [HttpGet("Click")]
    public async Task<ActionResult<ClickResponse>> Click()
    {
        return Ok(await _gameService.ClickAsync(GetUserId()));
    }

    // GET /api/Game/ResetCost
    [HttpGet("ResetCost")]
    public async Task<ActionResult<ResetCostResponse>> ResetCost()
    {
        return Ok(await _gameService.GetResetCostAsync(GetUserId()));
    }

    // POST /api/Game/Reset (corps {} ignoré)
    [HttpPost("Reset")]
    public async Task<ActionResult<Progression>> Reset()
    {
        return Ok(await _gameService.ResetAsync(GetUserId()));
    }

    // GET /api/Game/BestScore
    [HttpGet("BestScore")]
    public async Task<ActionResult<BestScoreResponse>> BestScore()
    {
        return Ok(await _gameService.GetBestScoreAsync());
    }
}
