using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using DosamaniaApi.Data;
using DosamaniaApi.Hubs;
using DosamaniaApi.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });

builder.Services.AddHttpContextAccessor();
builder.Services.AddSignalR();
builder.Services.AddOpenApi();

// Database
builder.Services.AddDbContext<DosamaniaDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Application Services
builder.Services.AddSingleton<IPosRealtimeNotifier, PosRealtimeNotifier>();
builder.Services.AddScoped<ITableCleanupService, TableCleanupService>();
builder.Services.AddScoped<ITablesService, TablesService>();
builder.Services.AddScoped<IOrdersService, OrdersService>();
builder.Services.AddScoped<IBillsService, BillsService>();
builder.Services.AddScoped<ICategoriesService, CategoriesService>();
builder.Services.AddScoped<IExpensesService, ExpensesService>();
builder.Services.AddScoped<IProductsService, ProductsService>();
builder.Services.AddScoped<IReportsService, ReportsService>();
builder.Services.AddScoped<IMaintenanceService, MaintenanceService>();
builder.Services.AddScoped<IUpiQrCodesService, UpiQrCodesService>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddHostedService<TableAutoReleaseHostedService>();

// JWT Authentication & Authorization
var jwtKey = builder.Configuration["Jwt:Key"] ?? "DosamaniaSuperSecretKeyForJwtAuthentication2026!#SecureTokenKey";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "DosamaniaApi";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "DosamaniaApp";

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = jwtIssuer,
        ValidateAudience = true,
        ValidAudience = jwtAudience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };

    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
            {
                context.Token = accessToken;
            }
            return Task.CompletedTask;
        }
    };
});
builder.Services.AddAuthorization();

// CORS - allow configured Angular origins (and Dev Tunnels origins in Development) with SignalR credentials
const string devTunnelsWildcardOrigin = "https://*.devtunnels.ms";
var configuredOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
var devTunnelOrigins = builder.Environment.IsDevelopment()
    ? builder.Configuration.GetSection("Cors:DevTunnelOrigins").Get<string[]>() ?? []
    : [];

var allowedOrigins = configuredOrigins
    .Concat(devTunnelOrigins)
    .Select(origin => origin.Trim().TrimEnd('/'))
    .Where(origin => !string.IsNullOrWhiteSpace(origin)
        && !origin.Equals(devTunnelsWildcardOrigin, StringComparison.OrdinalIgnoreCase))
    .ToHashSet(StringComparer.OrdinalIgnoreCase);

var allowDevTunnelsWildcard = builder.Environment.IsDevelopment()
    && devTunnelOrigins.Any(origin =>
        origin.Trim().TrimEnd('/').Equals(devTunnelsWildcardOrigin, StringComparison.OrdinalIgnoreCase));

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular", policy =>
    {
        policy.SetIsOriginAllowed(origin =>
                  IsAllowedCorsOrigin(origin, allowedOrigins, allowDevTunnelsWildcard))
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

var app = builder.Build();

// Auto-migrate and seed SuperAdmin on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<DosamaniaDbContext>();
    db.Database.Migrate();
    DbInitializer.SeedSuperAdmin(db);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseCors("AllowAngular");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<PosHub>("/hubs/pos");

app.Run();

/// <summary>
/// Checks whether an incoming CORS origin matches the configured allowlist or,
/// when explicitly enabled in Development, an HTTPS Microsoft Dev Tunnels subdomain.
/// </summary>
/// <param name="origin">The HTTP Origin header value sent by the browser.</param>
/// <param name="allowedOrigins">Normalized explicit origins loaded from configuration.</param>
/// <param name="allowDevTunnelsWildcard">True only in Development when <c>https://*.devtunnels.ms</c> is configured in <c>Cors:DevTunnelOrigins</c>.</param>
/// <returns><c>true</c> if the origin is allowed; otherwise, <c>false</c>.</returns>
static bool IsAllowedCorsOrigin(
    string? origin,
    HashSet<string> allowedOrigins,
    bool allowDevTunnelsWildcard)
{
    if (string.IsNullOrWhiteSpace(origin))
    {
        return false;
    }

    var normalizedOrigin = origin.Trim().TrimEnd('/');
    if (allowedOrigins.Contains(normalizedOrigin))
    {
        return true;
    }

    if (!Uri.TryCreate(normalizedOrigin, UriKind.Absolute, out var uri))
    {
        return false;
    }

    if (IsPrivateLanOrigin(uri))
    {
        return true;
    }

    if (!allowDevTunnelsWildcard)
    {
        return false;
    }

    return Uri.TryCreate(normalizedOrigin, UriKind.Absolute, out var uri)
        && uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
    return uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
        && uri.IsDefaultPort
        && uri.Host.EndsWith(".devtunnels.ms", StringComparison.OrdinalIgnoreCase);
}

static bool IsPrivateLanOrigin(Uri uri)
{
    if (!uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
        && !uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
    {
        return false;
    }

    if (uri.Port != 4200 && !uri.IsDefaultPort)
    {
        return false;
    }

    if (!System.Net.IPAddress.TryParse(uri.Host, out var ip)
        || ip.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
    {
        return false;
    }

    var bytes = ip.GetAddressBytes();
    return bytes[0] == 10
        || (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
        || (bytes[0] == 192 && bytes[1] == 168);
}
