export const HIGH_PRICE_DISH_THRESHOLD = 22;

export const BULK_TIERS = [
    { minQty: 3, percent: 5, label: 'Ưu đãi nhóm (3+ phần)' },
    { minQty: 5, percent: 10, label: 'Ưu đãi đơn lớn (5+ phần)' },
];

export const getBulkDiscountInfo = (totalQuantity, subtotal) => {
    const qty = Math.max(0, Number(totalQuantity) || 0);
    const sub = Math.max(0, Number(subtotal) || 0);

    let percent = 0;
    let tierLabel = '';
    if (qty >= 5) {
        percent = 10;
        tierLabel = 'Ưu đãi đơn lớn (5+ phần)';
    } else if (qty >= 3) {
        percent = 5;
        tierLabel = 'Ưu đãi nhóm (3+ phần)';
    }

    const amount = percent > 0 ? Math.round(((sub * percent) / 100) * 100) / 100 : 0;

    let nextTier = null;
    if (qty < 3) {
        nextTier = { minQty: 3, percent: 5, neededQty: 3 - qty };
    } else if (qty < 5) {
        nextTier = { minQty: 5, percent: 10, neededQty: 5 - qty };
    }

    return {
        totalQuantity: qty,
        percent,
        amount,
        tierLabel,
        nextTier,
    };
};

export const formatVoucherDiscount = (voucher) => {
    if (!voucher) return '';
    return voucher.discountType === 'percent'
        ? `-${voucher.discount}%`
        : `-$${voucher.discount}`;
};

export const getDishScatteredVoucher = (food, vouchers) => {
    if (!food || !Array.isArray(vouchers) || vouchers.length === 0) return null;

    const price = Number(food.effectivePrice ?? food.price ?? 0);
    if (price < HIGH_PRICE_DISH_THRESHOLD) return null;

    const activePool = vouchers.filter((v) => v && v.isActive !== false && Number(v.maxUses - v.usedCount) > 0);
    if (activePool.length === 0) return null;

    const singleOrderVouchers = activePool
        .filter((v) => price >= Number(v.minOrder || 0))
        .sort((a, b) => Number(b.discount || 0) - Number(a.discount || 0));

    const multiOrderVouchers = activePool
        .filter((v) => Number(v.minOrder || 0) > price && Number(v.minOrder || 0) <= price * 2)
        .sort((a, b) => Number(b.discount || 0) - Number(a.discount || 0));

    const foodIdNum = Math.abs(Number(food.id ?? food._id ?? 0)) || 1;

    let picked = null;
    let requiredQty = 1;

    if (multiOrderVouchers.length > 0 && (foodIdNum % 3 === 0 || singleOrderVouchers.length === 0)) {
        picked = multiOrderVouchers[foodIdNum % multiOrderVouchers.length];
        requiredQty = Math.max(2, Math.ceil(Number(picked.minOrder || 0) / Math.max(1, price)));
    } else if (singleOrderVouchers.length > 0) {
        picked = singleOrderVouchers[foodIdNum % singleOrderVouchers.length];
        requiredQty = 1;
    }

    if (!picked) return null;

    const discountText = formatVoucherDiscount(picked);
    const badgeText = requiredQty > 1
        ? `Mua ${requiredQty}+ mã ${picked.code} (${discountText})`
        : `Kèm mã ${picked.code} (${discountText})`;

    const hintText = requiredQty > 1
        ? `Đặt từ ${requiredQty} phần hoặc đơn ≥ $${picked.minOrder} để dùng mã ${picked.code} (${discountText})`
        : `Áp dụng ngay mã ${picked.code} (${discountText}) vì món đạt điều kiện ≥ $${picked.minOrder}`;

    return {
        voucher: picked,
        code: picked.code,
        discountText,
        badgeText,
        hintText,
        requiredQty,
        instantUnlock: requiredQty === 1,
    };
};
