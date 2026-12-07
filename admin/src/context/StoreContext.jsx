import React, { createContext, useState, useEffect } from "react";
import { toast } from "react-toastify";
import { API_URL } from "../api/axiosClient";
import { adminApi } from "../api/adminApi";

export const StoreContext = createContext(null);

const StoreContextProvider = (props) => {
    const url = API_URL;
    const [token, setToken] = useState(() => localStorage.getItem("token") || null);
    const [adminData, setAdminData] = useState(null);

    const loadAdminData = async (currentToken) => {
        try {
            const response = await adminApi.getAdminData(currentToken);
            if (response.data.success) {
                setAdminData(response.data.data);
            } else {
                toast.error("Tài khoản không có quyền Quản trị viên");
                setToken(null);
            }
        } catch (error) {
            if (error.response?.status === 403) {
                toast.error("Bạn không có quyền truy cập trang Quản trị!");
            }
            setToken(null);
        }
    };

    useEffect(() => {
        if (token) {
            localStorage.setItem("token", token);
            loadAdminData(token);
        } else {
            localStorage.removeItem("token");
            setAdminData(null);
        }
    }, [token]);

    useEffect(() => {
        const handleUnauthorized = () => setToken(null);
        window.addEventListener("admin:unauthorized", handleUnauthorized);
        return () => window.removeEventListener("admin:unauthorized", handleUnauthorized);
    }, []);

    const contextValue = {
        url,
        token,
        setToken,
        adminData,
    };

    return (
        <StoreContext.Provider value={contextValue}>
            {props.children}
        </StoreContext.Provider>
    );
};

export default StoreContextProvider;
