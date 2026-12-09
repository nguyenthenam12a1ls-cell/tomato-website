import axiosClient from "./axiosClient";

export const cartApi = {
    getCart: () => axiosClient.post("/api/cart/get", {}),
    addToCart: (itemId, extra = {}) =>
        axiosClient.post("/api/cart/add", { itemId, ...extra }),
    removeFromCart: (itemId, extra = {}) =>
        axiosClient.post("/api/cart/remove", { itemId, ...extra }),
    getWishlist: () => axiosClient.get("/api/wishlist/my"),
    toggleWishlist: (foodId) => axiosClient.post("/api/wishlist/toggle", { foodId }),
};
