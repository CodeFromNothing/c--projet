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
public class InventoryController : ControllerBase
{
    private readonly InventoryService _inventoryService;

    public InventoryController(InventoryService inventoryService)
    {
        _inventoryService = inventoryService;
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

    // POST /api/Inventory/Seed (corps {} ignoré)
    [HttpPost("Seed")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<bool>> Seed()
    {
        return Ok(await _inventoryService.SeedAsync());
    }

    // GET /api/Inventory/Items
    [HttpGet("Items")]
    [AllowAnonymous]
    public async Task<ActionResult<List<Item>>> GetItems()
    {
        return Ok(await _inventoryService.GetItemsAsync());
    }

    // GET /api/Inventory/UserInventory
    [HttpGet("UserInventory")]
    public async Task<ActionResult<List<InventoryEntry>>> GetUserInventory()
    {
        return Ok(await _inventoryService.GetUserInventoryAsync(GetUserId()));
    }

    // POST /api/Inventory/Buy/{itemId}
    [HttpPost("Buy/{itemId:int}")]
    public async Task<ActionResult<List<InventoryEntry>>> Buy(int itemId)
    {
        List<InventoryEntry> inventory = await _inventoryService.BuyItemAsync(GetUserId(), itemId);
        return Ok(inventory);
    }
}
