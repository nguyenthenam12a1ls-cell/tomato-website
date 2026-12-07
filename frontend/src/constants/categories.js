export const CATEGORY_EMOJIS = {
    "Asian": "🥢",
    "European": "🍝",
    "Americas": "🌮",
    "African": "🌍",
    "Oceania": "🥩",
    "Salad": "🥗",
    "Pure Veg": "🥦",
    "Desserts": "🍰",
    "Rolls": "🥖",
    "Deserts": "🍰",
    "Sandwich": "🥪",
    "Cake": "🎂",
    "Pasta": "🍝",
    "Noodles": "🍜",
};

export const FALLBACK_CATEGORIES = [
    { name: "Asian", slug: "asian", description: "Tinh hoa ẩm thực Châu Á" },
    { name: "European", slug: "european", description: "Ẩm thực cổ điển Châu Âu" },
    { name: "Americas", slug: "americas", description: "Hương vị phóng khoáng Châu Mỹ" },
    { name: "African", slug: "african", description: "Gia vị đặc trưng Châu Phi" },
    { name: "Oceania", slug: "oceania", description: "Đặc sản Úc & New Zealand" },
    { name: "Salad", slug: "salad", description: "Salad & gỏi tươi thanh mát" },
    { name: "Pure Veg", slug: "pure-veg", description: "Món chay quốc tế 100% thực vật" },
    { name: "Desserts", slug: "desserts", description: "Bánh ngọt & tráng miệng 5 châu" },
];

export const getCategoryEmoji = (name) => CATEGORY_EMOJIS[name] || "🍽️";

export const toCategorySlug = (category) =>
    category?.slug || encodeURIComponent(String(category?.name || "").toLowerCase());
