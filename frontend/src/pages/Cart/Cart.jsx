import React, { useContext, useEffect, useMemo, useState } from 'react';
import { toast } from 'react-toastify';
import { CartContext } from '../../Context/CartContext';
import { AuthContext } from '../../Context/AuthContext';
import { voucherApi } from '../../api/voucherApi';
import { foodApi } from '../../api/foodApi';
import { useLocation, useNavigate } from 'react-router-dom';

const Cart = () => {
  const {
    cartItems,
    cartEntries = [],
    food_list,
    removeFromCart,
    totalAmount,
    totalCartQuantity,
    bulkDiscountInfo,
    vouchers,
    claimedVoucherCodes,
    activeVoucherCode,
    setActiveVoucherCode,
    addToCart,
    getEffectivePrice,
    activeRestaurant,
  } = useContext(CartContext);
  const { url } = useContext(AuthContext);
  const navigate = useNavigate();
  const location = useLocation();

  const [voucherInput, setVoucherInput] = useState(
    () => (location.state?.voucherCode || activeVoucherCode || "").toUpperCase()
  );
  const [appliedVoucherCode, setAppliedVoucherCode] = useState(
    () => (location.state?.voucherCode || "").toUpperCase()
  );
  const [discountPercent, setDiscountPercent] = useState(() => Number(location.state?.discountPercent || 0));
  const [discountAmountState, setDiscountAmountState] = useState(() => Number(location.state?.discountAmountState || 0));
  const [driverNote, setDriverNote] = useState("");
  const [runtimeConfig, setRuntimeConfig] = useState({ deliveryFeeUSD: 2, vatRate: 0.08 });

  useEffect(() => {
    foodApi.getPublicSettings()
      .then((res) => {
        if (res.data.success && res.data.data) setRuntimeConfig(res.data.data);
      })
      .catch(() => {});
  }, []);

  const handleApplyPromo = async (codeOverride = null) => {
    const codeToApply = String(typeof codeOverride === 'string' ? codeOverride : voucherInput).trim().toUpperCase();
    if (!codeToApply) {
      toast.error("Vui lòng nhập hoặc chọn mã giảm giá");
      return;
    }

    try {
      const response = await voucherApi.apply(codeToApply, totalAmount);

      if (response.data.success) {
        const { discountPercent: pct, discountAmount: amt } = response.data.data;
        setDiscountPercent(pct);
        setDiscountAmountState(amt);
        setAppliedVoucherCode(codeToApply);
        setVoucherInput(codeToApply);
        setActiveVoucherCode(codeToApply);
        toast.success(response.data.message);
      } else {
        toast.error(response.data.message);
      }
    } catch (error) {
      toast.error(error.response?.data?.message || "Lỗi khi áp dụng mã giảm giá");
    }
  };

  // Surface ONLY vouchers either claimed from high-price dishes or unlocked by bulk/high-value order
  const contextualVouchers = useMemo(() => {
    if (!Array.isArray(vouchers)) return [];
    return vouchers.filter((v) => {
      const isClaimed = claimedVoucherCodes.includes(v.code);
      const isBigOrderUnlocked = totalAmount >= Number(v.minOrder || 0) && Number(v.minOrder || 0) >= 40;
      const isBulkUnlocked = totalCartQuantity >= 3 && totalAmount >= Number(v.minOrder || 0);
      return isClaimed || isBigOrderUnlocked || isBulkUnlocked;
    });
  }, [vouchers, claimedVoucherCodes, totalAmount, totalCartQuantity]);

  const subtotal = totalAmount;
  const deliveryFee = subtotal === 0 ? 0 : Number(runtimeConfig.deliveryFeeUSD ?? 2);
  const vatRate = Number(runtimeConfig.vatRate ?? 0.08);
  const bulkDiscountAmount = bulkDiscountInfo.amount || 0;
  const voucherDiscountAmount = discountPercent > 0
    ? Math.round(((subtotal * discountPercent) / 100) * 100) / 100
    : discountAmountState;
  const totalDiscount = Math.min(subtotal, Math.round((bulkDiscountAmount + voucherDiscountAmount) * 100) / 100);
  const vat = subtotal * vatRate;
  const total = subtotal === 0 ? 0 : Math.max(0.01, subtotal - totalDiscount + deliveryFee + vat);

  const crossSellItems = food_list
    .filter((item) => {
      if (cartItems[item.id] > 0 || item.isAvailable === false || item.stock === 0) return false;
      if (activeRestaurant?.id && item.restaurantId && item.restaurantId !== activeRestaurant.id) return false;
      return true;
    })
    .slice(0, 2);

  return (
    <main className="flex-grow max-w-container-max mx-auto px-4 md:px-margin-desktop py-stack-xl w-full mt-20 min-h-screen">
      <div className="grid grid-cols-1 lg:grid-cols-12 gap-gutter">

        {/* LEFT COLUMN: Cart Items */}
        <div className="lg:col-span-8">
          <h1 className="font-headline-md text-headline-md font-bold text-on-tertiary-fixed mb-stack-lg">Giỏ hàng của bạn</h1>

          {subtotal > 0 && (
            <div className="space-y-3 mb-stack-lg">
              <div className="bg-surface-container-low p-stack-md rounded-xl flex flex-col gap-1 border-l-4 border-secondary">
                <div className="flex items-center gap-2">
                  <span className="material-symbols-outlined text-secondary text-sm">restaurant</span>
                  <span className="font-label-md text-label-md text-on-surface">Đang đặt tại: <span className="font-bold">{activeRestaurant?.name || "Nhà hàng đối tác Tomato"}</span></span>
                </div>
                <p className="text-label-sm text-label-sm text-on-surface-variant opacity-80">Thêm từ quán khác sẽ xóa giỏ hàng hiện tại</p>
              </div>

              <div
                className={`p-3.5 rounded-xl border flex flex-wrap items-center justify-between gap-2 text-xs ${
                  bulkDiscountInfo.percent > 0
                    ? 'bg-emerald-50 border-emerald-200 text-emerald-900'
                    : 'bg-amber-50/70 border-amber-200 text-amber-900'
                }`}
              >
                <div className="flex items-center gap-2">
                  <span className="material-symbols-outlined text-[18px] text-primary">local_mall</span>
                  {bulkDiscountInfo.percent > 0 ? (
                    <span>
                      <strong>Đã kích hoạt {bulkDiscountInfo.tierLabel}:</strong> Tự động giảm{' '}
                      <strong className="text-emerald-700">{bulkDiscountInfo.percent}% (-${bulkDiscountAmount.toFixed(2)})</strong>
                      {bulkDiscountInfo.nextTier && (
                        <> · Thêm <strong>{bulkDiscountInfo.nextTier.neededQty} phần</strong> để lên mốc <strong>-{bulkDiscountInfo.nextTier.percent}%</strong></>
                      )}
                    </span>
                  ) : (
                    <span>
                      Đang có <strong>{totalCartQuantity} phần</strong> · Thêm{' '}
                      <strong>{bulkDiscountInfo.nextTier?.neededQty} phần</strong> nữa để tự động giảm <strong>{bulkDiscountInfo.nextTier?.percent}%</strong> toàn đơn!
                    </span>
                  )}
                </div>
              </div>
            </div>
          )}

          <div className="space-y-stack-md">
            {(cartEntries.length > 0
              ? cartEntries
              : food_list
                  .filter((f) => cartItems[f.id] > 0)
                  .map((f) => ({
                    cartKey: `${f.id}::default`,
                    foodId: f.id,
                    optionHash: 'default',
                    optionsSummary: '',
                    customization: null,
                    quantity: cartItems[f.id],
                    unitPrice: getEffectivePrice ? getEffectivePrice(f) : f.price,
                  }))
            ).map((entry) => {
              const item = food_list.find((f) => f.id === entry.foodId);
              if (!item || entry.quantity <= 0) return null;
              const unitPrice = Number(entry.unitPrice || (getEffectivePrice ? getEffectivePrice(item) : item.price));
              const hasPromo = !entry.optionsSummary && unitPrice < item.price;
              return (
                <div key={entry.cartKey} className="bg-surface-container-lowest p-stack-md rounded-xl border border-outline-variant flex gap-stack-md transition-all duration-200 hover:shadow-md">
                  <div className="w-24 h-24 rounded-lg overflow-hidden flex-shrink-0 cursor-pointer" onClick={() => navigate(`/food/${item.id}`)}>
                    <img className="w-full h-full object-cover" src={url + "/images/" + item.image} alt={item.name} />
                  </div>

                  <div className="flex-grow flex flex-col justify-between">
                    <div className="flex justify-between items-start gap-2">
                      <div className="cursor-pointer" onClick={() => navigate(`/food/${item.id}`)}>
                        <h3 className="font-label-md text-label-md text-on-surface font-bold line-clamp-1">{item.name}</h3>
                        {entry.optionsSummary && (
                          <p className="text-xs text-primary font-medium mt-0.5 leading-snug">
                            {entry.optionsSummary}
                          </p>
                        )}
                        <p className="text-label-sm text-label-sm text-on-surface-variant line-clamp-1 mt-1">
                          ${unitPrice.toFixed(2)} / phần
                          {hasPromo && <span className="ml-2 line-through opacity-60">${item.price.toFixed(2)}</span>}
                        </p>
                      </div>
                      <button
                        type="button"
                        onClick={() => removeFromCart(entry.foodId, entry.optionHash)}
                        className="text-outline hover:text-error transition-colors p-1"
                      >
                        <span className="material-symbols-outlined text-[20px]">delete</span>
                      </button>
                    </div>

                    <div className="flex justify-between items-center mt-stack-sm">
                      <div className="flex items-center gap-3 bg-surface-container rounded-full px-3 py-1">
                        <button
                          type="button"
                          onClick={() => removeFromCart(entry.foodId, entry.optionHash)}
                          className="w-6 h-6 flex items-center justify-center text-primary font-bold hover:bg-surface-container-highest rounded-full transition-colors"
                        >
                          <span className="material-symbols-outlined text-[16px]" style={{ fontVariationSettings: "'FILL' 1" }}>remove</span>
                        </button>
                        <span className="font-label-md text-[14px] w-4 text-center select-none">{entry.quantity}</span>
                        <button
                          type="button"
                          onClick={() =>
                            addToCart(entry.foodId, {
                              optionHash: entry.optionHash,
                              customization: entry.customization,
                            })
                          }
                          className="w-6 h-6 flex items-center justify-center text-primary font-bold hover:bg-surface-container-highest rounded-full transition-colors"
                        >
                          <span className="material-symbols-outlined text-[16px]" style={{ fontVariationSettings: "'FILL' 1" }}>add</span>
                        </button>
                      </div>
                      <span className="font-label-md text-[16px] md:text-label-md text-primary font-bold">${(unitPrice * entry.quantity).toFixed(2)}</span>
                    </div>
                  </div>
                </div>
              );
            })}

            {subtotal === 0 && (
              <div className="text-center py-12 bg-surface-container-lowest rounded-xl border border-outline-variant/50">
                <span className="material-symbols-outlined text-6xl text-outline-variant mb-4">shopping_cart</span>
                <p className="text-body-lg text-on-surface-variant">Giỏ hàng của bạn đang trống.</p>
                <button onClick={() => navigate('/')} className="mt-4 text-primary font-bold hover:underline">Tiếp tục chọn món</button>
              </div>
            )}
          </div>

          {subtotal > 0 && (
            <>
              <button onClick={() => navigate('/')} className="mt-stack-lg flex items-center gap-2 text-primary font-bold hover:opacity-80 transition-opacity">
                <span className="material-symbols-outlined">add_circle</span>
                <span>Thêm món khác</span>
              </button>

              <hr className="my-stack-xl border-outline-variant opacity-30" />

              <div className="space-y-stack-lg">
                <div className="flex-1 mt-6 lg:mt-0">
                  <div>
                    <p className="text-on-surface mb-2 font-medium">Bạn có mã giảm giá không?</p>
                    <div className="flex bg-surface-container rounded-lg overflow-hidden border border-outline-variant">
                      <input
                        type="text"
                        placeholder="Nhập mã giảm giá..."
                        className="bg-transparent px-4 py-2 flex-1 focus:outline-none"
                        value={voucherInput}
                        onChange={(e) => setVoucherInput(e.target.value.toUpperCase())}
                      />
                      <button
                        type="button"
                        onClick={() => handleApplyPromo()}
                        className="bg-primary text-on-primary px-6 py-2 font-medium hover:bg-primary/90 transition-colors"
                      >
                        ÁP DỤNG
                      </button>
                    </div>
                  </div>

                  {/* Chỉ hiển thị mã đã săn từ món đắt tiền hoặc mở khóa theo đơn lớn */}
                  {contextualVouchers.length > 0 ? (
                    <div className="mt-4 p-4 border border-outline-variant rounded-lg bg-surface-container-low shadow-sm">
                      <p className="font-semibold text-on-surface mb-3 flex items-center gap-2">
                        🎟️ Mã đã săn / Mở khóa theo đơn hàng:
                      </p>
                      <div className="flex flex-col gap-3">
                        {contextualVouchers.map((v) => {
                          const qualified = subtotal >= Number(v.minOrder || 0);
                          return (
                            <div key={v.id} className="flex justify-between items-center bg-white p-3 rounded-lg border border-dashed border-primary shadow-sm">
                              <div>
                                <div className="flex items-center gap-2">
                                  <span className="font-bold text-primary text-lg tracking-wide">{v.code}</span>
                                  {claimedVoucherCodes.includes(v.code) && (
                                    <span className="text-[10px] font-bold bg-amber-100 text-amber-800 px-2 py-0.5 rounded-full">
                                      Đã săn từ món
                                    </span>
                                  )}
                                </div>
                                <p className="text-sm text-on-surface-variant mt-1">
                                  Giảm {v.discountType === 'percent' ? `${v.discount}%` : `$${v.discount}`}
                                  <span className="text-xs ml-1 text-gray-500">(Đơn tối thiểu ${v.minOrder})</span>
                                </p>
                              </div>
                              <button
                                type="button"
                                disabled={!qualified}
                                onClick={() => handleApplyPromo(v.code)}
                                className={`text-sm px-4 py-2 rounded-full font-bold transition-colors ${
                                  qualified
                                    ? 'bg-primary/10 text-primary hover:bg-primary hover:text-white'
                                    : 'bg-surface-container text-on-surface-variant/60 cursor-not-allowed'
                                }`}
                              >
                                {qualified ? 'Áp dụng' : `Thiếu $${(v.minOrder - subtotal).toFixed(2)}`}
                              </button>
                            </div>
                          );
                        })}
                      </div>
                    </div>
                  ) : (
                    <div className="mt-3 flex flex-wrap items-center justify-between gap-2 text-xs text-on-surface-variant bg-surface-container-low px-3.5 py-2.5 rounded-lg border border-outline-variant/40">
                      <span>💡 Săn thêm mã giảm giá trên các món cao cấp từ $22 hoặc đặt từ 3 phần để giảm tự động!</span>
                      <button
                        type="button"
                        onClick={() => navigate('/vouchers')}
                        className="font-bold text-primary hover:underline whitespace-nowrap"
                      >
                        Săn ưu đãi →
                      </button>
                    </div>
                  )}
                </div>


                <div className="space-y-stack-sm mt-4">
                  <label className="font-label-md text-label-md text-on-surface">Ghi chú cho tài xế</label>
                  <textarea
                    value={driverNote}
                    onChange={(e) => setDriverNote(e.target.value)}
                    className="w-full bg-surface-container-lowest border border-outline rounded-lg px-4 py-3 focus:ring-secondary focus:border-secondary outline-none text-on-surface"
                    placeholder="Ghi chú cho tài xế hoặc nhà hàng..."
                    rows="3"
                  />
                </div>
              </div>
            </>
          )}
        </div>

        {/* RIGHT COLUMN: Summary */}
        {subtotal > 0 && (
          <div className="lg:col-span-4 mt-8 lg:mt-0">
            <div className="sticky top-28 space-y-stack-lg">

              <div className="bg-surface-container-lowest rounded-xl shadow-md p-stack-lg border border-outline-variant">
                <h2 className="font-headline-md text-[20px] font-bold text-on-tertiary-fixed mb-stack-md">Tổng cộng</h2>

                {/* Delivery Fee Info */}
                <div className="mb-stack-lg bg-surface-container-low p-3 rounded-lg border border-outline-variant/60 flex items-start gap-2.5">
                  <span className="material-symbols-outlined text-primary text-[18px] mt-0.5">local_shipping</span>
                  <div className="text-[12px] text-on-surface-variant leading-relaxed">
                    <span className="font-semibold text-on-surface block">Phí giao hàng tiêu chuẩn: ${deliveryFee.toFixed(2)}</span>
                    Áp dụng đồng giá cho đơn giao tận nơi trong khu vực phục vụ.
                  </div>
                </div>

                {/* Calculations */}
                <div className="space-y-3 mb-stack-lg border-b border-outline-variant pb-stack-md">
                  <div className="flex justify-between text-body-md text-body-md">
                    <span className="text-on-surface-variant">Tạm tính</span>
                    <span className="font-semibold text-on-surface">${subtotal.toFixed(2)}</span>
                  </div>
                  <div className="flex justify-between text-body-md text-body-md">
                    <div className="flex items-center gap-1 text-on-surface-variant">
                      <span>Phí giao hàng</span>
                      <span className="material-symbols-outlined text-[16px] cursor-help">info</span>
                    </div>
                    <span className="font-semibold text-on-surface">${deliveryFee.toFixed(2)}</span>
                  </div>
                  {bulkDiscountAmount > 0 && (
                    <div className="flex justify-between text-body-md text-body-md">
                      <span className="text-on-surface-variant">
                        {bulkDiscountInfo.tierLabel} (-{bulkDiscountInfo.percent}%)
                      </span>
                      <span className="font-bold text-[#2D6A4F]">-${bulkDiscountAmount.toFixed(2)}</span>
                    </div>
                  )}
                  {voucherDiscountAmount > 0 && (
                    <div className="flex justify-between text-body-md text-body-md">
                      <span className="text-on-surface-variant">
                        Voucher {appliedVoucherCode ? `(${appliedVoucherCode})` : ''}
                        {discountPercent > 0 ? ` -${discountPercent}%` : ''}
                      </span>
                      <span className="font-bold text-[#2D6A4F]">-${voucherDiscountAmount.toFixed(2)}</span>
                    </div>
                  )}
                  <div className="flex justify-between text-body-md text-body-md">
                    <span className="text-on-surface-variant">Thuế VAT ({Math.round(vatRate * 100)}%)</span>
                    <span className="font-semibold text-on-surface">${vat.toFixed(2)}</span>
                  </div>
                </div>

                {/* Final Total */}
                <div className="flex justify-between items-center mb-stack-lg">
                  <span className="font-headline-md text-headline-md text-on-tertiary-fixed">Tổng cộng</span>
                  <span className="font-display-lg text-[28px] font-extrabold text-primary">${total.toFixed(2)}</span>
                </div>

                {/* Checkout Button */}
                <button
                  onClick={() => navigate('/order', {
                    state: {
                      discountAmountState: voucherDiscountAmount,
                      discountPercent,
                      voucherCode: appliedVoucherCode || '',
                      cartNote: driverNote
                    }
                  })}
                  className="w-full bg-primary text-on-primary py-4 rounded-xl font-bold text-lg hover:bg-primary-container transform active:scale-[0.98] transition-all shadow-lg hover:shadow-xl flex items-center justify-center gap-2"
                >
                  <span>Thanh toán ngay</span>
                  <span className="material-symbols-outlined">arrow_forward</span>
                </button>
                <div className="mt-4 flex items-center justify-center gap-2 text-on-surface-variant opacity-70">
                  <span className="material-symbols-outlined text-[16px]">lock</span>
                  <span className="text-label-sm text-label-sm">Thanh toán bảo mật & an toàn</span>
                </div>
              </div>

              {crossSellItems.length > 0 && (
                <div className="bg-surface-container-lowest rounded-xl p-stack-md border border-outline-variant">
                  <h4 className="font-label-md text-label-md font-bold mb-stack-md">Gợi ý thêm món</h4>
                  <div className="space-y-stack-sm">
                    {crossSellItems.map((item) => {
                      const effPrice = getEffectivePrice ? getEffectivePrice(item) : item.price;
                      return (
                        <div key={item.id} className="flex items-center gap-3 p-2 hover:bg-surface-container-low rounded-lg transition-colors cursor-pointer group">
                          <div className="w-12 h-12 rounded-md overflow-hidden flex-shrink-0 bg-surface-container" onClick={() => navigate(`/food/${item.id}`)}>
                            <img className="w-full h-full object-cover" src={url + "/images/" + item.image} alt={item.name} />
                          </div>
                          <div className="flex-grow" onClick={() => navigate(`/food/${item.id}`)}>
                            <p className="text-label-sm text-label-sm font-bold group-hover:text-primary transition-colors line-clamp-1">{item.name}</p>
                            <p className="text-label-sm text-label-sm text-primary font-bold">${effPrice.toFixed(2)}</p>
                          </div>
                          <button onClick={() => addToCart(item.id)} className="text-primary hover:bg-primary-fixed-dim rounded-full p-1 transition-colors">
                            <span className="material-symbols-outlined">add</span>
                          </button>
                        </div>
                      );
                    })}
                  </div>
                </div>
              )}
            </div>
          </div>
        )}
      </div>
    </main>
  );
};

export default Cart;
