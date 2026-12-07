import { createContext, useState, useEffect, useContext, useCallback } from "react";
import { useNavigate } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import { API_URL } from "../api/axiosClient";
import { userApi } from "../api/userApi";

export const AuthContext = createContext(null);

export const useAuth = () => {
    return useContext(AuthContext);
};

const AuthContextProvider = (props) => {
    const [token, setToken] = useState(localStorage.getItem("token") || "");
    const url = API_URL;
    const navigate = useNavigate();

    const { data: user, isLoading, isError, error } = useQuery({
        queryKey: ["userProfile", token],
        queryFn: async () => {
            if (!token) return null;
            const response = await userApi.getProfile(token);
            if (!response.data.success) {
                throw new Error(response.data.message || "Failed to load profile");
            }
            return response.data.data;
        },
        enabled: !!token,
        retry: 1,
    });

    const logout = useCallback(() => {
        localStorage.removeItem("token");
        setToken("");
        navigate("/");
    }, [navigate]);

    useEffect(() => {
        if (token) {
            localStorage.setItem("token", token);
        } else {
            localStorage.removeItem("token");
        }
    }, [token]);

    useEffect(() => {
        const handleUnauthorized = () => {
            console.log("Token hết hạn hoặc không hợp lệ, đang tự động đăng xuất.");
            logout();
        };
        window.addEventListener("auth:unauthorized", handleUnauthorized);
        return () => window.removeEventListener("auth:unauthorized", handleUnauthorized);
    }, [logout]);

    const contextValue = {
        token,
        setToken,
        url,
        logout,
        user,
        isUserLoading: isLoading,
        isUserError: isError,
        userError: error,
    };

    return (
        <AuthContext.Provider value={contextValue}>
            {props.children}
        </AuthContext.Provider>
    );
};

export default AuthContextProvider;
