using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Tomato.Domain.Entities;

namespace Tomato.Infrastructure.DataAccess.DbContext;

public sealed class TomatoDbContext : Microsoft.EntityFrameworkCore.DbContext
{
    public TomatoDbContext(DbContextOptions<TomatoDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Food> Foods => Set<Food>();
    public DbSet<Restaurant> Restaurants => Set<Restaurant>();
    public DbSet<UserTastePreference> UserTastePreferences => Set<UserTastePreference>();
    public DbSet<Banner> Banners => Set<Banner>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Voucher> Vouchers => Set<Voucher>();
    public DbSet<VoucherUsage> VoucherUsages => Set<VoucherUsage>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Wishlist> Wishlists => Set<Wishlist>();
    public DbSet<FlashSale> FlashSales => Set<FlashSale>();
    public DbSet<CmsPage> CmsPages => Set<CmsPage>();
    public DbSet<HomeSection> HomeSections => Set<HomeSection>();
    public DbSet<FaqItem> FaqItems => Set<FaqItem>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<Campaign> Campaigns => Set<Campaign>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Prisma creates timestamp(3) without time zone in PostgreSQL storing UTC instants.
        configurationBuilder.Properties<DateTime>()
            .HaveColumnType("timestamp(3) without time zone")
            .HaveConversion<UtcToUnspecifiedDateTimeConverter>();

        configurationBuilder.Properties<DateTime?>()
            .HaveColumnType("timestamp(3) without time zone")
            .HaveConversion<NullableUtcToUnspecifiedDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TomatoDbContext).Assembly);
    }

    private sealed class UtcToUnspecifiedDateTimeConverter : ValueConverter<DateTime, DateTime>
    {
        public UtcToUnspecifiedDateTimeConverter()
            : base(
                v => DateTime.SpecifyKind(v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v, DateTimeKind.Unspecified),
                v => DateTime.SpecifyKind(v, DateTimeKind.Utc))
        { }
    }

    private sealed class NullableUtcToUnspecifiedDateTimeConverter : ValueConverter<DateTime?, DateTime?>
    {
        public NullableUtcToUnspecifiedDateTimeConverter()
            : base(
                v => v.HasValue
                    ? DateTime.SpecifyKind(v.Value.Kind == DateTimeKind.Local ? v.Value.ToUniversalTime() : v.Value, DateTimeKind.Unspecified)
                    : null,
                v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : null)
        { }
    }
}
