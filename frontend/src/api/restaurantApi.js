import axiosClient from "./axiosClient";

export const restaurantApi = {
    list: () => axiosClient.get("/api/restaurant/list"),
    getCollections: () => axiosClient.get("/api/restaurant/collections"),
    getNearby: (params = {}) => axiosClient.get("/api/restaurant/nearby", { params }),
    getById: (id) => axiosClient.get(`/api/restaurant/${id}`),
    getHighlights: (id) => axiosClient.get(`/api/restaurant/${id}/highlights`),
};
