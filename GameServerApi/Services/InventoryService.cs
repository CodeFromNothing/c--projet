using System.Text.Json;
using GameServerApi.Exceptions;
using GameServerApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GameServerApi.Services;

public class InventoryService
{
    private const string ITEMS_URL = "https://csharp.nouvet.fr/front4/items.json";

    private readonly BDDContext _context;
    private readonly HttpClient _httpClient;

    public InventoryService(BDDContext context, HttpClient httpClient)
    {
        _context = context;
        _httpClient = httpClient;
    }

    private static GameException SeedFailed(string message) =>
        new(message, "SEED_FAILED", StatusCodes.Status400BadRequest);

    private Task<List<InventoryEntry>> GetInventoryAsync(int userId) =>
        _context.Inventories.Where(i => i.UserId == userId).ToListAsync();

    public async Task<bool> SeedAsync()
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
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException)
        {
            throw SeedFailed("Failed to download items");
        }

        if (items == null)
            throw SeedFailed("No items in items.json");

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
        catch (DbUpdateException)
        {
            throw SeedFailed("Seeding failed");
        }

        return true;
    }

    public async Task<List<Item>> GetItemsAsync()
    {
        var items = await _context.Items.ToListAsync();
        if (items.Count == 0)
            throw new GameException("No items available", "NO_ITEMS", StatusCodes.Status404NotFound);
        return items;
    }

    public Task<List<InventoryEntry>> GetUserInventoryAsync(int userId) => GetInventoryAsync(userId);

    public async Task<List<InventoryEntry>> BuyItemAsync(int userId, int itemId)
    {
        // Transaction ouverte AVANT la première lecture : avec SQLite, deux achats simultanés
        // s'exécutent l'un après l'autre, et le second lit le Count déjà débité.
        // Sans CommitAsync (GameException), await using annule la transaction.
        await using var transaction = await _context.Database.BeginTransactionAsync();

        // 1. L'utilisateur existe (un token reste valide même si l'utilisateur a été supprimé)
        if (!await _context.Users.AnyAsync(u => u.Id == userId))
            throw new GameException("User not found", "USER_NOT_FOUND", StatusCodes.Status404NotFound);

        // 2. L'objet existe
        var item = await _context.Items.FirstOrDefaultAsync(i => i.Id == itemId)
            ?? throw new GameException("Item not found", "ITEM_NOT_FOUND", StatusCodes.Status404NotFound);

        // 3. L'utilisateur a une progression
        var progression = await _context.Progressions.FirstOrDefaultAsync(p => p.UserId == userId)
            ?? throw new GameException("No progression for this user", "NO_PROGRESSION", StatusCodes.Status400BadRequest);

        // 4. Assez de points
        if (progression.Count < item.Price)
            throw new GameException("Not enough money", "NOT_ENOUGH_MONEY", StatusCodes.Status400BadRequest);

        // 5. Quantité maximale non atteinte
        var entry = await _context.Inventories
            .FirstOrDefaultAsync(i => i.UserId == userId && i.ItemId == itemId);
        if (entry != null && entry.Quantity >= item.MaxQuantity)
            throw new GameException("Inventory full for this item", "INVENTORY_FULL", StatusCodes.Status400BadRequest);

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
        await transaction.CommitAsync();

        return await GetInventoryAsync(userId);
    }
}
