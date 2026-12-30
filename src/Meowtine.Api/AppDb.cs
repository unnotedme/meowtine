using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Meowtine.Api;

public class AppDb(DbContextOptions<AppDb> options)
    : IdentityUserContext<AppUser, Guid>(options), IDataProtectionKeyContext
{
    public DbSet<PlayerRow> Players => Set<PlayerRow>();
    public DbSet<CatRow> Cats => Set<CatRow>();
    public DbSet<HabitRow> Habits => Set<HabitRow>();
    public DbSet<HabitDayRow> HabitDays => Set<HabitDayRow>();
    public DbSet<FishRow> FishLedger => Set<FishRow>();
    public DbSet<OrderRow> Orders => Set<OrderRow>();
    public DbSet<EquippedRow> Equipped => Set<EquippedRow>();
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model); // the login tables

        model.Entity<PlayerRow>(e =>
        {
            e.HasKey(p => p.UserId);
            e.HasOne<AppUser>().WithOne().HasForeignKey<PlayerRow>(p => p.UserId);
        });

        model.Entity<HabitRow>(e =>
        {
            e.HasKey(h => h.Id);
            e.Property(h => h.Name).HasMaxLength(60);
            e.HasOne<PlayerRow>().WithMany().HasForeignKey(h => h.UserId);
        });

        model.Entity<HabitDayRow>(e =>
        {
            e.HasKey(d => new { d.HabitId, d.Day });
            e.HasOne<HabitRow>().WithMany().HasForeignKey(d => d.HabitId);
        });

        model.Entity<CatRow>(e =>
        {
            e.HasKey(c => new { c.UserId, c.Breed });
            e.Property(c => c.Name).HasMaxLength(12);
            e.HasOne<PlayerRow>().WithMany().HasForeignKey(c => c.UserId);
        });

        model.Entity<FishRow>(e =>
        {
            e.HasKey(f => new { f.UserId, f.Reason, f.Ref });
            e.HasOne<PlayerRow>().WithMany().HasForeignKey(f => f.UserId);
        });

        model.Entity<OrderRow>(e =>
        {
            e.HasKey(o => o.Id);
            e.HasOne<PlayerRow>().WithMany().HasForeignKey(o => o.UserId);
        });

        model.Entity<EquippedRow>(e =>
        {
            e.HasKey(q => new { q.UserId, q.Slot });
            e.HasOne<PlayerRow>().WithMany().HasForeignKey(q => q.UserId);
        });
    }
}
