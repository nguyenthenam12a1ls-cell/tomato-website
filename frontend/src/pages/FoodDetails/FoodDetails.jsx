import React, { useContext, useEffect, useMemo, useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { CartContext } from '../../Context/CartContext';
import { useAuth } from '../../Context/AuthContext';
import { foodApi } from '../../api/foodApi';
import { toast } from 'react-toastify';
import { Badge, Button, EmptyState } from '../../components/ui';
import FoodReviewsSection from '../../components/FoodReviewsSection/FoodReviewsSection';
import FoodCustomizer from '../../components/FoodCustomizer/FoodCustomizer';
import { getBulkDiscountInfo, getDishScatteredVoucher } from '../../utils/promoOffers';
import {
    computePreviewCustomization,
    createDefaultSelection,
    getCustomizationConfig,
} from '../../utils/foodCustomization';

const SPICY_LABELS = ['Không cay', 'Cay ít', 'Cay vừa', 'Siêu cay'];

const FoodDetails = () => {
    const { foodId } = useParams();
    const navigate = useNavigate();
    const { food_list, isFoodListLoading, addToCart, getEffectivePrice, vouchers, claimedVoucherCodes, claimVoucher } = useContext(CartContext);
    const { url, token } = useAuth();

    const [quantity, setQuantity] = useState(1);
    const [reviews, setReviews] = useState([]);
    const [rating, setRating] = useState(5);
    const [comment, setComment] = useState("");
    const [selection, setSelection] = useState(() => createDefaultSelection(null));

    const food = useMemo(() => {
        if (!food_list || food_list.length === 0) return null;
        return food_list.find(
            (item) => String(item._id) === String(foodId) || String(item.id) === String(foodId)
        ) || null;
    }, [food_list, foodId]);

    const fetchReviews = async (id) => {
        try {
            const res = await foodApi.getReviews(id);
            if (res.data.success) setReviews(res.data.data);
        } catch (error) {
            console.log("Error fetching reviews", error);
        }
    };

    const submitReview = async (e) => {
        e.preventDefault();
        if (!token) {
            toast.warning("Vui lòng đăng nhập để đánh giá");
            return false;
        }
        try {
            const actualId = food._id || food.id;
            const res = await foodApi.addReview({
                foodId: actualId,
                rating,
                comment
            });

            if (res.data.success) {
                toast.success("Đánh giá thành công!");
                setComment("");
                fetchReviews(actualId);
                return true;
            }
            return false;
        } catch (error) {
            toast.error(error.response?.data?.message || "Lỗi khi đánh giá");
            return false;
        }
    };

    useEffect(() => {
        if (food) {
            fetchReviews(food._id || food.id);
            setSelection(createDefaultSelection(getCustomizationConfig(food)));
        }
    }, [food]);

    const averageRating = useMemo(() => {
        if (reviews.length === 0) return "5.0";
        const total = reviews.reduce((sum, rv) => sum + Number(rv.rating || 0), 0);
        return (total / reviews.length).toFixed(1);
    }, [reviews]);

    if (isFoodListLoading) {
        return (
            <div className="min-h-screen flex flex-col items-center justify-center bg-background mt-20">
                <div className="w-12 h-12 border-4 border-primary border-t-transparent rounded-full animate-spin mb-4"></div>
                <p className="text-on-surface-variant font-bold">Đang tải thông tin món ăn...</p>
            </div>
        );
    }

    if (!food) {
        return (
            <div className="max-w-container-max mx-auto px-4 py-20 mt-20">
                <EmptyState
                    icon="restaurant"
                    title="Không tìm thấy món ăn"
                    description="Món ăn này có thể đã ngừng phục vụ hoặc đường dẫn không hợp lệ."
                    actionLabel="Quay về thực đơn"
                    onAction={() => navigate('/')}
                />
            </div>
        );
    }

    const actualId = food._id || food.id;
    const unitPrice = getEffectivePrice(food);
    const hasDiscount = unitPrice < Number(food.price);
    const discountPercent = food.discountPercent || food.activeFlashSale?.discountPercent || 0;
    const outOfStock = food.isAvailable === false || Number(food.stockQuantity ?? 100) <= 0;
    const maxStock = typeof food.stockQuantity === "number" ? Math.max(1, food.stockQuantity) : 99;

    const customPreview = computePreviewCustomization(food, unitPrice, selection);
    const configuredUnitPrice = customPreview.unitPrice;
    const displayPrice = (configuredUnitPrice * quantity).toFixed(2);

    const dietaryTags = Array.isArray(food.dietaryTags) ? food.dietaryTags : [];
    const allergens = Array.isArray(food.allergens) ? food.allergens : [];
    const dishOffer = getDishScatteredVoucher({ id: actualId, price: configuredUnitPrice }, vouchers);
    const qtyBulkInfo = getBulkDiscountInfo(quantity, configuredUnitPrice * quantity);
    const isOfferClaimed = dishOffer ? claimedVoucherCodes.includes(dishOffer.code) : false;

    const handleAddToCart = async () => {
        if (outOfStock) return;
        const added = await addToCart(actualId, {
            quantity,
            customization: selection,
        });
        if (added) {
            toast.success(`Đã thêm ${quantity} x ${food.name} vào giỏ hàng`);
            navigate('/cart');
        }
    };

    return (
        <main className="max-w-container-max mx-auto px-4 md:px-margin-desktop py-stack-lg lg:py-stack-xl mt-20 min-h-[calc(100vh-160px)]">
            <div className="flex items-center gap-2 text-sm text-on-surface-variant mb-8">
                <button onClick={() => navigate('/')} className="hover:text-primary transition-colors">Trang chủ</button>
                <span className="material-symbols-outlined text-[16px]">chevron_right</span>
                <button onClick={() => navigate('/#explore-menu')} className="hover:text-primary transition-colors">{food.category || "Thực đơn"}</button>
                <span className="material-symbols-outlined text-[16px]">chevron_right</span>
                <span className="text-primary font-bold line-clamp-1">{food.name}</span>
            </div>

            <div className="bg-surface-container-lowest rounded-2xl w-full overflow-hidden flex flex-col md:flex-row relative shadow-sm border border-outline-variant/40">
                <div className="w-full md:w-1/2 relative bg-surface-container min-h-[320px] md:min-h-[420px]">
                    <div
                        className={`w-full h-full bg-cover bg-center absolute inset-0 ${outOfStock ? 'grayscale-[45%]' : ''}`}
                        style={{ backgroundImage: `url(${url}/images/${food.image})` }}
                    ></div>
                    <div className="absolute top-4 left-4 flex flex-wrap gap-2">
                        <Badge variant="primary">{food.category}</Badge>
                        {hasDiscount && discountPercent > 0 && (
                            <Badge variant="error">Flash Sale -{discountPercent}%</Badge>
                        )}
                    </div>
                </div>

                <div className="w-full md:w-1/2 flex flex-col justify-between bg-surface-container-lowest">
                    <div className="flex-1 p-6 md:p-8">
                        <div className="mb-stack-lg">
                            {food.restaurant && (
                                <button
                                    type="button"
                                    onClick={() => navigate(`/restaurant/${food.restaurant.id}`)}
                                    className="inline-flex items-center gap-1.5 text-xs font-bold text-secondary hover:underline mb-2"
                                >
                                    <span className="material-symbols-outlined text-[16px]">storefront</span>
                                    {food.restaurant.name}
                                    {food.restaurant.province ? ` · ${food.restaurant.province}` : ""}
                                </button>
                            )}

                            <h2 className="font-display-lg text-[32px] md:text-headline-lg text-on-surface leading-tight mb-stack-xs font-bold">{food.name}</h2>

                            <div className="flex flex-wrap items-center gap-3 mb-stack-md">
                                <div className="flex text-secondary items-center">
                                    <span className="material-symbols-outlined text-[18px]" style={{ fontVariationSettings: "'FILL' 1" }}>star</span>
                                    <span className="font-label-md text-label-md ml-1">{averageRating}</span>
                                </div>
                                <button
                                    type="button"
                                    onClick={() => document.getElementById('food-reviews')?.scrollIntoView({ behavior: 'smooth' })}
                                    className="text-on-surface-variant hover:text-primary font-body-md text-label-md underline-offset-2 hover:underline transition-colors"
                                >
                                    ({reviews.length} đánh giá)
                                </button>
                                {outOfStock ? (
                                    <Badge variant="error">Tạm hết hàng</Badge>
                                ) : (
                                    <Badge variant="success">Còn {food.stockQuantity ?? 100} phần</Badge>
                                )}
                            </div>

                            <p className="font-body-md text-on-surface-variant mb-stack-md leading-relaxed">
                                {food.description}
                            </p>

                            <div className="flex flex-wrap gap-2 mb-4">
                                <Badge variant="neutral">🌶️ {SPICY_LABELS[food.spicyLevel] || 'Không cay'}</Badge>
                                {food.isVegetarian && <Badge variant="success">🥗 Món chay</Badge>}
                                {food.calories > 0 && <Badge variant="neutral">🔥 {food.calories} kcal</Badge>}
                                {dietaryTags.map((tag, idx) => (
                                    <Badge key={idx} variant="info">{tag}</Badge>
                                ))}
                            </div>

                            {allergens.length > 0 && (
                                <div className="mb-4 p-3 rounded-xl bg-amber-50 border border-amber-200 text-xs text-amber-900">
                                    <strong>Lưu ý dị ứng:</strong> Chứa {allergens.join(", ")}
                                </div>
                            )}

                            <div className="flex items-baseline gap-3">
                                <span className="text-primary font-display-lg text-headline-lg font-extrabold">${configuredUnitPrice.toFixed(2)}</span>
                                {hasDiscount && (
                                    <span className="text-on-surface-variant line-through text-lg">${Number(food.price).toFixed(2)}</span>
                                )}
                                {configuredUnitPrice > unitPrice && (
                                    <span className="text-xs font-semibold text-on-surface-variant">
                                        (Gốc ${unitPrice.toFixed(2)} + tùy chọn ${(configuredUnitPrice - unitPrice).toFixed(2)})
                                    </span>
                                )}
                            </div>

                            {!outOfStock && (
                                <FoodCustomizer
                                    food={food}
                                    selection={selection}
                                    onChange={setSelection}
                                />
                            )}

                            {/* Dish-attached voucher & bulk quantity incentives */}
                            <div className="mt-4 space-y-2.5">
                                {dishOffer && !outOfStock && (
                                    <div className="p-3.5 rounded-xl bg-amber-50/90 border border-amber-300/80 flex flex-wrap items-center justify-between gap-3">
                                        <div className="min-w-0 flex-1">
                                            <div className="flex items-center gap-1.5 text-amber-900 font-bold text-xs">
                                                <span className="material-symbols-outlined text-[16px]">confirmation_number</span>
                                                <span>Ưu đãi riêng cho món cao cấp: {dishOffer.code} ({dishOffer.discountText})</span>
                                            </div>
                                            <p className="text-[11px] text-amber-800/90 mt-0.5">{dishOffer.hintText}</p>
                                        </div>
                                        <button
                                            type="button"
                                            onClick={() => {
                                                claimVoucher(dishOffer.code);
                                                toast.success(`Đã lưu mã ${dishOffer.code}! Sẽ tự gợi ý khi vào Giỏ hàng.`);
                                            }}
                                            className={`px-3.5 py-1.5 rounded-lg text-xs font-bold transition-colors shrink-0 ${
                                                isOfferClaimed
                                                    ? 'bg-emerald-600 text-white'
                                                    : 'bg-amber-600 text-white hover:bg-amber-700'
                                            }`}
                                        >
                                            {isOfferClaimed ? '✓ Đã lưu mã' : 'Săn mã ngay'}
                                        </button>
                                    </div>
                                )}

                                <div
                                    className={`p-3 rounded-xl border text-xs flex items-center gap-2 ${
                                        qtyBulkInfo.percent > 0
                                            ? 'bg-emerald-50 border-emerald-200 text-emerald-900'
                                            : 'bg-surface-container-low border-outline-variant/40 text-on-surface-variant'
                                    }`}
                                >
                                    <span className="material-symbols-outlined text-[18px] text-primary shrink-0">
                                        local_mall
                                    </span>
                                    {qtyBulkInfo.percent > 0 ? (
                                        <span>
                                            <strong>{qtyBulkInfo.tierLabel}:</strong> giảm ngay{' '}
                                            <strong className="text-emerald-700">{qtyBulkInfo.percent}% (-${qtyBulkInfo.amount.toFixed(2)})</strong>{' '}
                                            khi thêm {quantity} phần vào giỏ!
                                        </span>
                                    ) : (
                                        <span>
                                            Mua từ <strong>3 phần</strong> giảm tự động <strong>5%</strong> · Từ <strong>5 phần</strong> giảm <strong>10%</strong> tại Giỏ hàng.
                                        </span>
                                    )}
                                </div>
                            </div>
                        </div>
                    </div>

                    <div className="p-6 md:p-8 bg-surface-container-lowest border-t border-outline-variant/40 flex items-center gap-stack-md">
                        <div className="flex items-center bg-surface-container rounded-full px-2 py-1 h-12 border border-outline-variant/50">
                            <button
                                type="button"
                                disabled={outOfStock}
                                onClick={() => setQuantity(Math.max(1, quantity - 1))}
                                className="w-8 h-8 flex items-center justify-center rounded-full hover:bg-white transition-colors disabled:opacity-40"
                            >
                                <span className="material-symbols-outlined text-[20px]">remove</span>
                            </button>
                            <span className="w-10 text-center font-bold text-[18px]">
                                {quantity}
                            </span>
                            <button
                                type="button"
                                disabled={outOfStock || quantity >= maxStock}
                                onClick={() => setQuantity(Math.min(maxStock, quantity + 1))}
                                className="w-8 h-8 flex items-center justify-center rounded-full hover:bg-white transition-colors disabled:opacity-40"
                            >
                                <span className="material-symbols-outlined text-[20px]">add</span>
                            </button>
                        </div>
                        <Button
                            onClick={handleAddToCart}
                            disabled={outOfStock}
                            size="lg"
                            className="flex-1 h-12"
                        >
                            {outOfStock ? "Tạm hết hàng" : <>Thêm vào giỏ — <span>${displayPrice}</span></>}
                        </Button>
                    </div>
                </div>
            </div>

            <FoodReviewsSection
                food={food}
                reviews={reviews}
                averageRating={averageRating}
                url={url}
                rating={rating}
                setRating={setRating}
                comment={comment}
                setComment={setComment}
                onSubmitReview={submitReview}
            />
        </main>
    );
};

export default FoodDetails;
