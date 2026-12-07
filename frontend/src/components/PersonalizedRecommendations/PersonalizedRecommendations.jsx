import React, { useContext, useState, useEffect } from 'react';
import { CartContext } from '../../Context/CartContext';
import { useAuth } from '../../Context/AuthContext';
import { useNavigate } from 'react-router-dom';
import { foodApi } from '../../api/foodApi';

const PersonalizedRecommendations = ({ onOpenLogin }) => {
    const { addToCart, url: cartUrl } = useContext(CartContext);
    const { token, url } = useAuth();
    const navigate = useNavigate();

    const [recommendations, setRecommendations] = useState([]);
    const [loading, setLoading] = useState(false);

    useEffect(() => {
        const fetchRecommendations = async () => {
            // Nếu chưa đăng nhập, không gọi API
            if (!token || !url) return;

            setLoading(true);
            try {
                const res = await foodApi.getRecommendations();
                if (res.data.success) {
                    setRecommendations(res.data.data);
                }
            } catch (error) {
                console.error("Không thể tải gợi ý món ăn", error);
            } finally {
                setLoading(false);
            }
        };

        fetchRecommendations();
    }, [token, url]);

    // Chưa đăng nhập → hiện banner mời đăng nhập
    if (!token) {
        return (
            <section className="max-w-container-max mx-auto px-4 md:px-margin-desktop py-stack-lg mb-8">
                <div className="bg-surface-container rounded-2xl p-8 text-center border border-outline-variant/30">
                    <span className="material-symbols-outlined text-[48px] text-primary mb-3" style={{ fontVariationSettings: "'FILL' 1" }}>recommend</span>
                    <h2 className="text-headline-md font-bold mb-2">Gợi ý cá nhân hóa</h2>
                    <p className="text-on-surface-variant mb-4">Đăng nhập để xem gợi ý món ăn dựa trên lịch sử của bạn</p>
                    <button
                        onClick={() => onOpenLogin ? onOpenLogin() : navigate('/')}
                        className="bg-primary text-white px-6 py-2 rounded-xl font-bold hover:opacity-90 transition-opacity"
                    >
                        Đăng nhập ngay
                    </button>
                </div>
            </section>
        );
    }

    // Đang loading → hiện skeleton
    if (loading) {
        return (
            <section className="max-w-container-max mx-auto px-4 md:px-margin-desktop py-stack-lg mb-8">
                <div className="h-6 w-64 bg-surface-container rounded mb-6 animate-pulse"></div>
                <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
                    {[1, 2, 3, 4].map(i => (
                        <div key={i} className="bg-surface-container rounded-2xl overflow-hidden animate-pulse">
                            <div className="aspect-[16/9] bg-surface-container-high"></div>
                            <div className="p-4 space-y-2">
                                <div className="h-4 bg-surface-container-high rounded w-3/4"></div>
                                <div className="h-4 bg-surface-container-high rounded w-1/2"></div>
                            </div>
                        </div>
                    ))}
                </div>
            </section>
        );
    }

    // Không có gợi ý → ẩn section
    if (recommendations.length === 0) return null;

    return (
        <section className="max-w-container-max mx-auto px-4 md:px-margin-desktop py-stack-lg mb-8">
            <h2 className="text-headline-md font-headline-md font-bold mb-6">
                Dựa trên lịch sử đặt món của bạn
            </h2>
            <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 md:gap-gutter">
                {recommendations.map((food) => (
                    <div
                        key={food.id}
                        className="bg-surface rounded-2xl overflow-hidden shadow-md card-hover border border-outline-variant/20 flex flex-col cursor-pointer group"
                        onClick={() => navigate(`/food/${food.id}`)}
                    >
                        <div className="aspect-[16/9] overflow-hidden">
                            <img
                                className="w-full h-full object-cover group-hover:scale-105 transition-transform duration-500"
                                src={(url || cartUrl) + "/images/" + food.image}
                                alt={food.name}
                                onError={(e) => {
                                    e.currentTarget.onerror = null;
                                    e.currentTarget.src = '/header_img.png';
                                }}
                            />
                        </div>
                        <div className="p-4 flex justify-between items-center bg-surface flex-grow">
                            <div className="pr-2">
                                <h4 className="text-label-md font-bold line-clamp-1 mb-1">{food.name}</h4>
                                <span className="text-primary font-bold">${Number(food.price).toFixed(2)}</span>
                            </div>
                            <button
                                onClick={(e) => {
                                    e.stopPropagation();
                                    addToCart(food.id);
                                }}
                                className="bg-surface-container-low text-primary w-10 h-10 rounded-full flex items-center justify-center hover:bg-primary hover:text-on-primary transition-colors shrink-0"
                            >
                                <span className="material-symbols-outlined text-[20px]" style={{ fontVariationSettings: "'FILL' 0" }}>add</span>
                            </button>
                        </div>
                    </div>
                ))}
            </div>
        </section>
    );
};

export default PersonalizedRecommendations;
