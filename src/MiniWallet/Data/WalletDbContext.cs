using Microsoft.EntityFrameworkCore;
using MiniWallet.Models;

namespace MiniWallet.Data;

public class WalletDbContext : DbContext
{
    public WalletDbContext(DbContextOptions<WalletDbContext> options) : base(options) { }

    public DbSet<Wallet> Wallets => Set<Wallet>();
    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Wallet configuration
        modelBuilder.Entity<Wallet>(entity =>
        {
            entity.HasIndex(w => w.Email).IsUnique();
            entity.HasIndex(w => w.MobileNumber).IsUnique();
            entity.Property(w => w.Balance).HasColumnType("decimal(18,2)");
            entity.Property(w => w.Version).IsConcurrencyToken();
        });

        // Transaction configuration
        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.HasIndex(t => t.ReferenceId).IsUnique();
            entity.HasIndex(t => new { t.WalletId, t.CreatedAt });
            entity.HasIndex(t => new { t.WalletId, t.Type });
            entity.Property(t => t.Amount).HasColumnType("decimal(18,2)");
            entity.Property(t => t.BalanceBefore).HasColumnType("decimal(18,2)");
            entity.Property(t => t.BalanceAfter).HasColumnType("decimal(18,2)");

            entity.HasOne(t => t.Wallet)
                  .WithMany(w => w.Transactions)
                  .HasForeignKey(t => t.WalletId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
