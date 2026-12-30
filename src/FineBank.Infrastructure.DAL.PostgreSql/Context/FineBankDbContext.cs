using FineBank.Domain.Models.Accounts;
using FineBank.Domain.Models.BankConnections;
using FineBank.Domain.Models.Bills;
using FineBank.Domain.Models.Goals;
using FineBank.Domain.Models.Sessions;
using FineBank.Domain.Models.Transactions;
using FineBank.Infrastructure.DAL.PostgreSql.Entities;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FineBank.Infrastructure.DAL.PostgreSql.Context;

public class FineBankDbContext(DbContextOptions<FineBankDbContext> options)
    : IdentityUserContext<UserEntity, Guid>(options)
{
    public DbSet<Session> Sessions => Set<Session>();

    public DbSet<BankConnection> BankConnections => Set<BankConnection>();

    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<Transaction> Transactions => Set<Transaction>();

    public DbSet<MonthlyGoal> MonthlyGoals => Set<MonthlyGoal>();

    public DbSet<CategoryLimit> CategoryLimits => Set<CategoryLimit>();

    public DbSet<GoalProgressEntry> GoalProgressEntries => Set<GoalProgressEntry>();

    public DbSet<Bill> Bills => Set<Bill>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<UserEntity>(user =>
        {
            user.ToTable("users");
            user.Property(x => x.FullName).HasMaxLength(100);
            user.Property(x => x.ProfilePictureUrl);

            user.HasIndex(x => x.NormalizedEmail).IsUnique();
        });
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens");

        builder.Entity<Session>(session =>
        {
            session.ToTable("sessions");
            session.HasKey(x => x.Id);
            session.Property(x => x.Id).ValueGeneratedNever();
            session.Property(x => x.UserId);
            session.Property(x => x.KeepSignedIn);
            session.Property(x => x.StartedAt);
            session.Property(x => x.LastActivityAt);
            session.HasOne<UserEntity>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<BankConnection>(connection =>
        {
            connection.ToTable("bank_connections");
            connection.HasKey(x => x.Id);
            connection.Property(x => x.Id).ValueGeneratedNever();
            connection.Property(x => x.UserId);
            connection.Property(x => x.ProviderItemId);
            connection.Property(x => x.EncryptedAccessToken);
            connection.Property(x => x.InstitutionId);
            connection.Property(x => x.BankName);
            connection.Property(x => x.BankLogo);
            connection.Property(x => x.ConnectedAt);
            connection.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            connection.HasIndex(x => x.ProviderItemId).IsUnique();
            connection.HasOne<UserEntity>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Account>(account =>
        {
            account.ToTable("accounts");
            account.HasKey(x => x.Id);
            account.Property(x => x.Id).ValueGeneratedNever();
            account.Property(x => x.UserId);
            account.Property(x => x.BankConnectionId);
            account.Property(x => x.ProviderAccountId);
            account.Property(x => x.LastDigits).HasMaxLength(10);
            account.Property(x => x.Type).HasConversion<string>().HasMaxLength(30);
            account.Property(x => x.Balance).HasPrecision(18, 2);
            account.Property(x => x.Currency).HasMaxLength(3);
            account.Property(x => x.BranchName).HasMaxLength(Account.BranchNameMaximumLength);
            account.HasIndex(x => x.ProviderAccountId).IsUnique();
            account.HasOne<UserEntity>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            account.HasOne<BankConnection>()
                .WithMany()
                .HasForeignKey(x => x.BankConnectionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Transaction>(transaction =>
        {
            transaction.ToTable("transactions");
            transaction.HasKey(x => x.Id);
            transaction.Property(x => x.Id).ValueGeneratedNever();
            transaction.Property(x => x.UserId);
            transaction.Property(x => x.AccountId);
            transaction.Property(x => x.Amount).HasPrecision(18, 2);
            transaction.Property(x => x.Currency).HasMaxLength(3);
            transaction.Property(x => x.Category).HasConversion<string>().HasMaxLength(30);
            transaction.Ignore(x => x.Reference);
            transaction.HasIndex(x => x.ProviderTransactionId).IsUnique();
            transaction.HasIndex(x => new { x.UserId, x.Date, x.Id }).IsDescending(false, true, true);
            transaction.HasIndex(x => new { x.AccountId, x.Date, x.Id }).IsDescending(false, true, true);
            transaction.HasOne<UserEntity>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            transaction.HasOne<Account>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<MonthlyGoal>(goal =>
        {
            goal.ToTable("monthly_goals");
            goal.HasKey(x => x.Id);
            goal.Property(x => x.Id).ValueGeneratedNever();
            goal.Property(x => x.UserId);
            goal.Property(x => x.Month);
            goal.Property(x => x.TargetAmount).HasPrecision(18, 2);
            goal.Property(x => x.PresentAmount).HasPrecision(18, 2);
            goal.HasIndex(x => new { x.UserId, x.Month }).IsUnique();
            goal.HasOne<UserEntity>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CategoryLimit>(limit =>
        {
            limit.ToTable("category_limits");
            limit.HasKey(x => x.Id);
            limit.Property(x => x.Id).ValueGeneratedNever();
            limit.Property(x => x.UserId);
            limit.Property(x => x.Category).HasConversion<string>().HasMaxLength(30);
            limit.Property(x => x.Amount).HasPrecision(18, 2);
            limit.HasIndex(x => new { x.UserId, x.Category }).IsUnique();
            limit.HasOne<UserEntity>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<GoalProgressEntry>(entry =>
        {
            entry.ToTable("goal_progress_entries");
            entry.HasKey(x => x.Id);
            entry.Property(x => x.Id).ValueGeneratedNever();
            entry.Property(x => x.UserId);
            entry.Property(x => x.Date);
            entry.Property(x => x.Amount).HasPrecision(18, 2);
            entry.HasIndex(x => new { x.UserId, x.Date }).IsUnique();
            entry.HasOne<UserEntity>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Bill>(bill =>
        {
            bill.ToTable("bills");
            bill.HasKey(x => x.Id);
            bill.Property(x => x.Id).ValueGeneratedNever();
            bill.Property(x => x.UserId);
            bill.Property(x => x.AccountId);
            bill.Property(x => x.Name).HasMaxLength(200);
            bill.Property(x => x.Frequency).HasConversion<string>().HasMaxLength(30);
            bill.Property(x => x.Amount).HasPrecision(18, 2);
            bill.Property(x => x.LatestProviderTransactionId);
            bill.HasIndex(x => new { x.AccountId, x.ProviderStreamId }).IsUnique();
            bill.HasOne<UserEntity>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            bill.HasOne<Account>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
