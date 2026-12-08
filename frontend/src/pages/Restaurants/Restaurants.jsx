import React, { useMemo, useState, useEffect } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { toast } from 'react-toastify';
import { useAuth } from '../../Context/AuthContext';
import { restaurantApi } from '../../api/restaurantApi';
import RestaurantCollections from '../../components/RestaurantCollections/RestaurantCollections';
import { RESTAURANT_COLLECTION_THEMES } from '../../constants/restaurantCollections';
import { Badge, Button, EmptyState } from '../../components/ui';

const PROVINCE_OPTIONS = [
    { value: "", label: "Toàn quốc (Tất cả tỉnh/thành)" },
    { value: "TP. Hồ Chí Minh", label: "TP. Hồ Chí Minh" },
    { value: "Hà Nội", label: "Hà Nội" },
    { value: "Đà Nẵng", label: "Đà Nẵng" },
    { value: "Cần Thơ", label: "Cần Thơ" },
];

const RADIUS_OPTIONS = [
    { value: "3", label: "Trong 3 km" },
    { value: "5", label: "Trong 5 km" },
    { value: "10", label: "Trong 10 km" },
    { value: "25", label: "Trong 25 km" },
    { value: "all", label: "Mọi khoảng cách" },
];

const CATEGORY_OPTIONS = ["", "Asian", "European", "Americas", "African", "Oceania", "Salad", "Pure Veg", "Desserts"];
const PAGE_SIZE = 8;

const readSavedLocation = () => {
    try {
        const raw = localStorage.getItem("userLocation");
        return raw ? JSON.parse(raw) : null;
    } catch {
        return null;
    }
};

const Restaurants = () => {
    const navigate = useNavigate();
    const [searchParams, setSearchParams] = useSearchParams();
    const { url } = useAuth();

    const selectedCollection = searchParams.get("collection") || "";
    const [searchTerm, setSearchTerm] = useState("");
    const [selectedProvince, setSelectedProvince] = useState("");
    const [selectedRadius, setSelectedRadius] = useState("10");
    const [selectedCategory, setSelectedCategory] = useState("");
    const [onlyOpen, setOnlyOpen] = useState(false);
    const [sortBy, setSortBy] = useState("default");
    const [page, setPage] = useState(1);
    const [userCoords, setUserCoords] = useState(readSavedLocation);
    const [locating, setLocating] = useState(false);

    const handleSelectCollection = (collectionKey) => {
        const next = new URLSearchParams(searchParams);
        if (collectionKey) next.set("collection", collectionKey);
        else next.delete("collection");
        setSearchParams(next, { replace: true });
    };

    const { data: nearbyResult, isLoading } = useQuery({
        queryKey: ['restaurantsNearby', userCoords?.lat, userCoords?.lng, selectedRadius, selectedProvince, selectedCollection],
        queryFn: async () => {
            const params = {};
            if (userCoords?.lat && userCoords?.lng) {
                params.lat = userCoords.lat;
                params.lng = userCoords.lng;
                params.radius = selectedRadius;
            }
            if (selectedProvince) {
                params.province = selectedProvince;
            }
            if (selectedCollection) {
                params.collection = selectedCollection;
            }
            const res = await restaurantApi.getNearby(params);
            return res.data.data;
        }
    });

    const handleDetectLocation = () => {
        if (!navigator.geolocation) {
            toast.error("Trình duyệt của bạn không hỗ trợ định vị GPS");
            return;
        }
        setLocating(true);
        navigator.geolocation.getCurrentPosition(
            (position) => {
                const coords = {
                    lat: Number(position.coords.latitude.toFixed(6)),
                    lng: Number(position.coords.longitude.toFixed(6)),
                };
                setUserCoords(coords);
                localStorage.setItem("userLocation", JSON.stringify(coords));
                setLocating(false);
                toast.success("Đã cập nhật vị trí GPS của bạn!");
            },
            (err) => {
                setLocating(false);
                if (err.code === 1) {
                    toast.warning("Bạn đã từ chối quyền vị trí. Hãy chọn Tỉnh/Thành phố để lọc quán.");
                } else {
                    toast.error("Không thể xác định vị trí lúc này.");
                }
            },
            { enableHighAccuracy: true, timeout: 8000 }
        );
    };

    const handleClearLocation = () => {
        setUserCoords(null);
        localStorage.removeItem("userLocation");
    };

    useEffect(() => {
        setPage(1);
    }, [searchTerm, selectedProvince, selectedRadius, selectedCategory, selectedCollection, onlyOpen, sortBy]);

    const filteredRestaurants = useMemo(() => {
        const rawList = nearbyResult?.restaurants || [];
        const q = searchTerm.trim().toLowerCase();

        const filtered = rawList.filter((r) => {
            const matchesSearch =
                !q ||
                r.name.toLowerCase().includes(q) ||
                (r.province && r.province.toLowerCase().includes(q)) ||
                (r.district && r.district.toLowerCase().includes(q)) ||
                (r.tags && r.tags.some((tag) => tag.toLowerCase().includes(q)));

            const matchesCategory =
                !selectedCategory ||
                (r.categoryMapping && r.categoryMapping.toLowerCase().includes(selectedCategory.toLowerCase())) ||
                (r.tags && r.tags.some((t) => t.toLowerCase() === selectedCategory.toLowerCase()));

            const matchesOpen = !onlyOpen || r.isOpen !== false;
            return matchesSearch && matchesCategory && matchesOpen;
        });

        if (sortBy === "rating") {
            return [...filtered].sort((a, b) => Number(b.rating || 0) - Number(a.rating || 0));
        }
        if (sortBy === "name") {
            return [...filtered].sort((a, b) => a.name.localeCompare(b.name, 'vi'));
        }
        return filtered;
    }, [nearbyResult, searchTerm, selectedCategory, onlyOpen, sortBy]);

    const totalPages = Math.max(1, Math.ceil(filteredRestaurants.length / PAGE_SIZE));
    const paginatedRestaurants = filteredRestaurants.slice((page - 1) * PAGE_SIZE, page * PAGE_SIZE);

    const getImageUrl = (imageName) => {
        if (!imageName) return "";
        if (imageName.startsWith("http")) return imageName;
        return url + "/images/" + imageName;
    };

    return (
        <main className="pt-28 pb-16 min-h-screen bg-background">
            <div className="max-w-container-max mx-auto px-4 md:px-margin-desktop">

                <div className="flex flex-col gap-4 mb-8">
                    <div className="flex flex-col md:flex-row md:items-end justify-between gap-4">
                        <div>
                            <h1 className="font-headline-lg text-[28px] md:text-headline-lg text-on-surface font-bold mb-2">
                                Hệ thống Nhà hàng Toàn quốc
                            </h1>
                            <p className="text-body-md text-on-surface-variant">
                                Tìm quán ngon theo tỉnh/thành hoặc bật GPS để xem quán gần bạn nhất.
                            </p>
                        </div>

                        <div className="relative w-full md:w-80">
                            <span className="material-symbols-outlined absolute left-3 top-1/2 -translate-y-1/2 text-on-surface-variant">search</span>
                            <input
                                className="bg-surface-container-lowest text-on-surface pl-10 pr-4 py-2.5 rounded-xl border border-outline-variant focus:outline-none focus:border-primary w-full text-sm"
                                placeholder="Tìm tên quán, quận, món..."
                                type="text"
                                value={searchTerm}
                                onChange={(e) => setSearchTerm(e.target.value)}
                            />
                        </div>
                    </div>

                    <RestaurantCollections
                        selectedCollection={selectedCollection}
                        onSelect={handleSelectCollection}
                    />

                    {selectedCollection && RESTAURANT_COLLECTION_THEMES[selectedCollection] && (
                        <div className="flex items-center justify-between gap-3 rounded-xl px-4 py-2.5 bg-primary/5 border border-primary/20 text-sm">
                            <span className="text-on-surface">
                                Đang lọc theo bộ sưu tập:{" "}
                                <strong className="text-primary">
                                    {RESTAURANT_COLLECTION_THEMES[selectedCollection].title}
                                </strong>{" "}
                                ({filteredRestaurants.length} nhà hàng)
                            </span>
                            <button
                                type="button"
                                onClick={() => handleSelectCollection("")}
                                className="text-xs font-bold text-primary hover:underline"
                            >
                                Bỏ lọc ×
                            </button>
                        </div>
                    )}

                    <div className="bg-surface-container-lowest border border-outline-variant/40 rounded-2xl p-4 flex flex-wrap items-center gap-3 shadow-sm">
                        <Button
                            onClick={handleDetectLocation}
                            loading={locating}
                            size="md"
                        >
                            <span className="material-symbols-outlined text-[18px]" style={{ fontVariationSettings: "'FILL' 1" }}>
                                my_location
                            </span>
                            {locating ? "Đang định vị..." : userCoords ? "Cập nhật vị trí GPS" : "Tìm quanh tôi (GPS)"}
                        </Button>

                        {userCoords && (
                            <Button
                                variant="secondary"
                                size="sm"
                                onClick={handleClearLocation}
                            >
                                Tắt GPS ({userCoords.lat.toFixed(2)}, {userCoords.lng.toFixed(2)}) ×
                            </Button>
                        )}

                        <select
                            value={selectedProvince}
                            onChange={(e) => setSelectedProvince(e.target.value)}
                            className="bg-surface-container-lowest border border-outline-variant rounded-xl px-4 py-2.5 text-sm font-medium text-on-surface focus:outline-none focus:border-primary"
                        >
                            {PROVINCE_OPTIONS.map((opt) => (
                                <option key={opt.value} value={opt.value}>{opt.label}</option>
                            ))}
                        </select>

                        {userCoords && (
                            <select
                                value={selectedRadius}
                                onChange={(e) => setSelectedRadius(e.target.value)}
                                className="bg-surface-container-lowest border border-outline-variant rounded-xl px-4 py-2.5 text-sm font-medium text-on-surface focus:outline-none focus:border-primary"
                            >
                                {RADIUS_OPTIONS.map((opt) => (
                                    <option key={opt.value} value={opt.value}>{opt.label}</option>
                                ))}
                            </select>
                        )}

                        <select
                            value={selectedCategory}
                            onChange={(e) => setSelectedCategory(e.target.value)}
                            className="bg-surface-container-lowest border border-outline-variant rounded-xl px-4 py-2.5 text-sm font-medium text-on-surface focus:outline-none focus:border-primary"
                        >
                            <option value="">Tất cả danh mục</option>
                            {CATEGORY_OPTIONS.filter(Boolean).map((cat) => (
                                <option key={cat} value={cat}>{cat}</option>
                            ))}
                        </select>

                        <select
                            value={sortBy}
                            onChange={(e) => setSortBy(e.target.value)}
                            className="bg-surface-container-lowest border border-outline-variant rounded-xl px-4 py-2.5 text-sm font-medium text-on-surface focus:outline-none focus:border-primary"
                        >
                            <option value="default">{userCoords ? "Gần nhất trước" : "Mới nhất"}</option>
                            <option value="rating">Đánh giá cao nhất</option>
                            <option value="name">Tên A → Z</option>
                        </select>

                        <label className="inline-flex items-center gap-2 text-sm font-medium text-on-surface cursor-pointer ml-auto">
                            <input
                                type="checkbox"
                                checked={onlyOpen}
                                onChange={(e) => setOnlyOpen(e.target.checked)}
                                className="w-4 h-4 accent-primary rounded"
                            />
                            Đang mở cửa
                        </label>
                    </div>

                    {userCoords && nearbyResult && (
                        <div
                            className={`rounded-xl px-4 py-3 text-sm font-medium flex items-center gap-2 border ${
                                nearbyResult.fallbackToAll
                                    ? "bg-amber-50 text-amber-900 border-amber-200"
                                    : "bg-emerald-50 text-emerald-800 border-emerald-200"
                            }`}
                        >
                            <span className="material-symbols-outlined text-[20px]">
                                {nearbyResult.fallbackToAll ? "info" : "check_circle"}
                            </span>
                            {nearbyResult.fallbackToAll ? (
                                <span>
                                    Không có nhà hàng đối tác nào trong bán kính <strong>{nearbyResult.appliedRadiusKm} km</strong> quanh bạn. Đang hiển thị các nhà hàng trên toàn quốc (xếp gần bạn nhất trước).
                                </span>
                            ) : (
                                <span>
                                    Tìm thấy <strong>{nearbyResult.nearbyCount}</strong> nhà hàng {nearbyResult.appliedRadiusKm ? `trong bán kính ${nearbyResult.appliedRadiusKm} km` : "trên toàn quốc"} quanh vị trí của bạn.
                                </span>
                            )}
                        </div>
                    )}
                </div>

                {isLoading ? (
                    <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-6">
                        {[1, 2, 3, 4].map((n) => (
                            <div key={n} className="bg-surface-container-lowest rounded-2xl overflow-hidden shadow-sm border border-outline-variant/30 h-[320px] animate-pulse">
                                <div className="h-36 bg-surface-container-high"></div>
                                <div className="p-4 flex flex-col gap-3">
                                    <div className="h-6 bg-surface-container-high rounded-md w-3/4"></div>
                                    <div className="h-4 bg-surface-container-high rounded-md w-full"></div>
                                    <div className="h-4 bg-surface-container-high rounded-md w-1/2"></div>
                                </div>
                            </div>
                        ))}
                    </div>
                ) : paginatedRestaurants.length === 0 ? (
                    <EmptyState
                        icon="storefront"
                        title="Không tìm thấy nhà hàng nào"
                        description="Thử thay đổi tỉnh/thành phố, bán kính hoặc từ khóa tìm kiếm."
                    />
                ) : (
                    <>
                        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-6">
                            {paginatedRestaurants.map((rest) => (
                                <div
                                    key={rest.id}
                                    onClick={() => navigate(`/restaurant/${rest.id}`)}
                                    className="bg-surface-container-lowest rounded-2xl overflow-hidden shadow-sm card-hover group cursor-pointer border border-outline-variant/40 flex flex-col"
                                >
                                    <div className="h-36 relative overflow-hidden bg-surface-container">
                                        <img className="w-full h-full object-cover group-hover:scale-105 transition-transform duration-500" src={getImageUrl(rest.image)} alt={rest.name} />
                                        <div className="absolute top-3 right-3">
                                            {rest.isOpen !== false ? (
                                                <Badge variant="success">Mở cửa</Badge>
                                            ) : (
                                                <Badge variant="error">Đóng cửa</Badge>
                                            )}
                                        </div>
                                        {rest.distanceKm !== null && rest.distanceKm !== undefined && (
                                            <div className="absolute top-3 left-3">
                                                <Badge variant={rest.isNearby ? "success" : "neutral"}>
                                                    {rest.isNearby ? `Gần bạn · ${rest.distanceKm} km` : `${rest.distanceKm} km`}
                                                </Badge>
                                            </div>
                                        )}
                                        <div className="absolute -bottom-6 left-4 w-14 h-14 rounded-full border-4 border-surface-container-lowest shadow-md bg-white overflow-hidden z-10">
                                            <img className="w-full h-full object-cover" src={getImageUrl(rest.logo)} alt="Logo" />
                                        </div>
                                    </div>
                                    <div className="pt-8 p-4 flex-grow flex flex-col">
                                        <h3 className="text-label-md font-headline-md mb-1 line-clamp-1 text-[16px] font-bold group-hover:text-primary transition-colors">{rest.name}</h3>
                                        <p className="text-on-surface-variant font-body-sm text-[12px] mb-1 line-clamp-1">
                                            {[rest.district, rest.province].filter(Boolean).join(", ") || rest.address}
                                        </p>
                                        <p className="text-on-surface-variant font-body-sm text-[12px] mb-3 line-clamp-2">{rest.description}</p>
                                        <div className="flex items-center gap-4 text-on-surface-variant text-label-sm mb-3">
                                            <span className="flex items-center gap-1">
                                                <span className="material-symbols-outlined text-[16px] text-yellow-500" style={{ fontVariationSettings: "'FILL' 1" }}>star</span>
                                                <span className="font-bold text-on-surface">{rest.rating || "5.0"}</span>
                                            </span>
                                            <span className="flex items-center gap-1 text-[12px]">
                                                <span className="material-symbols-outlined text-[16px]">schedule</span>
                                                {rest.estimatedDeliveryTime || rest.deliveryTime || "30-45'"}
                                            </span>
                                        </div>
                                        <div className="flex flex-wrap gap-2 mt-auto">
                                            {rest.tags && rest.tags.map((tag, idx) => (
                                                <Badge key={idx} variant="neutral">{tag}</Badge>
                                            ))}
                                        </div>
                                    </div>
                                </div>
                            ))}
                        </div>

                        {totalPages > 1 && (
                            <div className="flex items-center justify-center gap-3 mt-8">
                                <Button variant="outline" size="sm" disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>
                                    ← Trước
                                </Button>
                                <span className="text-label-md text-on-surface-variant">
                                    Trang <strong className="text-on-surface">{page}</strong> / {totalPages}
                                </span>
                                <Button variant="outline" size="sm" disabled={page >= totalPages} onClick={() => setPage((p) => p + 1)}>
                                    Sau →
                                </Button>
                            </div>
                        )}
                    </>
                )}
            </div>
        </main>
    );
};

export default Restaurants;
