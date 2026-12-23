using Microsoft.EntityFrameworkCore;
using SqlInterpol.E2E.Tests.Shared.Smoke;
using SqlInterpol.EFCore;

namespace SqlInterpol.EntityFrameworkCore.E2E.Tests;

public sealed class SmokeDbContext(DbContextOptions<SmokeDbContext> options) : DbContext(options)
{
    public DbSet<SmokeItem> SmokeItems => Set<SmokeItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.MapSqlEntity<SmokeItem>();
        modelBuilder.Entity<SmokeItem>().HasKey(x => x.Id);
        modelBuilder.Entity<SmokeItem>().Property(x => x.Id).ValueGeneratedNever();
    }
}
