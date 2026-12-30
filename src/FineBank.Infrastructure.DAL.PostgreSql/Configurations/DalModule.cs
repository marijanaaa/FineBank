using FineBank.Application.Identity;
using FineBank.Application.OpenBanking;
using FineBank.Domain.Models.Accounts.Repositories;
using FineBank.Domain.Models.BankConnections.Repositories;
using FineBank.Domain.Models.Bills.Repositories;
using FineBank.Domain.Models.Goals.Repositories;
using FineBank.Domain.Models.Sessions.Repositories;
using FineBank.Domain.Models.Transactions.Repositories;
using FineBank.Domain.Models.Users;
using FineBank.Domain.UnitOfWork;
using FineBank.Infrastructure.DAL.PostgreSql.Context;
using FineBank.Infrastructure.DAL.PostgreSql.Entities;
using FineBank.Infrastructure.DAL.PostgreSql.Identity;
using FineBank.Infrastructure.DAL.PostgreSql.Repositories;
using FineBank.Infrastructure.DAL.PostgreSql.Security;
using FineBank.Infrastructure.DAL.PostgreSql.UnitOfWork;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FineBank.Infrastructure.DAL.PostgreSql.Configurations;

public static class DalModule
{
    private const string ConnectionStringName = "FineBank";

    public static IServiceCollection AddPostgreSqlDal(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<FineBankDbContext>(options => options
            .UseNpgsql(configuration.GetConnectionString(ConnectionStringName))
            .UseSnakeCaseNamingConvention());

        services.AddIdentityCore<UserEntity>(options =>
            {
                options.User.RequireUniqueEmail = true;

                options.User.AllowedUserNameCharacters = string.Empty;

                options.Password.RequiredLength = PasswordRules.MinimumLength;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;

                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<FineBankDbContext>()
            .AddTokenProvider<DataProtectorTokenProvider<UserEntity>>(TokenOptions.DefaultProvider);

        services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(1));

        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<ISessionRepository, SessionRepository>();
        services.AddScoped<IUserAccountService, UserAccountService>();
        services.AddScoped<IBankConnectionRepository, BankConnectionRepository>();
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<IMonthlyGoalRepository, MonthlyGoalRepository>();
        services.AddScoped<ICategoryLimitRepository, CategoryLimitRepository>();
        services.AddScoped<IGoalProgressRepository, GoalProgressRepository>();
        services.AddScoped<IBillRepository, BillRepository>();
        services.AddSingleton<IAccessTokenProtector, AccessTokenProtector>();

        return services;
    }

    public static async Task MigrateDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<FineBankDbContext>().Database.MigrateAsync();
    }
}
