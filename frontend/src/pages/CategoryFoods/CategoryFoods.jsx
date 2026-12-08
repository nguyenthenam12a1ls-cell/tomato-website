import React, { useContext, useEffect, useMemo, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { CartContext } from '../../Context/CartContext.jsx';
import { foodApi } from '../../api/foodApi.js';
import FoodItem from '../../components/FoodItem/FoodItem';
import SmartFilterBar from '../../components/SmartFilterBar/SmartFilterBar';
import { Button, EmptyState } from '../../components/ui';
import { FALLBACK_CATEGORIES, getCategoryEmoji, toCategorySlug } from '../../constants/categories';
import { applySmartFilters, DEFAULT_SMART_FILTERS } from '../../utils/smartFilters';

const CategoryFoods = () => {
    const { slug } = useParams();
    const navigate = useNavigate();
    const { food_list, isFoodListLoading, getEffectivePrice } = useContext(CartContext);

    const [categories, setCategories] = useState(FALLBACK_CATEGORIES);
    const [searchText, setSearchText] = useState('');
    const [filters, setFilters] = useState(DEFAULT_SMART_FILTERS);

    useEffect(() => {
        foodApi
            .getPublicCategories()
            .then((res) => {
                if (res.data.success && Array.isArray(res.data.data) && res.data.data.length > 0) {
                    setCategories(res.data.data);
                }
            })
            .catch(() => {});
    }, []);

    useEffect(() => {
        setSearchText('');
        setFilters({ ...DEFAULT_SMART_FILTERS });
    }, [slug]);

    const normalizedSlug = decodeURIComponent(String(slug || '')).trim().toLowerCase();
    const isAllView = normalizedSlug === 'all' || normalizedSlug === '';

    const activeCategory = useMemo(() => {
        if (isAllView) return null;
        return (
            categories.find(
                (c) =>
                    String(c.slug || '').toLowerCase() === normalizedSlug ||
                    String(c.name || '').toLowerCase() === normalizedSlug
            ) || {
                name: decodeURIComponent(String(slug || '')),
                slug: normalizedSlug,
                description: '',
            }
        );
    }, [categories, isAllView, normalizedSlug, slug]);

    const filteredFoods = useMemo(() => {
        const scoped = food_list.filter((item) => {
            if (!isAllView && activeCategory) {
                return String(item.category || '').toLowerCase() === activeCategory.name.toLowerCase();
            }
            return true;
        });
        return applySmartFilters(scoped, searchText, filters, getEffectivePrice);
    }, [food_list, isAllView, activeCategory, searchText, filters, getEffectivePrice]);

    const titleText = isAllView ? 'Tất cả món ăn thế giới' : activeCategory?.name || 'Danh mục món ăn';
    const emoji = isAllView ? '🌎' : getCategoryEmoji(activeCategory?.name);

    return (
        <div className="bg-background min-h-screen pt-24 pb-16">
            <div className="max-w-container-max mx-auto px-4 md:px-margin-desktop">
                {/* Header & Breadcrumb */}
                <div className="bg-surface-container-lowest rounded-3xl border border-outline-variant/40 p-6 md:p-8 shadow-sm mb-8">
                    <button
                        type="button"
                        onClick={() => navigate('/')}
                        className="inline-flex items-center gap-1.5 text-label-md font-semibold text-primary hover:underline mb-4"
                    >
                        <span className="material-symbols-outlined text-[18px]">arrow_back</span>
                        Quay lại trang chủ
                    </button>

                    <div className="flex flex-col md:flex-row md:items-center justify-between gap-4">
                        <div className="flex items-start gap-4">
                            <div className="w-16 h-16 rounded-2xl bg-primary-container/60 flex items-center justify-center text-4xl shrink-0">
                                {emoji}
                            </div>
                            <div>
                                <h1 className="text-headline-md md:text-headline-lg font-bold text-on-surface">
                                    {titleText}
                                </h1>
                                <p className="text-body-md text-on-surface-variant mt-1 max-w-2xl">
                                    {activeCategory?.description ||
                                        'Khám phá trọn vẹn các món ăn đặc trưng trong danh mục này, giao nóng tận nơi.'}
                                </p>
                            </div>
                        </div>

                        <div className="bg-surface-container-low px-4 py-2.5 rounded-2xl border border-outline-variant/30 self-start md:self-center shrink-0">
                            <span className="text-label-sm text-on-surface-variant">Số lượng: </span>
                            <span className="text-title-md font-bold text-primary">{filteredFoods.length} món</span>
                        </div>
                    </div>

                    {/* Thanh chuyển nhanh giữa các danh mục */}
                    <div className="flex gap-2.5 overflow-x-auto hide-scrollbar pt-6 mt-6 border-t border-outline-variant/30">
                        <button
                            type="button"
                            onClick={() => navigate('/category/all')}
                            className={`px-4 py-2 rounded-full text-label-md font-semibold whitespace-nowrap transition-colors border ${
                                isAllView
                                    ? 'bg-primary text-on-primary border-primary'
                                    : 'bg-surface-container-low text-on-surface border-outline-variant/40 hover:border-primary/50'
                            }`}
                        >
                            🌎 Tất cả
                        </button>
                        {categories.map((cat) => {
                            const catSlug = toCategorySlug(cat);
                            const isActive =
                                !isAllView &&
                                (String(cat.slug || '').toLowerCase() === normalizedSlug ||
                                    String(cat.name || '').toLowerCase() === normalizedSlug);
                            return (
                                <button
                                    key={catSlug}
                                    type="button"
                                    onClick={() => navigate(`/category/${catSlug}`)}
                                    className={`px-4 py-2 rounded-full text-label-md font-semibold whitespace-nowrap transition-colors border inline-flex items-center gap-1.5 ${
                                        isActive
                                            ? 'bg-primary text-on-primary border-primary shadow-sm'
                                            : 'bg-surface-container-low text-on-surface border-outline-variant/40 hover:border-primary/50'
                                    }`}
                                >
                                    <span>{getCategoryEmoji(cat.name)}</span>
                                    <span>{cat.name}</span>
                                </button>
                            );
                        })}
                    </div>
                </div>

                {/* Tìm kiếm nhanh + Bộ lọc thông minh trong danh mục */}
                <div className="space-y-3 mb-6">
                    <div className="relative max-w-md">
                        <span className="material-symbols-outlined text-[18px] text-on-surface-variant absolute left-3.5 top-1/2 -translate-y-1/2">
                            search
                        </span>
                        <input
                            type="text"
                            value={searchText}
                            onChange={(e) => setSearchText(e.target.value)}
                            placeholder="Tìm tên món, nhà hàng hoặc nguyên liệu trong danh mục..."
                            className="w-full pl-10 pr-4 py-2.5 bg-surface-container-lowest border border-outline-variant/60 rounded-xl text-label-md text-on-surface focus:outline-none focus:border-primary"
                        />
                    </div>
                    <SmartFilterBar
                        filters={filters}
                        onChange={setFilters}
                        onReset={() => setFilters(DEFAULT_SMART_FILTERS)}
                        resultCount={filteredFoods.length}
                    />
                </div>

                {/* Danh sách món ăn */}
                {isFoodListLoading ? (
                    <div className="grid grid-cols-2 md:grid-cols-5 gap-4 md:gap-gutter">
                        {Array.from({ length: 10 }).map((_, idx) => (
                            <div
                                key={idx}
                                className="bg-surface-container-lowest rounded-2xl overflow-hidden border border-outline-variant/20 animate-pulse"
                            >
                                <div className="aspect-square bg-surface-container-high"></div>
                                <div className="p-4 space-y-2">
                                    <div className="h-4 bg-surface-container-high rounded w-3/4"></div>
                                    <div className="h-3 bg-surface-container-high rounded w-full"></div>
                                    <div className="h-5 bg-surface-container-high rounded w-1/3 mt-2"></div>
                                </div>
                            </div>
                        ))}
                    </div>
                ) : filteredFoods.length === 0 ? (
                    <EmptyState
                        icon="restaurant"
                        title="Không có món ăn phù hợp"
                        description="Thử xóa bộ lọc nhanh hoặc chọn danh mục ẩm thực khác nhé."
                        action={
                            <Button
                                variant="outline"
                                onClick={() => {
                                    setSearchText('');
                                    setFilters(DEFAULT_SMART_FILTERS);
                                }}
                            >
                                Đặt lại bộ lọc
                            </Button>
                        }
                    />
                ) : (
                    <div className="grid grid-cols-2 md:grid-cols-4 lg:grid-cols-5 gap-4 md:gap-gutter">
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
            </div>
        </div>
    );
};

export default CategoryFoods;
