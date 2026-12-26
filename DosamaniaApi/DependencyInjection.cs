using DosamaniaApi.Options;
using DosamaniaApi.Repositories;
using DosamaniaApi.Repositories.Interfaces;
using DosamaniaApi.Services;
using DosamaniaApi.Services.Interfaces;

namespace DosamaniaApi;

/// <summary>
/// Centralizes dependency injection registrations for options, repositories, and application services.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers configuration options, scoped repositories, unit of work, and application services.
    /// </summary>
    /// <param name="services">The service collection to register dependencies into.</param>
    /// <param name="configuration">The application configuration root.</param>
    /// <returns>The updated service collection.</returns>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Strongly typed configuration options
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<PosOptions>(configuration.GetSection(PosOptions.SectionName));

        // Unit of Work & Repositories
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IExpenseRepository, ExpenseRepository>();
        services.AddScoped<ITableRepository, TableRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IBillRepository, BillRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUpiQrCodeRepository, UpiQrCodeRepository>();

        // Real-time notifier & background worker
        services.AddSingleton<IPosRealtimeNotifier, PosRealtimeNotifier>();
        services.AddHostedService<TableAutoReleaseHostedService>();

        // Application Services
        services.AddScoped<ITableCleanupService, TableCleanupService>();
        services.AddScoped<ITablesService, TablesService>();
        services.AddScoped<IOrdersService, OrdersService>();
        services.AddScoped<IBillsService, BillsService>();
        services.AddScoped<ICategoriesService, CategoriesService>();
        services.AddScoped<IExpensesService, ExpensesService>();
        services.AddScoped<IProductsService, ProductsService>();
        services.AddScoped<IReportsService, ReportsService>();
        services.AddScoped<IMaintenanceService, MaintenanceService>();
        services.AddScoped<IUpiQrCodesService, UpiQrCodesService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUsersService, UsersService>();

        return services;
    }
}
