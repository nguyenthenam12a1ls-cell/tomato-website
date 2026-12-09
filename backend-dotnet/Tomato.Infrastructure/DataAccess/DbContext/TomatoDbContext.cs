using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Tomato.Domain.Entities;

namespace Tomato.Infrastructure.DataAccess.DbContext;

public sealed class TomatoDbContext : Microsoft.EntityFrameworkCore.DbContext
{
    public TomatoDbContext(DbContextOptions<TomatoDbContext> options) : base(options) { }

    public DbSet<User> Users { get { return Set<User>(); } }
    public DbSet<Food> Foods { get { return Set<Food>(); } }
    public DbSet<Restaurant> Restaurants { get { return Set<Restaurant>(); } }
    public DbSet<UserTastePreference> UserTastePreferences { get { return Set<UserTastePreference>(); } }
    public DbSet<Banner> Banners { get { return Set<Banner>(); } }
    public DbSet<SystemSetting> SystemSettings { get { return Set<SystemSetting>(); } }
    public DbSet<Cart> Carts { get { return Set<Cart>(); } }
    public DbSet<CartItem> CartItems { get { return Set<CartItem>(); } }
    public DbSet<Order> Orders { get { return Set<Order>(); } }
    public DbSet<OrderItem> OrderItems { get { return Set<OrderItem>(); } }
    public DbSet<Voucher> Vouchers { get { return Set<Voucher>(); } }
    public DbSet<VoucherUsage> VoucherUsages { get { return Set<VoucherUsage>(); } }
    public DbSet<Category> Categories { get { return Set<Category>(); } }
    public DbSet<AuditLog> AuditLogs { get { return Set<AuditLog>(); } }
    public DbSet<Review> Reviews { get { return Set<Review>(); } }
    public DbSet<Wishlist> Wishlists { get { return Set<Wishlist>(); } }
    public DbSet<FlashSale> FlashSales { get { return Set<FlashSale>(); } }
    public DbSet<CmsPage> CmsPages { get { return Set<CmsPage>(); } }
    public DbSet<HomeSection> HomeSections { get { return Set<HomeSection>(); } }
    public DbSet<FaqItem> FaqItems { get { return Set<FaqItem>(); } }
    public DbSet<SupportTicket> SupportTickets { get { return Set<SupportTicket>(); } }
    public DbSet<Campaign> Campaigns { get { return Set<Campaign>(); } }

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
