import React, { useState, useEffect, useContext, useRef } from 'react';
import { CartContext } from '../../Context/CartContext.jsx';
import { useAuth } from '../../Context/AuthContext.jsx';
import { orderApi } from '../../api/orderApi.js';
import { foodApi } from '../../api/foodApi.js';
import { useNavigate, useLocation } from 'react-router-dom';
import { toast } from 'react-toastify';

const PlaceOrder = () => {
  const { totalAmount, bulkDiscountInfo, food_list, cartItems, cartEntries = [], setCartItems, getEffectivePrice } = useContext(CartContext);
  const { token, user } = useAuth();
  const navigate = useNavigate();

  const location = useLocation();
  const {
    discountAmountState = 0,
    discountPercent = 0,
    voucherCode = "",
    cartNote = "",
  } = location.state || {};
  const idempotencyKeyRef = useRef(
    typeof crypto !== "undefined" && crypto.randomUUID
      ? crypto.randomUUID()
      : `${Date.now()}-${Math.random().toString(36).slice(2)}`
  );
  // Combine original fields into the new design's single inputs where possible
  const [data, setData] = useState({
    fullName: "", phone: "", city: "Ho Chi Minh City", district: "District 1",
    address: "", notes: ""
  });

  const [paymentMethod, setPaymentMethod] = useState("stripe");
  const [showNewAddress, setShowNewAddress] = useState(true); // Default show for new users
  const [runtimeConfig, setRuntimeConfig] = useState({ deliveryFeeUSD: 2, vatRate: 0.08 });
  const [isSubmitting, setIsSubmitting] = useState(false);
  const orderCompletedRef = useRef(false);

  useEffect(() => {
    if (user?.name) {
      setData((prev) => prev.fullName ? prev : { ...prev, fullName: user.name });
    }
  }, [user]);

  useEffect(() => {
    foodApi.getPublicSettings()
      .then((res) => {
        if (res.data.success && res.data.data) setRuntimeConfig(res.data.data);
      })
      .catch(() => {});
  }, []);

  const onChangeHandler = (event) => {
    const name = event.target.name;
    const value = event.target.value;
    setData((data) => ({ ...data, [name]: value }));
  };

  const subtotal = totalAmount;
  const bulkDiscountAmount = bulkDiscountInfo?.amount || 0;
  const voucherDiscountAmount = discountPercent > 0
    ? Math.round(((subtotal * discountPercent) / 100) * 100) / 100
    : discountAmountState;
  const discountAmount = Math.min(subtotal, Math.round((bulkDiscountAmount + voucherDiscountAmount) * 100) / 100);

  const deliveryFee = subtotal === 0 ? 0 : Number(runtimeConfig.deliveryFeeUSD ?? 2);
  const vatRate = Number(runtimeConfig.vatRate ?? 0.08);
  const vat = subtotal * vatRate;
  const totalAfterDiscount = subtotal === 0 ? 0 : Math.max(0.01, subtotal - discountAmount + deliveryFee + vat);

  const placeOrder = async (event) => {
    event.preventDefault();
    let orderItems = [];
    if (cartEntries.length > 0) {
      orderItems = cartEntries
        .filter((entry) => entry.quantity > 0)
        .map((entry) => {
          const item = food_list.find((f) => f.id === entry.foodId);
          return {
            id: entry.foodId,
            name: item?.name || `Food #${entry.foodId}`,
            price: entry.unitPrice || (item ? (getEffectivePrice ? getEffectivePrice(item) : item.price) : 0),
            quantity: entry.quantity,
            customization: entry.customization || undefined,
          };
        });
    } else {
      food_list.forEach((item) => {
        if (cartItems[item.id] > 0) {
          orderItems.push({
            id: item.id,
            name: item.name,
            price: getEffectivePrice ? getEffectivePrice(item) : item.price,
            quantity: cartItems[item.id]
          });
        }
      });
    }

    const trimmedName = data.fullName.trim();
    const nameParts = trimmedName ? trimmedName.split(/\s+/) : [];
    const firstName = nameParts[0] || '';
    const lastName = nameParts.length > 1 ? nameParts.slice(1).join(' ') : firstName;

    let orderData = {
      // Map back to original structure if needed by backend, or just send the new one
      address: {
        firstName,
        lastName,
        email: user?.email || '',
        street: data.address.trim(),
        city: data.city,
        state: data.district,
        zipcode: '00000',
        country: 'Vietnam',
        phone: data.phone.trim()
      },
      items: orderItems,
      amount: totalAfterDiscount,
      discount: discountPercent,
      voucherCode: voucherCode || undefined,
      note: data.notes || cartNote || undefined,
      idempotencyKey: idempotencyKeyRef.current,
      paymentMethod: paymentMethod
    };

    if (isSubmitting) return;
    setIsSubmitting(true);
    try {
      let response = await orderApi.placeOrder(orderData);
      if (response.data.success) {
        if (paymentMethod === 'stripe' || paymentMethod === "vnpay") {
          const session_url = response.data.data ? response.data.data.session_url : response.data.session_url;
          if (!session_url) {
            toast.error("Không nhận được đường dẫn thanh toán từ hệ thống.");
            return;
          }
          window.location.replace(session_url);
        } else if (paymentMethod === "cod") {
          orderCompletedRef.current = true;
          localStorage.removeItem("discountCode");
          localStorage.removeItem("discountPercent");
          localStorage.removeItem("activeVoucherCode");
          setCartItems({});
          toast.success("Đặt hàng thành công!");
          navigate('/myorders');
        }
      } else {
        toast.error(response.data.message || "Không thể tạo đơn hàng");
      }
    } catch (error) {
      const msg = error?.response?.data?.message || error?.message || "Lỗi server, không thể đặt hàng";
      toast.error(msg);
    } finally {
      setIsSubmitting(false);
    }
  };

  useEffect(() => {
    if (orderCompletedRef.current) return;
    if (!token) {
      navigate('/cart');
    } else if (totalAmount === 0) {
      navigate('/cart');
    }
  }, [token, totalAmount, navigate]);

  return (
    <form onSubmit={placeOrder} className="max-w-container-max mx-auto px-4 md:px-margin-desktop py-stack-xl mt-20 min-h-screen">
      <div className="mb-stack-xl">
        <h1 className="text-display-lg font-extrabold text-on-background tracking-tight">Thanh toán</h1>
        <p className="text-on-surface-variant mt-2">Vui lòng kiểm tra chi tiết đơn hàng và thông tin giao hàng.</p>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-gutter items-start">
        {/* LEFT COLUMN: Checkout Flow */}
        <div className="lg:col-span-8 space-y-stack-xl">

          {/* 1. Delivery Address */}
          <section className="relative">
            <div className="absolute left-[15px] top-[32px] bottom-[-48px] w-[2px] bg-outline-variant z-0 hidden md:block"></div>
            <div className="flex items-center gap-4 mb-stack-lg relative z-10">
              <span className="flex items-center justify-center w-8 h-8 rounded-full bg-primary text-on-primary font-bold text-label-sm">1</span>
              <h2 className="text-headline-md font-bold">Địa chỉ giao hàng</h2>
            </div>
            <div className="pl-0 md:pl-12 space-y-stack-md">

              {/* Add New Address Button */}
              {!showNewAddress && (
                <button type="button" onClick={() => setShowNewAddress(true)} className="w-full py-4 border-2 border-dashed border-outline-variant rounded-2xl text-on-surface-variant font-semibold flex items-center justify-center gap-2 hover:bg-surface-container-low transition-colors">
                  <span className="material-symbols-outlined">add</span>
                  Thêm địa chỉ mới
                </button>
              )}

              {/* Expandable New Address Form */}
              {showNewAddress && (
                <div className="bg-surface-container-low p-stack-lg rounded-2xl border border-outline-variant animate-in fade-in zoom-in-95 duration-300">
                  <div className="grid grid-cols-1 md:grid-cols-2 gap-stack-md">
                    <div className="space-y-1">
                      <label className="text-label-sm font-bold text-on-surface-variant">Họ và tên</label>
                      <input required name="fullName" value={data.fullName} onChange={onChangeHandler} className="w-full rounded-xl border-outline p-3 focus:border-primary focus:ring-primary bg-surface-container-lowest" placeholder="Nhập họ và tên" type="text" />
                    </div>
                    <div className="space-y-1">
                      <label className="text-label-sm font-bold text-on-surface-variant">Số điện thoại</label>
                      <input required name="phone" value={data.phone} onChange={onChangeHandler} className="w-full rounded-xl border-outline p-3 focus:border-primary focus:ring-primary bg-surface-container-lowest" placeholder="Nhập số điện thoại" type="tel" />
                    </div>
                    <div className="space-y-1">
                      <label className="text-label-sm font-bold text-on-surface-variant">Tỉnh/Thành phố</label>
                      <select name="city" value={data.city} onChange={onChangeHandler} className="w-full rounded-xl border-outline p-3 focus:border-primary focus:ring-primary bg-surface-container-lowest">
                        <option value="Ho Chi Minh City">Hồ Chí Minh</option>
                        <option value="Hanoi">Hà Nội</option>
                        <option value="Da Nang">Đà Nẵng</option>
                      </select>
                    </div>
                    <div className="space-y-1">
                      <label className="text-label-sm font-bold text-on-surface-variant">Quận/Huyện</label>
                      <select name="district" value={data.district} onChange={onChangeHandler} className="w-full rounded-xl border-outline p-3 focus:border-primary focus:ring-primary bg-surface-container-lowest">
                        <option value="District 1">Quận 1</option>
                        <option value="District 3">Quận 3</option>
                        <option value="Binh Thanh">Bình Thạnh</option>
                      </select>
                    </div>
                    <div className="md:col-span-2 space-y-1">
                      <label className="text-label-sm font-bold text-on-surface-variant">Địa chỉ chi tiết</label>
                      <textarea required name="address" value={data.address} onChange={onChangeHandler} className="w-full rounded-xl border-outline p-3 focus:border-primary focus:ring-primary bg-surface-container-lowest" placeholder="Số nhà, tên đường..." rows="2"></textarea>
                    </div>
                    <div className="md:col-span-2 space-y-1">
                      <label className="text-label-sm font-bold text-on-surface-variant">Ghi chú giao hàng (Tùy chọn)</label>
                      <input name="notes" value={data.notes} onChange={onChangeHandler} className="w-full rounded-xl border-outline p-3 focus:border-primary focus:ring-primary bg-surface-container-lowest" placeholder="VD: Giao giờ hành chính, gọi trước khi giao" type="text" />
                    </div>
                  </div>
                  <div className="mt-stack-lg flex gap-4">
                    <button type="button" onClick={() => setShowNewAddress(false)} className="flex-1 bg-outline-variant text-on-background py-3 rounded-xl font-bold hover:bg-surface-variant transition-colors">Đóng</button>
                  </div>
                </div>
              )}
            </div>
          </section>

          {/* 3. Payment Method */}
          <section className="relative">
            <div className="flex items-center gap-4 mb-stack-lg relative z-10">
              <span className="flex items-center justify-center w-8 h-8 rounded-full bg-primary text-on-primary font-bold text-label-sm">2</span>
              <h2 className="text-headline-md font-bold">Phương thức thanh toán</h2>
            </div>
            <div className="pl-0 md:pl-12 space-y-stack-lg">
              <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-3 gap-stack-md">

                {/* Visa Card Selection */}
                <label className="cursor-pointer group">
                  <input type="radio" name="paymentMethod" value="stripe" checked={paymentMethod === "stripe"} onChange={(e) => setPaymentMethod(e.target.value)} className="peer hidden" />
                  <div className="h-full p-stack-md rounded-2xl border-2 border-outline-variant peer-checked:border-primary peer-checked:bg-surface-container transition-all group-hover:scale-105 group-hover:shadow-lg">
                    <div className="flex flex-col h-full justify-between">
                      <div className="flex justify-between items-start">
                        <span className="material-symbols-outlined text-primary">credit_card</span>
                        <div className="flex gap-1">
                          <div className="w-6 h-4 bg-[#1434CB] rounded-sm"></div>
                          <div className="w-6 h-4 bg-[#EB001B] rounded-sm"></div>
                        </div>
                      </div>
                      <div className="mt-4">
                        <p className="font-bold">Thẻ Tín dụng/Ghi nợ</p>
                        <p className="text-xs text-on-surface-variant">Visa, Mastercard, JCB</p>
                      </div>
                    </div>
                  </div>
                </label>

                {/* VNPay */}
                <label className="cursor-pointer group">
                  <input type="radio" name="paymentMethod" value="vnpay" checked={paymentMethod === "vnpay"} onChange={(e) => setPaymentMethod(e.target.value)} className="peer hidden" />
                  <div className="h-full p-stack-md rounded-2xl border-2 border-outline-variant peer-checked:border-primary peer-checked:bg-surface-container transition-all group-hover:scale-105 group-hover:shadow-lg">
                    <div className="flex flex-col h-full justify-between">
                      <div className="flex justify-between items-start">
                        <span className="material-symbols-outlined text-[#005BAA]">qr_code_2</span>
                      </div>
                      <div className="mt-4">
                        <p className="font-bold">VNPay</p>
                        <p className="text-xs text-on-surface-variant">Quét mã QR qua App</p>
                      </div>
                    </div>
                  </div>
                </label>

                {/* Cash on Delivery */}
                <label className="cursor-pointer group">
                  <input type="radio" name="paymentMethod" value="cod" checked={paymentMethod === "cod"} onChange={(e) => setPaymentMethod(e.target.value)} className="peer hidden" />
                  <div className="h-full p-stack-md rounded-2xl border-2 border-outline-variant peer-checked:border-primary peer-checked:bg-surface-container transition-all group-hover:scale-105 group-hover:shadow-lg">
                    <div className="flex flex-col h-full justify-between">
                      <div className="flex justify-between items-start">
                        <span className="material-symbols-outlined text-green-600">payments</span>
                      </div>
                      <div className="mt-4">
                        <p className="font-bold">Tiền mặt</p>
                        <p className="text-xs text-on-surface-variant">Thanh toán khi nhận hàng</p>
                      </div>
                    </div>
                  </div>
                </label>

              </div>

              {/* Stripe Redirect Notice */}
              {paymentMethod === "stripe" && (
                <div className="bg-surface-container-low p-stack-lg rounded-2xl border border-outline-variant flex items-start gap-3 animate-in fade-in slide-in-from-top-4">
                  <span className="material-symbols-outlined text-primary mt-0.5">shield</span>
                  <div className="text-body-md text-on-surface-variant">
                    <p className="font-bold text-on-surface">Thanh toán an toàn qua Stripe Checkout</p>
                    <p className="text-sm mt-1">Sau khi bấm <strong>Xác nhận Đặt hàng</strong>, bạn sẽ được chuyển hướng sang cổng thanh toán bảo mật của Stripe để nhập thông tin thẻ.</p>
                  </div>
                </div>
              )}
            </div>
          </section>

        </div>

        {/* RIGHT COLUMN: Order Summary (Sticky) */}
        <aside className="lg:col-span-4 lg:sticky lg:top-24 space-y-stack-lg mt-8 lg:mt-0">
          <div className="bg-surface-container-lowest rounded-2xl shadow-lg p-stack-lg border border-surface-variant overflow-hidden">
            <h3 className="text-headline-md font-bold mb-stack-md">Tóm tắt đơn hàng</h3>

            {/* Price Breakdown */}
            <div className="space-y-3">
              <div className="flex justify-between text-body-md text-on-surface-variant">
                <span>Tạm tính</span>
                <span>${subtotal.toFixed(2)}</span>
              </div>
              <div className="flex justify-between text-body-md text-on-surface-variant">
                <span>Phí giao hàng</span>
                <span>${deliveryFee.toFixed(2)}</span>
              </div>
              {bulkDiscountAmount > 0 && (
                <div className="flex justify-between text-body-md text-green-600 font-semibold">
                  <span>{bulkDiscountInfo.tierLabel} (-{bulkDiscountInfo.percent}%)</span>
                  <span>-${bulkDiscountAmount.toFixed(2)}</span>
                </div>
              )}
              {voucherDiscountAmount > 0 && (
                <div className="flex justify-between text-body-md text-green-600 font-semibold">
                  <span>Voucher {voucherCode ? `(${voucherCode})` : ''} {discountPercent > 0 ? `(-${discountPercent}%)` : ''}</span>
                  <span>-${voucherDiscountAmount.toFixed(2)}</span>
                </div>
              )}
              <div className="flex justify-between text-body-md text-on-surface-variant">
                <span>VAT ({Math.round(vatRate * 100)}%)</span>
                <span>${vat.toFixed(2)}</span>
              </div>

              <div className="pt-stack-md border-t border-outline-variant/30 flex justify-between items-end mt-4">
                <div>
                  <p className="text-label-sm font-bold text-on-surface-variant uppercase">Tổng thanh toán</p>
                  <p className="text-[32px] leading-none font-extrabold text-primary">${totalAfterDiscount.toFixed(2)}</p>
                </div>
                <span className="text-label-sm text-on-surface-variant mb-1">Đã bao gồm thuế</span>
              </div>
            </div>

            <button type="submit" disabled={isSubmitting} className="w-full mt-stack-lg bg-primary text-on-primary py-4 rounded-xl font-extrabold text-[18px] flex items-center justify-center gap-2 hover:bg-primary-container transition-all active:scale-95 shadow-md disabled:opacity-60 disabled:cursor-not-allowed">
              {isSubmitting ? "Đang xử lý..." : "Xác nhận Đặt hàng"}
              <span className="material-symbols-outlined">arrow_forward</span>
            </button>
            <p className="mt-4 text-[11px] text-center text-on-surface-variant leading-relaxed">
              Bằng việc đặt hàng, bạn đồng ý với <a className="underline hover:text-primary" href="/privacy-policy">Điều khoản dịch vụ</a> và <a className="underline hover:text-primary" href="/privacy-policy">Chính sách bảo mật</a> của chúng tôi.
            </p>
          </div>

          {/* Trust Badges */}
          <div className="bg-surface-container-low p-4 rounded-2xl flex justify-between items-center opacity-80 border border-outline-variant/30">
            <div className="flex flex-col items-center gap-1">
              <span className="material-symbols-outlined text-primary text-[20px]">lock</span>
              <span className="text-[10px] font-bold uppercase text-on-surface-variant">Bảo mật SSL</span>
            </div>
            <div className="h-6 w-px bg-outline-variant"></div>
            <div className="flex flex-col items-center gap-1">
              <span className="material-symbols-outlined text-primary text-[20px]">verified</span>
              <span className="text-[10px] font-bold uppercase text-on-surface-variant">Đảm bảo</span>
            </div>
            <div className="h-6 w-px bg-outline-variant"></div>
            <div className="flex flex-col items-center gap-1">
              <span className="material-symbols-outlined text-primary text-[20px]">currency_exchange</span>
              <span className="text-[10px] font-bold uppercase text-on-surface-variant">Hoàn tiền</span>
            </div>
          </div>
        </aside>

      </div>
    </form>
  );
};

export default PlaceOrder;
