import axios from "axios";

export const API_URL = import.meta.env.VITE_API_URL || "http://localhost:4000";

const axiosClient = axios.create({
    baseURL: API_URL,
});

axiosClient.interceptors.request.use(
    (config) => {
        const token = localStorage.getItem("token");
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
        if (
            error.response &&
            (error.response.status === 401 ||
                error.response.data?.message === "Error in Auth Middleware (Token invalid or expired)")
        ) {
            window.dispatchEvent(new Event("auth:unauthorized"));
        }
        return Promise.reject(error);
    }
);

export default axiosClient;
