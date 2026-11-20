using Microsoft.EntityFrameworkCore;
using GameServerApi.Models;

namespace GameServerApi.Data;

public class GameDbContext : DbContext
{
    public GameDbContext(DbContextOptions<GameDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
}