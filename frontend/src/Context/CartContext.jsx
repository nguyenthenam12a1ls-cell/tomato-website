import { createContext, useEffect, useState, useMemo, useContext } from "react";
import axios from "axios";
import { useQuery } from '@tanstack/react-query';
import { AuthContext } from "./AuthContext"; 

export const CartContext = createContext(null);

const CartContextProvider = (props) => {
    
    const [cartItems, setCartItems] = useState({});
    const [searchTerm, setSearchTerm] = useState("");
    const [wishlist, setWishlist] = useState([]); // Set chứa các foodId đã thích

    const { token, url } = useContext(AuthContext); 

    const { 
        data: food_list = [],
        isLoading: isFoodListLoading,
        isError: isFoodListError
    } = useQuery({
        queryKey: ['foodList', url],
        queryFn: async () => {
            const response = await axios.get(url + "/api/food/list");
            return response.data.data;
        },
        enabled: !!url, 
        staleTime: 1000 * 60 * 5 
    });

    // ... (Các hàm addToCart, removeFromCart, totalAmount, loadCartData, useEffect giữ nguyên) ...
    const addToCart = async (itemId) => {
        setCartItems((prev) => ({ ...prev, [itemId]: (prev[itemId] || 0) + 1 }));
        if (token) {
            await axios.post(url + "/api/cart/add", { itemId }, { headers: { token } });
        }
    };

    const removeFromCart = async (itemId) => {
        setCartItems((prev) => ({ ...prev, [itemId]: prev[itemId] - 1 }));
        if (token) {
            await axios.post(url + "/api/cart/remove", { itemId }, { headers: { token } });
        }
    };

    const totalAmount = useMemo(() => {
        let amount = 0;
        for (const item in cartItems) {
            if (cartItems[item] > 0) {
                let itemInfo = food_list.find((product) => String(product.id) === item);
                if (itemInfo) {
                    amount += itemInfo.price * cartItems[item];
                }
            }
        }
        return amount;
    }, [cartItems, food_list]);

    const loadCartData = async (currentToken) => {
        try {
            const response = await axios.post(url + "/api/cart/get", {}, { headers: { token: currentToken } });
            setCartItems(response.data.cartData || {});
        } catch (error) {
            console.error("Lỗi: Không thể tải giỏ hàng.", error);
            setCartItems({});
        }
    };

    useEffect(() => {
        if (token && url) {
            loadCartData(token);
            fetchWishlist(token);
        } else {
            setWishlist([]);
        }
    }, [token, url]);

    const fetchWishlist = async (currentToken) => {
        try {
            const res = await axios.get(url + "/api/wishlist/my", { headers: { token: currentToken } });
            if (res.data.success) {
                // Lưu dạng Set các foodId để check nhanh
                setWishlist(res.data.data.map(item => item.foodId));
            }
        } catch (e) {
            console.error("Không thể tải wishlist", e);
        }
    };

    const toggleWishlist = async (foodId) => {
        if (!token) return;
        try {
            await axios.post(url + "/api/wishlist/toggle", { foodId }, { headers: { token } });
            setWishlist(prev =>
                prev.includes(foodId)
                    ? prev.filter(id => id !== foodId)
                    : [...prev, foodId]
            );
        } catch (e) {
            console.error("Lỗi toggle wishlist", e);
        }
    };


    const contextValue = {
        food_list,
        isFoodListLoading,
        isFoodListError,
        cartItems,
        setCartItems,
        addToCart,
        removeFromCart,
        totalAmount,
        searchTerm,
        setSearchTerm,
        url,
        wishlist,
        toggleWishlist,
    };

    return (
        <CartContext.Provider value={contextValue}>
            {props.children}
        </CartContext.Provider>
    );
};

export default CartContextProvider;