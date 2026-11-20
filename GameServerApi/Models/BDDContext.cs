using Microsoft.EntityFrameworkCore;

namespace GameServerApi.Models;

public class BDDContext : DbContext
{
    public BDDContext(DbContextOptions<BDDContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
}