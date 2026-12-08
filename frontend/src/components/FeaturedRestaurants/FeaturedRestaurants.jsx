import React from 'react';
import { useNavigate } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { useAuth } from '../../Context/AuthContext';
import { restaurantApi } from '../../api/restaurantApi';
import RestaurantCollections from '../RestaurantCollections/RestaurantCollections';

const readSavedLocation = () => {
    try {
        const raw = localStorage.getItem("userLocation");
        return raw ? JSON.parse(raw) : null;
    } catch {
        return null;
    }
};

const FeaturedRestaurants = () => {
    const navigate = useNavigate();
    const { url } = useAuth();
    const savedCoords = readSavedLocation();

    const { data: restaurants = [], isLoading } = useQuery({
        queryKey: ['featuredRestaurants', savedCoords?.lat, savedCoords?.lng],
        queryFn: async () => {
            if (savedCoords?.lat && savedCoords?.lng) {
                const res = await restaurantApi.getNearby({
                    lat: savedCoords.lat,
                    lng: savedCoords.lng,
                    radius: "all",
                });
                return res.data.data?.restaurants || [];
            }
            const res = await restaurantApi.list();
            return res.data.data || [];
        }
    });

    const featuredList = restaurants.slice(0, 4);

    const getImageUrl = (imageName) => {
        if (!imageName) return "";
        if (imageName.startsWith("http")) return imageName;
        return url + "/images/" + imageName;
    };

    return (
        <section className="max-w-container-max mx-auto px-4 md:px-margin-desktop py-stack-lg mt-4">
            <div className="flex justify-between items-end mb-6">
                <div>
                    <h2 className="text-headline-md font-headline-md font-bold">
                        {savedCoords ? "Nhà hàng gần bạn" : "Nhà hàng được yêu thích"}
                    </h2>
                    {savedCoords && (
                        <p className="text-xs text-on-surface-variant mt-1">Đã sắp xếp theo khoảng cách từ vị trí GPS của bạn</p>
                    )}
                </div>
                <button onClick={() => navigate('/restaurants')} className="text-primary hover:underline text-label-md font-bold">Xem tất cả</button>
            </div>

            <RestaurantCollections
                compact
                onSelect={(key) => navigate(`/restaurants?collection=${encodeURIComponent(key)}`)}
            />

            <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-4 gap-4 md:gap-gutter">
                {isLoading ? (
                    [1, 2, 3, 4].map((n) => (
                        <div key={n} className="bg-white rounded-2xl h-[300px] border border-outline-variant/30 animate-pulse">
                            <div className="h-36 bg-gray-200 rounded-t-2xl"></div>
                            <div className="p-4 space-y-3">
                                <div className="h-5 bg-gray-200 rounded w-3/4"></div>
                                <div className="h-4 bg-gray-200 rounded w-1/2"></div>
                            </div>
                        </div>
                    ))
                ) : (
                    featuredList.map((rest) => (
                        <div
                            key={rest.id}
                            onClick={() => navigate(`/restaurant/${rest.id}`)}
                            className="bg-surface rounded-2xl overflow-hidden shadow-md card-hover group cursor-pointer border border-outline-variant/30 flex flex-col"
                        >
                            <div className="h-36 relative overflow-hidden">
                                <img className="w-full h-full object-cover group-hover:scale-105 transition-transform duration-500" src={getImageUrl(rest.image)} alt={rest.name} loading="lazy" decoding="async" />
                                {rest.isOpen && <div className="absolute top-3 right-3 bg-green-500/95 text-white px-2 py-1 rounded-lg text-label-sm font-bold shadow-sm">Mở cửa</div>}
                                {rest.distanceKm !== null && rest.distanceKm !== undefined ? (
                                    <div className="absolute top-3 left-3 bg-black/65 text-white px-2 py-1 rounded-lg text-[11px] font-bold shadow-sm">
                                        {rest.distanceKm} km
                                    </div>
                                ) : rest.province ? (
                                    <div className="absolute top-3 left-3 bg-black/65 text-white px-2 py-1 rounded-lg text-[11px] font-bold shadow-sm">
                                        {rest.province}
                                    </div>
                                ) : null}
                                <div className="absolute -bottom-6 left-4 w-14 h-14 rounded-full border-4 border-surface shadow-md bg-white overflow-hidden z-10">
                                    <img className="w-full h-full object-cover" src={getImageUrl(rest.logo)} alt="Logo" loading="lazy" />
                                </div>
                            </div>
                            <div className="pt-8 p-4 flex-grow flex flex-col">
                                <h3 className="text-label-md font-headline-md mb-1 line-clamp-1 text-[16px] font-bold">{rest.name}</h3>
                                {rest.province && (
                                    <p className="text-on-surface-variant text-xs mb-2 line-clamp-1">
                                        {[rest.district, rest.province].filter(Boolean).join(", ")}
                                    </p>
                                )}
                                <div className="flex items-center gap-4 text-on-surface-variant text-label-sm mb-3">
                                    <span className="flex items-center gap-1">
                                        <span className="material-symbols-outlined text-[16px] text-yellow-500" style={{ fontVariationSettings: "'FILL' 1" }}>star</span>
                                        <span className="font-bold text-on-surface">{rest.rating || "5.0"}</span>
                                    </span>
                                    <span className="flex items-center gap-1">
                                        <span className="material-symbols-outlined text-[16px]">schedule</span>
                                        {rest.estimatedDeliveryTime || rest.deliveryTime || "30-45'"}
                                    </span>
                                </div>
                                <div className="flex flex-wrap gap-2 mt-auto">
                                    {rest.tags && rest.tags.map((tag, idx) => (
                                        <span key={idx} className="bg-surface-container-low text-on-surface px-2 py-1 rounded-lg text-label-sm border border-outline-variant/20">{tag}</span>
                                    ))}
                                </div>
                            </div>
                        </div>
                    ))
                )}
            </div>
        </section>
    );
};

export default FeaturedRestaurants;
