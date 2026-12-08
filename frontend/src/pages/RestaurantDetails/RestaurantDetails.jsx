import React, { useContext, useMemo, useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { CartContext } from '../../Context/CartContext';
import { useAuth } from '../../Context/AuthContext';
import { useQuery } from '@tanstack/react-query';
import { restaurantApi } from '../../api/restaurantApi';
import PopularDishes from '../../components/PopularDishes/PopularDishes';
import StickyMenuNav from '../../components/StickyMenuNav/StickyMenuNav';
import { Badge, Button, EmptyState } from '../../components/ui';
import { getDishScatteredVoucher } from '../../utils/promoOffers';

const toSectionId = (category) =>
    `section-cat-${String(category || 'other')
        .toLowerCase()
        .replace(/[^a-z0-9]+/g, '-')
        .replace(/^-|-$/g, '')}`;

const RestaurantDetails = () => {
    const { id } = useParams();
    const navigate = useNavigate();
    const { url } = useAuth();
    const { food_list, cartItems, addToCart, removeFromCart, totalAmount, getEffectivePrice, vouchers } = useContext(CartContext);

    const [menuSearch, setMenuSearch] = useState("");

    const { data: restaurant, isLoading, isError } = useQuery({
        queryKey: ['restaurant', id],
        queryFn: async () => {
            const res = await restaurantApi.getById(id);
            return res.data.data;
        }
    });

    const { data: highlights, isLoading: isHighlightsLoading } = useQuery({
        queryKey: ['restaurantHighlights', id],
        enabled: Boolean(id),
        queryFn: async () => {
            const res = await restaurantApi.getHighlights(id);
            return res.data.data;
        }
    });

    const baseRestaurantFoods = useMemo(() => {
        if (!food_list || !restaurant) return [];
        return food_list.filter((item) => item.restaurantId === restaurant.id);
    }, [food_list, restaurant]);

    const restaurantFoods = useMemo(() => {
        const q = menuSearch.trim().toLowerCase();
        return baseRestaurantFoods.filter((item) => {
            if (!q) return true;
            return (
                item.name?.toLowerCase().includes(q) ||
                item.description?.toLowerCase().includes(q) ||
                item.category?.toLowerCase().includes(q)
            );
        });
    }, [baseRestaurantFoods, menuSearch]);

    const groupedCategories = useMemo(() => {
        const map = new Map();
        for (const food of restaurantFoods) {
            const cat = food.category || "Khác";
            if (!map.has(cat)) map.set(cat, []);
            map.get(cat).push(food);
        }
        return Array.from(map.entries()).map(([category, foods]) => ({
            id: toSectionId(category),
            category,
            foods,
        }));
    }, [restaurantFoods]);

    const hasPopularSection = useMemo(() => {
        if (menuSearch.trim().length > 0) return false;
        const h = highlights;
        return Boolean(
            (h?.bestSellers?.length || 0) +
            (h?.topRated?.length || 0) +
            (h?.featured?.length || 0) > 0
        );
    }, [highlights, menuSearch]);

    const navSections = useMemo(() => {
        const list = [];
        if (hasPopularSection) {
            list.push({ id: "section-popular", label: "Món nổi bật", icon: "local_fire_department" });
        }
        for (const group of groupedCategories) {
            list.push({
                id: group.id,
                label: group.category,
                count: group.foods.length,
            });
        }
        return list;
    }, [hasPopularSection, groupedCategories]);

    const activeCartItems = useMemo(() => {
        if (!food_list || !cartItems) return [];
        return food_list
            .filter((item) => cartItems[item.id || item._id] > 0)
            .map((item) => ({
                ...item,
                effectivePrice: getEffectivePrice(item),
                quantity: cartItems[item.id || item._id],
            }));
    }, [food_list, cartItems, getEffectivePrice]);

    const getImageUrl = (imageName) => {
        if (!imageName) return "";
        if (imageName.startsWith("http")) return imageName;
        return url + "/images/" + imageName;
    };

    if (isLoading) {
        return (
            <main className="pt-20 min-h-screen bg-background flex items-center justify-center">
                <div className="w-10 h-10 border-4 border-primary border-t-transparent rounded-full animate-spin"></div>
            </main>
        );
    }

    if (isError || !restaurant) {
        return (
            <main className="pt-28 pb-16 min-h-screen bg-background max-w-container-max mx-auto px-4">
                <EmptyState
                    icon="storefront"
                    title="Không tìm thấy nhà hàng"
                    description="Nhà hàng này có thể đã đóng cửa hoặc đường dẫn không đúng."
                    actionLabel="Quay lại danh sách"
                    onAction={() => navigate('/restaurants')}
                />
            </main>
        );
    }

    return (
        <main className="pt-20 min-h-screen bg-background">
            <section className="relative w-full aspect-[21/9] md:aspect-[16/6] overflow-hidden">
                <div className="w-full h-full bg-cover bg-center" style={{ backgroundImage: `url(${getImageUrl(restaurant.image)})` }}>
                    <div className="absolute inset-0 bg-gradient-to-t from-black/85 via-black/35 to-transparent"></div>
                </div>

                <div className="absolute bottom-0 left-0 w-full px-4 md:px-margin-desktop pb-6 flex flex-col md:flex-row md:items-end gap-6 z-10">
                    <div className="relative w-20 h-20 md:w-28 md:h-28 rounded-full border-4 border-background bg-white shadow-lg overflow-hidden shrink-0">
                        <img className="w-full h-full object-cover" src={getImageUrl(restaurant.logo)} alt="Logo" />
                    </div>
                    <div className="flex-grow text-white pb-1">
                        <div className="flex items-center gap-2 mb-1">
                            {restaurant.isOpen !== false ? (
                                <Badge variant="success">Đang mở</Badge>
                            ) : (
                                <Badge variant="error">Đóng cửa</Badge>
                            )}
                            <div className="flex items-center gap-1 text-yellow-400">
                                <span className="material-symbols-outlined text-[16px]" style={{ fontVariationSettings: "'FILL' 1" }}>star</span>
                                <span className="font-bold">{restaurant.rating || "5.0"}</span>
                            </div>
                        </div>
                        <h1 className="font-headline-lg text-[24px] md:text-[36px] font-bold drop-shadow-md">{restaurant.name}</h1>
                        <p className="text-white/85 text-sm mb-2">{restaurant.description}</p>
                        <div className="flex flex-wrap gap-x-4 gap-y-1 text-[12px] text-white/80">
                            <span className="flex items-center gap-1">
                                <span className="material-symbols-outlined text-[16px]">location_on</span>
                                {[restaurant.address, restaurant.district, restaurant.province].filter(Boolean).join(", ") || "Chi nhánh chính"}
                            </span>
                            <span className="flex items-center gap-1">
                                <span className="material-symbols-outlined text-[16px]">schedule</span>
                                {restaurant.hours || "08:00-22:00"} · Giao {restaurant.deliveryTime || "30-45'"}
                            </span>
                            <span className="flex items-center gap-1">
                                <span className="material-symbols-outlined text-[16px]">delivery_dining</span>
                                {restaurant.deliveryFee || "Free ship"}
                            </span>
                        </div>
                    </div>
                </div>
            </section>

            <div className="max-w-container-max mx-auto px-4 md:px-margin-desktop py-8 flex flex-col md:flex-row gap-gutter items-start">
                <div className="flex-grow w-full md:w-2/3 space-y-6">
                    <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
                        <h2 className="font-headline-md text-headline-md font-bold flex items-center gap-2">
                            Thực đơn của quán ({restaurantFoods.length})
                        </h2>
                        <div className="relative w-full sm:w-64">
                            <span className="material-symbols-outlined absolute left-3 top-1/2 -translate-y-1/2 text-on-surface-variant text-[18px]">search</span>
                            <input
                                type="text"
                                value={menuSearch}
                                onChange={(e) => setMenuSearch(e.target.value)}
                                placeholder="Tìm món trong quán..."
                                className="w-full pl-9 pr-3 py-2 rounded-xl border border-outline-variant bg-surface-container-lowest text-sm focus:outline-none focus:border-primary"
                            />
                        </div>
                    </div>

                    <StickyMenuNav sections={navSections} />

                    {!menuSearch.trim() && (
                        <PopularDishes
                            highlights={highlights}
                            isLoading={isHighlightsLoading}
                            url={url}
                            cartItems={cartItems}
                            addToCart={addToCart}
                            removeFromCart={removeFromCart}
                            getEffectivePrice={getEffectivePrice}
                        />
                    )}

                    {groupedCategories.length === 0 ? (
                        <EmptyState
                            icon="restaurant_menu"
                            title="Không có món ăn phù hợp"
                            description="Thử xóa từ khóa tìm kiếm để xem lại toàn bộ thực đơn."
                        />
                    ) : (
                        <div className="space-y-8">
                            {groupedCategories.map((group) => (
                                <section key={group.id} id={group.id} className="scroll-mt-36 space-y-3">
                                    <div className="flex items-center justify-between border-b border-outline-variant/40 pb-2">
                                        <h3 className="font-headline-md text-[19px] font-bold text-on-surface">
                                            {group.category}
                                        </h3>
                                        <span className="text-xs font-bold text-on-surface-variant bg-surface-container px-2.5 py-0.5 rounded-full">
                                            {group.foods.length} món
                                        </span>
                                    </div>

                                    <div className="grid grid-cols-1 lg:grid-cols-2 gap-gutter">
                                        {group.foods.map((food) => {
                                            const foodId = food.id || food._id;
                                            const qty = cartItems[foodId] || 0;
                                            const unitPrice = getEffectivePrice(food);
                                            const hasDiscount = unitPrice < Number(food.price);
                                            const outOfStock = food.isAvailable === false || Number(food.stockQuantity ?? 100) <= 0;
                                            const dishOffer = getDishScatteredVoucher({ id: foodId, price: unitPrice }, vouchers);

                                            return (
                                                <div key={foodId} className={`bg-surface-container-lowest p-4 rounded-2xl flex gap-4 shadow-sm hover:shadow-md transition-shadow border border-outline-variant/40 group ${outOfStock ? 'opacity-70' : ''}`}>
                                                    <div
                                                        className="w-24 h-24 md:w-28 md:h-28 rounded-xl overflow-hidden shrink-0 bg-surface-container-low cursor-pointer relative"
                                                        onClick={() => navigate(`/food/${foodId}`)}
                                                    >
                                                        <img className="w-full h-full object-cover group-hover:scale-105 transition-transform duration-300" src={`${url}/images/${food.image}`} alt={food.name} />
                                                        {hasDiscount && (
                                                            <span className="absolute top-1.5 left-1.5 bg-primary text-white text-[10px] font-bold px-1.5 py-0.5 rounded-full">
                                                                -{food.discountPercent}%
                                                            </span>
                                                        )}
                                                    </div>
                                                    <div className="flex flex-col justify-between flex-grow">
                                                        <div>
                                                            <div className="flex justify-between items-start gap-2 mb-1">
                                                                <h4 className="font-bold text-[16px] group-hover:text-primary transition-colors cursor-pointer" onClick={() => navigate(`/food/${foodId}`)}>{food.name}</h4>
                                                                <div className="text-right shrink-0">
                                                                    <span className="text-primary font-bold">${unitPrice.toFixed(2)}</span>
                                                                    {hasDiscount && (
                                                                        <span className="block text-[11px] text-on-surface-variant line-through">${Number(food.price).toFixed(2)}</span>
                                                                    )}
                                                                </div>
                                                            </div>
                                                            <p className="text-on-surface-variant text-[12px] line-clamp-2">{food.description}</p>
                                                            {dishOffer && !outOfStock && (
                                                                <span className="inline-flex items-center gap-1 mt-1.5 text-[11px] font-bold text-amber-800 bg-amber-50 border border-amber-200 px-2 py-0.5 rounded-md">
                                                                    <span className="material-symbols-outlined text-[13px]">confirmation_number</span>
                                                                    {dishOffer.badgeText}
                                                                </span>
                                                            )}
                                                        </div>

                                                        <div className="flex items-center justify-between mt-2">
                                                            {outOfStock ? (
                                                                <Badge variant="error">Hết hàng</Badge>
                                                            ) : (
                                                                <span className="text-[11px] text-on-surface-variant">{food.category}</span>
                                                            )}

                                                            {!outOfStock && (
                                                                qty === 0 ? (
                                                                    <button
                                                                        type="button"
                                                                        onClick={() => addToCart(foodId)}
                                                                        className="w-8 h-8 rounded-full bg-primary text-white flex items-center justify-center hover:opacity-90 transition-opacity shadow-sm"
                                                                    >
                                                                        <span className="material-symbols-outlined text-[18px]">add</span>
                                                                    </button>
                                                                ) : (
                                                                    <div className="flex items-center gap-2 bg-primary-fixed text-on-primary-fixed-variant rounded-full px-2 py-1 shadow-sm">
                                                                        <button type="button" onClick={() => removeFromCart(foodId)} className="w-6 h-6 flex items-center justify-center font-bold text-lg hover:bg-black/5 rounded-full">-</button>
                                                                        <span className="font-bold text-sm min-w-[12px] text-center">{qty}</span>
                                                                        <button type="button" onClick={() => addToCart(foodId)} className="w-6 h-6 flex items-center justify-center font-bold text-lg hover:bg-black/5 rounded-full">+</button>
                                                                    </div>
                                                                )
                                                            )}
                                                        </div>
                                                    </div>
                                                </div>
                                            );
                                        })}
                                    </div>
                                </section>
                            ))}
                        </div>
                    )}
                </div>

                <aside className="w-full md:w-1/3 sticky top-24 bg-surface-container-lowest rounded-2xl shadow-sm border border-outline-variant/40 overflow-hidden">
                    <div className="p-5 bg-surface-container-low border-b border-outline-variant/50">
                        <h3 className="font-bold text-lg text-on-surface">Giỏ hàng của bạn</h3>
                        <p className="text-xs text-on-surface-variant mt-1">Từ: {restaurant.name}</p>
                    </div>

                    <div className="p-5 max-h-[300px] overflow-y-auto space-y-4">
                        {activeCartItems.length === 0 ? (
                            <div className="py-8 text-center text-on-surface-variant">
                                <span className="material-symbols-outlined text-4xl text-outline-variant mb-2">shopping_basket</span>
                                <p className="text-sm">Chưa có món nào trong giỏ hàng</p>
                            </div>
                        ) : (
                            activeCartItems.map((item) => (
                                <div key={item.id || item._id} className="flex justify-between items-center border-b border-outline-variant/20 pb-3 last:border-0 last:pb-0">
                                    <div className="flex-grow">
                                        <h4 className="font-bold text-sm text-on-surface line-clamp-1">{item.name}</h4>
                                        <span className="text-xs text-primary font-bold">${item.effectivePrice.toFixed(2)} x {item.quantity}</span>
                                    </div>
                                    <div className="flex items-center gap-2 bg-surface-container rounded-full px-2 py-0.5">
                                        <button type="button" onClick={() => removeFromCart(item.id || item._id)} className="w-5 h-5 flex items-center justify-center text-sm font-bold text-primary">-</button>
                                        <span className="font-bold text-xs">{item.quantity}</span>
                                        <button type="button" onClick={() => addToCart(item.id || item._id)} className="w-5 h-5 flex items-center justify-center text-sm font-bold text-primary">+</button>
                                    </div>
                                </div>
                            ))
                        )}
                    </div>

                    <div className="p-5 bg-surface-container-lowest border-t border-outline-variant/30 space-y-4">
                        <div className="flex justify-between items-center text-sm font-bold text-on-surface">
                            <span>Tạm tính:</span>
                            <span className="text-primary text-[16px]">${totalAmount.toFixed(2)}</span>
                        </div>
                        <Button
                            disabled={activeCartItems.length === 0}
                            onClick={() => navigate('/order')}
                            className="w-full"
                        >
                            Thanh toán ngay
                        </Button>
                    </div>
                </aside>
            </div>
        </main>
    );
};

export default RestaurantDetails;
