import React, { useContext, useEffect, useMemo, useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { CartContext } from '../../Context/CartContext';
import FoodItem from '../../components/FoodItem/FoodItem';
import SearchBarAutocomplete from '../../components/SearchBarAutocomplete/SearchBarAutocomplete';
import SmartFilterBar from '../../components/SmartFilterBar/SmartFilterBar';
import { Button, EmptyState } from '../../components/ui';
import { applySmartFilters, DEFAULT_SMART_FILTERS } from '../../utils/smartFilters';

const Search = () => {
    const [searchParams, setSearchParams] = useSearchParams();
    const navigate = useNavigate();

    const {
        food_list,
        isFoodListLoading,
        searchTerm,
        setSearchTerm,
        searchHistory,
        recordSearchHistory,
        removeSearchHistory,
        clearAllSearchHistory,
        getEffectivePrice,
    } = useContext(CartContext);

    const urlQuery = searchParams.get('q') || '';
    const [filters, setFilters] = useState(DEFAULT_SMART_FILTERS);

    useEffect(() => {
        if (urlQuery !== searchTerm) {
            setSearchTerm(urlQuery);
        }
    }, [urlQuery, searchTerm, setSearchTerm]);

    const activeQuery = urlQuery || searchTerm;

    const handleSearchCommit = (cleanQuery) => {
        if (cleanQuery) {
            setSearchParams({ q: cleanQuery });
        } else {
            setSearchParams({});
        }
    };

    const filteredFoods = useMemo(
        () => applySmartFilters(food_list, activeQuery, filters, getEffectivePrice),
        [food_list, activeQuery, filters, getEffectivePrice]
    );

    const matchingRestaurants = useMemo(() => {
        const q = String(activeQuery || '').trim().toLowerCase();
        if (!q) return [];
        const map = new Map();
        for (const item of food_list) {
            const rest = item.restaurant;
            if (!rest || map.has(rest.id)) continue;
            const hay = `${rest.name || ''} ${rest.province || ''} ${rest.district || ''}`.toLowerCase();
            if (hay.includes(q) || filteredFoods.some((f) => f.restaurantId === rest.id)) {
                map.set(rest.id, {
                    ...rest,
                    estimatedDeliveryMinutes: item.estimatedDeliveryMinutes || 30,
                });
            }
        }
        return Array.from(map.values()).slice(0, 4);
    }, [food_list, activeQuery, filteredFoods]);

    return (
        <main className="bg-background min-h-screen pt-24 pb-16">
            <div className="max-w-container-max mx-auto px-4 md:px-margin-desktop space-y-6">
                {/* Search Hero Box */}
                <section className="bg-surface-container-lowest rounded-3xl border border-outline-variant/40 p-6 md:p-8 shadow-sm">
                    <div className="flex flex-wrap items-center justify-between gap-3 mb-4">
                        <div>
                            <h1 className="text-headline-md md:text-headline-lg font-bold text-on-surface">
                                Tìm kiếm &amp; Lọc món thông minh
                            </h1>
                            <p className="text-body-md text-on-surface-variant mt-1">
                                Tìm nhanh theo tên món, nhà hàng, nguyên liệu, đánh giá, mức giá, thời gian giao và chế độ ăn.
                            </p>
                        </div>
                        <button
                            type="button"
                            onClick={() => navigate('/restaurants')}
                            className="text-xs font-bold text-primary hover:underline flex items-center gap-1"
                        >
                            Xem danh sách nhà hàng
                            <span className="material-symbols-outlined text-[16px]">arrow_forward</span>
                        </button>
                    </div>

                    <SearchBarAutocomplete
                        className="w-full"
                        onSearchSubmitted={(clean) => {
                            handleSearchCommit(clean);
                        }}
                    />

                    {/* Search History Strip */}
                    {searchHistory.length > 0 && (
                        <div className="mt-4 pt-4 border-t border-outline-variant/25 flex flex-wrap items-center gap-2">
                            <span className="text-xs font-bold text-on-surface-variant flex items-center gap-1 mr-1">
                                <span className="material-symbols-outlined text-[15px]">history</span>
                                Lịch sử tìm kiếm:
                            </span>
                            {searchHistory.map((term) => (
                                <div
                                    key={term}
                                    className="inline-flex items-center gap-1 bg-surface-container-low hover:bg-surface-container rounded-full pl-3 pr-1.5 py-1 text-xs border border-outline-variant/35"
                                >
                                    <button
                                        type="button"
                                        onClick={() => {
                                            setSearchTerm(term);
                                            recordSearchHistory(term);
                                            handleSearchCommit(term);
                                        }}
                                        className="font-semibold text-on-surface hover:text-primary"
                                    >
                                        {term}
                                    </button>
                                    <button
                                        type="button"
                                        onClick={() => removeSearchHistory(term)}
                                        aria-label={`Xóa "${term}"`}
                                        className="w-4 h-4 rounded-full flex items-center justify-center text-on-surface-variant hover:text-error"
                                    >
                                        <span className="material-symbols-outlined text-[12px]">close</span>
                                    </button>
                                </div>
                            ))}
                            <button
                                type="button"
                                onClick={clearAllSearchHistory}
                                className="text-xs font-bold text-error hover:underline ml-auto"
                            >
                                Xóa toàn bộ
                            </button>
                        </div>
                    )}
                </section>

                {/* Smart Filters Bar */}
                <SmartFilterBar
                    filters={filters}
                    onChange={setFilters}
                    onReset={() => setFilters(DEFAULT_SMART_FILTERS)}
                    resultCount={filteredFoods.length}
                />

                {/* Matching Restaurants */}
                {matchingRestaurants.length > 0 && (
                    <section className="space-y-3">
                        <h2 className="text-title-md font-bold text-on-surface flex items-center gap-2">
                            <span className="material-symbols-outlined text-primary">storefront</span>
                            Nhà hàng liên quan ({matchingRestaurants.length})
                        </h2>
                        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
                            {matchingRestaurants.map((rest) => (
                                <button
                                    key={rest.id}
                                    type="button"
                                    onClick={() => navigate(`/restaurant/${rest.id}`)}
                                    className="p-4 rounded-2xl bg-surface-container-lowest border border-outline-variant/40 hover:border-primary/60 hover:shadow-md transition-all text-left flex items-center justify-between gap-2"
                                >
                                    <div className="min-w-0">
                                        <h3 className="font-bold text-sm text-on-surface truncate">{rest.name}</h3>
                                        <p className="text-xs text-on-surface-variant truncate mt-0.5">
                                            {[rest.district, rest.province].filter(Boolean).join(', ')}
                                        </p>
                                    </div>
                                    <span className="text-[11px] font-bold text-primary bg-primary/10 px-2.5 py-1 rounded-full shrink-0">
                                        ~{rest.estimatedDeliveryMinutes}p
                                    </span>
                                </button>
                            ))}
                        </div>
                    </section>
                )}

                {/* Results Grid */}
                <section className="space-y-4">
                    <div className="flex items-center justify-between">
                        <h2 className="text-headline-md font-bold text-on-surface">
                            {activeQuery
                                ? `Món ăn khớp với "${activeQuery}" (${filteredFoods.length})`
                                : `Tất cả món ăn (${filteredFoods.length})`}
                        </h2>
                    </div>

                    {isFoodListLoading ? (
                        <div className="grid grid-cols-2 md:grid-cols-5 gap-4 md:gap-gutter">
                            {Array.from({ length: 10 }).map((_, idx) => (
                                <div key={idx} className="bg-surface-container-lowest rounded-2xl overflow-hidden border border-outline-variant/20 animate-pulse">
                                    <div className="aspect-square bg-surface-container-high"></div>
                                    <div className="p-4 space-y-2">
                                        <div className="h-4 bg-surface-container-high rounded w-3/4"></div>
                                        <div className="h-5 bg-surface-container-high rounded w-1/3"></div>
                                    </div>
                                </div>
                            ))}
                        </div>
                    ) : filteredFoods.length === 0 ? (
                        <EmptyState
                            icon="search_off"
                            title="Không tìm thấy món ăn phù hợp"
                            description="Thử thay đổi từ khóa, nguyên liệu hoặc nới rộng bộ lọc để khám phá thêm nhiều món ngon nhé."
                            actionLabel="Xóa từ khóa & bộ lọc"
                            onAction={() => {
                                setFilters({ ...DEFAULT_SMART_FILTERS });
                                setSearchTerm('');
                                setSearchParams({});
                            }}
                        />
                    ) : (
                        <div className="grid grid-cols-2 md:grid-cols-5 gap-4 md:gap-gutter">
                            {filteredFoods.map((item) => (
                                <FoodItem
                                    key={item.id}
                                    id={item.id}
                                    name={item.name}
                                    description={item.description}
                                    price={item.price}
                                    effectivePrice={getEffectivePrice(item)}
                                    discountPercent={item.discountPercent || item.activeFlashSale?.discountPercent || 0}
                                    isAvailable={item.isAvailable}
                                    stockQuantity={item.stockQuantity}
                                    restaurant={item.restaurant}
                                    averageRating={item.averageRating}
                                    estimatedDeliveryMinutes={item.estimatedDeliveryMinutes}
                                    image={item.image}
                                />
                            ))}
                        </div>
                    )}

                    {filteredFoods.length > 0 && activeQuery && (
                        <div className="pt-2 flex justify-center">
                            <Button
                                type="button"
                                variant="outline"
                                size="sm"
                                onClick={() => {
                                    setFilters({ ...DEFAULT_SMART_FILTERS });
                                    setSearchTerm('');
                                    setSearchParams({});
                                }}
                            >
                                Xem toàn bộ thực đơn
                            </Button>
                        </div>
                    )}
                </section>
            </div>
        </main>
    );
};

export default Search;
