using Microsoft.EntityFrameworkCore;
using Sabi.Api.Models;

namespace Sabi.Api.Data
{
    public class SabiDbContext : DbContext
    {
        public SabiDbContext(DbContextOptions<SabiDbContext> options)
            : base(options)
        {
        }

        public DbSet<Account> Accounts => Set<Account>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Transaction> Transactions => Set<Transaction>();
        public DbSet<NavItem> NavItems => Set<NavItem>();
        public DbSet<CashDenomination> CashDenominations => Set<CashDenomination>();
        public DbSet<TransactionCashDenomination> TransactionCashDenominations => Set<TransactionCashDenomination>();
        public DbSet<CreditPayment> CreditPayments => Set<CreditPayment>();
        public DbSet<TransferTransaction> TransferTransactions => Set<TransferTransaction>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Account>(entity =>
            {
                entity.Property(a => a.InitialBalance)
                    .HasPrecision(18, 2);

                entity.Property(a => a.CreditLimit)
                    .HasPrecision(18, 2);

                entity.Property(a => a.Name)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(a => a.Currency)
                    .HasMaxLength(3)
                    .IsRequired();

            });

            modelBuilder.Entity<Category>(entity =>
            {
                entity.Property(c => c.Name)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.HasIndex(c => new { c.Name, c.Type })
                    .IsUnique()
                    .HasFilter("[IsDeleted] = 0");
            });

            modelBuilder.Entity<Transaction>(entity =>
            {
                entity.Property(t => t.Amount)
                    .HasPrecision(18, 2);

                entity.Property(t => t.Description)
                    .HasMaxLength(500);

                entity.HasOne(t => t.Account)
                    .WithMany(a => a.Transactions)
                    .HasForeignKey(t => t.AccountId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(t => t.Category)
                    .WithMany(c => c.Transactions)
                    .HasForeignKey(t => t.CategoryId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<TransactionCashDenomination>(entity =>
            {
                entity.HasOne(t => t.Transaction)
                    .WithMany(t => t.TransactionCashDenominations)
                    .HasForeignKey(t => t.TransactionId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.Property(c => c.DenominationValue)
                    .HasPrecision(18, 2);
                entity.HasIndex(t => new
                {
                    t.TransactionId,
                    t.DenominationValue
                })
                .IsUnique();
            });

            modelBuilder.Entity<NavItem>()
                .HasOne(n => n.Parent)
                .WithMany(n => n.Children)
                .HasForeignKey(n => n.ParentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CashDenomination>(entity =>
            {
                entity.HasOne(c => c.Account)
                    .WithMany(a => a.CashDenominations)
                    .HasForeignKey(c => c.AccountId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(c => new
                {
                    c.AccountId,
                    c.DenominationValue
                })
                    .IsUnique();
                entity.Property(c => c.DenominationValue)
                    .HasPrecision(18, 2);
            });

            modelBuilder.Entity<CreditPayment>(entity =>
            {
                entity.Property(p => p.Amount)
                    .HasPrecision(18, 2);

                entity.Property(p => p.Description)
                    .HasMaxLength(500);

                entity.HasOne(p => p.SourceAccount)
                    .WithMany()
                    .HasForeignKey(p => p.SourceAccountId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(p => p.CreditAccount)
                    .WithMany()
                    .HasForeignKey(p => p.CreditAccountId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<TransferTransaction>(entity =>
            {
                entity.Property(p => p.Amount)
                    .HasPrecision(18, 2);

                entity.Property(p => p.Description)
                    .HasMaxLength(500);

                entity.HasOne(p => p.SourceAccount)
                    .WithMany()
                    .HasForeignKey(p => p.SourceAccountId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(p => p.DestinationAccount)
                    .WithMany()
                    .HasForeignKey(p => p.DestinationAccountId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}