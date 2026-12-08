import axiosClient from "./axiosClient";

export const foodApi = {
    list: () => axiosClient.get("/api/food/list"),
    searchFoods: (params) => axiosClient.get("/api/food/list", { params }),
    getSuggestions: (q, limit = 8) =>
        axiosClient.get("/api/food/suggestions", { params: { q, limit } }),
    getReviews: (foodId) => axiosClient.get(`/api/review/food/${foodId}`),
    addReview: (data) => axiosClient.post("/api/review/add", data),
    getRecommendations: () => axiosClient.get("/api/recommendations"),
    getTastePreference: () => axiosClient.get("/api/recommendations/preferences"),
    updateTastePreference: (data) => axiosClient.put("/api/recommendations/preferences", data),
    getActiveFlashSales: () => axiosClient.get("/api/flashsale/list"),
    getPublicCategories: () => axiosClient.get("/api/categories", { params: { activeOnly: true } }),
    getPublicBanners: (position = "home_top") =>
        axiosClient.get("/api/banners", { params: { position } }),
    getPublicSettings: () => axiosClient.get("/api/settings/public"),
    getCmsSections: () => axiosClient.get("/api/cms/sections"),
    getCmsPage: (slug) => axiosClient.get(`/api/cms/pages/${slug}`),
    getCmsFaqs: () => axiosClient.get("/api/cms/faqs"),
    askChatbot: (message) => axiosClient.post("/api/chat/ask", { message }),
    submitPublicContact: (data) => axiosClient.post("/api/tickets/contact", data),
    createCustomerTicket: (data) => axiosClient.post("/api/tickets", data),
    listMyTickets: () => axiosClient.get("/api/tickets/my"),
    applyPartner: (formData) => axiosClient.post("/api/restaurant/apply", formData),
    getMyPartnerApplication: () => axiosClient.get("/api/restaurant/my-application"),
};
