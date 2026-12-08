import React, { useState, useContext, useMemo } from 'react';
import { useNavigate } from 'react-router-dom';
import { toast } from 'react-toastify';
import { CartContext } from '../../Context/CartContext.jsx';
import { voucherApi } from '../../api/voucherApi.js';
import {
    BULK_TIERS,
    HIGH_PRICE_DISH_THRESHOLD,
    getDishScatteredVoucher,
} from '../../utils/promoOffers.js';

const Vouchers = () => {
    const navigate = useNavigate();
    const {
        food_list,
        isFoodListLoading,
        totalAmount,
        totalCartQuantity,
        bulkDiscountInfo,
        vouchers,
        claimedVoucherCodes,
        claimVoucher,
        getEffectivePrice,
        url,
    } = useContext(CartContext);

    const [voucherInput, setVoucherInput] = useState('');

    const premiumDealFoods = useMemo(() => {
        if (!Array.isArray(food_list) || food_list.length === 0) return [];
        return food_list
            .filter((item) => {
                const eff = getEffectivePrice ? getEffectivePrice(item) : Number(item.price || 0);
                return eff >= HIGH_PRICE_DISH_THRESHOLD && item.isAvailable !== false;
            })
            .map((item) => {
                const eff = getEffectivePrice ? getEffectivePrice(item) : Number(item.price || 0);
                const offer = getDishScatteredVoucher({ ...item, effectivePrice: eff }, vouchers);
                return { item, eff, offer };
            })
            .filter((entry) => Boolean(entry.offer))
            .sort((a, b) => b.eff - a.eff);
    }, [food_list, getEffectivePrice, vouchers]);

    const handleApplyVoucher = async (codeOverride = null) => {
        const codeToApply = (codeOverride || voucherInput).trim().toUpperCase();
        if (!codeToApply) {
            toast.warning('Vui lòng nhập mã ưu đãi');
            return;
        }

        try {
            const response = await voucherApi.apply(codeToApply, totalAmount);
            if (response.data.success) {
                const { discountPercent, discountAmount } = response.data.data;
                claimVoucher(codeToApply);
                toast.success(response.data.message);
                navigate('/cart', {
                    state: {
                        discountPercent,
                        discountAmountState: discountAmount,
                        voucherCode: codeToApply,
                    },
                });
            }
        } catch (error) {
            toast.error(error.response?.data?.message || 'Mã ưu đãi không hợp lệ!');
        }
    };

    return (
        <main className="max-w-container-max mx-auto px-4 md:px-margin-desktop py-stack-lg space-y-stack-xl mt-20">
            {/* Hero Banner */}
            <section className="relative group mt-4 cursor-pointer" onClick={() => navigate('/restaurants')}>
                <div className="relative aspect-[21/9] md:aspect-[16/6] rounded-xl overflow-hidden shadow-lg bg-surface-container">
                    <div
                        className="w-full h-full bg-cover bg-center"
                        style={{ backgroundImage: "url('https://lh3.googleusercontent.com/aida-public/AB6AXuAGsBJaZ4ZMuNSjwiR4ghYA4hsDDRgsniC_U77VOvOjDTOaYhEy-knjMvgSqDpVFoNW7jSChJIJq3T6TCQjUNCLN35aEYm44xt9IACYRRv-0y1m5CWijSaquyOklQzPsWHKcrcmNQE92wgK7LQWi87v1xCnijDBCMDqaDewpwcQ7PgnIx56WKstTX9A_2t2Pt4W7abbh-YMROHuKYcjseoVjg6SuYI5-jSiVGnx0Pw1WGye_fujnAM')" }}
                    ></div>
                    <div className="absolute inset-0 bg-gradient-to-r from-black/70 via-black/45 to-transparent flex flex-col justify-center px-6 md:px-stack-xl">
                        <span className="bg-primary text-white text-label-sm px-3 py-1 rounded-full w-fit mb-stack-sm font-bold">
                            SĂN ƯU ĐÃI THÔNG MINH
                        </span>
                        <h2 className="text-white text-[24px] md:text-display-lg max-w-xl mb-stack-sm font-bold leading-tight">
                            Gọi Món Cao Cấp &amp; Tiệc Lớn<br />
                            <span className="text-secondary-fixed">Mở Khóa Giảm Giá Tự Động</span>
                        </h2>
                        <p className="text-white/85 text-sm max-w-lg hidden sm:block">
                            Mã ưu đãi được gắn trực tiếp trên các món đặc sản giá từ ${HIGH_PRICE_DISH_THRESHOLD}, cộng dồn thêm giảm 5%–10% khi đặt từ 3–5 phần trở lên.
                        </p>
                    </div>
                </div>
            </section>

            {/* Manual Voucher Input */}
            <section className="bg-surface-container-high p-6 md:p-stack-lg rounded-xl flex flex-col md:flex-row items-center justify-between gap-stack-md shadow-sm">
                <div className="flex items-center gap-stack-md w-full md:w-auto">
                    <span className="material-symbols-outlined text-primary text-[32px]" style={{ fontVariationSettings: "'FILL' 1" }}>
                        confirmation_number
                    </span>
                    <div>
                        <h3 className="font-headline-md text-on-surface font-bold">Bạn đã săn được mã ưu đãi?</h3>
                        <p className="text-body-md text-on-surface-variant">
                            Nhập mã tìm thấy trên món ăn cao cấp để áp dụng ngay cho giỏ hàng
                        </p>
                    </div>
                </div>
                <div className="flex flex-col sm:flex-row w-full md:w-[420px] gap-stack-sm">
                    <input
                        value={voucherInput}
                        onChange={(e) => setVoucherInput(e.target.value.toUpperCase())}
                        className="flex-1 rounded-xl border border-outline-variant focus:border-primary focus:ring-1 focus:ring-primary outline-none px-4 py-3 bg-surface-container-lowest text-body-md uppercase font-bold tracking-widest"
                        placeholder="Nhập mã đã săn..."
                        type="text"
                        onKeyDown={(e) => e.key === 'Enter' && handleApplyVoucher()}
                    />
                    <button
                        type="button"
                        onClick={() => handleApplyVoucher()}
                        className="bg-primary text-on-primary px-6 py-3 rounded-xl font-bold hover:bg-primary-container transition-colors whitespace-nowrap"
                    >
                        Áp dụng
                    </button>
                </div>
            </section>

            {/* Section 1: Bulk Quantity Automatic Incentives */}
            <section className="space-y-4">
                <div className="flex flex-wrap items-end justify-between gap-3">
                    <div>
                        <span className="text-xs font-bold uppercase tracking-wider text-primary">Ưu đãi tự động theo số lượng</span>
                        <h2 className="text-[22px] md:text-headline-lg font-bold text-on-surface mt-0.5">
                            Đặt càng nhiều — Giảm càng sâu
                        </h2>
                        <p className="text-body-md text-on-surface-variant">
                            Không cần nhập mã: hệ thống tự trừ chiết khấu khi giỏ hàng đạt mốc số lượng, và vẫn cộng dồn được cùng voucher!
                        </p>
                    </div>
                    <div className="px-4 py-2 rounded-full bg-surface-container-low border border-outline-variant/40 text-sm font-semibold text-on-surface">
                        Giỏ hàng hiện tại: <span className="text-primary font-bold">{totalCartQuantity} phần</span>
                        {bulkDiscountInfo.percent > 0 && (
                            <span className="ml-2 text-emerald-700 font-bold">(-{bulkDiscountInfo.percent}%)</span>
                        )}
                    </div>
                </div>

                <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                    {BULK_TIERS.map((tier) => {
                        const unlocked = totalCartQuantity >= tier.minQty;
                        const needed = Math.max(0, tier.minQty - totalCartQuantity);
                        return (
                            <div
                                key={tier.minQty}
                                className={`p-5 rounded-2xl border flex items-center justify-between gap-4 transition-all ${
                                    unlocked
                                        ? 'bg-emerald-50/70 border-emerald-300 shadow-sm'
                                        : 'bg-surface-container-lowest border-outline-variant/50'
                                }`}
                            >
                                <div className="flex items-start gap-3.5">
                                    <div
                                        className={`w-12 h-12 rounded-xl flex items-center justify-center shrink-0 font-extrabold text-lg ${
                                            unlocked ? 'bg-emerald-600 text-white' : 'bg-primary/10 text-primary'
                                        }`}
                                    >
                                        -{tier.percent}%
                                    </div>
                                    <div>
                                        <h3 className="font-bold text-base text-on-surface">{tier.label}</h3>
                                        <p className="text-xs text-on-surface-variant mt-1">
                                            {unlocked
                                                ? 'Đã mở khóa! Hệ thống sẽ tự động trừ trực tiếp ở Giỏ hàng & Thanh toán.'
                                                : `Thêm ${needed} phần bất kỳ nữa để tự động giảm thêm ${tier.percent}% tổng tiền món.`}
                                        </p>
                                    </div>
                                </div>

                                <button
                                    type="button"
                                    onClick={() => navigate(unlocked ? '/cart' : '/restaurants')}
                                    className={`px-4 py-2 rounded-xl text-xs font-bold whitespace-nowrap transition-colors ${
                                        unlocked
                                            ? 'bg-emerald-600 text-white hover:bg-emerald-700'
                                            : 'bg-primary text-white hover:bg-primary-container'
                                    }`}
                                >
                                    {unlocked ? 'Vào Giỏ hàng' : 'Chọn thêm món'}
                                </button>
                            </div>
                        );
                    })}
                </div>
            </section>

            {/* Section 2: Scattered Vouchers on High-Price Dishes */}
            <section className="space-y-4">
                <div>
                    <span className="text-xs font-bold uppercase tracking-wider text-primary">Rải rác trên thực đơn cao cấp</span>
                    <h2 className="text-[22px] md:text-headline-lg font-bold text-on-surface mt-0.5">
                        Săn mã ưu đãi theo từng món đặc biệt
                    </h2>
                    <p className="text-body-md text-on-surface-variant">
                        Các món ăn cao cấp từ ${HIGH_PRICE_DISH_THRESHOLD} trở lên được đính kèm mã giảm giá riêng — nhấn lưu mã hoặc xem chi tiết món để đặt ngay.
                    </p>
                </div>

                {isFoodListLoading ? (
                    <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
                        {[1, 2, 3].map((i) => (
                            <div key={i} className="h-44 bg-surface-container rounded-2xl animate-pulse"></div>
                        ))}
                    </div>
                ) : premiumDealFoods.length === 0 ? (
                    <div className="bg-surface-container-lowest border border-outline-variant/40 rounded-xl p-10 text-center">
                        <span className="material-symbols-outlined text-5xl text-outline-variant mb-3">local_offer</span>
                        <p className="font-bold text-on-surface">Hiện chưa có món cao cấp nào mở kèm mã</p>
                        <button
                            type="button"
                            onClick={() => navigate('/restaurants')}
                            className="mt-4 bg-primary text-on-primary px-6 py-2.5 rounded-xl font-bold"
                        >
                            Khám phá nhà hàng
                        </button>
                    </div>
                ) : (
                    <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
                        {premiumDealFoods.map(({ item, eff, offer }) => {
                            const isClaimed = claimedVoucherCodes.includes(offer.code);
                            return (
                                <div
                                    key={item.id}
                                    className="bg-surface-container-lowest rounded-2xl border border-outline-variant/40 overflow-hidden shadow-sm hover:shadow-md transition-shadow flex flex-col"
                                >
                                    <div
                                        className="relative h-40 bg-surface-container cursor-pointer overflow-hidden group"
                                        onClick={() => navigate(`/food/${item.id}`)}
                                    >
                                        <img
                                            src={`${url}/images/${item.image}`}
                                            alt={item.name}
                                            className="w-full h-full object-cover group-hover:scale-105 transition-transform duration-300"
                                            loading="lazy"
                                        />
                                        <span className="absolute top-3 left-3 bg-amber-500 text-white text-xs font-extrabold px-2.5 py-1 rounded-full shadow">
                                            {offer.discountText} · {offer.code}
                                        </span>
                                        <span className="absolute bottom-2.5 right-2.5 bg-black/75 text-white text-xs font-bold px-2.5 py-1 rounded-lg">
                                            ${eff.toFixed(2)}
                                        </span>
                                    </div>

                                    <div className="p-4 flex flex-col flex-1 justify-between gap-3">
                                        <div>
                                            {item.restaurant?.name && (
                                                <p className="text-[11px] font-bold text-secondary mb-0.5 truncate">
                                                    {item.restaurant.name}
                                                </p>
                                            )}
                                            <h3
                                                className="font-bold text-base text-on-surface line-clamp-1 cursor-pointer hover:text-primary"
                                                onClick={() => navigate(`/food/${item.id}`)}
                                            >
                                                {item.name}
                                            </h3>
                                            <p className="text-xs text-on-surface-variant mt-1 leading-relaxed">
                                                {offer.hintText}
                                            </p>
                                        </div>

                                        <div className="flex items-center gap-2 pt-2 border-t border-outline-variant/25">
                                            <button
                                                type="button"
                                                onClick={() => {
                                                    claimVoucher(offer.code);
                                                    setVoucherInput(offer.code);
                                                    toast.success(`Đã lưu mã ${offer.code}! Mã sẽ được gợi ý sẵn trong Giỏ hàng.`);
                                                }}
                                                className={`flex-1 py-2 px-3 rounded-xl text-xs font-bold transition-colors ${
                                                    isClaimed
                                                        ? 'bg-emerald-50 text-emerald-700 border border-emerald-300'
                                                        : 'bg-primary/10 text-primary hover:bg-primary hover:text-white'
                                                }`}
                                            >
                                                {isClaimed ? `✓ Đã lưu ${offer.code}` : `Săn mã ${offer.code}`}
                                            </button>
                                            <button
                                                type="button"
                                                onClick={() => navigate(`/food/${item.id}`)}
                                                className="py-2 px-3 rounded-xl text-xs font-bold bg-surface-container text-on-surface hover:bg-surface-container-high transition-colors whitespace-nowrap"
                                            >
                                                Xem món
                                            </button>
                                        </div>
                                    </div>
                                </div>
                            );
                        })}
                    </div>
                )}
            </section>
        </main>
    );
};

export default Vouchers;
