import React, { useState, useContext, useEffect } from 'react';
import Header from '../../components/Header/Header';
import ExploreMenu from '../../components/ExploreMenu/ExploreMenu';
import FoodDisplay from '../../components/FoodDisplay/FoodDisplay';
import AppDownload from '../../components/AppDownload/AppDownload';
import FlashSale from '../../components/FlashSale/FlashSale';
import FeaturedRestaurants from '../../components/FeaturedRestaurants/FeaturedRestaurants';
import PromoBanners from '../../components/PromoBanners/PromoBanners';
import PersonalizedRecommendations from '../../components/PersonalizedRecommendations/PersonalizedRecommendations';
import { CartContext } from '../../Context/CartContext';
import { foodApi } from '../../api/foodApi';

const DEFAULT_SECTION_ORDER = [
    'hero',
    'explore_menu',
    'flash_sale',
    'featured_restaurants',
    'food_display',
    'promo_banners',
    'recommendations',
    'app_download',
];

const Home = ({ setShowLogin }) => {
    const [category, setCategory] = useState('All');
    const [cmsSections, setCmsSections] = useState(null);
    const { searchTerm, setSearchTerm } = useContext(CartContext);
    const isSearching = searchTerm.trim().length > 0;

    useEffect(() => {
        if (isSearching) {
            setCategory('All');
        }
    }, [isSearching]);

    useEffect(() => {
        foodApi
            .getCmsSections()
            .then((res) => {
                if (res.data.success && Array.isArray(res.data.data) && res.data.data.length > 0) {
                    setCmsSections(res.data.data);
                }
            })
            .catch(() => {});
    }, []);

    const sectionMap = cmsSections
        ? new Map(cmsSections.map((s) => [s.sectionKey, s]))
        : new Map();

    const orderedKeys = cmsSections
        ? cmsSections.map((s) => s.sectionKey).filter((k) => k !== 'footer')
        : DEFAULT_SECTION_ORDER;

    const renderSection = (key) => {
        const meta = sectionMap.get(key) || null;
        if (cmsSections && !meta) return null;

        switch (key) {
            case 'hero':
                return <Header key={key} sectionMeta={meta} />;
            case 'explore_menu':
                return <ExploreMenu key={key} category={category} setCategory={setCategory} sectionMeta={meta} />;
            case 'flash_sale':
                return <FlashSale key={key} />;
            case 'featured_restaurants':
                return <FeaturedRestaurants key={key} setCategory={setCategory} />;
            case 'food_display':
                return <FoodDisplay key={key} category={category} />;
            case 'promo_banners':
                return <PromoBanners key={key} />;
            case 'recommendations':
                return <PersonalizedRecommendations key={key} onOpenLogin={() => setShowLogin?.(true)} />;
            case 'app_download':
                return <AppDownload key={key} />;
            default:
                return null;
        }
    };

    return (
        <div className="bg-background min-h-screen pt-4 pb-12">
            {!isSearching ? (
                orderedKeys.map(renderSection)
            ) : (
                <>
                    <div className="max-w-container-max mx-auto px-4 md:px-margin-desktop py-8 pt-28">
                        <div className="flex flex-wrap items-center justify-between gap-4 mb-2">
                            <h2 className="text-headline-md font-headline-md font-bold text-on-surface">
                                Kết quả tìm kiếm cho: "{searchTerm}"
                            </h2>
                            <button
                                type="button"
                                onClick={() => setSearchTerm('')}
                                className="text-label-md font-bold text-primary hover:underline"
                            >
                                Xóa bộ lọc tìm kiếm
                            </button>
                        </div>
                        <FoodDisplay category={category} />
                    </div>
                    <AppDownload />
                </>
            )}
        </div>
    );
};

export default Home;
