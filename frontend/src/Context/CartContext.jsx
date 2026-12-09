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
    computePreviewCustomization,
    parseSelectionFromOptionsJson,
} from "../utils/foodCustomization";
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
    const [cartEntries, setCartEntries] = useState([]);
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

    const cartItems = useMemo(() => {
        const map = {};
        for (const entry of cartEntries) {
            if (entry.quantity > 0) {
                const k = String(entry.foodId);
                map[k] = (map[k] || 0) + entry.quantity;
            }
        }
        return map;
    }, [cartEntries]);

    const setCartItems = useCallback((updater) => {
        if (typeof updater === "function") {
            return;
        }
        if (!updater || Object.keys(updater).length === 0) {
            setCartEntries([]);
        }
    }, []);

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

    const loadCartData = useCallback(async () => {
        try {
            const response = await cartApi.getCart();
            const detailed = response.data?.items;
            if (Array.isArray(detailed)) {
                setCartEntries(
                    detailed
                        .filter((ci) => ci.quantity > 0)
                        .map((ci) => ({
                            cartKey: `${ci.foodId}::${ci.optionHash || "default"}`,
                            foodId: ci.foodId,
                            optionHash: ci.optionHash || "default",
                            optionsSummary: ci.optionsSummary || "",
                            customization: parseSelectionFromOptionsJson(ci.optionsJson),
                            quantity: ci.quantity,
                            unitPrice: Number(ci.finalUnitPrice || 0),
                        }))
                );
            } else {
                const map = response.data?.cartData || response.data?.data || {};
                setCartEntries(
                    Object.entries(map)
                        .filter(([, q]) => q > 0)
                        .map(([idStr, qty]) => {
                            const f = food_list.find((x) => String(x.id) === idStr);
                            return {
                                cartKey: `${idStr}::default`,
                                foodId: Number(idStr),
                                optionHash: "default",
                                optionsSummary: "",
                                customization: null,
                                quantity: qty,
                                unitPrice: f ? getEffectivePrice(f) : 0,
                            };
                        })
                );
            }
        } catch (error) {
            console.error("Lỗi: Không thể tải giỏ hàng.", error);
            setCartEntries([]);
        }
    }, [food_list]);

    const addToCart = useCallback(async (itemId, options = {}) => {
        const qtyToAdd = Math.max(1, Number(options?.quantity || 1));
        const customization = options?.customization || null;
        const explicitHash = options?.optionHash || null;

        const product = food_list.find((f) => String(f.id) === String(itemId));
        if (product) {
            if (product.isAvailable === false || (typeof product.stockQuantity === "number" && product.stockQuantity <= 0)) {
                toast.warning(`Món "${product.name}" hiện đã hết hàng.`);
                return false;
            }
            const currentQty = cartItems[itemId] || 0;
            if (typeof product.stockQuantity === "number" && currentQty + qtyToAdd > product.stockQuantity) {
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
                    options,
                    currentRestaurantName: activeRestaurant.name,
                    newRestaurantName: product.restaurant?.name || `Nhà hàng #${product.restaurantId}`,
                });
                return false;
            }
        }

        const basePrice = product ? getEffectivePrice(product) : 0;
        const preview = computePreviewCustomization(product, basePrice, customization);
        const targetHash = explicitHash || preview.localKey || "default";
        const targetKey = `${itemId}::${targetHash}`;

        setCartEntries((prev) => {
            const idx = prev.findIndex((e) => e.cartKey === targetKey);
            if (idx >= 0) {
                const updated = [...prev];
                updated[idx] = { ...updated[idx], quantity: updated[idx].quantity + qtyToAdd };
                return updated;
            }
            return [
                ...prev,
                {
                    cartKey: targetKey,
                    foodId: Number(itemId),
                    optionHash: targetHash,
                    optionsSummary: preview.optionsSummary,
                    customization,
                    quantity: qtyToAdd,
                    unitPrice: preview.unitPrice,
                },
            ];
        });

        if (token) {
            await cartApi.addToCart(itemId, {
                optionHash: explicitHash || undefined,
                quantity: qtyToAdd,
                customization: customization || undefined,
            });
            await loadCartData();
        }
        return true;
    }, [food_list, cartItems, activeRestaurant, token, loadCartData]);

    const confirmSwitchRestaurant = async () => {
        if (!switchPrompt) return;
        const { itemId, options = {} } = switchPrompt;
        const qtyToAdd = Math.max(1, Number(options?.quantity || 1));
        const customization = options?.customization || null;
        setSwitchingCart(true);
        try {
            if (token) {
                for (const entry of cartEntries) {
                    for (let i = 0; i < entry.quantity; i++) {
                        await cartApi.removeFromCart(Number(entry.foodId), {
                            optionHash: entry.optionHash,
                        });
                    }
                }
                await cartApi.addToCart(itemId, {
                    quantity: qtyToAdd,
                    customization: customization || undefined,
                });
                await loadCartData();
            } else {
                const product = food_list.find((f) => String(f.id) === String(itemId));
                const preview = computePreviewCustomization(product, product ? getEffectivePrice(product) : 0, customization);
                const targetHash = preview.localKey || "default";
                setCartEntries([
                    {
                        cartKey: `${itemId}::${targetHash}`,
                        foodId: Number(itemId),
                        optionHash: targetHash,
                        optionsSummary: preview.optionsSummary,
                        customization,
                        quantity: qtyToAdd,
                        unitPrice: preview.unitPrice,
                    },
                ]);
            }
            toast.success("Đã chuyển giỏ hàng sang nhà hàng mới");
            setSwitchPrompt(null);
        } catch {
            toast.error("Không thể cập nhật giỏ hàng");
        } finally {
            setSwitchingCart(false);
        }
    };

    const removeFromCart = useCallback(async (itemId, optionHash = null) => {
        setCartEntries((prev) => {
            const idx = optionHash
                ? prev.findIndex((e) => e.foodId === Number(itemId) && e.optionHash === optionHash)
                : prev.findIndex((e) => e.foodId === Number(itemId));
            if (idx < 0) return prev;
            const target = prev[idx];
            if (target.quantity > 1) {
                const updated = [...prev];
                updated[idx] = { ...target, quantity: target.quantity - 1 };
                return updated;
            }
            return prev.filter((_, i) => i !== idx);
        });
        if (token) {
            await cartApi.removeFromCart(itemId, optionHash ? { optionHash } : {});
            await loadCartData();
        }
    }, [token, loadCartData]);

    const totalAmount = useMemo(() => {
        let amount = 0;
        for (const entry of cartEntries) {
            if (entry.quantity > 0) {
                const unit = Number(entry.unitPrice || 0);
                if (unit > 0) {
                    amount += unit * entry.quantity;
                } else {
                    const itemInfo = food_list.find((product) => product.id === entry.foodId);
                    if (itemInfo) {
                        amount += getEffectivePrice(itemInfo) * entry.quantity;
                    }
                }
            }
        }
        return Number(amount.toFixed(2));
    }, [cartEntries, food_list]);

    const totalCartQuantity = useMemo(() => {
        return cartEntries.reduce((sum, entry) => sum + (entry.quantity > 0 ? entry.quantity : 0), 0);
    }, [cartEntries]);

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
    }, [token, url, loadCartData]);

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
        cartEntries,
        setCartItems,
        setCartEntries,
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
        cartEntries,
        setCartItems,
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
