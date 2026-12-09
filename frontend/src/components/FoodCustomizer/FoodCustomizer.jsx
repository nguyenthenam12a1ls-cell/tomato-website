import React from 'react';
import { getCustomizationConfig } from '../../utils/foodCustomization';

const FoodCustomizer = ({ food, selection, onChange }) => {
    const config = getCustomizationConfig(food);
    const { sizes = [], toppings = [], preferences = {} } = config;

    const toggleTopping = (code) => {
        const current = selection.toppingCodes || [];
        const next = current.includes(code)
            ? current.filter((c) => c !== code)
            : [...current, code];
        onChange({ ...selection, toppingCodes: next });
    };

    const toggleExcluded = (ing) => {
        const current = selection.excludedIngredients || [];
        const next = current.includes(ing)
            ? current.filter((i) => i !== ing)
            : [...current, ing];
        onChange({ ...selection, excludedIngredients: next });
    };

    return (
        <div className="space-y-4 mt-4 pt-4 border-t border-outline-variant/40">
            {/* 1. Food Size Selection */}
            {sizes.length > 0 && (
                <div>
                    <div className="flex items-center justify-between mb-2">
                        <span className="text-xs font-bold uppercase tracking-wider text-on-surface">
                            1. Chọn kích cỡ
                        </span>
                        <span className="text-[11px] text-on-surface-variant">Bắt buộc · Chọn 1</span>
                    </div>
                    <div className="grid grid-cols-3 gap-2">
                        {sizes.map((size) => {
                            const active = (selection.sizeCode || sizes[0].code) === size.code;
                            return (
                                <button
                                    key={size.code}
                                    type="button"
                                    onClick={() => onChange({ ...selection, sizeCode: size.code })}
                                    className={`p-2.5 rounded-xl border text-left transition-all ${
                                        active
                                            ? 'bg-primary/10 border-primary text-primary shadow-sm'
                                            : 'bg-surface-container-low/60 border-outline-variant/50 text-on-surface hover:border-primary/50'
                                    }`}
                                >
                                    <p className="text-xs font-extrabold">{size.code}</p>
                                    <p className="text-[11px] text-on-surface-variant truncate">{size.label}</p>
                                    <p className="text-[11px] font-bold mt-0.5">
                                        {size.priceDelta > 0 ? `+$${Number(size.priceDelta).toFixed(2)}` : 'Mặc định'}
                                    </p>
                                </button>
                            );
                        })}
                    </div>
                </div>
            )}

            {/* 2. Topping & Add-ons */}
            {toppings.length > 0 && (
                <div>
                    <div className="flex items-center justify-between mb-2">
                        <span className="text-xs font-bold uppercase tracking-wider text-on-surface">
                            2. Topping &amp; Thêm món kèm
                        </span>
                        <span className="text-[11px] text-on-surface-variant">Tùy chọn nhiều</span>
                    </div>
                    <div className="grid grid-cols-1 sm:grid-cols-2 gap-2">
                        {toppings.map((topping) => {
                            const checked = (selection.toppingCodes || []).includes(topping.code);
                            return (
                                <button
                                    key={topping.code}
                                    type="button"
                                    onClick={() => toggleTopping(topping.code)}
                                    className={`px-3 py-2 rounded-xl border text-xs flex items-center justify-between gap-2 transition-all ${
                                        checked
                                            ? 'bg-primary/10 border-primary text-primary font-bold'
                                            : 'bg-surface-container-lowest border-outline-variant/50 text-on-surface hover:border-primary/40'
                                    }`}
                                >
                                    <span className="flex items-center gap-1.5 truncate">
                                        <span className="material-symbols-outlined text-[16px]">
                                            {checked ? 'check_box' : 'check_box_outline_blank'}
                                        </span>
                                        <span className="truncate">{topping.label}</span>
                                    </span>
                                    <span className="font-bold shrink-0">+${Number(topping.price).toFixed(2)}</span>
                                </button>
                            );
                        })}
                    </div>
                </div>
            )}

            {/* 3. Food Preferences */}
            <div className="space-y-3">
                <span className="text-xs font-bold uppercase tracking-wider text-on-surface block">
                    3. Tùy chỉnh hương vị &amp; Nguyên liệu
                </span>

                {preferences.allowSpice && preferences.spiceLevels?.length > 0 && (
                    <div>
                        <p className="text-[11px] font-semibold text-on-surface-variant mb-1.5">Độ cay</p>
                        <div className="flex flex-wrap gap-1.5">
                            {preferences.spiceLevels.map((lvl) => {
                                const active = selection.spiceLevel === lvl;
                                return (
                                    <button
                                        key={lvl}
                                        type="button"
                                        onClick={() =>
                                            onChange({ ...selection, spiceLevel: active ? '' : lvl })
                                        }
                                        className={`px-3 py-1 rounded-full text-xs border transition-colors ${
                                            active
                                                ? 'bg-primary text-white border-primary font-bold'
                                                : 'bg-surface-container-low border-outline-variant/50 text-on-surface hover:border-primary/50'
                                        }`}
                                    >
                                        {lvl}
                                    </button>
                                );
                            })}
                        </div>
                    </div>
                )}

                {preferences.allowSugarIce && (
                    <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                        {preferences.sugarLevels?.length > 0 && (
                            <div>
                                <p className="text-[11px] font-semibold text-on-surface-variant mb-1.5">Lượng đường</p>
                                <div className="flex flex-wrap gap-1.5">
                                    {preferences.sugarLevels.map((lvl) => {
                                        const active = selection.sugarLevel === lvl;
                                        return (
                                            <button
                                                key={lvl}
                                                type="button"
                                                onClick={() =>
                                                    onChange({ ...selection, sugarLevel: active ? '' : lvl })
                                                }
                                                className={`px-2.5 py-1 rounded-full text-xs border transition-colors ${
                                                    active
                                                        ? 'bg-primary text-white border-primary font-bold'
                                                        : 'bg-surface-container-low border-outline-variant/50 text-on-surface'
                                                }`}
                                            >
                                                {lvl}
                                            </button>
                                        );
                                    })}
                                </div>
                            </div>
                        )}
                        {preferences.iceLevels?.length > 0 && (
                            <div>
                                <p className="text-[11px] font-semibold text-on-surface-variant mb-1.5">Lượng đá</p>
                                <div className="flex flex-wrap gap-1.5">
                                    {preferences.iceLevels.map((lvl) => {
                                        const active = selection.iceLevel === lvl;
                                        return (
                                            <button
                                                key={lvl}
                                                type="button"
                                                onClick={() =>
                                                    onChange({ ...selection, iceLevel: active ? '' : lvl })
                                                }
                                                className={`px-2.5 py-1 rounded-full text-xs border transition-colors ${
                                                    active
                                                        ? 'bg-primary text-white border-primary font-bold'
                                                        : 'bg-surface-container-low border-outline-variant/50 text-on-surface'
                                                }`}
                                            >
                                                {lvl}
                                            </button>
                                        );
                                    })}
                                </div>
                            </div>
                        )}
                    </div>
                )}

                {preferences.excludableIngredients?.length > 0 && (
                    <div>
                        <p className="text-[11px] font-semibold text-on-surface-variant mb-1.5">
                            Bỏ nguyên liệu không mong muốn
                        </p>
                        <div className="flex flex-wrap gap-1.5">
                            {preferences.excludableIngredients.map((ing) => {
                                const active = (selection.excludedIngredients || []).includes(ing);
                                return (
                                    <button
                                        key={ing}
                                        type="button"
                                        onClick={() => toggleExcluded(ing)}
                                        className={`px-2.5 py-1 rounded-full text-xs border transition-colors ${
                                            active
                                                ? 'bg-amber-600 text-white border-amber-600 font-bold'
                                                : 'bg-surface-container-low border-outline-variant/50 text-on-surface hover:border-amber-500'
                                        }`}
                                    >
                                        {active ? `Không ${ing}` : ing}
                                    </button>
                                );
                            })}
                        </div>
                    </div>
                )}
            </div>
        </div>
    );
};

export default FoodCustomizer;
