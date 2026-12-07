import React, { useContext, useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { foodApi } from '../../api/foodApi';
import { AuthContext } from '../../Context/AuthContext';

const PromoBanners = () => {
    const navigate = useNavigate();
    const { url } = useContext(AuthContext);
    const [banners, setBanners] = useState([]);

    useEffect(() => {
        foodApi
            .getPublicBanners('home_top')
            .then((res) => {
                if (res.data.success && Array.isArray(res.data.data)) {
                    setBanners(res.data.data);
                }
            })
            .catch(() => {});
    }, []);

    const scrollToDownload = () => {
        document.getElementById('app-download')?.scrollIntoView({ behavior: 'smooth' });
    };

    const handleBannerClick = (link) => {
        if (!link) return;
        if (link.startsWith('http://') || link.startsWith('https://')) {
            window.open(link, '_blank', 'noopener,noreferrer');
        } else {
            navigate(link);
        }
    };

    return (
        <section className="max-w-container-max mx-auto px-4 md:px-margin-desktop py-stack-lg mb-8">
            {banners.length > 0 ? (
                <div className="grid md:grid-cols-2 gap-4 md:gap-gutter">
                    {banners.map((banner) => (
                        <div
                            key={banner.id}
                            onClick={() => handleBannerClick(banner.link)}
                            className={`h-48 rounded-2xl overflow-hidden relative flex items-end p-6 md:p-8 group shadow-md hover:shadow-lg transition-shadow bg-surface-container ${
                                banner.link ? 'cursor-pointer' : ''
                            }`}
                        >
                            <img
                                src={`${url}/images/${banner.image}`}
                                alt={banner.title}
                                className="absolute inset-0 w-full h-full object-cover group-hover:scale-105 transition-transform duration-500"
                            />
                            <div className="absolute inset-0 bg-gradient-to-t from-black/75 via-black/30 to-transparent" />
                            <div className="relative z-10 text-white">
                                <h3 className="text-[20px] md:text-headline-md font-headline-md font-bold leading-tight">
                                    {banner.title}
                                </h3>
                                {banner.subtitle && (
                                    <p className="text-label-md opacity-90 mt-1 line-clamp-1">{banner.subtitle}</p>
                                )}
                                {banner.link && (
                                    <span className="text-label-sm bg-primary/90 inline-block px-3 py-1 rounded-full mt-2 font-bold">
                                        {banner.ctaText || 'Khám phá ngay →'}
                                    </span>
                                )}
                            </div>
                        </div>
                    ))}
                </div>
            ) : (
                <div className="grid md:grid-cols-2 gap-4 md:gap-gutter">
                    <div
                        onClick={() => navigate('/vouchers')}
                        className="h-48 rounded-2xl bg-green-600 overflow-hidden relative flex items-center p-6 md:p-8 group cursor-pointer shadow-md hover:shadow-lg transition-shadow"
                    >
                        <div className="relative z-10 text-white max-w-[70%]">
                            <h3 className="text-[20px] md:text-headline-md font-headline-md mb-2 font-bold leading-tight">
                                Săn mã giảm giá hôm nay
                            </h3>
                            <p className="text-label-md opacity-90 bg-black/20 inline-block px-3 py-1 rounded-full mt-2">
                                Xem các ưu đãi đang mở →
                            </p>
                        </div>
                        <div className="absolute right-[-20px] top-[-20px] opacity-20 transform scale-[2] md:scale-[2.5] group-hover:rotate-12 transition-transform duration-500 pointer-events-none">
                            <span className="material-symbols-outlined text-[120px]" style={{ fontVariationSettings: "'FILL' 1" }}>
                                local_shipping
                            </span>
                        </div>
                    </div>

                    <div
                        onClick={scrollToDownload}
                        className="h-48 rounded-2xl bg-secondary-container overflow-hidden relative flex items-center p-6 md:p-8 group cursor-pointer shadow-md hover:shadow-lg transition-shadow"
                    >
                        <div className="relative z-10 text-white max-w-[70%]">
                            <h3 className="text-[20px] md:text-headline-md font-headline-md mb-2 font-bold leading-tight">
                                Đặt món tiện lợi trên Mobile
                            </h3>
                            <p className="text-label-md opacity-90 mt-2">Theo dõi đơn hàng mọi lúc mọi nơi</p>
                        </div>
                        <div className="absolute right-[-20px] top-[-20px] opacity-20 transform scale-[2] md:scale-[2.5] group-hover:-rotate-12 transition-transform duration-500 pointer-events-none">
                            <span className="material-symbols-outlined text-[120px]" style={{ fontVariationSettings: "'FILL' 1" }}>
                                smartphone
                            </span>
                        </div>
                    </div>
                </div>
            )}
        </section>
    );
};

export default PromoBanners;
