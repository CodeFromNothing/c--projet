using GameServerApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameServerApi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class InventoryController : ControllerBase
{
    private const string ITEMS_URL = "https://csharp.nouvet.fr/front4/items.json";

    private readonly BDDContext _context;
    private readonly HttpClient _httpClient;

    public InventoryController(BDDContext context, HttpClient httpClient)
    {
        _context = context;
        _httpClient = httpClient;
    }

    private Task<List<InventoryEntry>> GetInventory(int userId) =>
        _context.Inventories.Where(i => i.UserId == userId).ToListAsync();

    // GET /api/Inventory/Seed
    [HttpGet("Seed")]
    public async Task<ActionResult<bool>> Seed()
    {
        // 1. Télécharger items.json AVANT de vider les tables :
        //    si le téléchargement échoue, la boutique et les inventaires restent intacts.
        List<Item>? items;
        try
        {
            var response = await _httpClient.GetAsync(ITEMS_URL);
            response.EnsureSuccessStatusCode();
            // ReadFromJsonAsync associe les champs en minuscule aux propriétés PascalCase
            items = await response.Content.ReadFromJsonAsync<List<Item>>();
        }
        catch (Exception)
        {
            return BadRequest(new ErrorResponse("Failed to download items", "SEED_FAILED"));
        }

        if (items == null)
            return BadRequest(new ErrorResponse("No items in items.json", "SEED_FAILED"));

        try
        {
            // 2. Vider les inventaires et la boutique
            _context.Inventories.RemoveRange(_context.Inventories);
            _context.Items.RemoveRange(_context.Items);

            // 3. Les objets qui donnaient un bonus n'existent plus
            var progressions = await _context.Progressions.ToListAsync();
            foreach (var progression in progressions)
                progression.TotalClickValue = 0;

            await _context.SaveChangesAsync();

            // 4. Insérer les objets avec leurs id
            _context.Items.AddRange(items);
            await _context.SaveChangesAsync();
        }
        catch (Exception)
        {
            return BadRequest(new ErrorResponse("Seeding failed", "SEED_FAILED"));
        }

        return Ok(true);
    }

    // GET /api/Inventory/Items
    [HttpGet("Items")]
    public async Task<ActionResult<IEnumerable<Item>>> GetItems()
    {
        var items = await _context.Items.ToListAsync();

        if (items.Count == 0)
            return NotFound(new ErrorResponse("No items available", "NO_ITEMS"));

        return Ok(items);
    }

    // GET /api/Inventory/UserInventory/{userId}
    [HttpGet("UserInventory/{userId:int}")]
    public async Task<ActionResult<IEnumerable<InventoryEntry>>> GetUserInventory(int userId)
    {
        return Ok(await GetInventory(userId));
    }

    // POST /api/Inventory/Buy/{userId}/{itemId}
    [HttpPost("Buy/{userId:int}/{itemId:int}")]
    public async Task<ActionResult<IEnumerable<InventoryEntry>>> Buy(int userId, int itemId)
    {
        // 1. L'utilisateur existe
        if (!await _context.Users.AnyAsync(u => u.Id == userId))
            return NotFound(new ErrorResponse("User not found", "USER_NOT_FOUND"));

        // 2. L'objet existe
        var item = await _context.Items.FirstOrDefaultAsync(i => i.Id == itemId);
        if (item == null)
            return NotFound(new ErrorResponse("Item not found", "ITEM_NOT_FOUND"));

        // 3. L'utilisateur a une progression
        var progression = await _context.Progressions.FirstOrDefaultAsync(p => p.UserId == userId);
        if (progression == null)
            return BadRequest(new ErrorResponse("No progression for this user", "NO_PROGRESSION"));

        // 4. Assez de points
        if (progression.Count < item.Price)
            return BadRequest(new ErrorResponse("Not enough money", "NOT_ENOUGH_MONEY"));

        // 5. Quantité maximale non atteinte
        var entry = await _context.Inventories
            .FirstOrDefaultAsync(i => i.UserId == userId && i.ItemId == itemId);
        if (entry != null && entry.Quantity >= item.MaxQuantity)
            return BadRequest(new ErrorResponse("Inventory full for this item", "INVENTORY_FULL"));

        if (entry != null)
        {
            entry.Quantity += 1;
        }
        else
        {
            _context.Inventories.Add(new InventoryEntry
            {
                UserId = userId,
                ItemId = itemId,
                Quantity = 1
            });
        }

        progression.Count -= item.Price;
        progression.TotalClickValue += item.ClickValue;

        await _context.SaveChangesAsync();

        return Ok(await GetInventory(userId));
    }
}
