import React from "react";
import { useQuery } from "@tanstack/react-query";
import { restaurantApi } from "../../api/restaurantApi";
import {
    DEFAULT_COLLECTIONS_LIST,
    RESTAURANT_COLLECTION_THEMES,
} from "../../constants/restaurantCollections";

const RestaurantCollections = ({
    selectedCollection = "",
    onSelect,
    compact = false,
}) => {
    const { data: apiCollections = [] } = useQuery({
        queryKey: ["restaurantCollections"],
        queryFn: async () => {
            const res = await restaurantApi.getCollections();
            return res.data?.data || [];
        },
        staleTime: 60 * 1000,
    });

    const collections = (apiCollections.length > 0 ? apiCollections : DEFAULT_COLLECTIONS_LIST).map(
        (item) => {
            const theme = RESTAURANT_COLLECTION_THEMES[item.key] || RESTAURANT_COLLECTION_THEMES.breakfast;
            return {
                ...theme,
                ...item,
                restaurantCount: item.restaurantCount ?? null,
            };
        }
    );

    if (compact) {
        return (
            <div className="mb-6">
                <div className="flex items-center justify-between mb-3">
                    <span className="text-label-md font-bold text-on-surface flex items-center gap-1.5">
                        <span className="material-symbols-outlined text-primary text-[18px]">explore</span>
                        Khám phá theo bộ sưu tập
                    </span>
                </div>
                <div className="grid grid-cols-2 sm:grid-cols-4 gap-3">
                    {collections.map((col) => (
                        <button
                            key={col.key}
                            type="button"
                            onClick={() => onSelect?.(col.key)}
                            className="flex items-center gap-3 p-3 rounded-2xl border border-outline-variant/40 bg-surface-container-lowest hover:border-primary/50 hover:shadow-sm transition-all text-left group"
                        >
                            <div className={`w-10 h-10 rounded-xl flex items-center justify-center shrink-0 ${col.iconBg} group-hover:scale-105 transition-transform`}>
                                <span className="material-symbols-outlined text-[20px]" style={{ fontVariationSettings: "'FILL' 1" }}>
                                    {col.icon}
                                </span>
                            </div>
                            <div className="min-w-0">
                                <div className="font-bold text-sm text-on-surface truncate group-hover:text-primary transition-colors">
                                    {col.title}
                                </div>
                                {col.restaurantCount !== null && (
                                    <div className="text-[11px] text-on-surface-variant">
                                        {col.restaurantCount} nhà hàng
                                    </div>
                                )}
                            </div>
                        </button>
                    ))}
                </div>
            </div>
        );
    }

    return (
        <section className="mb-6">
            <div className="flex items-center justify-between mb-3">
                <h2 className="font-headline-md text-[17px] font-bold text-on-surface flex items-center gap-2">
                    <span className="material-symbols-outlined text-primary text-[20px]">collections_bookmark</span>
                    Bộ sưu tập theo nhu cầu
                </h2>
                {selectedCollection && (
                    <button
                        type="button"
                        onClick={() => onSelect?.("")}
                        className="text-xs font-bold text-primary hover:underline"
                    >
                        Xem tất cả nhà hàng
                    </button>
                )}
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
                {collections.map((col) => {
                    const isActive = selectedCollection === col.key;
                    return (
                        <button
                            key={col.key}
                            type="button"
                            onClick={() => onSelect?.(isActive ? "" : col.key)}
                            className={`flex items-start gap-3.5 p-4 rounded-2xl border text-left transition-all ${
                                isActive
                                    ? col.activeClass
                                    : "bg-surface-container-lowest border-outline-variant/40 hover:border-primary/40 hover:shadow-sm"
                            }`}
                        >
                            <div className={`w-11 h-11 rounded-xl flex items-center justify-center shrink-0 ${col.iconBg}`}>
                                <span className="material-symbols-outlined text-[22px]" style={{ fontVariationSettings: "'FILL' 1" }}>
                                    {col.icon}
                                </span>
                            </div>
                            <div className="min-w-0 flex-1">
                                <div className="flex items-center justify-between gap-2">
                                    <span className="font-bold text-[15px] text-on-surface">{col.title}</span>
                                    {col.restaurantCount !== null && (
                                        <span className={`text-[11px] font-bold px-2 py-0.5 rounded-full border ${col.badgeClass}`}>
                                            {col.restaurantCount}
                                        </span>
                                    )}
                                </div>
                                <p className="text-[12px] text-on-surface-variant mt-1 line-clamp-2">
                                    {col.subtitle}
                                </p>
                            </div>
                        </button>
                    );
                })}
            </div>
        </section>
    );
};

export default RestaurantCollections;
