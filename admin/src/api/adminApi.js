import axiosClient from "./axiosClient";

export const adminApi = {
    // Auth
    login: (data) => axiosClient.post("/api/user/login", data),
    getAdminData: (token) =>
        axiosClient.post("/api/user/getadmin", {}, token ? { headers: { token } } : undefined),

    // Dashboard & Analytics
    getStats: () =>
        axiosClient.get("/api/order/admin/stats", { headers: { "Cache-Control": "no-cache" } }),
    getRecentOrders: () =>
        axiosClient.get("/api/order/recent", { headers: { "Cache-Control": "no-cache" } }),
    getMonthlyRevenue: (year) =>
        axiosClient.get(`/api/order/admin/revenue/monthly?year=${year}`, {
            headers: { "Cache-Control": "no-cache" },
        }),

    // Orders & Payments
    listOrders: (params = {}) => axiosClient.get("/api/admin/orders", { params }),
    updateOrderStatus: (orderId, status) =>
        axiosClient.post("/api/order/status", { orderId, status }),
    updateOrderPaymentStatus: (orderId, paymentStatus) =>
        axiosClient.patch(`/api/admin/orders/${orderId}/payment-status`, { paymentStatus }),
    refundOrder: (orderId, data) => axiosClient.post(`/api/admin/orders/${orderId}/refund`, data),
    listPayments: (params = {}) => axiosClient.get("/api/admin/payments", { params }),

    // Foods & Categories
    listFoods: () => axiosClient.get("/api/food/list"),
    getFoodById: (foodId) => axiosClient.get(`/api/food/get/${foodId}`),
    addFood: (formData) => axiosClient.post("/api/food/add", formData),
    updateFood: (formData) => axiosClient.post("/api/food/update", formData),
    removeFood: (id) => axiosClient.post("/api/food/remove", { id }),

    listCategories: () => axiosClient.get("/api/categories"),
    seedCategories: () => axiosClient.post("/api/categories/seed"),
    createCategory: (data) => axiosClient.post("/api/categories", data),
    updateCategory: (id, data) => axiosClient.put(`/api/categories/${id}`, data),
    deleteCategory: (id) => axiosClient.delete(`/api/categories/${id}`),

    // Restaurants & Merchant Ownership & Partner Approval
    listRestaurants: () => axiosClient.get("/api/admin/restaurants"),
    listPartnersByApproval: (approvalStatus = "") =>
        axiosClient.get("/api/admin/restaurants", { params: { approvalStatus } }),
    reviewPartnerApproval: (restaurantId, data) =>
        axiosClient.patch(`/api/admin/restaurants/${restaurantId}/approval`, data),
    addRestaurant: (formData) => axiosClient.post("/api/restaurant/add", formData),
    updateRestaurant: (formData) => axiosClient.post("/api/restaurant/update", formData),
    removeRestaurant: (id) => axiosClient.post("/api/restaurant/remove", { id }),
    assignRestaurantOwner: (restaurantId, ownerId) =>
        axiosClient.post(`/api/admin/restaurants/${restaurantId}/assign-owner`, { ownerId }),

    // Users & Merchants
    listUsers: (params = {}) => axiosClient.get("/api/admin/users", { params }),
    updateUserRole: (id, role) => axiosClient.patch(`/api/admin/users/${id}/role`, { role }),
    updateUserStatus: (id, status) => axiosClient.patch(`/api/admin/users/${id}/status`, { status }),

    // Vouchers
    listVouchers: () => axiosClient.get("/api/voucher/admin/list"),
    addVoucher: (data) => axiosClient.post("/api/voucher/add", data),
    updateVoucher: (id, data) => axiosClient.put(`/api/voucher/${id}`, data),
    toggleVoucher: (id) => axiosClient.patch(`/api/voucher/${id}/toggle`),
    deleteVoucher: (id) => axiosClient.delete(`/api/voucher/${id}`),

    // Flash Sales
    listFlashSales: () => axiosClient.get("/api/flashsale/list"),
    addFlashSale: (data) => axiosClient.post("/api/flashsale/add", data),
    rotateFlashSales: () => axiosClient.post("/api/flashsale/rotate"),
    deleteFlashSale: (id) => axiosClient.delete(`/api/flashsale/${id}`),

    // Reviews & Audit Logs
    listReviews: (params = {}) => axiosClient.get("/api/admin/reviews", { params }),
    deleteReview: (id) => axiosClient.delete(`/api/admin/reviews/${id}`),
    listAuditLogs: (params = {}) => axiosClient.get("/api/admin/audit-logs", { params }),

    // Banners & System Settings
    listBanners: () => axiosClient.get("/api/banners/admin"),
    createBanner: (formData) => axiosClient.post("/api/banners", formData),
    updateBanner: (id, formData) => axiosClient.put(`/api/banners/${id}`, formData),
    deleteBanner: (id) => axiosClient.delete(`/api/banners/${id}`),

    getSettings: () => axiosClient.get("/api/settings"),
    updateSettings: (settings) => axiosClient.put("/api/settings", { settings }),

    // Website CMS
    seedCms: () => axiosClient.post("/api/cms/admin/seed"),
    listCmsPages: () => axiosClient.get("/api/cms/admin/pages"),
    createCmsPage: (data) => axiosClient.post("/api/cms/admin/pages", data),
    updateCmsPage: (id, data) => axiosClient.put(`/api/cms/admin/pages/${id}`, data),
    deleteCmsPage: (id) => axiosClient.delete(`/api/cms/admin/pages/${id}`),

    listCmsSections: () => axiosClient.get("/api/cms/admin/sections"),
    upsertCmsSection: (sectionKey, data) => axiosClient.put(`/api/cms/admin/sections/${sectionKey}`, data),
    reorderCmsSections: (items) => axiosClient.put("/api/cms/admin/sections/reorder", { items }),

    listCmsFaqs: () => axiosClient.get("/api/cms/admin/faqs"),
    createCmsFaq: (data) => axiosClient.post("/api/cms/admin/faqs", data),
    updateCmsFaq: (id, data) => axiosClient.put(`/api/cms/admin/faqs/${id}`, data),
    deleteCmsFaq: (id) => axiosClient.delete(`/api/cms/admin/faqs/${id}`),

    // Support Tickets, Campaigns, BI Analytics & Media Library
    listTickets: (params = {}) => axiosClient.get("/api/admin/tickets", { params }),
    resolveTicket: (id, data) => axiosClient.patch(`/api/admin/tickets/${id}`, data),

    listCampaigns: () => axiosClient.get("/api/campaigns/admin"),
    createCampaign: (data) => axiosClient.post("/api/campaigns/admin", data),
    updateCampaign: (id, data) => axiosClient.put(`/api/campaigns/admin/${id}`, data),
    deleteCampaign: (id) => axiosClient.delete(`/api/campaigns/admin/${id}`),

    getBusinessAnalytics: (year) => axiosClient.get("/api/admin/analytics", { params: { year } }),

    listMedia: () => axiosClient.get("/api/admin/media"),
    uploadMedia: (formData) => axiosClient.post("/api/admin/media/upload", formData),
    deleteMedia: (filename, force = false) =>
        axiosClient.delete(`/api/admin/media/${encodeURIComponent(filename)}`, {
            params: { force },
        }),
};
