import React, { useContext, useMemo, useState } from "react";
import { useNavigate } from "react-router-dom";
import { Badge } from "../ui";
import { CartContext } from "../../Context/CartContext";
import { getDishScatteredVoucher } from "../../utils/promoOffers";

const TABS = [
    { key: "all", label: "Tổng hợp nổi bật", icon: "local_fire_department" },
    { key: "bestSellers", label: "Bán chạy", icon: "trending_up" },
    { key: "topRated", label: "Đánh giá cao", icon: "star" },
    { key: "featured", label: "Nổi bật của quán", icon: "auto_awesome" },
];

const PopularDishes = ({
    highlights,
    isLoading,
    url,
    cartItems,
    addToCart,
    removeFromCart,
    getEffectivePrice,
}) => {
    const navigate = useNavigate();
    const { vouchers } = useContext(CartContext);
    const [activeTab, setActiveTab] = useState("all");

    const bestSellers = useMemo(() => highlights?.bestSellers || [], [highlights?.bestSellers]);
    const topRated = useMemo(() => highlights?.topRated || [], [highlights?.topRated]);
    const featured = useMemo(() => highlights?.featured || [], [highlights?.featured]);

    const combinedDishes = useMemo(() => {
        const seen = new Set();
        const merged = [];
        for (const item of [...bestSellers, ...topRated, ...featured]) {
            const id = item.food?.id;
            if (!id || seen.has(id)) continue;
            seen.add(id);
            merged.push(item);
            if (merged.length >= 4) break;
        }
        return merged;
    }, [bestSellers, topRated, featured]);

    const visibleDishes = useMemo(() => {
        if (activeTab === "bestSellers") return bestSellers;
        if (activeTab === "topRated") return topRated;
        if (activeTab === "featured") return featured;
        return combinedDishes;
    }, [activeTab, bestSellers, topRated, featured, combinedDishes]);

    const availableTabs = useMemo(() => {
        return TABS.filter((tab) => {
            if (tab.key === "all") return combinedDishes.length > 0;
            return (highlights?.[tab.key] || []).length > 0;
        });
    }, [highlights, combinedDishes.length]);

    if (isLoading) {
        return (
            <section id="section-popular" className="scroll-mt-36 space-y-3">
                <div className="h-6 w-48 bg-surface-container-high rounded animate-pulse" />
                <div className="grid grid-cols-1 lg:grid-cols-2 gap-4">
                    {[1, 2].map((i) => (
                        <div key={i} className="h-28 rounded-2xl bg-surface-container-low animate-pulse" />
                    ))}
                </div>
            </section>
        );
    }

    if (combinedDishes.length === 0) {
        return null;
    }

    return (
        <section id="section-popular" className="scroll-mt-36 space-y-4">
            <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
                <h2 className="font-headline-md text-[20px] font-bold text-on-surface flex items-center gap-2">
                    <span className="material-symbols-outlined text-primary" style={{ fontVariationSettings: "'FILL' 1" }}>
                        local_fire_department
                    </span>
                    Món phổ biến & Nổi bật
                </h2>

                {availableTabs.length > 1 && (
                    <div className="flex gap-1.5 overflow-x-auto pb-1 hide-scrollbar">
                        {availableTabs.map((tab) => {
                            const active = activeTab === tab.key;
                            return (
                                <button
                                    key={tab.key}
                                    type="button"
                                    onClick={() => setActiveTab(tab.key)}
                                    className={`inline-flex items-center gap-1 px-3 py-1.5 rounded-full text-xs font-bold whitespace-nowrap border transition-colors ${
                                        active
                                            ? "bg-primary/10 text-primary border-primary/40"
                                            : "bg-surface-container-lowest text-on-surface-variant border-outline-variant/60 hover:bg-surface-container-low"
                                    }`}
                                >
                                    <span className="material-symbols-outlined text-[15px]">{tab.icon}</span>
                                    {tab.label}
                                </button>
                            );
                        })}
                    </div>
                )}
            </div>

            <div className="grid grid-cols-1 lg:grid-cols-2 gap-4">
                {visibleDishes.map((entry) => {
                    const food = entry.food;
                    const foodId = food.id;
                    const qty = cartItems[foodId] || 0;
                    const unitPrice = getEffectivePrice(food);
                    const hasDiscount = unitPrice < Number(food.price);
                    const dishOffer = getDishScatteredVoucher({ id: foodId, price: unitPrice }, vouchers);

                    return (
                        <div
                            key={`${activeTab}-${foodId}`}
                            className="bg-surface-container-lowest p-3.5 rounded-2xl flex gap-3.5 shadow-sm hover:shadow-md transition-all border border-primary/20 group relative"
                        >
                            <div
                                className="w-24 h-24 rounded-xl overflow-hidden shrink-0 bg-surface-container-low cursor-pointer relative"
                                onClick={() => navigate(`/food/${foodId}`)}
                            >
                                <img
                                    className="w-full h-full object-cover group-hover:scale-105 transition-transform duration-300"
                                    src={`${url}/images/${food.image}`}
                                    alt={food.name}
                                    loading="lazy"
                                />
                                {hasDiscount && (
                                    <span className="absolute top-1.5 left-1.5 bg-primary text-white text-[10px] font-bold px-1.5 py-0.5 rounded-full">
                                        -{food.discountPercent}%
                                    </span>
                                )}
                            </div>

                            <div className="flex flex-col justify-between flex-grow min-w-0">
                                <div>
                                    <div className="flex items-center gap-1.5 mb-1 flex-wrap">
                                        <Badge variant="warning">{entry.highlightTag}</Badge>
                                        {entry.reviewCount > 0 && (
                                            <span className="inline-flex items-center gap-0.5 text-[11px] font-bold text-amber-700 bg-amber-50 px-1.5 py-0.5 rounded-full">
                                                <span className="material-symbols-outlined text-[13px]" style={{ fontVariationSettings: "'FILL' 1" }}>
                                                    star
                                                </span>
                                                {entry.averageRating.toFixed(1)} ({entry.reviewCount})
                                            </span>
                                        )}
                                        {entry.soldCount > 0 && (
                                            <span className="text-[11px] text-on-surface-variant font-medium">
                                                Đã bán {entry.soldCount}
                                            </span>
                                        )}
                                        {dishOffer && (
                                            <span className="inline-flex items-center gap-0.5 text-[10px] font-bold text-primary bg-primary/10 px-1.5 py-0.5 rounded-full">
                                                🎟️ {dishOffer.code} ({dishOffer.discountText})
                                            </span>
                                        )}
                                    </div>
                                    <h3
                                        className="font-bold text-[15px] text-on-surface line-clamp-1 group-hover:text-primary transition-colors cursor-pointer"
                                        onClick={() => navigate(`/food/${foodId}`)}
                                    >
                                        {food.name}
                                    </h3>
                                </div>

                                <div className="flex items-center justify-between mt-2">
                                    <div className="flex items-baseline gap-1.5">
                                        <span className="text-primary font-bold text-[15px]">
                                            ${unitPrice.toFixed(2)}
                                        </span>
                                        {hasDiscount && (
                                            <span className="text-[11px] text-on-surface-variant line-through">
                                                ${Number(food.price).toFixed(2)}
                                            </span>
                                        )}
                                    </div>

                                    {qty === 0 ? (
                                        <button
                                            type="button"
                                            onClick={() => addToCart(foodId)}
                                            className="w-8 h-8 rounded-full bg-primary text-white flex items-center justify-center hover:opacity-90 transition-opacity shadow-sm"
                                            aria-label={`Thêm ${food.name}`}
                                        >
                                            <span className="material-symbols-outlined text-[18px]">add</span>
                                        </button>
                                    ) : (
                                        <div className="flex items-center gap-2 bg-primary-fixed text-on-primary-fixed-variant rounded-full px-2 py-0.5 shadow-sm">
                                            <button
                                                type="button"
                                                onClick={() => removeFromCart(foodId)}
                                                className="w-6 h-6 flex items-center justify-center font-bold text-base hover:bg-black/5 rounded-full"
                                            >
                                                -
                                            </button>
                                            <span className="font-bold text-xs min-w-[12px] text-center">{qty}</span>
                                            <button
                                                type="button"
                                                onClick={() => addToCart(foodId)}
                                                className="w-6 h-6 flex items-center justify-center font-bold text-base hover:bg-black/5 rounded-full"
                                            >
                                                +
                                            </button>
                                        </div>
                                    )}
                                </div>
                            </div>
                        </div>
                    );
                })}
            </div>
        </section>
    );
};

export default PopularDishes;
