import React, { createContext, useCallback, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { API_URL } from "../api/axiosClient";
import { merchantApi } from "../api/merchantApi";

export const MerchantContext = createContext(null);

const MerchantContextProvider = ({ children }) => {
    const [token, setToken] = useState(() => localStorage.getItem("merchant_token") || "");
    const [merchantUser, setMerchantUser] = useState(null);
    const [restaurant, setRestaurant] = useState(null);
    const [loadingProfile, setLoadingProfile] = useState(false);

    const refreshProfile = useCallback(async (activeToken) => {
        const useToken = activeToken ?? token;
        if (!useToken) return;
        setLoadingProfile(true);
        try {
            const res = await merchantApi.getRestaurantProfile(useToken);
            if (res.data.success) {
                setMerchantUser(res.data.data.user);
                setRestaurant(res.data.data.restaurant);
            } else {
                toast.error("Tài khoản không có quyền Đối tác Nhà hàng");
                setToken("");
            }
        } catch (err) {
            if (err.response?.status === 403 || err.response?.status === 401) {
                toast.error(
                    err.response?.data?.message ||
                        "Bạn cần tài khoản Đối tác (Merchant) đã liên kết nhà hàng."
                );
                setToken("");
            }
        } finally {
            setLoadingProfile(false);
        }
    }, [token]);

    useEffect(() => {
        if (token) {
            localStorage.setItem("merchant_token", token);
            refreshProfile(token);
        } else {
            localStorage.removeItem("merchant_token");
            setMerchantUser(null);
            setRestaurant(null);
        }
    }, [token, refreshProfile]);

    useEffect(() => {
        const handleUnauthorized = () => setToken("");
        window.addEventListener("merchant:unauthorized", handleUnauthorized);
        return () => window.removeEventListener("merchant:unauthorized", handleUnauthorized);
    }, []);

    return (
        <MerchantContext.Provider
            value={{
                url: API_URL,
                token,
                setToken,
                merchantUser,
                restaurant,
                setRestaurant,
                loadingProfile,
                refreshProfile,
            }}
        >
            {children}
        </MerchantContext.Provider>
    );
};

export default MerchantContextProvider;
