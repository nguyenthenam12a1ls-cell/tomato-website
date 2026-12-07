import React, { useContext, useEffect, useState } from 'react';
import { toast } from 'react-toastify';
import { CartContext } from '../../Context/CartContext';
import { AuthContext } from '../../Context/AuthContext';
import { voucherApi } from '../../api/voucherApi';
import { foodApi } from '../../api/foodApi';
import { useNavigate } from 'react-router-dom';

const Cart = () => {
  const { cartItems, food_list, removeFromCart, totalAmount, addToCart, getEffectivePrice, activeRestaurant } = useContext(CartContext);
  const { url } = useContext(AuthContext);
  const navigate = useNavigate();

  const [vouchers, setVouchers] = useState([]);
  const [voucherInput, setVoucherInput] = useState("");
  const [driverNote, setDriverNote] = useState("");
  const [runtimeConfig, setRuntimeConfig] = useState({ deliveryFeeUSD: 2, vatRate: 0.08 });

  useEffect(() => {
    foodApi.getPublicSettings()
      .then((res) => {
        if (res.data.success && res.data.data) setRuntimeConfig(res.data.data);
      })
      .catch(() => {});
  }, []);

  useEffect(() => {
    const fetchVouchers = async () => {
      try {
        const response = await voucherApi.list();
        if (response.data.success) {
          setVouchers(response.data.data);
        }
      } catch (error) {
        console.error("Lỗi lấy danh sách voucher", error);
      }
    };
    fetchVouchers();
  }, [url]);

  const [discountPercent, setDiscountPercent] = useState(0);
  const [discountAmountState, setDiscountAmountState] = useState(0);

  const handleApplyPromo = async () => {
    if (!voucherInput) {
      toast.error("Vui lòng nhập hoặc chọn mã giảm giá");
      return;
    }

    try {
      const response = await voucherApi.apply(voucherInput, totalAmount);

      if (response.data.success) {
        const { discountPercent, discountAmount, message } = response.data.data;
        setDiscountPercent(discountPercent);
        setDiscountAmountState(discountAmount);
        toast.success(message);
      } else {
        toast.error(response.data.message);
      }
    } catch (error) {
      toast.error(error.response?.data?.message || "Lỗi khi áp dụng mã giảm giá");
    }
  };

  const subtotal = totalAmount;
  const deliveryFee = subtotal === 0 ? 0 : Number(runtimeConfig.deliveryFeeUSD ?? 2);
  const vatRate = Number(runtimeConfig.vatRate ?? 0.08);
  const discountAmount = discountPercent > 0
    ? (subtotal * discountPercent) / 100
    : discountAmountState;
  const vat = subtotal * vatRate;
  const total = subtotal - discountAmount + deliveryFee + vat;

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
            <div className="bg-surface-container-low p-stack-md rounded-xl mb-stack-lg flex flex-col gap-1 border-l-4 border-secondary">
              <div className="flex items-center gap-2">
                <span className="material-symbols-outlined text-secondary text-sm">restaurant</span>
                <span className="font-label-md text-label-md text-on-surface">Đang đặt tại: <span className="font-bold">{activeRestaurant?.name || "Nhà hàng đối tác Tomato"}</span></span>
              </div>
              <p className="text-label-sm text-label-sm text-on-surface-variant opacity-80">Thêm từ quán khác sẽ xóa giỏ hàng hiện tại</p>
            </div>
          )}

          <div className="space-y-stack-md">
            {food_list.map((item) => {
              if (cartItems[item.id] > 0) {
                const unitPrice = getEffectivePrice ? getEffectivePrice(item) : item.price;
                const hasPromo = unitPrice < item.price;
                return (
                  <div key={item.id} className="bg-surface-container-lowest p-stack-md rounded-xl border border-outline-variant flex gap-stack-md transition-all duration-200 hover:shadow-md">
                    <div className="w-24 h-24 rounded-lg overflow-hidden flex-shrink-0 cursor-pointer" onClick={() => navigate(`/food/${item.id}`)}>
                      <img className="w-full h-full object-cover" src={url + "/images/" + item.image} alt={item.name} />
                    </div>

                    <div className="flex-grow flex flex-col justify-between">
                      <div className="flex justify-between items-start">
                        <div className="cursor-pointer" onClick={() => navigate(`/food/${item.id}`)}>
                          <h3 className="font-label-md text-label-md text-on-surface font-bold line-clamp-1">{item.name}</h3>
                          <p className="text-label-sm text-label-sm text-on-surface-variant line-clamp-1 mt-1">
                            ${unitPrice.toFixed(2)} / phần
                            {hasPromo && <span className="ml-2 line-through opacity-60">${item.price.toFixed(2)}</span>}
                          </p>
                        </div>
                        <button onClick={() => removeFromCart(item.id)} className="text-outline hover:text-error transition-colors p-1">
                          <span className="material-symbols-outlined text-[20px]">delete</span>
                        </button>
                      </div>

                      <div className="flex justify-between items-center mt-stack-sm">
                        <div className="flex items-center gap-3 bg-surface-container rounded-full px-3 py-1">
                          <button onClick={() => removeFromCart(item.id)} className="w-6 h-6 flex items-center justify-center text-primary font-bold hover:bg-surface-container-highest rounded-full transition-colors">
                            <span className="material-symbols-outlined text-[16px]" style={{ fontVariationSettings: "'FILL' 1" }}>remove</span>
                          </button>
                          <span className="font-label-md text-[14px] w-4 text-center select-none">{cartItems[item.id]}</span>
                          <button onClick={() => addToCart(item.id)} className="w-6 h-6 flex items-center justify-center text-primary font-bold hover:bg-surface-container-highest rounded-full transition-colors">
                            <span className="material-symbols-outlined text-[16px]" style={{ fontVariationSettings: "'FILL' 1" }}>add</span>
                          </button>
                        </div>
                        <span className="font-label-md text-[16px] md:text-label-md text-primary font-bold">${(unitPrice * cartItems[item.id]).toFixed(2)}</span>
                      </div>
                    </div>
                  </div>
                );
              }
              return null;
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
                        onClick={handleApplyPromo}
                        className="bg-primary text-on-primary px-6 py-2 font-medium hover:bg-primary/90 transition-colors"
                      >
                        ÁP DỤNG
                      </button>
                    </div>
                  </div>

                  {/* Danh sách các voucher hiển thị bên dưới */}
                  {vouchers.length > 0 && (
                    <div className="mt-4 p-4 border border-outline-variant rounded-lg bg-surface-container-low shadow-sm">
                      <p className="font-semibold text-on-surface mb-3 flex items-center gap-2">
                        🎟️ Mã giảm giá dành cho bạn:
                      </p>
                      <div className="flex flex-col gap-3">
                        {vouchers.map((v) => (
                          <div key={v.id} className="flex justify-between items-center bg-white p-3 rounded-lg border border-dashed border-primary shadow-sm hover:shadow-md transition-shadow">
                            <div>
                              <span className="font-bold text-primary text-lg tracking-wide">{v.code}</span>
                              <p className="text-sm text-on-surface-variant mt-1">
                                Giảm {v.discountType === 'percent' ? `${v.discount}%` : `$${v.discount}`}
                                <span className="text-xs ml-1 text-gray-500">(Đơn tối thiểu ${v.minOrder})</span>
                              </p>
                            </div>
                            <button
                              onClick={() => setVoucherInput(v.code)}
                              className="text-sm bg-primary/10 text-primary px-4 py-2 rounded-full font-bold hover:bg-primary hover:text-white transition-colors"
                            >
                              Chọn
                            </button>
                          </div>
                        ))}
                      </div>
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
                  {(discountPercent > 0 || discountAmount > 0) && (
                    <div className="flex justify-between text-body-md text-body-md">
                      <span className="text-on-surface-variant">
                        Giảm giá {discountPercent > 0 ? `(${discountPercent}%)` : ''}
                      </span>
                      <span className="font-bold text-[#2D6A4F]">-${discountAmount.toFixed(2)}</span>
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
                      discountAmountState,
                      discountPercent,
                      voucherCode: voucherInput,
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
