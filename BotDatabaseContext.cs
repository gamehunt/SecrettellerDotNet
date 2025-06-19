using Microsoft.EntityFrameworkCore;
using Secretteller.Entities;

namespace Secretteller;

public class BotDatabaseContext : DbContext
{
    public DbSet<Guild> Guilds { get; set; }
    public DbSet<VoiceRoom> Rooms { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        string connString = DotNetEnv.Env.GetString("DATABASE_URL");
        if(string.IsNullOrEmpty(connString)) {
            DotNetEnv.Env.Load();
            connString = DotNetEnv.Env.GetString("DATABASE_URL");
        }
        options.UseNpgsql(connString);
    } 
}