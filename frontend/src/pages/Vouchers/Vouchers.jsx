import React, { useState, useContext, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { toast } from 'react-toastify';
import { CartContext } from "../../Context/CartContext.jsx";
import { voucherApi } from "../../api/voucherApi.js";

const Vouchers = () => {
    const navigate = useNavigate();
    const [voucherInput, setVoucherInput] = useState('');
    const [vouchers, setVouchers] = useState([]);
    const [loading, setLoading] = useState(true);
    const { totalAmount } = useContext(CartContext);

    useEffect(() => {
        const fetchVouchers = async () => {
            try {
                const res = await voucherApi.list();
                if (res.data.success) {
                    setVouchers(res.data.data || []);
                }
            } catch (error) {
                console.error("Không thể tải danh sách voucher", error);
            } finally {
                setLoading(false);
            }
        };
        fetchVouchers();
    }, []);

    const handleApplyVoucher = async (codeOverride = null) => {
        const codeToApply = (codeOverride || voucherInput).trim().toUpperCase();
        if (!codeToApply) {
            toast.warning("Vui lòng nhập mã ưu đãi");
            return;
        }

        try {
            const response = await voucherApi.apply(codeToApply, totalAmount);
            if (response.data.success) {
                const { discountPercent, discountAmount } = response.data.data;
                toast.success(response.data.message);
                navigate('/cart', {
                    state: {
                        discountPercent,
                        discountAmountState: discountAmount,
                        voucherCode: codeToApply
                    }
                });
            }
        } catch (error) {
            toast.error(error.response?.data?.message || "Mã ưu đãi không hợp lệ!");
        }
    };

    return (
        <main className="max-w-container-max mx-auto px-4 md:px-margin-desktop py-stack-lg space-y-stack-xl mt-20">
            <section className="relative group mt-4 cursor-pointer" onClick={() => navigate('/restaurants')}>
                <div className="relative aspect-[21/9] md:aspect-[16/6] rounded-xl overflow-hidden shadow-lg bg-surface-container">
                    <div
                        className="w-full h-full bg-cover bg-center"
                        style={{ backgroundImage: "url('https://lh3.googleusercontent.com/aida-public/AB6AXuAGsBJaZ4ZMuNSjwiR4ghYA4hsDDRgsniC_U77VOvOjDTOaYhEy-knjMvgSqDpVFoNW7jSChJIJq3T6TCQjUNCLN35aEYm44xt9IACYRRv-0y1m5CWijSaquyOklQzPsWHKcrcmNQE92wgK7LQWi87v1xCnijDBCMDqaDewpwcQ7PgnIx56WKstTX9A_2t2Pt4W7abbh-YMROHuKYcjseoVjg6SuYI5-jSiVGnx0Pw1WGye_fujnAM')" }}
                    ></div>
                    <div className="absolute inset-0 bg-gradient-to-r from-black/60 to-transparent flex flex-col justify-center px-6 md:px-stack-xl">
                        <span className="bg-primary text-white text-label-sm px-3 py-1 rounded-full w-fit mb-stack-sm font-bold">DEAL TUẦN NÀY</span>
                        <h2 className="text-white text-[24px] md:text-display-lg max-w-lg mb-stack-md font-bold leading-tight">Tiệc Sang Giá Xịn<br /><span className="text-secondary-fixed">Ưu đãi hấp dẫn</span></h2>
                    </div>
                </div>
            </section>

            <section className="bg-surface-container-high p-6 md:p-stack-lg rounded-xl flex flex-col md:flex-row items-center justify-between gap-stack-md shadow-sm">
                <div className="flex items-center gap-stack-md w-full md:w-auto">
                    <span className="material-symbols-outlined text-primary text-[32px]" style={{ fontVariationSettings: "'FILL' 1" }}>confirmation_number</span>
                    <div>
                        <h3 className="font-headline-md text-on-surface font-bold">Bạn có mã ưu đãi?</h3>
                        <p className="text-body-md text-on-surface-variant">Nhập mã để nhận ngay giảm giá cho giỏ hàng</p>
                    </div>
                </div>
                <div className="flex flex-col sm:flex-row w-full md:w-[400px] gap-stack-sm">
                    <input
                        value={voucherInput}
                        onChange={(e) => setVoucherInput(e.target.value.toUpperCase())}
                        className="flex-1 rounded-xl border border-outline-variant focus:border-primary focus:ring-1 focus:ring-primary outline-none px-4 py-3 bg-surface-container-lowest text-body-md uppercase font-bold tracking-widest"
                        placeholder="Ví dụ: TOMATO2026"
                        type="text"
                        onKeyDown={(e) => e.key === 'Enter' && handleApplyVoucher()}
                    />
                    <button
                        onClick={() => handleApplyVoucher()}
                        className="bg-primary text-on-primary px-6 py-3 rounded-xl font-bold hover:bg-primary-container transition-colors whitespace-nowrap"
                    >
                        Áp dụng
                    </button>
                </div>
            </section>

            <section className="space-y-stack-lg">
                <div>
                    <h2 className="text-[24px] md:text-headline-lg font-bold text-on-surface">Ưu đãi đang hoạt động</h2>
                    <p className="text-body-md text-on-surface-variant">Chọn voucher bên dưới để áp dụng trực tiếp cho đơn hàng hiện tại</p>
                </div>

                {loading ? (
                    <div className="grid grid-cols-1 lg:grid-cols-2 gap-4 md:gap-gutter">
                        {[1, 2].map((i) => (
                            <div key={i} className="h-32 bg-surface-container rounded-xl animate-pulse"></div>
                        ))}
                    </div>
                ) : vouchers.length === 0 ? (
                    <div className="bg-surface-container-lowest border border-outline-variant/40 rounded-xl p-10 text-center">
                        <span className="material-symbols-outlined text-5xl text-outline-variant mb-3">local_offer</span>
                        <p className="font-bold text-on-surface">Hiện chưa có mã giảm giá nào đang mở</p>
                        <p className="text-sm text-on-surface-variant mt-1">Quay lại sau hoặc tiếp tục chọn món ngon trên thực đơn nhé!</p>
                        <button onClick={() => navigate('/')} className="mt-4 bg-primary text-on-primary px-6 py-2.5 rounded-xl font-bold">
                            Xem thực đơn
                        </button>
                    </div>
                ) : (
                    <div className="grid grid-cols-1 lg:grid-cols-2 gap-4 md:gap-gutter">
                        {vouchers.map((v) => {
                            const usagePercent = v.maxUses > 0 ? Math.min(100, Math.round((v.usedCount / v.maxUses) * 100)) : 0;
                            return (
                                <div key={v.id} className="bg-surface-container-lowest p-6 flex flex-col sm:flex-row gap-4 sm:gap-stack-lg items-center relative shadow-sm border border-outline-variant hover:shadow-md transition-shadow rounded-xl overflow-hidden">
                                    <div className="w-16 h-16 rounded-full bg-primary/10 text-primary flex items-center justify-center shrink-0">
                                        <span className="material-symbols-outlined text-3xl">confirmation_number</span>
                                    </div>
                                    <div className="flex-1 w-full">
                                        <div className="flex justify-between items-start gap-2">
                                            <div>
                                                <h4 className="font-headline-md text-primary font-bold text-[20px]">
                                                    Giảm {v.discountType === 'percent' ? `${v.discount}%` : `$${v.discount}`}
                                                </h4>
                                                <p className="font-label-md text-on-surface font-bold">Mã: {v.code}</p>
                                            </div>
                                            <span className="text-[11px] bg-surface-container-low text-secondary px-2 py-1 rounded border border-secondary/20 font-bold whitespace-nowrap">
                                                Còn {Math.max(0, v.maxUses - v.usedCount)} lượt
                                            </span>
                                        </div>
                                        <div className="mt-4 space-y-2">
                                            <div className="flex justify-between text-label-sm text-on-surface-variant font-bold">
                                                <span>Đơn tối thiểu ${v.minOrder}</span>
                                                <span>HSD: {new Date(v.expiresAt).toLocaleDateString('vi-VN')}</span>
                                            </div>
                                            <div className="w-full bg-surface-container-low h-1.5 rounded-full overflow-hidden">
                                                <div className="bg-primary h-full rounded-full" style={{ width: `${usagePercent}%` }}></div>
                                            </div>
                                        </div>
                                    </div>
                                    <button
                                        onClick={() => {
                                            setVoucherInput(v.code);
                                            if (totalAmount > 0) {
                                                handleApplyVoucher(v.code);
                                            } else {
                                                navigator.clipboard?.writeText(v.code);
                                                toast.info(`Đã chọn mã ${v.code}. Hãy thêm món vào giỏ để áp dụng!`);
                                            }
                                        }}
                                        className="bg-primary text-on-primary px-6 py-2.5 rounded-xl font-bold h-fit hover:bg-primary-container transition-colors w-full sm:w-auto whitespace-nowrap"
                                    >
                                        Dùng ngay
                                    </button>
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
