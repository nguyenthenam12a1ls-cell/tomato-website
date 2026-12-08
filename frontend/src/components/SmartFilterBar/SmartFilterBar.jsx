import React from 'react';
import { countActiveSmartFilters, DEFAULT_SMART_FILTERS } from '../../utils/smartFilters';

const SmartFilterBar = ({
    filters,
    onChange,
    totalCount = null,
    className = '',
}) => {
    const activeCount = countActiveSmartFilters(filters);

    const updateField = (key, value) => {
        onChange({ ...filters, [key]: value });
    };

    const toggleDeals = () => updateField('onlyDeals', !filters.onlyDeals);
    const toggleTopRated = () => updateField('minRating', filters.minRating === 4.5 ? 0 : 4.5);
    const toggleFastDelivery = () => updateField('maxDeliveryMinutes', filters.maxDeliveryMinutes === 30 ? 0 : 30);

    return (
        <div className={`bg-surface-container-lowest rounded-2xl border border-outline-variant/40 p-4 shadow-sm space-y-3 ${className}`}>
            {/* Quick Toggle Pills Row */}
            <div className="flex flex-wrap items-center justify-between gap-2">
                <div className="flex flex-wrap items-center gap-2">
                    <span className="text-xs font-bold text-on-surface-variant flex items-center gap-1 mr-1">
                        <span className="material-symbols-outlined text-[16px] text-primary">tune</span>
                        Bộ lọc nhanh:
                    </span>

                    <button
                        type="button"
                        onClick={toggleDeals}
                        className={`px-3 py-1.5 rounded-full text-xs font-bold border transition-colors ${
                            filters.onlyDeals
                                ? 'bg-primary text-white border-primary shadow-sm'
                                : 'bg-surface-container-low text-on-surface border-outline-variant/40 hover:border-primary'
                        }`}
                    >
                        🔥 Đang ưu đãi
                    </button>

                    <button
                        type="button"
                        onClick={toggleTopRated}
                        className={`px-3 py-1.5 rounded-full text-xs font-bold border transition-colors ${
                            filters.minRating === 4.5
                                ? 'bg-amber-500 text-white border-amber-500 shadow-sm'
                                : 'bg-surface-container-low text-on-surface border-outline-variant/40 hover:border-amber-500'
                        }`}
                    >
                        ★ Từ 4.5+
                    </button>

                    <button
                        type="button"
                        onClick={toggleFastDelivery}
                        className={`px-3 py-1.5 rounded-full text-xs font-bold border transition-colors ${
                            filters.maxDeliveryMinutes === 30
                                ? 'bg-emerald-600 text-white border-emerald-600 shadow-sm'
                                : 'bg-surface-container-low text-on-surface border-outline-variant/40 hover:border-emerald-600'
                        }`}
                    >
                        ⚡ Giao nhanh ≤ 30p
                    </button>
                </div>

                <div className="flex items-center gap-3">
                    {totalCount !== null && (
                        <span className="text-xs font-semibold text-on-surface-variant">
                            <strong className="text-primary">{totalCount}</strong> món phù hợp
                        </span>
                    )}
                    {activeCount > 0 && (
                        <button
                            type="button"
                            onClick={() => onChange({ ...DEFAULT_SMART_FILTERS })}
                            className="text-xs font-bold text-error hover:underline flex items-center gap-1"
                        >
                            <span className="material-symbols-outlined text-[15px]">filter_alt_off</span>
                            Xóa lọc ({activeCount})
                        </button>
                    )}
                </div>
            </div>

            {/* Detailed Smart Filter Controls */}
            <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-5 gap-2.5 pt-2.5 border-t border-outline-variant/25">
                <select
                    aria-label="Lọc theo đánh giá"
                    value={String(filters.minRating)}
                    onChange={(e) => updateField('minRating', Number(e.target.value))}
                    className="bg-surface-container-low border border-outline-variant/40 rounded-xl px-3 py-2 text-xs font-semibold text-on-surface outline-none focus:border-primary"
                >
                    <option value="0">Đánh giá: Tất cả</option>
                    <option value="4.5">★ Từ 4.5 sao trở lên</option>
                    <option value="4">★ Từ 4.0 sao trở lên</option>
                    <option value="3.5">★ Từ 3.5 sao trở lên</option>
                </select>

                <select
                    aria-label="Lọc theo khoảng giá"
                    value={filters.priceRange}
                    onChange={(e) => updateField('priceRange', e.target.value)}
                    className="bg-surface-container-low border border-outline-variant/40 rounded-xl px-3 py-2 text-xs font-semibold text-on-surface outline-none focus:border-primary"
                >
                    <option value="all">Khoảng giá: Tất cả</option>
                    <option value="under12">Tiết kiệm (&lt; $12)</option>
                    <option value="12to20">Phổ thông ($12 – $20)</option>
                    <option value="over20">Cao cấp (&gt; $20)</option>
                </select>

                <select
                    aria-label="Lọc theo thời gian giao hàng"
                    value={String(filters.maxDeliveryMinutes)}
                    onChange={(e) => updateField('maxDeliveryMinutes', Number(e.target.value))}
                    className="bg-surface-container-low border border-outline-variant/40 rounded-xl px-3 py-2 text-xs font-semibold text-on-surface outline-none focus:border-primary"
                >
                    <option value="0">Giao hàng: Mọi thời gian</option>
                    <option value="25">Siêu tốc ≤ 25 phút</option>
                    <option value="30">Nhanh ≤ 30 phút</option>
                    <option value="40">Trong ≤ 40 phút</option>
                </select>

                <select
                    aria-label="Lọc theo chế độ ăn"
                    value={filters.dietary}
                    onChange={(e) => updateField('dietary', e.target.value)}
                    className="bg-surface-container-low border border-outline-variant/40 rounded-xl px-3 py-2 text-xs font-semibold text-on-surface outline-none focus:border-primary"
                >
                    <option value="all">Chế độ ăn: Tất cả</option>
                    <option value="vegetarian">🥦 Món chay</option>
                    <option value="healthy">🥗 Healthy / Ít calo</option>
                    <option value="high_protein">💪 Giàu đạm (High Protein)</option>
                    <option value="non_spicy">🌿 Không cay</option>
                </select>

                <select
                    aria-label="Sắp xếp kết quả"
                    value={filters.sortBy}
                    onChange={(e) => updateField('sortBy', e.target.value)}
                    className="col-span-2 sm:col-span-1 bg-surface-container-low border border-outline-variant/40 rounded-xl px-3 py-2 text-xs font-semibold text-on-surface outline-none focus:border-primary"
                >
                    <option value="default">Sắp xếp: Mặc định</option>
                    <option value="rating_desc">Đánh giá cao nhất</option>
                    <option value="price_asc">Giá thấp → cao</option>
                    <option value="price_desc">Giá cao → thấp</option>
                    <option value="delivery_asc">Giao nhanh nhất</option>
                </select>
            </div>
        </div>
    );
};

export default SmartFilterBar;
