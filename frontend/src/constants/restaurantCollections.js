export const RESTAURANT_COLLECTION_THEMES = {
    breakfast: {
        key: "breakfast",
        title: "Ăn sáng",
        subtitle: "Mở cửa sớm · Phở, bánh mì & điểm tâm nhẹ",
        icon: "bakery_dining",
        badgeClass: "bg-amber-50 text-amber-800 border-amber-200",
        iconBg: "bg-amber-100 text-amber-700",
        activeClass: "border-amber-500 bg-amber-50/90 ring-2 ring-amber-400/40",
    },
    "late-night": {
        key: "late-night",
        title: "Ăn đêm",
        subtitle: "Phục vụ khuya · Món nóng hổi đến tận đêm muộn",
        icon: "nightlife",
        badgeClass: "bg-indigo-50 text-indigo-800 border-indigo-200",
        iconBg: "bg-indigo-100 text-indigo-700",
        activeClass: "border-indigo-500 bg-indigo-50/90 ring-2 ring-indigo-400/40",
    },
    healthy: {
        key: "healthy",
        title: "Healthy",
        subtitle: "Thanh đạm · Salad, món chay & ít calo",
        icon: "eco",
        badgeClass: "bg-emerald-50 text-emerald-800 border-emerald-200",
        iconBg: "bg-emerald-100 text-emerald-700",
        activeClass: "border-emerald-500 bg-emerald-50/90 ring-2 ring-emerald-400/40",
    },
    "fast-food": {
        key: "fast-food",
        title: "Đồ ăn nhanh",
        subtitle: "Tiện lợi · Burger, tacos, sandwich giao nhanh",
        icon: "fastfood",
        badgeClass: "bg-orange-50 text-orange-800 border-orange-200",
        iconBg: "bg-orange-100 text-orange-700",
        activeClass: "border-orange-500 bg-orange-50/90 ring-2 ring-orange-400/40",
    },
};

export const DEFAULT_COLLECTIONS_LIST = Object.values(RESTAURANT_COLLECTION_THEMES);
