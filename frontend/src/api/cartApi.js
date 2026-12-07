import axiosClient from "./axiosClient";

export const cartApi = {
    getCart: () => axiosClient.post("/api/cart/get", {}),
    addToCart: (itemId) => axiosClient.post("/api/cart/add", { itemId }),
    removeFromCart: (itemId) => axiosClient.post("/api/cart/remove", { itemId }),
    getWishlist: () => axiosClient.get("/api/wishlist/my"),
    toggleWishlist: (foodId) => axiosClient.post("/api/wishlist/toggle", { foodId }),
};
