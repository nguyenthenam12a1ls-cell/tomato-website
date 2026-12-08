import React, { useContext, useEffect, useMemo, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { CartContext } from '../../Context/CartContext';
import { foodApi } from '../../api/foodApi';

const POPULAR_INGREDIENT_CHIPS = [
    'Bò',
    'Gà',
    'Hải sản',
    'Tôm',
    'Phô mai',
    'Nấm',
    'Salad',
    'Tráng miệng',
];

const HighlightText = ({ text, query }) => {
    const cleanText = String(text || '');
    const cleanQuery = String(query || '').trim();
    if (!cleanQuery) return <>{cleanText}</>;

    const idx = cleanText.toLowerCase().indexOf(cleanQuery.toLowerCase());
    if (idx === -1) return <>{cleanText}</>;

    return (
        <>
            {cleanText.slice(0, idx)}
            <mark className="bg-amber-200/80 text-on-surface rounded px-0.5 font-bold">
                {cleanText.slice(idx, idx + cleanQuery.length)}
            </mark>
            {cleanText.slice(idx + cleanQuery.length)}
        </>
    );
};

const SearchBarAutocomplete = ({
    className = '',
    placeholder = 'Tìm món ăn, nhà hàng, nguyên liệu...',
    autoFocus = false,
    onSearchSubmitted = null,
}) => {
    const {
        food_list,
        searchTerm,
        setSearchTerm,
        searchHistory,
        recordSearchHistory,
        removeSearchHistory,
        clearAllSearchHistory,
        getEffectivePrice,
        url,
    } = useContext(CartContext);

    const navigate = useNavigate();
    const containerRef = useRef(null);
    const [inputValue, setInputValue] = useState(searchTerm || '');
    const [isOpen, setIsOpen] = useState(false);
    const [apiSuggestions, setApiSuggestions] = useState(null);
    const [isFetching, setIsFetching] = useState(false);

    useEffect(() => {
        setInputValue(searchTerm || '');
    }, [searchTerm]);

    useEffect(() => {
        const handleOutside = (e) => {
            if (containerRef.current && !containerRef.current.contains(e.target)) {
                setIsOpen(false);
            }
        };
        document.addEventListener('mousedown', handleOutside);
        return () => document.removeEventListener('mousedown', handleOutside);
    }, []);

    useEffect(() => {
        const q = inputValue.trim();
        if (!isOpen) return undefined;

        const timer = setTimeout(async () => {
            setIsFetching(true);
            try {
                const res = await foodApi.getSuggestions(q, 6);
                if (res.data?.success && res.data?.data) {
                    setApiSuggestions(res.data.data);
                }
            } catch {
                // Local catalog fallback remains seamlessly active
            } finally {
                setIsFetching(false);
            }
        }, q ? 200 : 0);

        return () => clearTimeout(timer);
    }, [inputValue, isOpen]);

    const localFallback = useMemo(() => {
        const q = inputValue.trim().toLowerCase();
        if (!q) {
            return {
                dishes: [],
                restaurants: [],
                ingredients: POPULAR_INGREDIENT_CHIPS,
            };
        }

        const matchedDishes = food_list
            .filter((f) => {
                const hay = `${f.name || ''} ${f.description || ''} ${f.category || ''} ${f.restaurant?.name || ''} ${(f.dietaryTags || []).join(' ')} ${(f.allergens || []).join(' ')}`.toLowerCase();
                return hay.includes(q);
            })
            .slice(0, 6)
            .map((f) => ({
                id: f.id,
                name: f.name,
                category: f.category,
                image: f.image,
                effectivePrice: getEffectivePrice(f),
                discountPercent: f.discountPercent || 0,
                averageRating: f.averageRating || 0,
                restaurantName: f.restaurant?.name || '',
            }));

        const seenRest = new Set();
        const matchedRests = [];
        for (const f of food_list) {
            if (f.restaurant?.name?.toLowerCase().includes(q) && !seenRest.has(f.restaurant.id)) {
                seenRest.add(f.restaurant.id);
                matchedRests.push({
                    id: f.restaurant.id,
                    name: f.restaurant.name,
                    province: f.restaurant.province,
                    district: f.restaurant.district,
                });
                if (matchedRests.length >= 4) break;
            }
        }

        const matchedIngredients = POPULAR_INGREDIENT_CHIPS.filter((chip) =>
            chip.toLowerCase().includes(q)
        );

        return {
            dishes: matchedDishes,
            restaurants: matchedRests,
            ingredients: matchedIngredients,
        };
    }, [inputValue, food_list, getEffectivePrice]);

    const trimmedQuery = inputValue.trim();
    const useApi = apiSuggestions && String(apiSuggestions.query || '').trim() === trimmedQuery;
    const dishes = useApi ? apiSuggestions.dishes || [] : localFallback.dishes;
    const restaurants = useApi ? apiSuggestions.restaurants || [] : localFallback.restaurants;
    const ingredients = useApi ? apiSuggestions.ingredients || [] : localFallback.ingredients;

    const matchingHistory = useMemo(() => {
        if (!trimmedQuery) return searchHistory;
        const lower = trimmedQuery.toLowerCase();
        return searchHistory.filter((item) => item.toLowerCase().includes(lower));
    }, [searchHistory, trimmedQuery]);

    const executeSearch = (rawQuery) => {
        const clean = String(rawQuery || '').trim();
        setSearchTerm(clean);
        setInputValue(clean);
        if (clean) {
            recordSearchHistory(clean);
        }
        setIsOpen(false);
        if (onSearchSubmitted) {
            onSearchSubmitted(clean);
        } else {
            navigate(clean ? `/search?q=${encodeURIComponent(clean)}` : '/search');
        }
    };

    const handleFormSubmit = (e) => {
        e.preventDefault();
        executeSearch(inputValue);
    };

    return (
        <div ref={containerRef} className={`relative ${className}`}>
            <form onSubmit={handleFormSubmit} className="relative flex items-center">
                <span className="material-symbols-outlined text-[18px] text-on-surface-variant/75 absolute left-3.5 pointer-events-none">
                    search
                </span>
                <input
                    type="text"
                    autoFocus={autoFocus}
                    value={inputValue}
                    onFocus={() => setIsOpen(true)}
                    onChange={(e) => {
                        setInputValue(e.target.value);
                        setIsOpen(true);
                    }}
                    onKeyDown={(e) => {
                        if (e.key === 'Escape') {
                            setIsOpen(false);
                        }
                    }}
                    placeholder={placeholder}
                    aria-label="Tìm kiếm món ăn, nhà hàng, nguyên liệu"
                    className="w-full bg-surface-container-low border border-outline-variant/40 rounded-full py-2 pl-10 pr-9 text-label-md focus:ring-2 focus:ring-primary focus:bg-white text-on-surface placeholder:text-on-surface-variant/70 transition-all outline-none"
                />
                {inputValue && (
                    <button
                        type="button"
                        onClick={() => {
                            setInputValue('');
                            setSearchTerm('');
                            setIsOpen(true);
                        }}
                        aria-label="Xóa từ khóa"
                        className="absolute right-3 top-1/2 -translate-y-1/2 text-on-surface-variant hover:text-on-surface"
                    >
                        <span className="material-symbols-outlined text-[18px]">close</span>
                    </button>
                )}
            </form>

            {isOpen && (
                <div className="absolute left-0 right-0 mt-2 min-w-[320px] sm:w-[430px] max-w-[92vw] bg-surface-container-lowest rounded-2xl shadow-2xl border border-outline-variant/40 overflow-hidden z-50">
                    <div className="max-h-[72vh] overflow-y-auto divide-y divide-outline-variant/25">
                        {/* Search History Section */}
                        {matchingHistory.length > 0 && (
                            <div className="p-3.5">
                                <div className="flex items-center justify-between mb-2">
                                    <span className="text-[11px] font-bold uppercase tracking-wider text-on-surface-variant flex items-center gap-1">
                                        <span className="material-symbols-outlined text-[15px]">history</span>
                                        Tìm kiếm gần đây
                                    </span>
                                    <button
                                        type="button"
                                        onClick={clearAllSearchHistory}
                                        className="text-[11px] font-semibold text-error hover:underline"
                                    >
                                        Xóa tất cả
                                    </button>
                                </div>
                                <div className="flex flex-wrap gap-1.5">
                                    {matchingHistory.map((term) => (
                                        <div
                                            key={term}
                                            className="inline-flex items-center gap-1 bg-surface-container-low hover:bg-surface-container rounded-full pl-3 pr-1.5 py-1 text-xs text-on-surface border border-outline-variant/30 transition-colors"
                                        >
                                            <button
                                                type="button"
                                                onClick={() => executeSearch(term)}
                                                className="font-medium hover:text-primary"
                                            >
                                                <HighlightText text={term} query={trimmedQuery} />
                                            </button>
                                            <button
                                                type="button"
                                                onClick={(e) => {
                                                    e.stopPropagation();
                                                    removeSearchHistory(term);
                                                }}
                                                aria-label={`Xóa "${term}" khỏi lịch sử`}
                                                className="w-4 h-4 rounded-full flex items-center justify-center text-on-surface-variant hover:bg-black/10 hover:text-error"
                                            >
                                                <span className="material-symbols-outlined text-[12px]">close</span>
                                            </button>
                                        </div>
                                    ))}
                                </div>
                            </div>
                        )}

                        {/* Ingredients / Quick Keywords */}
                        {ingredients.length > 0 && (
                            <div className="p-3.5">
                                <span className="text-[11px] font-bold uppercase tracking-wider text-on-surface-variant flex items-center gap-1 mb-2">
                                    <span className="material-symbols-outlined text-[15px] text-primary">nutrition</span>
                                    {trimmedQuery ? 'Nguyên liệu liên quan' : 'Nguyên liệu & Từ khóa phổ biến'}
                                </span>
                                <div className="flex flex-wrap gap-1.5">
                                    {ingredients.map((ing) => (
                                        <button
                                            key={ing}
                                            type="button"
                                            onClick={() => executeSearch(ing)}
                                            className="px-2.5 py-1 rounded-full text-xs font-medium bg-amber-50 text-amber-900 border border-amber-200 hover:bg-primary hover:text-white hover:border-primary transition-colors"
                                        >
                                            {ing}
                                        </button>
                                    ))}
                                </div>
                            </div>
                        )}

                        {/* Matching Restaurants */}
                        {restaurants.length > 0 && (
                            <div className="p-3.5">
                                <span className="text-[11px] font-bold uppercase tracking-wider text-on-surface-variant flex items-center gap-1 mb-2">
                                    <span className="material-symbols-outlined text-[15px] text-secondary">storefront</span>
                                    Nhà hàng phù hợp
                                </span>
                                <div className="space-y-1">
                                    {restaurants.map((rest) => (
                                        <button
                                            key={rest.id}
                                            type="button"
                                            onClick={() => {
                                                if (trimmedQuery) recordSearchHistory(trimmedQuery);
                                                setIsOpen(false);
                                                navigate(`/restaurant/${rest.id}`);
                                            }}
                                            className="w-full flex items-center justify-between gap-2 p-2 rounded-xl hover:bg-surface-container-low text-left transition-colors"
                                        >
                                            <div className="min-w-0">
                                                <p className="text-xs font-bold text-on-surface truncate">
                                                    <HighlightText text={rest.name} query={trimmedQuery} />
                                                </p>
                                                <p className="text-[11px] text-on-surface-variant truncate">
                                                    {[rest.district, rest.province].filter(Boolean).join(', ')}
                                                </p>
                                            </div>
                                            {rest.deliveryTime && (
                                                <span className="text-[10px] font-bold bg-surface-container px-2 py-0.5 rounded-full text-on-surface-variant shrink-0">
                                                    {rest.deliveryTime}
                                                </span>
                                            )}
                                        </button>
                                    ))}
                                </div>
                            </div>
                        )}

                        {/* Matching / Popular Dishes */}
                        {dishes.length > 0 && (
                            <div className="p-3.5">
                                <div className="flex items-center justify-between mb-2">
                                    <span className="text-[11px] font-bold uppercase tracking-wider text-on-surface-variant flex items-center gap-1">
                                        <span className="material-symbols-outlined text-[15px] text-primary">restaurant_menu</span>
                                        {trimmedQuery ? 'Món ăn gợi ý' : 'Gợi ý món ngon'}
                                    </span>
                                    {isFetching && (
                                        <span className="text-[10px] text-on-surface-variant">Đang tìm...</span>
                                    )}
                                </div>
                                <div className="space-y-1">
                                    {dishes.map((dish) => (
                                        <button
                                            key={dish.id}
                                            type="button"
                                            onClick={() => {
                                                if (trimmedQuery) recordSearchHistory(trimmedQuery);
                                                setIsOpen(false);
                                                navigate(`/food/${dish.id}`);
                                            }}
                                            className="w-full flex items-center gap-3 p-2 rounded-xl hover:bg-surface-container-low text-left transition-colors"
                                        >
                                            <img
                                                src={`${url}/images/${dish.image}`}
                                                alt={dish.name}
                                                className="w-10 h-10 rounded-lg object-cover bg-surface-container shrink-0"
                                            />
                                            <div className="min-w-0 flex-1">
                                                <p className="text-xs font-bold text-on-surface truncate">
                                                    <HighlightText text={dish.name} query={trimmedQuery} />
                                                </p>
                                                <p className="text-[11px] text-on-surface-variant truncate">
                                                    {dish.restaurantName || dish.category}
                                                    {dish.averageRating > 0 && ` · ★ ${dish.averageRating.toFixed(1)}`}
                                                </p>
                                            </div>
                                            <span className="text-xs font-extrabold text-primary shrink-0">
                                                ${Number(dish.effectivePrice || 0).toFixed(2)}
                                            </span>
                                        </button>
                                    ))}
                                </div>
                            </div>
                        )}

                        {/* Empty Query Hint or No Result */}
                        {trimmedQuery && dishes.length === 0 && restaurants.length === 0 && (
                            <div className="p-4 text-center text-xs text-on-surface-variant">
                                Không có gợi ý nhanh cho &ldquo;{trimmedQuery}&rdquo;. Nhấn Enter để tìm trong toàn bộ thực đơn.
                            </div>
                        )}
                    </div>

                    {/* Sticky Search All Footer */}
                    <button
                        type="button"
                        onClick={() => executeSearch(inputValue)}
                        className="w-full px-4 py-2.5 bg-surface-container-low hover:bg-primary hover:text-white text-primary text-xs font-bold flex items-center justify-between transition-colors border-t border-outline-variant/30"
                    >
                        <span>
                            {trimmedQuery
                                ? `Xem tất cả kết quả & bộ lọc cho "${trimmedQuery}"`
                                : 'Mở trang Tìm kiếm & Bộ lọc thông minh'}
                        </span>
                        <span className="material-symbols-outlined text-[16px]">arrow_forward</span>
                    </button>
                </div>
            )}
        </div>
    );
};

export default SearchBarAutocomplete;
