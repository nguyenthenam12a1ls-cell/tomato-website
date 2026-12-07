import React, { useContext, useEffect, useMemo, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { CartContext } from '../../Context/CartContext.jsx';
import { foodApi } from '../../api/foodApi.js';
import FoodItem from '../../components/FoodItem/FoodItem';
import { Button, EmptyState } from '../../components/ui';
import { FALLBACK_CATEGORIES, getCategoryEmoji, toCategorySlug } from '../../constants/categories';

const CategoryFoods = () => {
    const { slug } = useParams();
    const navigate = useNavigate();
    const { food_list, isFoodListLoading, getEffectivePrice } = useContext(CartContext);

    const [categories, setCategories] = useState(FALLBACK_CATEGORIES);
    const [searchText, setSearchText] = useState('');
    const [sortBy, setSortBy] = useState('default');
    const [quickFilter, setQuickFilter] = useState('all'); // 'all' | 'veg' | 'mild' | 'sale'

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
        setQuickFilter('all');
        setSortBy('default');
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
        const query = searchText.trim().toLowerCase();

        const list = food_list.filter((item) => {
            if (!isAllView && activeCategory) {
                const matchSlugOrName =
                    String(item.category || '').toLowerCase() === activeCategory.name.toLowerCase();
                if (!matchSlugOrName) return false;
            }

            if (quickFilter === 'veg' && !item.isVegetarian) return false;
            if (quickFilter === 'mild' && Number(item.spicyLevel || 0) > 0) return false;
            if (quickFilter === 'sale') {
                const discount = item.discountPercent || item.activeFlashSale?.discountPercent || 0;
                if (discount <= 0) return false;
            }

            if (query) {
                const hay = `${item.name || ''} ${item.description || ''} ${item.restaurant?.name || ''}`.toLowerCase();
                if (!hay.includes(query)) return false;
            }

            return true;
        });

        if (sortBy === 'price_asc') {
            return [...list].sort((a, b) => getEffectivePrice(a) - getEffectivePrice(b));
        }
        if (sortBy === 'price_desc') {
            return [...list].sort((a, b) => getEffectivePrice(b) - getEffectivePrice(a));
        }
        if (sortBy === 'calories_asc') {
            return [...list].sort((a, b) => Number(a.calories || 0) - Number(b.calories || 0));
        }
        return list;
    }, [food_list, isAllView, activeCategory, quickFilter, searchText, sortBy, getEffectivePrice]);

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

                {/* Bộ lọc & Sắp xếp trong danh mục */}
                <div className="flex flex-col md:flex-row md:items-center justify-between gap-4 mb-6">
                    <div className="flex flex-wrap items-center gap-2">
                        {[
                            { key: 'all', label: 'Tất cả' },
                            { key: 'veg', label: '🥦 Món chay' },
                            { key: 'mild', label: '🌿 Không cay' },
                            { key: 'sale', label: '⚡ Đang Flash Sale' },
                        ].map((chip) => (
                            <button
                                key={chip.key}
                                type="button"
                                onClick={() => setQuickFilter(chip.key)}
                                className={`px-3.5 py-1.5 rounded-full text-label-sm font-semibold border transition-colors ${
                                    quickFilter === chip.key
                                        ? 'bg-primary/10 text-primary border-primary'
                                        : 'bg-surface-container-lowest text-on-surface-variant border-outline-variant/40 hover:text-on-surface'
                                }`}
                            >
                                {chip.label}
                            </button>
                        ))}
                    </div>

                    <div className="flex flex-wrap items-center gap-3">
                        <div className="relative">
                            <span className="material-symbols-outlined text-[18px] text-on-surface-variant absolute left-3 top-1/2 -translate-y-1/2">
                                search
                            </span>
                            <input
                                type="text"
                                value={searchText}
                                onChange={(e) => setSearchText(e.target.value)}
                                placeholder="Tìm món hoặc quốc gia..."
                                className="pl-9 pr-3 py-2 bg-surface-container-lowest border border-outline-variant rounded-xl text-label-md text-on-surface focus:outline-none focus:border-primary w-56"
                            />
                        </div>

                        <select
                            value={sortBy}
                            onChange={(e) => setSortBy(e.target.value)}
                            className="bg-surface-container-lowest border border-outline-variant rounded-xl px-3 py-2 text-label-sm font-semibold text-on-surface focus:outline-none focus:border-primary"
                        >
                            <option value="default">Sắp xếp: Mặc định</option>
                            <option value="price_asc">Giá thấp → cao</option>
                            <option value="price_desc">Giá cao → thấp</option>
                            <option value="calories_asc">Ít calo nhất</option>
                        </select>
                    </div>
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
                                    setQuickFilter('all');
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
