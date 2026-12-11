using Microsoft.EntityFrameworkCore;

namespace GameServerApi.Models;

public class BDDContext : DbContext
{
    public BDDContext(DbContextOptions<BDDContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<Progression> Progressions { get; set; }
    public DbSet<Item> Items { get; set; }
    public DbSet<InventoryEntry> Inventories { get; set; }
}
