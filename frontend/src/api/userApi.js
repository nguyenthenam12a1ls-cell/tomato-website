import axiosClient from "./axiosClient";

export const userApi = {
    login: (data) => axiosClient.post("/api/user/login", data),
    register: (data) => axiosClient.post("/api/user/register", data),
    getProfile: (token) =>
        axiosClient.get("/api/user/profile", token ? { headers: { token } } : undefined),
    updateProfile: (formData) =>
        axiosClient.put("/api/user/update", formData, {
            headers: { "Content-Type": "multipart/form-data" },
        }),
    forgotPassword: (email) => axiosClient.post("/api/user/forgot-password", { email }),
    resetPassword: (token, password) =>
        axiosClient.post(`/api/user/reset-password/${token}`, { password }),
    changePassword: (currentPassword, newPassword) =>
        axiosClient.post("/api/user/change-password", { currentPassword, newPassword }),
};
