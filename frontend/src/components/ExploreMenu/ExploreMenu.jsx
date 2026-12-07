import React, { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { foodApi } from '../../api/foodApi.js';
import { FALLBACK_CATEGORIES, getCategoryEmoji, toCategorySlug } from '../../constants/categories';

const ExploreMenu = ({ category, sectionMeta = null }) => {
    const navigate = useNavigate();
    const [categories, setCategories] = useState(FALLBACK_CATEGORIES);

    useEffect(() => {
        foodApi
            .getPublicCategories()
            .then((res) => {
                if (res.data.success && Array.isArray(res.data.data) && res.data.data.length > 0) {
                    setCategories(res.data.data);
                }
            })
            .catch(() => {});
    }, []);

    return (
        <section className="max-w-container-max mx-auto px-4 md:px-margin-desktop py-stack-lg" id="explore-menu">
            <div className="flex flex-wrap items-end justify-between gap-4 mb-6">
                <div>
                    <h2 className="text-headline-md font-headline-md mb-2 font-bold">
                        {sectionMeta?.title || 'Khám phá thực đơn'}
                    </h2>
                    <p className="text-body-md text-on-surface-variant max-w-2xl">
                        {sectionMeta?.subtitle || 'Thỏa mãn vị giác của bạn với các danh mục ẩm thực phong phú của chúng tôi.'}
                    </p>
                </div>
                <button
                    type="button"
                    onClick={() => navigate('/category/all')}
                    className="text-primary hover:underline text-label-md font-bold inline-flex items-center gap-1"
                >
                    Xem tất cả món
                    <span className="material-symbols-outlined text-[18px]">chevron_right</span>
                </button>
            </div>

            <div className="flex gap-8 overflow-x-auto hide-scrollbar pb-4 pt-2">
                {categories.map((item) => {
                    const isActive = category === item.name;
                    const emoji = getCategoryEmoji(item.name);

                    return (
                        <button
                            key={item.slug || item.name}
                            type="button"
                            onClick={() => navigate(`/category/${toCategorySlug(item)}`)}
                            className="flex flex-col items-center gap-2 group min-w-[64px]"
                        >
                            <div
                                className={`w-16 h-16 rounded-full flex items-center justify-center transition-transform ${
                                    isActive
                                        ? 'bg-primary-container scale-110 shadow-md'
                                        : 'bg-surface-container-high group-hover:scale-110'
                                }`}
                            >
                                <span className="text-3xl">{emoji}</span>
                            </div>
                            <span
                                className={`text-label-md font-label-md whitespace-nowrap ${
                                    isActive ? 'text-primary font-bold' : 'text-on-surface'
                                }`}
                            >
                                {item.name}
                            </span>
                        </button>
                    );
                })}
            </div>
        </section>
    );
};

export default ExploreMenu;
