using Microsoft.Extensions.DependencyInjection;
using Tomato.Application.Services.Implementations;
using Tomato.Application.Services.Interfaces;

namespace Tomato.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IHealthDiagService, HealthDiagService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IFoodService, FoodService>();
        services.AddScoped<IRestaurantService, RestaurantService>();
        services.AddScoped<IFlashSaleService, FlashSaleService>();
        services.AddScoped<ICartService, CartService>();
        services.AddScoped<IVoucherService, VoucherService>();
        services.AddScoped<IWishlistService, WishlistService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IMerchantService, MerchantService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<IMediaService, MediaService>();
        services.AddScoped<IBannerService, BannerService>();
        services.AddScoped<ICampaignService, CampaignService>();
        services.AddScoped<ICmsService, CmsService>();
        services.AddScoped<ISettingService, SettingService>();
        services.AddScoped<ITicketService, TicketService>();
        services.AddScoped<IRecommendationService, RecommendationService>();
        services.AddScoped<IChatService, ChatService>();
        return services;
    }
}
