import React, { useContext, useEffect, useMemo, useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { CartContext } from '../../Context/CartContext';
import { useAuth } from '../../Context/AuthContext';
import { foodApi } from '../../api/foodApi';
import { toast } from 'react-toastify';
import { Badge, Button, EmptyState } from '../../components/ui';

const SPICY_LABELS = ['Không cay', 'Cay ít', 'Cay vừa', 'Siêu cay'];

const FoodDetails = () => {
    const { foodId } = useParams();
    const navigate = useNavigate();
    const { food_list, isFoodListLoading, addToCart, getEffectivePrice } = useContext(CartContext);
    const { url, token } = useAuth();

    const [quantity, setQuantity] = useState(1);
    const [reviews, setReviews] = useState([]);
    const [rating, setRating] = useState(5);
    const [comment, setComment] = useState("");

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
        if (!token) return toast.warning("Vui lòng đăng nhập để đánh giá");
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
            }
        } catch (error) {
            toast.error(error.response?.data?.message || "Lỗi khi đánh giá");
        }
    };

    useEffect(() => {
        if (food) {
            fetchReviews(food._id || food.id);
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
    const displayPrice = (unitPrice * quantity).toFixed(2);

    const dietaryTags = Array.isArray(food.dietaryTags) ? food.dietaryTags : [];
    const allergens = Array.isArray(food.allergens) ? food.allergens : [];

    const handleAddToCart = async () => {
        if (outOfStock) return;
        let ok = true;
        for (let i = 0; i < quantity; i++) {
            const added = await addToCart(actualId);
            if (!added) {
                ok = false;
                break;
            }
        }
        if (ok) {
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
                <div className="w-full md:w-1/2 relative bg-surface-container min-h-[320px] md:min-h-[540px]">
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

                <div className="w-full md:w-1/2 flex flex-col h-full bg-surface-container-lowest">
                    <div className="flex-1 p-stack-lg custom-scrollbar">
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
                                <span className="text-on-surface-variant font-body-md text-label-md">({reviews.length} đánh giá)</span>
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
                                <span className="text-primary font-display-lg text-headline-lg font-extrabold">${unitPrice.toFixed(2)}</span>
                                {hasDiscount && (
                                    <span className="text-on-surface-variant line-through text-lg">${Number(food.price).toFixed(2)}</span>
                                )}
                            </div>
                        </div>

                        <div className="h-px bg-outline-variant w-full mb-stack-lg opacity-50"></div>

                        <section className="mt-4">
                            <h3 className="font-headline-md text-[18px] md:text-body-lg text-on-tertiary-fixed mb-stack-sm font-bold">Đánh giá khách hàng</h3>

                            <form onSubmit={submitReview} className="mb-6 p-4 bg-surface-container-low rounded-xl border border-outline-variant/30">
                                <div className="flex gap-2 mb-2">
                                    {[1, 2, 3, 4, 5].map((star) => (
                                        <span
                                            key={star}
                                            onClick={() => setRating(star)}
                                            className={`material-symbols-outlined cursor-pointer text-[24px] ${star <= rating ? 'text-[#ffc107]' : 'text-outline-variant'}`}
                                            style={{ fontVariationSettings: star <= rating ? "'FILL' 1" : "'FILL' 0" }}
                                        >star</span>
                                    ))}
                                </div>
                                <textarea
                                    value={comment}
                                    onChange={(e) => setComment(e.target.value)}
                                    className="w-full rounded-xl border border-outline-variant bg-surface-container-lowest p-3 outline-none focus:border-primary"
                                    placeholder="Để lại bình luận của bạn (chỉ dành cho khách đã mua món này)..."
                                    required
                                ></textarea>
                                <Button type="submit" size="sm" className="mt-2">Gửi đánh giá</Button>
                            </form>

                            <div className="space-y-4">
                                {reviews.map((rv, idx) => (
                                    <div key={rv.id || idx} className="flex gap-4 p-4 border-b border-outline-variant/30">
                                        <div className="w-10 h-10 rounded-full bg-surface-variant flex items-center justify-center font-bold text-on-surface-variant overflow-hidden shrink-0">
                                            {rv.user?.avatar ? <img src={url + "/images/" + rv.user.avatar} className="w-full h-full object-cover" alt="" /> : rv.user?.name?.[0]}
                                        </div>
                                        <div>
                                            <h4 className="font-bold text-label-md">{rv.user?.name || "Khách hàng"}</h4>
                                            <div className="flex text-[#ffc107] text-[14px]">
                                                {Array(rv.rating).fill('★').join('')}{Array(5 - rv.rating).fill('☆').join('')}
                                            </div>
                                            <p className="text-body-md text-on-surface mt-1">{rv.comment}</p>
                                        </div>
                                    </div>
                                ))}
                                {reviews.length === 0 && <p className="text-on-surface-variant text-sm italic">Chưa có đánh giá nào. Hãy là người đầu tiên!</p>}
                            </div>
                        </section>
                    </div>

                    <div className="p-stack-lg bg-surface-container-lowest border-t border-outline-variant/40 flex items-center gap-stack-md">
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
        </main>
    );
};

export default FoodDetails;
