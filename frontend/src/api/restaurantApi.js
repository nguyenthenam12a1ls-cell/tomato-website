import axiosClient from "./axiosClient";

export const restaurantApi = {
    list: () => axiosClient.get("/api/restaurant/list"),
    getNearby: (params = {}) => axiosClient.get("/api/restaurant/nearby", { params }),
    getById: (id) => axiosClient.get(`/api/restaurant/${id}`),
};
