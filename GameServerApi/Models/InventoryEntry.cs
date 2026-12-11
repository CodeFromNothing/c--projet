namespace GameServerApi.Models;

// Nombre d'exemplaires d'un objet (ItemId) possédés par un utilisateur (UserId)
public class InventoryEntry
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int ItemId { get; set; }
    public int Quantity { get; set; }
}
