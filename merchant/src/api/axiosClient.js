import axios from "axios";

export const API_URL = import.meta.env.VITE_API_URL || "http://localhost:4000";

const axiosClient = axios.create({
    baseURL: API_URL,
});

axiosClient.interceptors.request.use(
    (config) => {
        const token = localStorage.getItem("merchant_token");
        if (token && !config.headers.token) {
            config.headers.token = token;
        }
        return config;
    },
    (error) => Promise.reject(error)
);

axiosClient.interceptors.response.use(
    (response) => response,
    (error) => {
        if (error.response?.status === 401) {
            window.dispatchEvent(new Event("merchant:unauthorized"));
        }
        return Promise.reject(error);
    }
);

export default axiosClient;
