import React, { memo, useContext } from 'react';
import { assets } from '../../assets/assets.js';
import { CartContext } from '../../Context/CartContext.jsx';
import { useAuth } from '../../Context/AuthContext.jsx';
import { useNavigate } from 'react-router-dom';
import { toast } from 'react-toastify';
import { getDishScatteredVoucher } from '../../utils/promoOffers.js';

const FoodItem = memo(({
    id,
    name,
    price,
    effectivePrice,
    discountPercent = 0,
    isAvailable = true,
    stockQuantity = 100,
    restaurant = null,
    averageRating = 0,
    estimatedDeliveryMinutes = 0,
    description,
    image,
}) => {
    const { cartItems, addToCart, removeFromCart, wishlist, toggleWishlist, vouchers } = useContext(CartContext);
    const { url, token } = useAuth();
    const navigate = useNavigate();

    const finalPrice = effectivePrice !== undefined && effectivePrice !== null ? Number(effectivePrice) : Number(price);
    const hasDiscount = discountPercent > 0 && finalPrice < Number(price);
    const outOfStock = isAvailable === false || Number(stockQuantity) <= 0;
    const dishOffer = getDishScatteredVoucher({ id, price: finalPrice }, vouchers);

    return (
        <div className={`bg-surface-container-lowest rounded-2xl overflow-hidden shadow-sm card-hover flex flex-col group cursor-pointer border border-outline-variant/40 relative ${outOfStock ? 'opacity-80' : ''}`}>
            <div
                className="aspect-square overflow-hidden relative bg-surface-container"
                onClick={() => navigate(`/food/${id}`)}
            >
                <img
                    className={`w-full h-full object-cover group-hover:scale-105 transition-transform duration-500 ${outOfStock ? 'grayscale-[45%]' : ''}`}
                    src={url + "/images/" + image}
                    alt={name}
                    loading="lazy"
                    decoding="async"
                />

                {hasDiscount && (
                    <span className="absolute top-2.5 left-2.5 z-10 bg-primary text-on-primary text-[11px] font-bold px-2 py-0.5 rounded-full shadow-sm">
                        -{discountPercent}%
                    </span>
                )}

                {outOfStock && (
                    <div className="absolute inset-0 bg-black/45 flex items-center justify-center z-10">
                        <span className="bg-white/95 text-on-surface text-xs font-bold px-3 py-1 rounded-full shadow">
                            Tạm hết hàng
                        </span>
                    </div>
                )}

                <button
                    type="button"
                    aria-label="Yêu thích"
                    onClick={(e) => {
                        e.stopPropagation();
                        if (!token) return toast.warning("Vui lòng đăng nhập để lưu món yêu thích!");
                        toggleWishlist(id);
                    }}
                    className="absolute top-2 right-2 z-20 w-8 h-8 rounded-full bg-white/95 flex items-center justify-center shadow-md hover:scale-110 transition-transform"
                >
                    <span
                        className={`material-symbols-outlined text-[18px] ${wishlist.includes(id) ? 'text-primary' : 'text-on-surface-variant'}`}
                        style={{ fontVariationSettings: wishlist.includes(id) ? "'FILL' 1" : "'FILL' 0" }}
                    >favorite</span>
                </button>
            </div>

            {!outOfStock && (
                !cartItems[id] ? (
                    <button
                        type="button"
                        aria-label={`Thêm ${name} vào giỏ`}
                        onClick={(e) => { e.stopPropagation(); addToCart(id); }}
                        className="absolute top-[48%] -translate-y-4 right-3 bg-primary text-on-primary w-10 h-10 rounded-full flex items-center justify-center shadow-lg hover:bg-primary-container hover:scale-105 active:scale-95 transition-all z-20"
                    >
                        <span className="material-symbols-outlined text-xl" style={{ fontVariationSettings: "'FILL' 0" }}>add</span>
                    </button>
                ) : (
                    <div
                        className="absolute top-[48%] -translate-y-4 right-3 flex items-center gap-2 bg-surface-container-lowest shadow-lg rounded-full px-2 py-1 z-20 border border-outline-variant/40"
                        onClick={(e) => e.stopPropagation()}
                    >
                        <button type="button" onClick={() => removeFromCart(id)} className="w-7 h-7 rounded-full bg-error-container text-on-error-container flex items-center justify-center hover:bg-error hover:text-on-error transition-colors">
                            <span className="material-symbols-outlined text-sm" style={{ fontVariationSettings: "'FILL' 1" }}>remove</span>
                        </button>
                        <span className="text-label-md font-bold text-on-surface w-4 text-center">{cartItems[id]}</span>
                        <button type="button" onClick={() => addToCart(id)} className="w-7 h-7 rounded-full bg-primary-fixed text-on-primary-fixed-variant flex items-center justify-center hover:bg-primary hover:text-on-primary transition-colors">
                            <span className="material-symbols-outlined text-sm" style={{ fontVariationSettings: "'FILL' 1" }}>add</span>
                        </button>
                    </div>
                )
            )}

            <div className="p-4 flex flex-col flex-grow" onClick={() => navigate(`/food/${id}`)}>
                <div className="flex justify-between items-start mb-1 gap-2">
                    <h4 className="text-label-md font-headline-md line-clamp-1 font-bold text-on-surface">{name}</h4>
                    <img src={assets.rating_starts} alt="rating" className="h-3 shrink-0 mt-1" />
                </div>
                {restaurant?.name && (
                    <p className="text-[11px] font-semibold text-secondary line-clamp-1 mb-0.5">{restaurant.name}</p>
                )}
                {(averageRating > 0 || estimatedDeliveryMinutes > 0) && (
                    <div className="flex items-center gap-2 text-[11px] text-on-surface-variant mb-1">
                        {averageRating > 0 && (
                            <span className="inline-flex items-center gap-0.5 font-semibold text-amber-700">
                                <span
                                    className="material-symbols-outlined text-[13px] text-[#f59e0b]"
                                    style={{ fontVariationSettings: "'FILL' 1" }}
                                >
                                    star
                                </span>
                                {Number(averageRating).toFixed(1)}
                            </span>
                        )}
                        {estimatedDeliveryMinutes > 0 && (
                            <span className="inline-flex items-center gap-0.5">
                                <span className="material-symbols-outlined text-[12px]">schedule</span>
                                ~{estimatedDeliveryMinutes}p
                            </span>
                        )}
                    </div>
                )}
                <p className="text-on-surface-variant text-label-sm line-clamp-2 mb-3 flex-grow">{description}</p>
                <div className="flex items-baseline gap-2">
                    <span className="text-primary font-extrabold text-[18px]">${finalPrice.toFixed(2)}</span>
                    {hasDiscount && (
                        <span className="text-on-surface-variant line-through text-xs">${Number(price).toFixed(2)}</span>
                    )}
                </div>
                {dishOffer && !outOfStock && (
                    <div className="mt-2 inline-flex items-center gap-1 text-[11px] font-bold text-amber-800 bg-amber-50 border border-amber-200 px-2 py-0.5 rounded-md w-fit max-w-full truncate">
                        <span className="material-symbols-outlined text-[13px] shrink-0">confirmation_number</span>
                        <span className="truncate">{dishOffer.badgeText}</span>
                    </div>
                )}
            </div>
        </div>
    );
});

FoodItem.displayName = 'FoodItem';

export default FoodItem;
