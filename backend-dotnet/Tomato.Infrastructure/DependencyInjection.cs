using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Tomato.Application.Interfaces.ExternalServices;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Infrastructure.APIClients.AI;
using Tomato.Infrastructure.APIClients.Email;
using Tomato.Infrastructure.APIClients.Geo;
using Tomato.Infrastructure.APIClients.Payment;
using Tomato.Infrastructure.BackgroundJobs;
using Tomato.Infrastructure.Cache;
using Tomato.Infrastructure.DataAccess.DbContext;
using Tomato.Infrastructure.DataAccess.Repositories;
using Tomato.Infrastructure.Security;
using Tomato.Infrastructure.Storage;

namespace Tomato.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? configuration["DATABASE_URL"]
            ?? "Host=localhost;Port=5432;Database=tomato_website;Username=postgres;Password=postgres";

        services.AddDbContext<TomatoDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IUserAccessRepository, UserAccessRepository>();
        services.AddScoped<IDatabaseDiagnosticsRepository, DatabaseDiagnosticsRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IFoodRepository, FoodRepository>();
        services.AddScoped<IRestaurantRepository, RestaurantRepository>();
        services.AddScoped<IFlashSaleRepository, FlashSaleRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<ICartRepository, CartRepository>();
        services.AddScoped<IVoucherRepository, VoucherRepository>();
        services.AddScoped<IWishlistRepository, WishlistRepository>();
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddScoped<IRuntimeSettingReader, RuntimeSettingReader>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IMerchantRepository, MerchantRepository>();
        services.AddScoped<IAdminRepository, AdminRepository>();
        services.AddScoped<IAuditLogQueryRepository, AuditLogQueryRepository>();
        services.AddScoped<IBannerRepository, BannerRepository>();
        services.AddScoped<ICampaignRepository, CampaignRepository>();
        services.AddScoped<ICmsRepository, CmsRepository>();
        services.AddScoped<ISettingRepository, SettingRepository>();
        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<IRecommendationRepository, RecommendationRepository>();

        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddSingleton<IGeoClient, NominatimGeoClient>();
        services.AddSingleton<IEmailClient, SmtpEmailClient>();
        services.AddSingleton<IAiChatClient, GeminiChatClient>();

        services.AddSingleton<CodPaymentClient>();
        services.AddSingleton<StripePaymentClient>();
        services.AddSingleton<VnPayPaymentClient>();
        services.AddSingleton<IPaymentClient>(sp => sp.GetRequiredService<CodPaymentClient>());
        services.AddSingleton<IPaymentClient>(sp => sp.GetRequiredService<StripePaymentClient>());
        services.AddSingleton<IPaymentClient>(sp => sp.GetRequiredService<VnPayPaymentClient>());
        services.AddSingleton<IStripeWebhookParser>(sp => sp.GetRequiredService<StripePaymentClient>());
        services.AddSingleton<IVnPaySignatureVerifier>(sp => sp.GetRequiredService<VnPayPaymentClient>());
        services.AddSingleton<IPaymentClientFactory, PaymentClientFactory>();

        services.AddHostedService<FlashSaleRotationWorker>();
        services.AddHostedService<UnpaidOrderCleanupWorker>();

        var redisUrl = configuration["Redis:Url"] ?? configuration["REDIS_URL"];
        services.AddSingleton<ICacheService>(sp =>
            new RedisCacheService(redisUrl, sp.GetRequiredService<ILogger<RedisCacheService>>()));

        var readPath = configuration["Storage:ReadPath"]
            ?? Path.Combine(environment.ContentRootPath, "uploads");
        var writePath = configuration["Storage:WritePath"]
            ?? readPath;

        services.AddSingleton<IFileStorageService>(_ => new LocalFileStorageService(readPath, writePath));

        return services;
    }
}
