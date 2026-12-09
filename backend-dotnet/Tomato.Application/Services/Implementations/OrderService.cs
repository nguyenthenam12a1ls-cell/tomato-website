using System.Globalization;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.ExternalServices;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Application.Mappings;
using Tomato.Application.Services.Interfaces;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Domain.Exceptions;

namespace Tomato.Application.Services.Implementations;

public sealed class OrderService : IOrderService
{
    private const double UsdToVndRate = 25000.0;

    private static readonly HashSet<string> ValidAdminOrderStatuses = new(StringComparer.Ordinal)
    {
        OrderStatuses.Processing,
        OrderStatuses.OutForDelivery,
        OrderStatuses.Delivered,
        OrderStatuses.Cancelled
    };

    private readonly IOrderRepository _orderRepository;
    private readonly IPaymentClientFactory _paymentClientFactory;
    private readonly IVnPaySignatureVerifier _vnPayVerifier;
    private readonly IStripeWebhookParser _stripeWebhookParser;
    private readonly IEmailClient _emailClient;
    private readonly IRuntimeSettingReader _settingReader;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly ICacheService? _cache;

    public OrderService(IOrderRepository orderRepository, IPaymentClientFactory paymentClientFactory, IVnPaySignatureVerifier vnPayVerifier, IStripeWebhookParser stripeWebhookParser, IEmailClient emailClient, IRuntimeSettingReader settingReader, IAuditLogRepository auditLogRepository, ICacheService? cache = null)
    {
        _orderRepository = orderRepository;
        _paymentClientFactory = paymentClientFactory;
        _vnPayVerifier = vnPayVerifier;
        _stripeWebhookParser = stripeWebhookParser;
        _emailClient = emailClient;
        _settingReader = settingReader;
        _auditLogRepository = auditLogRepository;
        _cache = cache;
    }

    public async Task<PlaceOrderOutcome> PlaceOrderAsync(int userId, PlaceOrderRequest request, string frontendBaseUrl, string apiBaseUrl, string clientIp, CancellationToken ct = default)
    {
        if (userId <= 0 || double.IsNaN(request.Amount) || request.Items.Count == 0)
        {
            throw new BusinessRuleException("Dữ liệu đơn hàng không hợp lệ");
        }

        var normalizedMethod = (request.PaymentMethod ?? string.Empty).Trim().ToLowerInvariant();
        var paymentClient = _paymentClientFactory.GetClient(normalizedMethod);

        var idempotencyKey = string.IsNullOrWhiteSpace(request.IdempotencyKey)
            ? null
            : request.IdempotencyKey.Trim();

        if (!string.IsNullOrEmpty(idempotencyKey))
        {
            var existingOrder = await _orderRepository.FindByIdempotencyKeyAsync(idempotencyKey, ct);
            if (existingOrder is not null)
            {
                return await HandleDeduplicatedOrderAsync(existingOrder, userId, paymentClient, frontendBaseUrl, apiBaseUrl, clientIp, ct);
            }
        }

        foreach (var item in request.Items)
        {
            if (item.Quantity <= 0 || double.IsNaN(item.Price) || item.Price < 0)
            {
                throw new BusinessRuleException("Số lượng hoặc giá món ăn không hợp lệ");
            }
        }

        var runtimeSettings = await _settingReader.GetOrderRuntimeSettingsAsync(ct);
        if (runtimeSettings.MaintenanceMode)
        {
            throw new BusinessRuleException("Hệ thống đang bảo trì, tạm ngưng tiếp nhận đơn hàng mới");
        }

        var (resolvedItems, subtotal, restaurantId) = await ResolveAndPriceItemsAsync(request.Items, ct);

        var deliveryFee = runtimeSettings.DeliveryFeeUsd;
        var vatAmount = Math.Round(subtotal * runtimeSettings.VatRate, 2, MidpointRounding.AwayFromZero);

        var totalQuantity = resolvedItems.Sum(i => i.Quantity);
        var bulkDiscountPercent = GetBulkDiscountPercent(totalQuantity);
        var bulkDiscountAmount = bulkDiscountPercent > 0
            ? Math.Round((subtotal * bulkDiscountPercent) / 100.0, 2, MidpointRounding.AwayFromZero)
            : 0;

        double voucherDiscountAmount = 0;
        int? voucherId = null;
        int? voucherMaxUses = null;
        var voucherCode = string.Empty;

        var requestedCode = request.VoucherCode?.Trim();
        if (!string.IsNullOrWhiteSpace(requestedCode))
        {
            var voucher = await _orderRepository.FindVoucherByCodeAsync(requestedCode.ToUpperInvariant(), ct);
            if (voucher is null || !voucher.IsActive || DateTime.UtcNow > voucher.ExpiresAt || voucher.UsedCount >= voucher.MaxUses)
            {
                throw new BusinessRuleException("Mã giảm giá không hợp lệ hoặc đã hết hạn");
            }

            if (await _orderRepository.HasUserUsedVoucherAsync(voucher.Id, userId, ct))
            {
                throw new BusinessRuleException("Bạn đã sử dụng mã giảm giá này trước đó");
            }

            if (subtotal < voucher.MinOrder)
            {
                throw new BusinessRuleException($"Đơn hàng cần đạt tối thiểu $ {voucher.MinOrder}");
            }

            voucherDiscountAmount = string.Equals(voucher.DiscountType, "percent", StringComparison.OrdinalIgnoreCase)
                ? Math.Round((subtotal * voucher.Discount) / 100.0, 2, MidpointRounding.AwayFromZero)
                : Math.Round(voucher.Discount, 2, MidpointRounding.AwayFromZero);

            voucherId = voucher.Id;
            voucherMaxUses = voucher.MaxUses;
            voucherCode = voucher.Code;
        }

        var discountAmount = Math.Round(
            Math.Min(subtotal, bulkDiscountAmount + voucherDiscountAmount),
            2,
            MidpointRounding.AwayFromZero);

        var amountUsd = Math.Max(0.01, Math.Round(subtotal - discountAmount + deliveryFee + vatAmount, 2, MidpointRounding.AwayFromZero));
        var isVnd = normalizedMethod is PaymentMethods.VnPay or PaymentMethods.Cod;
        var finalAmount = isVnd ? Math.Round(amountUsd * UsdToVndRate, 0, MidpointRounding.AwayFromZero) : amountUsd;
        var currency = isVnd ? "vnd" : "usd";

        var now = DateTime.UtcNow;
        var address = request.Address ?? new OrderAddressDto();
        var orderEntity = new Order
        {
            UserId = userId,
            RestaurantId = restaurantId,
            Amount = finalAmount,
            Subtotal = Math.Round(subtotal, 2, MidpointRounding.AwayFromZero),
            DeliveryFee = deliveryFee,
            VatAmount = vatAmount,
            DiscountAmount = discountAmount,
            VoucherCode = voucherCode,
            OriginalAmount = amountUsd,
            Currency = currency,
            Status = OrderStatuses.Processing,
            Payment = false,
            PaymentStatus = PaymentStatuses.Pending,
            PaymentMethod = normalizedMethod,
            IdempotencyKey = idempotencyKey,
            Note = request.Note?.Trim() ?? string.Empty,
            FirstName = address.FirstName,
            LastName = address.LastName,
            Email = address.Email,
            Street = address.Street,
            City = address.City,
            State = address.State,
            Zipcode = address.Zipcode,
            Country = address.Country,
            Phone = address.Phone,
            CreatedAt = now,
            UpdatedAt = now,
            Items = resolvedItems.Select(i => new OrderItem
            {
                FoodId = i.Id,
                FoodName = i.Name,
                BasePrice = i.BasePrice,
                FoodPrice = i.Price,
                Quantity = i.Quantity,
                OptionsSummary = i.OptionsSummary,
                OptionsJson = i.OptionsJson,
                CreatedAt = now
            }).ToList()
        };

        Order newOrder;
        try
        {
            newOrder = await _orderRepository.CreateOrderAndClearCartAsync(orderEntity, userId, voucherId, voucherMaxUses, ct);
        }
        catch (ConflictException) when (!string.IsNullOrEmpty(idempotencyKey))
        {
            // Concurrency guard: Postgres unique constraint 23505 on idempotencyKey raced past initial read
            var winningOrder = await _orderRepository.FindByIdempotencyKeyAsync(idempotencyKey, ct);
            if (winningOrder is not null)
            {
                return await HandleDeduplicatedOrderAsync(winningOrder, userId, paymentClient, frontendBaseUrl, apiBaseUrl, clientIp, ct);
            }
            throw;
        }

        // External payment calls happen OUTSIDE DB transaction to avoid holding Postgres locks.
        // Auto-rollback order + stock + voucher if payment session initiation fails.
        PaymentInitiationResult paymentResult;
        try
        {
            var lineItems = resolvedItems
                .Select(i => new PaymentLineItemDto(
                    string.IsNullOrEmpty(i.OptionsSummary) ? i.Name : $"{i.Name} ({i.OptionsSummary})",
                    i.Price,
                    i.Quantity))
                .ToList();
            var paymentInitiationRequest = new PaymentInitiationRequest(
                newOrder.Id,
                amountUsd,
                finalAmount,
                deliveryFee,
                vatAmount,
                discountAmount,
                currency,
                frontendBaseUrl,
                apiBaseUrl,
                clientIp,
                voucherCode,
                lineItems);

            paymentResult = await paymentClient.InitiatePaymentAsync(paymentInitiationRequest, ct);
        }
        catch
        {
            await _orderRepository.DeleteUnpaidAndRestoreStockAsync(newOrder.Id, CancellationToken.None);
            throw;
        }

        if (!string.IsNullOrWhiteSpace(paymentResult.SessionId))
        {
            await _orderRepository.AttachPaymentTransactionAsync(newOrder.Id, paymentResult.SessionId, ct);
        }

        return BuildPlaceOrderOutcome(newOrder, amountUsd, paymentResult, deduplicated: false);
    }

    public async Task<bool> VerifyOrderAsync(int orderId, bool isSuccess, int? currentUserId = null, string? sessionId = null, CancellationToken ct = default)
    {
        if (orderId <= 0)
        {
            throw new BusinessRuleException("ID đơn hàng không hợp lệ");
        }

        var existing = await _orderRepository.FindByIdAsync(orderId, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy đơn hàng");

        if (currentUserId.HasValue && existing.UserId != currentUserId.Value)
        {
            throw new ForbiddenAccessException("Không có quyền xác minh đơn hàng này");
        }

        if (isSuccess)
        {
            if (existing.Payment)
            {
                return true;
            }

            if (string.Equals(existing.PaymentMethod, PaymentMethods.Stripe, StringComparison.OrdinalIgnoreCase))
            {
                var targetSessionId = !string.IsNullOrWhiteSpace(sessionId) ? sessionId : existing.PaymentTransactionId;
                if (string.IsNullOrWhiteSpace(targetSessionId))
                {
                    throw new BusinessRuleException("Không tìm thấy mã phiên thanh toán Stripe để xác minh");
                }

                var stripeClient = _paymentClientFactory.GetClient(PaymentMethods.Stripe);
                var paid = await stripeClient.VerifySessionPaidAsync(targetSessionId, ct);
                if (!paid)
                {
                    throw new BusinessRuleException("Giao dịch Stripe chưa hoàn tất thanh toán");
                }
            }
            else if (string.Equals(existing.PaymentMethod, PaymentMethods.VnPay, StringComparison.OrdinalIgnoreCase))
            {
                throw new BusinessRuleException("Đơn hàng VNPay chỉ được xác nhận qua chữ ký callback từ cổng VNPay");
            }
            else
            {
                throw new BusinessRuleException("Phương thức thanh toán này không hỗ trợ xác minh trực tuyến");
            }

            var (updated, updatedOrder) = await _orderRepository.MarkPaidAtomicAsync(orderId, OrderStatuses.Processing, ct);
            if (updated && updatedOrder is not null)
            {
                await SendOrderConfirmationSafeAsync(updatedOrder, ct);
            }
            return true;
        }

        if (existing.Payment)
        {
            return true;
        }

        if (string.Equals(existing.PaymentMethod, PaymentMethods.Cod, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessRuleException("Đơn COD không hỗ trợ hủy qua bước xác minh thanh toán");
        }

        await _orderRepository.DeleteUnpaidAndRestoreStockAsync(orderId, ct);
        if (_cache is not null)
        {
            await _cache.RemoveAsync(CacheKeys.FoodsAll, ct);
        }
        return false;
    }

    public async Task<bool> HandleVnpayReturnAsync(IReadOnlyDictionary<string, string> queryParams, CancellationToken ct = default)
    {
        if (!queryParams.TryGetValue("vnp_TxnRef", out var txnRefRaw) || !int.TryParse(txnRefRaw, out var orderId))
        {
            return false;
        }

        // Security guard: never mutate or delete any order when callback signature is invalid
        if (!_vnPayVerifier.VerifyReturnSignature(queryParams))
        {
            return false;
        }

        var existing = await _orderRepository.FindByIdAsync(orderId, ct);
        var responseCode = queryParams.GetValueOrDefault("vnp_ResponseCode");

        if (responseCode == "00")
        {
            if (existing is not null && existing.Payment)
            {
                return true;
            }

            var (updated, updatedOrder) = await _orderRepository.MarkPaidAtomicAsync(orderId, OrderStatuses.Processing, ct);
            if (updated && updatedOrder is not null)
            {
                await SendOrderConfirmationSafeAsync(updatedOrder, ct);
            }
            return updated || (existing?.Payment ?? false);
        }

        if (existing is not null && existing.Payment)
        {
            return true;
        }

        if (existing is not null &&
            string.Equals(existing.PaymentMethod, PaymentMethods.VnPay, StringComparison.OrdinalIgnoreCase))
        {
            await _orderRepository.DeleteUnpaidAndRestoreStockAsync(orderId, ct);
            if (_cache is not null)
            {
                await _cache.RemoveAsync(CacheKeys.FoodsAll, ct);
            }
        }
        return false;
    }

    public async Task<VnpayIpnResultDto> HandleVnpayIpnAsync(IReadOnlyDictionary<string, string> queryParams, CancellationToken ct = default)
    {
        if (!_vnPayVerifier.VerifyReturnSignature(queryParams))
        {
            return new VnpayIpnResultDto("97", "Invalid signature");
        }

        if (!queryParams.TryGetValue("vnp_TxnRef", out var txnRefRaw) || !int.TryParse(txnRefRaw, out var orderId))
        {
            return new VnpayIpnResultDto("01", "Order not found");
        }

        var order = await _orderRepository.FindByIdAsync(orderId, ct);
        if (order is null)
        {
            return new VnpayIpnResultDto("01", "Order not found");
        }

        if (queryParams.TryGetValue("vnp_Amount", out var amtRaw) && long.TryParse(amtRaw, out var vnpAmountX100))
        {
            var expectedX100 = (long)Math.Round(order.Amount * 100, 0, MidpointRounding.AwayFromZero);
            if (Math.Abs(vnpAmountX100 - expectedX100) > 100)
            {
                return new VnpayIpnResultDto("04", "Invalid amount");
            }
        }

        if (order.Payment)
        {
            return new VnpayIpnResultDto("02", "Order already confirmed");
        }

        var responseCode = queryParams.GetValueOrDefault("vnp_ResponseCode");
        if (responseCode == "00")
        {
            var (updated, updatedOrder) = await _orderRepository.MarkPaidAtomicAsync(orderId, OrderStatuses.Processing, ct);
            if (updated && updatedOrder is not null)
            {
                await SendOrderConfirmationSafeAsync(updatedOrder, ct);
            }
        }
        else
        {
            await _orderRepository.DeleteUnpaidAndRestoreStockAsync(orderId, ct);
        }

        return new VnpayIpnResultDto("00", "Confirm Success");
    }

    public async Task HandleStripeWebhookAsync(string rawBody, string? signatureHeader, CancellationToken ct = default)
    {
        var evt = _stripeWebhookParser.ParseAndVerify(rawBody, signatureHeader)
            ?? throw new UnauthorizedDomainException("Chữ ký Stripe Webhook không hợp lệ");

        var orderId = evt.OrderId;
        if (!orderId.HasValue && !string.IsNullOrWhiteSpace(evt.SessionId))
        {
            var bySession = await _orderRepository.FindByPaymentTransactionIdAsync(evt.SessionId, ct);
            orderId = bySession?.Id;
        }

        if (!orderId.HasValue)
        {
            return;
        }

        if (string.Equals(evt.EventType, "checkout.session.completed", StringComparison.Ordinal) && evt.IsPaid)
        {
            var (updated, updatedOrder) = await _orderRepository.MarkPaidAtomicAsync(orderId.Value, OrderStatuses.Processing, ct);
            if (updated && updatedOrder is not null)
            {
                await SendOrderConfirmationSafeAsync(updatedOrder, ct);
            }
        }
        else if (string.Equals(evt.EventType, "checkout.session.expired", StringComparison.Ordinal))
        {
            await _orderRepository.DeleteUnpaidAndRestoreStockAsync(orderId.Value, ct);
        }
    }

    public async Task<IReadOnlyList<OrderDto>> GetUserOrdersAsync(int userId, string? status = null, CancellationToken ct = default)
    {
        var orders = await _orderRepository.FindByUserIdAsync(userId, status, ct);
        return orders.Select(o => o.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<OrderDto>> GetAllOrdersAsync(string? status = null, CancellationToken ct = default)
    {
        var orders = await _orderRepository.FindAllWithItemsAsync(status, ct);
        return orders.Select(o => o.ToDto()).ToList();
    }

    public async Task UpdateOrderStatusAsync(int orderId, string status, ActorContext actor, CancellationToken ct = default)
    {
        if (orderId <= 0)
        {
            throw new BusinessRuleException("ID đơn hàng không hợp lệ");
        }

        if (string.IsNullOrWhiteSpace(status) || !ValidAdminOrderStatuses.Contains(status))
        {
            throw new BusinessRuleException("Trạng thái đơn hàng không hợp lệ");
        }

        var existing = await _orderRepository.FindByIdAsync(orderId, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy đơn hàng");

        if (existing.Status == OrderStatuses.Cancelled || existing.Status == OrderStatuses.Delivered)
        {
            throw new BusinessRuleException($"Đơn hàng đã ở trạng thái \"{existing.Status}\", không thể thay đổi thêm");
        }

        var restoreStock = status == OrderStatuses.Cancelled;
        var transitioned = await _orderRepository.UpdateStatusTransitionAsync(orderId, status, restoreStock, ct);
        if (!transitioned)
        {
            throw new BusinessRuleException("Không thể cập nhật trạng thái do đơn hàng đã hoàn tất hoặc đã bị hủy");
        }

        if (restoreStock && _cache is not null)
        {
            await _cache.RemoveAsync(CacheKeys.FoodsAll, ct);
        }

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "ORDER_STATUS_UPDATE",
            "Order",
            orderId.ToString(),
            new { previousStatus = existing.Status, status },
            ct);
    }

    public async Task CancelOrderAsync(int orderId, int userId, string cancelReason = "", CancellationToken ct = default)
    {
        if (orderId <= 0)
        {
            throw new BusinessRuleException("ID đơn hàng không hợp lệ");
        }

        var order = await _orderRepository.FindByIdAsync(orderId, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy đơn hàng");

        if (order.UserId != userId)
        {
            throw new ForbiddenAccessException("Không có quyền hủy đơn hàng này");
        }

        if (!string.Equals(order.Status, OrderStatuses.Processing, StringComparison.Ordinal))
        {
            throw new BusinessRuleException("Chỉ có thể hủy đơn hàng đang chờ xử lý");
        }

        var cancelled = await _orderRepository.CancelAndRestoreStockAsync(orderId, cancelReason, ct);
        if (cancelled is null)
        {
            throw new BusinessRuleException("Chỉ có thể hủy đơn hàng đang chờ xử lý");
        }

        if (_cache is not null)
        {
            await _cache.RemoveAsync(CacheKeys.FoodsAll, ct);
        }
    }

    public async Task<OrderStatsDto> GetStatsAsync(CancellationToken ct = default)
    {
        var (totalOrders, totalUsers, totalRevenue) = await _orderRepository.GetStatsSummaryAsync(ct);
        return new OrderStatsDto(totalOrders, totalRevenue, totalUsers);
    }

    public async Task<IReadOnlyList<OrderDto>> GetRecentOrdersAsync(CancellationToken ct = default)
    {
        var orders = await _orderRepository.FindRecentAsync(10, ct);
        return orders.Select(o => o.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<MonthlyRevenuePointDto>> GetMonthlyRevenueAsync(int? year, CancellationToken ct = default)
    {
        var targetYear = year.HasValue && year.Value > 2000 ? year.Value : DateTime.UtcNow.Year;
        var points = new List<MonthlyRevenuePointDto>(12);

        for (var month = 1; month <= 12; month++)
        {
            var start = new DateTime(targetYear, month, 1, 0, 0, 0, DateTimeKind.Utc);
            var end = start.AddMonths(1).AddSeconds(-1);
            var revenue = await _orderRepository.GetRevenueSumInRangeAsync(start, end, ct);
            var monthlyRevenuePointDto = new MonthlyRevenuePointDto($"Tháng {month}", revenue);
            points.Add(monthlyRevenuePointDto);
        }

        return points;
    }

    public async Task<ChartDataDto> GetQuarterlyRevenueAsync(int year, int quarter, CancellationToken ct = default)
    {
        var q = Math.Clamp(quarter, 1, 4);
        var startMonth = (q - 1) * 3 + 1;
        var start = new DateTime(year, startMonth, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = start.AddMonths(3).AddDays(-1);

        var orders = await _orderRepository.FindPaidInRangeAsync(start, end.AddDays(1).AddTicks(-1), ct);
        var grouped = orders
            .GroupBy(o => o.CreatedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));

        var labels = new List<string>();
        var values = new List<double>();

        for (var cur = start; cur <= end; cur = cur.AddDays(1))
        {
            var dateStr = cur.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            labels.Add(dateStr);
            values.Add(grouped.GetValueOrDefault(dateStr, 0));
        }

        return new ChartDataDto(labels, [
            new ChartDatasetDto(
                $"Doanh thu Quý {q}/{year}",
                values,
                "rgba(153, 102, 255, 0.5)",
                "rgb(153, 102, 255)",
                1,
                0.4)
        ]);
    }

    public async Task<YearlyRevenueResponseDto> GetYearlyRevenueAsync(int year, CancellationToken ct = default)
    {
        var start = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = new DateTime(year, 12, 31, 23, 59, 59, DateTimeKind.Utc);

        var orders = await _orderRepository.FindPaidInRangeAsync(start, end, ct);
        var grouped = orders
            .GroupBy(o => o.CreatedAt.Month)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));

        string[] labels = ["Th 1", "Th 2", "Th 3", "Th 4", "Th 5", "Th 6", "Th 7", "Th 8", "Th 9", "Th 10", "Th 11", "Th 12"];
        var points = Enumerable.Range(1, 12).Select(m => grouped.GetValueOrDefault(m, 0)).ToList();
        var chartDataDto = new ChartDataDto(labels, [
            new ChartDatasetDto(
                $"Doanh thu năm {year}",
                points,
                "rgba(75, 192, 192, 0.5)",
                "rgb(75, 192, 192)",
                1,
                0.4)
        ]);

        return new YearlyRevenueResponseDto(chartDataDto);
    }

    public async Task<int> CleanupExpiredUnpaidOnlineOrdersAsync(TimeSpan maxAge, CancellationToken ct = default)
    {
        var cutoff = DateTime.UtcNow.Subtract(maxAge);
        var ids = await _orderRepository.FindExpiredUnpaidOnlineOrderIdsAsync(cutoff, 50, ct);
        var cleaned = 0;

        foreach (var orderId in ids)
        {
            if (await _orderRepository.DeleteUnpaidAndRestoreStockAsync(orderId, ct))
            {
                cleaned++;
            }
        }

        return cleaned;
    }

    private async Task<(List<(int? Id, string Name, double BasePrice, double Price, int Quantity, string OptionsSummary, string OptionsJson)> Items, double Subtotal, int? RestaurantId)> ResolveAndPriceItemsAsync(IReadOnlyList<PlaceOrderItemRequest> requestedItems, CancellationToken ct)
    {
        var itemIds = requestedItems.Where(i => i.Id.HasValue && i.Id.Value > 0).Select(i => i.Id!.Value).Distinct().ToList();
        if (itemIds.Count == 0)
        {
            var rawSubtotal = requestedItems.Sum(i => i.Price * i.Quantity);
            return (requestedItems.Select(i => ((int?)null, i.Name, i.Price, i.Price, i.Quantity, string.Empty, "{}")).ToList(), rawSubtotal, null);
        }

        var dbFoods = await _orderRepository.FindFoodsWithActiveSaleByIdsAsync(itemIds, ct);
        var foodMap = dbFoods.ToDictionary(f => f.Id);

        double subtotal = 0;
        var restaurantIds = new HashSet<int>();
        var resolved = new List<(int? Id, string Name, double BasePrice, double Price, int Quantity, string OptionsSummary, string OptionsJson)>(requestedItems.Count);
        var now = DateTime.UtcNow;

        foreach (var item in requestedItems)
        {
            if (!item.Id.HasValue || !foodMap.TryGetValue(item.Id.Value, out var dbFood))
            {
                throw new EntityNotFoundException($"Món ăn \"{(string.IsNullOrWhiteSpace(item.Name) ? item.Id?.ToString() : item.Name)}\" không tồn tại");
            }

            if (!dbFood.IsAvailable)
            {
                throw new BusinessRuleException($"Món \"{dbFood.Name}\" hiện đang tạm ngưng phục vụ");
            }

            if (dbFood.StockQuantity < item.Quantity)
            {
                throw new BusinessRuleException($"Món \"{dbFood.Name}\" chỉ còn {dbFood.StockQuantity} phần");
            }

            if (dbFood.RestaurantId.HasValue)
            {
                restaurantIds.Add(dbFood.RestaurantId.Value);
            }

            var activeSale = dbFood.FlashSales.FirstOrDefault(fs => fs.IsActive && fs.EndsAt > now);
            var baseEffectivePrice = activeSale?.SalePrice ?? dbFood.Price;
            var resolvedCustomization = FoodCustomizationCalculator.ResolveAndPrice(
                dbFood,
                baseEffectivePrice,
                item.Customization);

            subtotal += resolvedCustomization.FinalUnitPrice * item.Quantity;
            resolved.Add((
                dbFood.Id,
                dbFood.Name,
                resolvedCustomization.BasePrice,
                resolvedCustomization.FinalUnitPrice,
                item.Quantity,
                resolvedCustomization.OptionsSummary,
                resolvedCustomization.OptionsJson));
        }

        if (restaurantIds.Count > 1)
        {
            throw new BusinessRuleException("Mỗi đơn hàng chỉ có thể đặt món từ một nhà hàng");
        }

        int? singleRestaurantId = restaurantIds.Count == 1 ? restaurantIds.First() : null;
        return (resolved, subtotal, singleRestaurantId);
    }

    private async Task<PlaceOrderOutcome> HandleDeduplicatedOrderAsync(Order existingOrder, int userId, IPaymentClient paymentClient, string frontendBaseUrl, string apiBaseUrl, string clientIp, CancellationToken ct)
    {
        if (existingOrder.UserId != userId)
        {
            throw new ForbiddenAccessException("Idempotency key không hợp lệ");
        }

        var amountUsd = existingOrder.OriginalAmount ?? existingOrder.Amount;

        if (existingOrder.Payment || string.Equals(existingOrder.PaymentMethod, PaymentMethods.Cod, StringComparison.OrdinalIgnoreCase))
        {
            var placeOrderPaymentPayload = new PlaceOrderPaymentPayload(OrderId: existingOrder.Id);
            return new PlaceOrderOutcome(
                "Đặt hàng thành công! Vui lòng thanh toán khi nhận hàng.",
                placeOrderPaymentPayload,
                Deduplicated: true);
        }

        // Reuse open Stripe checkout session on retry instead of creating duplicate session
        if (string.Equals(existingOrder.PaymentMethod, PaymentMethods.Stripe, StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(existingOrder.PaymentTransactionId))
        {
            var reusableUrl = await paymentClient.TryGetReusableCheckoutUrlAsync(existingOrder.PaymentTransactionId, ct);
            if (!string.IsNullOrWhiteSpace(reusableUrl))
            {
                var placeOrderPaymentPayload = new PlaceOrderPaymentPayload(SessionUrl: reusableUrl, Amount: amountUsd, Currency: "USD");
                return new PlaceOrderOutcome(
                    "Tạo link thanh toán thành công",
                    placeOrderPaymentPayload,
                    Deduplicated: true);
            }
        }

        var lineItems = existingOrder.Items
            .Select(i => new PaymentLineItemDto(i.FoodName, i.FoodPrice, i.Quantity))
            .ToList();
        var paymentInitiationRequest = new PaymentInitiationRequest(
            existingOrder.Id,
            amountUsd,
            existingOrder.Amount,
            existingOrder.DeliveryFee,
            existingOrder.VatAmount,
            existingOrder.DiscountAmount,
            existingOrder.Currency,
            frontendBaseUrl,
            apiBaseUrl,
            clientIp,
            existingOrder.VoucherCode,
            lineItems);

        var paymentResult = await paymentClient.InitiatePaymentAsync(paymentInitiationRequest, ct);

        if (!string.IsNullOrWhiteSpace(paymentResult.SessionId))
        {
            await _orderRepository.AttachPaymentTransactionAsync(existingOrder.Id, paymentResult.SessionId, ct);
        }

        return BuildPlaceOrderOutcome(existingOrder, amountUsd, paymentResult, deduplicated: true);
    }

    private static PlaceOrderOutcome BuildPlaceOrderOutcome(Order order, double amountUsd, PaymentInitiationResult paymentResult, bool deduplicated)
    {
        if (string.Equals(paymentResult.Method, PaymentMethods.Stripe, StringComparison.OrdinalIgnoreCase))
        {
            var placeOrderPaymentPayload = new PlaceOrderPaymentPayload(SessionUrl: paymentResult.PaymentUrl, Amount: amountUsd, Currency: "USD");
            return new PlaceOrderOutcome(
                "Tạo link thanh toán thành công",
                placeOrderPaymentPayload,
                deduplicated);
        }

        if (string.Equals(paymentResult.Method, PaymentMethods.VnPay, StringComparison.OrdinalIgnoreCase))
        {
            var placeOrderPaymentPayload = new PlaceOrderPaymentPayload(SessionUrl: paymentResult.PaymentUrl, Amount: paymentResult.AmountVnd, Currency: "VND");
            return new PlaceOrderOutcome(
                "Tạo link thanh toán thành công",
                placeOrderPaymentPayload,
                deduplicated);
        }
        var placeOrderPaymentPayload2 = new PlaceOrderPaymentPayload(OrderId: order.Id);

        return new PlaceOrderOutcome(
            "Đặt hàng thành công! Vui lòng thanh toán khi nhận hàng.",
            placeOrderPaymentPayload2,
            deduplicated);
    }

    public static int GetBulkDiscountPercent(int totalQuantity)
    {
        if (totalQuantity >= 5)
        {
            return 10;
        }
        if (totalQuantity >= 3)
        {
            return 5;
        }
        return 0;
    }

    private async Task SendOrderConfirmationSafeAsync(Order order, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(order.Email))
        {
            return;
        }
        try
        {
            await _emailClient.SendOrderConfirmationEmailAsync(
                order.Email,
                order.Id,
                order.Amount,
                order.Currency,
                order.PaymentMethod,
                ct);
        }
        catch
        {
            // SmtpEmailClient logs email dispatch errors without aborting verified order flows
        }
    }
}
