import React, { useState, useEffect, useContext, useCallback } from 'react';
import { useNavigate } from 'react-router-dom';
import { useQueryClient } from '@tanstack/react-query';
import { CartContext } from '../../Context/CartContext';
import { foodApi } from '../../api/foodApi';

const FlashSale = () => {
    const { url } = useContext(CartContext);
    const navigate = useNavigate();
    const queryClient = useQueryClient();

    // State chứa danh sách Flash Sale lấy từ API
    const [flashSales, setFlashSales] = useState([]);
    // State cho countdown — tính từ endsAt của flash sale đầu tiên
    const [timeLeft, setTimeLeft] = useState({ h: 0, m: 0, s: 0 });

    const fetchFlashSales = useCallback(async () => {
        try {
            const res = await foodApi.getActiveFlashSales();
            if (res.data.success) {
                setFlashSales(res.data.data || []);
            }
        } catch (error) {
            console.error("Không thể tải Flash Sale", error);
        }
    }, []);

    // Gọi API lấy danh sách Flash Sale đang active
    useEffect(() => {
        if (url) fetchFlashSales();
    }, [url, fetchFlashSales]);

    // Countdown thật từ endsAt — hết 8 tiếng tự động tải đợt Flash Sale ngẫu nhiên mới
    useEffect(() => {
        if (flashSales.length === 0) return;

        const targetTime = new Date(flashSales[0].endsAt).getTime();

        const updateTimer = () => {
            const now = new Date().getTime();
            const diff = targetTime - now;

            if (diff <= 0) {
                setTimeLeft({ h: 0, m: 0, s: 0 });
                return false;
            }

            const h = Math.floor(diff / (1000 * 60 * 60));
            const m = Math.floor((diff % (1000 * 60 * 60)) / (1000 * 60));
            const s = Math.floor((diff % (1000 * 60)) / 1000);
            setTimeLeft({ h, m, s });
            return true;
        };

        updateTimer();
        const timer = setInterval(() => {
            const stillRunning = updateTimer();
            if (!stillRunning) {
                clearInterval(timer);
                fetchFlashSales();
                queryClient.invalidateQueries({ queryKey: ['foodList'] });
            }
        }, 1000);

        return () => clearInterval(timer);
    }, [flashSales, fetchFlashSales, queryClient]);

    const format = (num) => num.toString().padStart(2, '0');

    // Không hiển thị gì nếu chưa có Flash Sale nào
    if (flashSales.length === 0) return null;

    return (
        <section className="bg-gradient-to-r from-[#FF9D2E] to-[#FF6B35] py-stack-lg mb-12 rounded-2xl mx-auto max-w-container-max px-4 md:px-margin-desktop mt-8 shadow-sm">
            <div className="flex flex-col md:flex-row md:items-center justify-between mb-6 text-on-primary gap-4">
                <div className="flex items-center gap-4">
                    <h2 className="text-headline-md font-headline-md text-white font-bold">⚡ Flash Sale</h2>
                    {/* Countdown thật từ endsAt server */}
                    <div className="flex gap-1 items-center">
                        <span className="bg-black/30 px-2 py-1 rounded text-label-md font-bold text-white min-w-[32px] text-center">{format(timeLeft.h)}</span>
                        <span className="text-white font-bold">:</span>
                        <span className="bg-black/30 px-2 py-1 rounded text-label-md font-bold text-white min-w-[32px] text-center">{format(timeLeft.m)}</span>
                        <span className="text-white font-bold">:</span>
                        <span className="bg-black/30 px-2 py-1 rounded text-label-md font-bold text-white min-w-[32px] text-center">{format(timeLeft.s)}</span>
                    </div>
                </div>
                <button onClick={() => navigate('/vouchers')} className="text-label-md font-label-md text-white flex items-center gap-1 hover:underline">
                    Xem tất cả ưu đãi <span className="material-symbols-outlined text-sm">chevron_right</span>
                </button>
            </div>
            
            <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 md:gap-gutter">
                {flashSales.map((item) => (
                    <div 
                        key={item.id} 
                        onClick={() => navigate(`/food/${item.foodId}`)}
                        className="bg-surface rounded-2xl overflow-hidden shadow-md card-hover relative group cursor-pointer"
                    >
                        {/* Badge giảm giá */}
                        <div className="absolute top-3 left-3 bg-primary text-on-primary px-2 py-1 rounded-lg text-label-sm font-bold shadow-sm z-10">
                            -{item.discountPercent}%
                        </div>
                        <div className="h-40 overflow-hidden bg-surface-container">
                            <img 
                                className="w-full h-full object-cover group-hover:scale-110 transition-transform duration-500" 
                                src={url + "/images/" + item.food.image} 
                                alt={item.food.name}
                                loading="lazy"
                            />
                        </div>
                        <div className="p-4">
                            <h3 className="text-label-md font-headline-md line-clamp-1 mb-1">{item.food.name}</h3>
                            <div className="flex items-center gap-2 mt-2">
                                {/* Giá sale từ server */}
                                <span className="text-primary font-bold text-[16px]">${Number(item.salePrice).toFixed(2)}</span>
                                {/* Giá gốc bị gạch ngang */}
                                <span className="text-on-surface-variant line-through text-label-sm">${Number(item.food.price).toFixed(2)}</span>
                            </div>
                        </div>
                    </div>
                ))}
            </div>
        </section>
    );
};

export default FlashSale;

