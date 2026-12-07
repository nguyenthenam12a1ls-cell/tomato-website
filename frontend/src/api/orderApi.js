import axiosClient from "./axiosClient";

export const orderApi = {
    placeOrder: (orderData) => axiosClient.post("/api/order/place", orderData),
    verifyOrder: (payload) => axiosClient.post("/api/order/verify", payload),
    getUserOrders: (status = null) => axiosClient.post("/api/order/userorders", { status }),
    cancelOrder: (orderId) => axiosClient.post(`/api/order/${orderId}/cancel`, {}),
};
