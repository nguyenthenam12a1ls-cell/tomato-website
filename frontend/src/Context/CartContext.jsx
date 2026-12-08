import { createContext, useEffect, useState, useMemo, useContext, useCallback } from "react";
import { useQuery } from "@tanstack/react-query";
import { toast } from "react-toastify";
import { AuthContext } from "./AuthContext";
import { foodApi } from "../api/foodApi";
import { cartApi } from "../api/cartApi";
import { voucherApi } from "../api/voucherApi";
import { ConfirmDialog } from "../components/ui";
import { getBulkDiscountInfo } from "../utils/promoOffers";
import {
    addSearchHistoryTerm,
    clearSearchHistory,
    loadSearchHistory,
    removeSearchHistoryTerm,
} from "../utils/searchHistory";

export const CartContext = createContext(null);

export const getEffectivePrice = (food) => {
    if (!food) return 0;
    if (food.effectivePrice !== undefined && food.effectivePrice !== null) {
        return Number(food.effectivePrice);
    }
    const activeSale = Array.isArray(food.flashSales) ? food.flashSales[0] : food.activeFlashSale;
    if (activeSale && activeSale.salePrice !== undefined) {
        return Number(activeSale.salePrice);
    }
    return Number(food.price || 0);
};

const CartContextProvider = (props) => {
    const [cartItems, setCartItems] = useState({});
    const [searchTerm, setSearchTerm] = useState("");
    const [searchHistory, setSearchHistory] = useState(() => loadSearchHistory());
    const [wishlist, setWishlist] = useState([]);
    const [switchPrompt, setSwitchPrompt] = useState(null);
    const [switchingCart, setSwitchingCart] = useState(false);
    const [claimedVoucherCodes, setClaimedVoucherCodes] = useState(() => {
        try {
            const raw = localStorage.getItem("claimedVoucherCodes");
            const parsed = raw ? JSON.parse(raw) : [];
            return Array.isArray(parsed) ? parsed : [];
        } catch {
            return [];
        }
    });
    const [activeVoucherCode, setActiveVoucherCode] = useState(
        () => localStorage.getItem("activeVoucherCode") || ""
    );

    const { token, url } = useContext(AuthContext);

    const { data: vouchers = [] } = useQuery({
        queryKey: ["activeVouchers", url],
        queryFn: async () => {
            const response = await voucherApi.list();
            return response.data?.data || [];
        },
        enabled: !!url,
        staleTime: 1000 * 60 * 5,
    });

    const {
        data: food_list = [],
        isLoading: isFoodListLoading,
        isError: isFoodListError,
    } = useQuery({
        queryKey: ["foodList", url],
        queryFn: async () => {
            const response = await foodApi.list();
            return response.data.data || [];
        },
        enabled: !!url,
        staleTime: 1000 * 60 * 5,
    });

    const activeRestaurant = useMemo(() => {
        for (const idStr of Object.keys(cartItems)) {
            if (cartItems[idStr] > 0) {
                const product = food_list.find((f) => String(f.id) === idStr);
                if (product?.restaurantId) {
                    return {
                        id: product.restaurantId,
                        name: product.restaurant?.name || `Nhà hàng #${product.restaurantId}`,
                    };
                }
            }
        }
        return null;
    }, [cartItems, food_list]);

    const addToCart = useCallback(async (itemId) => {
        const product = food_list.find((f) => String(f.id) === String(itemId));
        if (product) {
            if (product.isAvailable === false || (typeof product.stockQuantity === "number" && product.stockQuantity <= 0)) {
                toast.warning(`Món "${product.name}" hiện đã hết hàng.`);
                return false;
            }
            const currentQty = cartItems[itemId] || 0;
            if (typeof product.stockQuantity === "number" && currentQty + 1 > product.stockQuantity) {
                toast.warning(`Chỉ còn ${product.stockQuantity} phần "${product.name}".`);
                return false;
            }
            if (
                activeRestaurant &&
                product.restaurantId &&
                Number(product.restaurantId) !== Number(activeRestaurant.id)
            ) {
                setSwitchPrompt({
                    itemId,
                    currentRestaurantName: activeRestaurant.name,
                    newRestaurantName: product.restaurant?.name || `Nhà hàng #${product.restaurantId}`,
                });
                return false;
            }
        }

        setCartItems((prev) => ({ ...prev, [itemId]: (prev[itemId] || 0) + 1 }));
        if (token) {
            await cartApi.addToCart(itemId);
        }
        return true;
    }, [food_list, cartItems, activeRestaurant, token]);

    const confirmSwitchRestaurant = async () => {
        if (!switchPrompt) return;
        const { itemId } = switchPrompt;
        setSwitchingCart(true);
        try {
            if (token) {
                // Xóa các món cũ khỏi DB cart trước khi thêm món của quán mới
                const entries = Object.entries(cartItems).filter(([, qty]) => qty > 0);
                for (const [oldId, qty] of entries) {
                    for (let i = 0; i < qty; i++) {
                        await cartApi.removeFromCart(Number(oldId));
                    }
                }
                await cartApi.addToCart(itemId);
            }
            setCartItems({ [itemId]: 1 });
            toast.success("Đã chuyển giỏ hàng sang nhà hàng mới");
            setSwitchPrompt(null);
        } catch {
            toast.error("Không thể cập nhật giỏ hàng");
        } finally {
            setSwitchingCart(false);
        }
    };

    const removeFromCart = useCallback(async (itemId) => {
        setCartItems((prev) => ({
            ...prev,
            [itemId]: Math.max(0, (prev[itemId] || 0) - 1),
        }));
        if (token) {
            await cartApi.removeFromCart(itemId);
        }
    }, [token]);

    const totalAmount = useMemo(() => {
        let amount = 0;
        for (const item in cartItems) {
            if (cartItems[item] > 0) {
                const itemInfo = food_list.find((product) => String(product.id) === item);
                if (itemInfo) {
                    amount += getEffectivePrice(itemInfo) * cartItems[item];
                }
            }
        }
        return Number(amount.toFixed(2));
    }, [cartItems, food_list]);

    const totalCartQuantity = useMemo(() => {
        let totalQty = 0;
        for (const item in cartItems) {
            if (cartItems[item] > 0) {
                totalQty += Number(cartItems[item]) || 0;
            }
        }
        return totalQty;
    }, [cartItems]);

    const bulkDiscountInfo = useMemo(
        () => getBulkDiscountInfo(totalCartQuantity, totalAmount),
        [totalCartQuantity, totalAmount]
    );

    const claimVoucher = useCallback((code) => {
        const normalized = String(code || "").trim().toUpperCase();
        if (!normalized) return;
        setClaimedVoucherCodes((prev) => {
            if (prev.includes(normalized)) return prev;
            const next = [...prev, normalized];
            try {
                localStorage.setItem("claimedVoucherCodes", JSON.stringify(next));
            } catch {
                // Ignore storage quota errors
            }
            return next;
        });
        setActiveVoucherCode(normalized);
        try {
            localStorage.setItem("activeVoucherCode", normalized);
        } catch {
            // Ignore storage quota errors
        }
    }, []);

    const loadCartData = async () => {
        try {
            const response = await cartApi.getCart();
            setCartItems(response.data.cartData || response.data.data || {});
        } catch (error) {
            console.error("Lỗi: Không thể tải giỏ hàng.", error);
            setCartItems({});
        }
    };

    const fetchWishlist = async () => {
        try {
            const res = await cartApi.getWishlist();
            if (res.data.success) {
                setWishlist(res.data.data.map((item) => item.foodId));
            }
        } catch (e) {
            console.error("Không thể tải wishlist", e);
        }
    };

    useEffect(() => {
        if (token && url) {
            loadCartData();
            fetchWishlist();
        } else {
            setWishlist([]);
        }
    }, [token, url]);

    const recordSearchHistory = useCallback((term) => {
        setSearchHistory(addSearchHistoryTerm(term));
    }, []);

    const removeSearchHistory = useCallback((term) => {
        setSearchHistory(removeSearchHistoryTerm(term));
    }, []);

    const clearAllSearchHistory = useCallback(() => {
        setSearchHistory(clearSearchHistory());
    }, []);

    const toggleWishlist = useCallback(async (foodId) => {
        if (!token) return;
        try {
            await cartApi.toggleWishlist(foodId);
            setWishlist((prev) =>
                prev.includes(foodId)
                    ? prev.filter((id) => id !== foodId)
                    : [...prev, foodId]
            );
        } catch (e) {
            console.error("Lỗi toggle wishlist", e);
        }
    }, [token]);

    const contextValue = useMemo(() => ({
        food_list,
        isFoodListLoading,
        isFoodListError,
        cartItems,
        setCartItems,
        addToCart,
        removeFromCart,
        totalAmount,
        totalCartQuantity,
        bulkDiscountInfo,
        vouchers,
        claimedVoucherCodes,
        activeVoucherCode,
        setActiveVoucherCode,
        claimVoucher,
        getEffectivePrice,
        activeRestaurant,
        searchTerm,
        setSearchTerm,
        searchHistory,
        recordSearchHistory,
        removeSearchHistory,
        clearAllSearchHistory,
        url,
        wishlist,
        toggleWishlist,
    }), [
        food_list,
        isFoodListLoading,
        isFoodListError,
        cartItems,
        addToCart,
        removeFromCart,
        totalAmount,
        totalCartQuantity,
        bulkDiscountInfo,
        vouchers,
        claimedVoucherCodes,
        activeVoucherCode,
        claimVoucher,
        activeRestaurant,
        searchTerm,
        searchHistory,
        recordSearchHistory,
        removeSearchHistory,
        clearAllSearchHistory,
        url,
        wishlist,
        toggleWishlist,
    ]);

    return (
        <CartContext.Provider value={contextValue}>
            {props.children}
            <ConfirmDialog
                open={Boolean(switchPrompt)}
                title="Đổi nhà hàng trong giỏ hàng?"
                message={
                    switchPrompt
                        ? `Giỏ hàng hiện đang có món từ "${switchPrompt.currentRestaurantName}". Bạn có muốn xóa giỏ hiện tại để thêm món từ "${switchPrompt.newRestaurantName}" không?`
                        : ""
                }
                confirmLabel="Đồng ý đổi quán"
                cancelLabel="Giữ giỏ cũ"
                confirmVariant="primary"
                loading={switchingCart}
                onConfirm={confirmSwitchRestaurant}
                onCancel={() => setSwitchPrompt(null)}
            />
        </CartContext.Provider>
    );
};

export default CartContextProvider;
