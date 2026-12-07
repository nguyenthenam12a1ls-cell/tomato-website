import React, { useContext, useMemo, useState, useEffect } from 'react';
import { CartContext } from '../../Context/CartContext.jsx';
import FoodItem from '../FoodItem/FoodItem';
import { Button, EmptyState } from '../ui';

const PAGE_SIZE = 10;

const FoodDisplay = ({ category, excludeId = null }) => {
    const { food_list, searchTerm, isFoodListLoading, getEffectivePrice } = useContext(CartContext);
    const [sortBy, setSortBy] = useState('default');
    const [page, setPage] = useState(1);

    const normalizedSearch = searchTerm.trim().toLowerCase();

    useEffect(() => {
        setPage(1);
    }, [category, normalizedSearch, sortBy]);

    const filteredFoodList = useMemo(() => {
        const list = food_list.filter((item) => {
            const matchesCategory = category === "All" || category === item.category;
            const matchesExclude = item.id !== excludeId;
            const matchesSearch =
                !normalizedSearch ||
                item.name?.toLowerCase().includes(normalizedSearch) ||
                item.description?.toLowerCase().includes(normalizedSearch) ||
                item.category?.toLowerCase().includes(normalizedSearch) ||
                item.restaurant?.name?.toLowerCase().includes(normalizedSearch);

            return matchesCategory && matchesExclude && matchesSearch;
        });

        if (sortBy === 'price_asc') {
            return [...list].sort((a, b) => getEffectivePrice(a) - getEffectivePrice(b));
        }
        if (sortBy === 'price_desc') {
            return [...list].sort((a, b) => getEffectivePrice(b) - getEffectivePrice(a));
        }
        return list;
    }, [food_list, category, excludeId, normalizedSearch, sortBy, getEffectivePrice]);

    const totalPages = Math.max(1, Math.ceil(filteredFoodList.length / PAGE_SIZE));
    const paginatedFoods = filteredFoodList.slice((page - 1) * PAGE_SIZE, page * PAGE_SIZE);

    return (
        <section className="max-w-container-max mx-auto px-4 md:px-margin-desktop py-stack-lg" id="food-display">
            <div className="flex flex-wrap items-center justify-between gap-4 mb-stack-md">
                <h2 className="text-headline-md font-headline-md font-bold text-on-surface">
                    {normalizedSearch
                        ? `Kết quả phù hợp (${filteredFoodList.length})`
                        : category === "All"
                            ? "Đang hot hôm nay"
                            : `Danh mục: ${category} (${filteredFoodList.length})`}
                </h2>

                <div className="flex items-center gap-2">
                    <span className="text-label-sm text-on-surface-variant">Sắp xếp:</span>
                    <select
                        value={sortBy}
                        onChange={(e) => setSortBy(e.target.value)}
                        className="bg-surface-container-lowest border border-outline-variant rounded-xl px-3 py-2 text-label-sm font-semibold text-on-surface focus:outline-none focus:border-primary"
                    >
                        <option value="default">Mặc định</option>
                        <option value="price_asc">Giá thấp → cao</option>
                        <option value="price_desc">Giá cao → thấp</option>
                    </select>
                </div>
            </div>

            {isFoodListLoading ? (
                <div className="grid grid-cols-2 md:grid-cols-5 gap-4 md:gap-gutter">
                    {Array.from({ length: 10 }).map((_, idx) => (
                        <div key={idx} className="bg-surface-container-lowest rounded-2xl overflow-hidden border border-outline-variant/20 animate-pulse">
                            <div className="aspect-square bg-surface-container-high"></div>
                            <div className="p-4 space-y-2">
                                <div className="h-4 bg-surface-container-high rounded w-3/4"></div>
                                <div className="h-3 bg-surface-container-high rounded w-full"></div>
                                <div className="h-5 bg-surface-container-high rounded w-1/3 mt-2"></div>
                            </div>
                        </div>
                    ))}
                </div>
            ) : filteredFoodList.length === 0 ? (
                <EmptyState
                    icon="restaurant"
                    title="Không tìm thấy món ăn nào"
                    description={
                        normalizedSearch
                            ? `Không có món nào khớp với "${searchTerm}".`
                            : "Không có món ăn nào trong danh mục này."
                    }
                />
            ) : (
                <>
                    <div className="grid grid-cols-2 md:grid-cols-5 gap-4 md:gap-gutter">
                        {paginatedFoods.map((item) => (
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
                                image={item.image}
                            />
                        ))}
                    </div>

                    {totalPages > 1 && (
                        <div className="flex items-center justify-center gap-3 mt-8">
                            <Button
                                variant="outline"
                                size="sm"
                                disabled={page <= 1}
                                onClick={() => setPage((p) => p - 1)}
                            >
                                ← Trước
                            </Button>
                            <span className="text-label-md text-on-surface-variant">
                                Trang <strong className="text-on-surface">{page}</strong> / {totalPages}
                            </span>
                            <Button
                                variant="outline"
                                size="sm"
                                disabled={page >= totalPages}
                                onClick={() => setPage((p) => p + 1)}
                            >
                                Sau →
                            </Button>
                        </div>
                    )}
                </>
            )}
        </section>
    );
};

export default FoodDisplay;
