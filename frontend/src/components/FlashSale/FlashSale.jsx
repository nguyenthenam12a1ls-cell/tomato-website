import React, { useState, useEffect, useContext } from 'react';
import { useNavigate } from 'react-router-dom';
import { CartContext } from '../../Context/CartContext';

const FlashSale = () => {
    const [timeLeft, setTimeLeft] = useState({ h: 2, m: 45, s: 12 });
    const { food_list, url } = useContext(CartContext);
    const navigate = useNavigate();

    useEffect(() => {
        const timer = setInterval(() => {
            setTimeLeft(prev => {
                let { h, m, s } = prev;
                s--;
                if (s < 0) {
                    s = 59;
                    m--;
                    if (m < 0) {
                        m = 59;
                        h--;
                        if (h < 0) h = 23;
                    }
                }
                return { h, m, s };
            });
        }, 1000);
        return () => clearInterval(timer);
    }, []);

    const format = (num) => num.toString().padStart(2, '0');

    // Use actual food items for flash sale instead of hardcoded ones
    const flashSales = food_list && food_list.length >= 4 
        ? food_list.slice(0, 4).map(item => ({
            id: item.id || item._id,
            title: item.name,
            image: url + "/images/" + item.image,
            price: "$" + Number(item.price).toFixed(2),
            oldPrice: "$" + (Number(item.price) * 1.5).toFixed(2),
            discount: "-33%"
        }))
        : [];

    const handleCardClick = (id) => {
        navigate(`/food/${id}`);
    };

    if (flashSales.length === 0) return null;

    return (
        <section className="bg-gradient-to-r from-[#FF9D2E] to-[#FF6B35] py-stack-lg mb-12 rounded-2xl mx-auto max-w-container-max px-4 md:px-margin-desktop mt-8 shadow-sm">
            <div className="flex flex-col md:flex-row md:items-center justify-between mb-6 text-on-primary gap-4">
                <div className="flex items-center gap-4">
                    <h2 className="text-headline-md font-headline-md text-white font-bold">⚡ Flash Sale</h2>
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
                {flashSales.map((item, index) => (
                    <div 
                        key={index} 
                        onClick={() => handleCardClick(item.id)}
                        className="bg-surface rounded-2xl overflow-hidden shadow-md card-hover relative group cursor-pointer"
                    >
                        <div className="absolute top-3 left-3 bg-primary text-on-primary px-2 py-1 rounded-lg text-label-sm font-bold shadow-sm z-10">{item.discount}</div>
                        <div className="h-40 overflow-hidden bg-surface-container">
                            <img className="w-full h-full object-cover group-hover:scale-110 transition-transform duration-500" src={item.image} alt={item.title} />
                        </div>
                        <div className="p-4">
                            <h3 className="text-label-md font-headline-md line-clamp-1 mb-1">{item.title}</h3>
                            <div className="flex items-center gap-2 mt-2">
                                <span className="text-primary font-bold text-[16px]">{item.price}</span>
                                <span className="text-on-surface-variant line-through text-label-sm">{item.oldPrice}</span>
                            </div>
                        </div>
                    </div>
                ))}
            </div>
        </section>
    );
};

export default FlashSale;
