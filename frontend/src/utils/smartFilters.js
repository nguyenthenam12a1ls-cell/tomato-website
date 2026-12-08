import { HIGH_PRICE_DISH_THRESHOLD } from './promoOffers';

export const DEFAULT_SMART_FILTERS = {
    minRating: 0,
    priceRange: 'all', // 'all' | 'under12' | '12to20' | 'over20'
    maxDeliveryMinutes: 0, // 0 | 25 | 35 | 45
    onlyDeals: false,
    dietary: 'all', // 'all' | 'vegetarian' | 'non_spicy' | 'high_protein' | 'healthy'
    sortBy: 'default', // 'default' | 'rating_desc' | 'price_asc' | 'price_desc' | 'delivery_asc'
};

export const matchesFoodQuery = (food, rawQuery) => {
    const q = String(rawQuery || '').trim().toLowerCase();
    if (!q) return true;

    const tags = Array.isArray(food.dietaryTags) ? food.dietaryTags.join(' ') : '';
    const allergens = Array.isArray(food.allergens) ? food.allergens.join(' ') : '';
    const haystack = `${food.name || ''} ${food.description || ''} ${food.category || ''} ${food.restaurant?.name || ''} ${tags} ${allergens}`.toLowerCase();
    return haystack.includes(q);
};

export const applySmartFilters = (foods, rawQuery, filters = DEFAULT_SMART_FILTERS, getEffectivePrice) => {
    const safeList = Array.isArray(foods) ? foods : [];
    const resolvePrice = (item) =>
        getEffectivePrice ? getEffectivePrice(item) : Number(item.effectivePrice ?? item.price ?? 0);

    const filtered = safeList.filter((item) => {
        if (!matchesFoodQuery(item, rawQuery)) return false;

        if (filters.minRating > 0 && Number(item.averageRating || 0) < filters.minRating) {
            return false;
        }

        const price = resolvePrice(item);
        if (filters.priceRange === 'under12' && price >= 12) return false;
        if (filters.priceRange === '12to20' && (price < 12 || price > 20)) return false;
        if (filters.priceRange === 'over20' && price <= 20) return false;

        if (filters.maxDeliveryMinutes > 0 && Number(item.estimatedDeliveryMinutes || 30) > filters.maxDeliveryMinutes) {
            return false;
        }

        if (filters.onlyDeals) {
            const discount = Number(item.discountPercent || item.activeFlashSale?.discountPercent || 0);
            const hasVoucher = price >= HIGH_PRICE_DISH_THRESHOLD;
            if (discount <= 0 && !hasVoucher) return false;
        }

        if (filters.dietary === 'vegetarian' && !item.isVegetarian) return false;
        if (filters.dietary === 'non_spicy' && Number(item.spicyLevel || 0) > 0) return false;
        if (filters.dietary === 'high_protein') {
            const tags = Array.isArray(item.dietaryTags) ? item.dietaryTags.map((t) => t.toLowerCase()) : [];
            if (!tags.some((t) => t.includes('protein'))) return false;
        }
        if (filters.dietary === 'healthy') {
            const tags = Array.isArray(item.dietaryTags) ? item.dietaryTags.map((t) => t.toLowerCase()) : [];
            const cat = String(item.category || '').toLowerCase();
            const isHealthy =
                item.isVegetarian ||
                cat.includes('salad') ||
                cat.includes('healthy') ||
                tags.some((t) => t.includes('healthy') || t.includes('vegan') || t.includes('low-cal'));
            if (!isHealthy) return false;
        }

        return true;
    });

    if (filters.sortBy === 'rating_desc') {
        return [...filtered].sort(
            (a, b) =>
                Number(b.averageRating || 0) - Number(a.averageRating || 0) ||
                Number(b.reviewCount || 0) - Number(a.reviewCount || 0)
        );
    }
    if (filters.sortBy === 'price_asc') {
        return [...filtered].sort((a, b) => resolvePrice(a) - resolvePrice(b));
    }
    if (filters.sortBy === 'price_desc') {
        return [...filtered].sort((a, b) => resolvePrice(b) - resolvePrice(a));
    }
    if (filters.sortBy === 'delivery_asc') {
        return [...filtered].sort(
            (a, b) =>
                Number(a.estimatedDeliveryMinutes || 30) - Number(b.estimatedDeliveryMinutes || 30) ||
                Number(b.averageRating || 0) - Number(a.averageRating || 0)
        );
    }

    return filtered;
};

export const countActiveSmartFilters = (filters = DEFAULT_SMART_FILTERS) => {
    let count = 0;
    if (filters.minRating > 0) count += 1;
    if (filters.priceRange !== 'all') count += 1;
    if (filters.maxDeliveryMinutes > 0) count += 1;
    if (filters.onlyDeals) count += 1;
    if (filters.dietary !== 'all') count += 1;
    return count;
};
