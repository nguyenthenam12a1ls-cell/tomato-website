export const getCustomizationConfig = (food) => {
    if (food?.customizationConfig && Array.isArray(food.customizationConfig.sizes)) {
        return food.customizationConfig;
    }

    const cat = String(food?.category || '').toLowerCase();
    const isSweet = cat.includes('tráng miệng') || cat.includes('dessert') || cat.includes('đồ uống');

    return {
        sizes: [
            { code: 'S', label: 'Size S (Nhỏ)', priceDelta: 0 },
            { code: 'M', label: 'Size M (Tiêu chuẩn)', priceDelta: 2 },
            { code: 'L', label: 'Size L (Lớn)', priceDelta: 4 },
        ],
        toppings: isSweet
            ? [
                  { code: 'cream', label: 'Kem tươi Vanilla', price: 1 },
                  { code: 'cheese_foam', label: 'Kem phô mai mặn', price: 1.5 },
                  { code: 'boba', label: 'Trân châu đường đen', price: 1 },
                  { code: 'almonds', label: 'Hạnh nhân nướng', price: 1 },
              ]
            : [
                  { code: 'cheese', label: 'Phô mai Mozzarella', price: 1.5 },
                  { code: 'egg', label: 'Trứng lòng đào / ốp la', price: 1 },
                  { code: 'sausage', label: 'Xúc xích nướng', price: 2 },
                  { code: 'extra_meat', label: 'Thêm thịt đặc biệt', price: 3 },
              ],
        preferences: {
            allowSpice: !isSweet,
            spiceLevels: isSweet ? [] : ['Không cay', 'Ít cay', 'Cay vừa', 'Siêu cay'],
            allowSugarIce: isSweet,
            sugarLevels: isSweet ? ['0%', '30%', '50%', '70%', '100%'] : [],
            iceLevels: isSweet ? ['Không đá', 'Ít đá', 'Bình thường'] : [],
            excludableIngredients: isSweet
                ? ['Sốt kem', 'Đậu phộng', 'Quế']
                : ['Hành lá', 'Ngò rí', 'Tỏi', 'Tiêu', 'Đậu phộng'],
        },
    };
};

export const createDefaultSelection = (config) => ({
    sizeCode: config?.sizes?.[0]?.code || 'S',
    toppingCodes: [],
    spiceLevel: '',
    sugarLevel: '',
    iceLevel: '',
    excludedIngredients: [],
});

export const computePreviewCustomization = (food, baseEffectivePrice, selection) => {
    const config = getCustomizationConfig(food);
    const sizeCode = selection?.sizeCode || config.sizes[0]?.code || 'S';
    const sizeObj = config.sizes.find((s) => s.code === sizeCode) || config.sizes[0];
    const selectedToppings = (selection?.toppingCodes || [])
        .map((code) => config.toppings.find((t) => t.code === code))
        .filter(Boolean);

    const sizeDelta = Number(sizeObj?.priceDelta || 0);
    const toppingsTotal = Math.round(selectedToppings.reduce((sum, t) => sum + Number(t.price || 0), 0) * 100) / 100;
    const unitPrice = Math.round((Number(baseEffectivePrice || 0) + sizeDelta + toppingsTotal) * 100) / 100;

    const parts = [];
    if ((sizeObj && sizeObj.code !== config.sizes[0]?.code) || selectedToppings.length > 0) {
        parts.push(sizeDelta > 0 ? `${sizeObj.label} (+$${sizeDelta})` : sizeObj.label);
    }
    if (selectedToppings.length > 0) {
        parts.push(`Topping: ${selectedToppings.map((t) => t.label).join(', ')}`);
    }
    if (selection?.spiceLevel) parts.push(selection.spiceLevel);
    if (selection?.sugarLevel) parts.push(`Đường ${selection.sugarLevel}`);
    if (selection?.iceLevel) parts.push(selection.iceLevel);
    if (selection?.excludedIngredients?.length > 0) {
        parts.push(`Không: ${selection.excludedIngredients.join(', ')}`);
    }

    const isDefault =
        sizeCode === (config.sizes[0]?.code || 'S') &&
        selectedToppings.length === 0 &&
        !selection?.spiceLevel &&
        !selection?.sugarLevel &&
        !selection?.iceLevel &&
        (!selection?.excludedIngredients || selection.excludedIngredients.length === 0);

    const localKey = isDefault
        ? 'default'
        : [
              sizeCode,
              [...(selection?.toppingCodes || [])].sort().join(','),
              selection?.spiceLevel || '',
              selection?.sugarLevel || '',
              selection?.iceLevel || '',
              [...(selection?.excludedIngredients || [])].sort().join(','),
          ].join('|');

    return {
        unitPrice,
        sizeDelta,
        toppingsTotal,
        optionsSummary: parts.join(' · '),
        localKey,
    };
};

export const parseSelectionFromOptionsJson = (optionsJson) => {
    if (!optionsJson || optionsJson === '{}') return null;
    try {
        const parsed = JSON.parse(optionsJson);
        return {
            sizeCode: parsed?.size?.code || 'S',
            toppingCodes: Array.isArray(parsed?.toppings)
                ? parsed.toppings.map((t) => t.code).filter(Boolean)
                : [],
            spiceLevel: parsed?.preferences?.spiceLevel || '',
            sugarLevel: parsed?.preferences?.sugarLevel || '',
            iceLevel: parsed?.preferences?.iceLevel || '',
            excludedIngredients: Array.isArray(parsed?.preferences?.excludedIngredients)
                ? parsed.preferences.excludedIngredients
                : [],
        };
    } catch {
        return null;
    }
};
