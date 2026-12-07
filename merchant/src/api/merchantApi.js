import axiosClient from "./axiosClient";

export const merchantApi = {
    login: (data) => axiosClient.post("/api/user/login", data),

    getRestaurantProfile: (token) =>
        axiosClient.get(
            "/api/merchant/restaurant",
            token ? { headers: { token } } : undefined
        ),
    updateRestaurantProfile: (formData) =>
        axiosClient.put("/api/merchant/restaurant", formData),

    listFoods: () => axiosClient.get("/api/merchant/foods"),
    createFood: (formData) => axiosClient.post("/api/merchant/foods", formData),
    updateFood: (id, formData) => axiosClient.put(`/api/merchant/foods/${id}`, formData),
    updateInventory: (id, data) =>
        axiosClient.patch(`/api/merchant/foods/${id}/inventory`, data),
    deleteFood: (id) => axiosClient.delete(`/api/merchant/foods/${id}`),

    listOrders: (params = {}) => axiosClient.get("/api/merchant/orders", { params }),
    updateOrderStatus: (id, status) =>
        axiosClient.patch(`/api/merchant/orders/${id}/status`, { status }),

    getAnalytics: (year) =>
        axiosClient.get("/api/merchant/analytics", { params: { year } }),
    listReviews: (params = {}) => axiosClient.get("/api/merchant/reviews", { params }),
    listCategories: () => axiosClient.get("/api/categories"),
};
