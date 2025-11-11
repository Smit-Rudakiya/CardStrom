using CardStorm.Models;
using Microsoft.EntityFrameworkCore;

namespace CardStorm.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        // This line tells EF Core: "I want a table called 'Users' based on my 'User' class"
        public DbSet<User> Users { get; set; }
        public DbSet<GameSession> GameSessions { get; set; }
    }
}
