
using Fundwise.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Fundwise.Data
{
    public class ApplicationDbContext
        : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Account> Accounts { get; set; }

        public DbSet<MiniAccount> MiniAccounts { get; set; }

        public DbSet<BankTransaction> Transactions { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Identity User -> Main Account
            builder.Entity<Account>()
                .HasOne(a => a.User)
                .WithOne()
                .HasForeignKey<Account>(a => a.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Main Account -> Mini Accounts
            builder.Entity<MiniAccount>()
                .HasOne(m => m.Account)
                .WithMany(a => a.MiniAccounts)
                .HasForeignKey(m => m.AccountId)
                .OnDelete(DeleteBehavior.Restrict);

            // Main Account -> Transactions
            builder.Entity<BankTransaction>()
                .HasOne(t => t.Account)
                .WithMany(a => a.Transactions)
                .HasForeignKey(t => t.AccountId)
                .OnDelete(DeleteBehavior.Restrict);

            // Mini Account -> Transactions
            builder.Entity<BankTransaction>()
                .HasOne(t => t.MiniAccount)
                .WithMany()
                .HasForeignKey(t => t.MiniAccountId)
                .OnDelete(DeleteBehavior.Restrict);

            // One main account per Identity user
            builder.Entity<Account>()
                .HasIndex(a => a.UserId)
                .IsUnique();

            // Unique account number
            builder.Entity<Account>()
                .HasIndex(a => a.AccountNumber)
                .IsUnique();

            // Currency precision
            builder.Entity<Account>()
                .Property(a => a.Balance)
                .HasPrecision(18, 2);

            builder.Entity<MiniAccount>()
                .Property(m => m.Budget)
                .HasPrecision(18, 2);

            builder.Entity<MiniAccount>()
                .Property(m => m.Balance)
                .HasPrecision(18, 2);

            builder.Entity<BankTransaction>()
                .Property(t => t.Amount)
                .HasPrecision(18, 2);
        }
    }
}
