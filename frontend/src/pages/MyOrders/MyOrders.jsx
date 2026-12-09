import React, { useContext, useEffect, useMemo, useState, useCallback } from 'react';
import { AuthContext } from '../../Context/AuthContext';
import { CartContext } from '../../Context/CartContext';
import { orderApi } from '../../api/orderApi';
import { foodApi } from '../../api/foodApi';
import ProfileSidebar from '../../components/ProfileSidebar/ProfileSidebar';
import { useNavigate } from 'react-router-dom';
import { toast } from 'react-toastify';
import { Button, ConfirmDialog, EmptyState, StatusIndicator } from '../../components/ui';

const FILTER_MAP = {
  all: null,
  processing: 'Food Processing',
  delivering: 'Out for delivery',
  delivered: 'Delivered',
  cancelled: 'Cancelled',
};

const TIMELINE_STEPS = [
  { key: 'Food Processing', label: 'Đang chuẩn bị', icon: 'skillet' },
  { key: 'Out for delivery', label: 'Đang giao hàng', icon: 'two_wheeler' },
  { key: 'Delivered', label: 'Đã giao thành công', icon: 'task_alt' },
];

const MyOrders = () => {
  const [data, setData] = useState([]);
  const [activeFilter, setActiveFilter] = useState('all');
  const [searchQuery, setSearchQuery] = useState('');
  const [sortOrder, setSortOrder] = useState('newest');
  const [selectedOrder, setSelectedOrder] = useState(null);
  const [cancelTargetId, setCancelTargetId] = useState(null);
  const [cancelling, setCancelling] = useState(false);
  const [complaintOrder, setComplaintOrder] = useState(null);
  const [complaintForm, setComplaintForm] = useState({ subject: '', description: '' });
  const [sendingComplaint, setSendingComplaint] = useState(false);

  const { url, token } = useContext(AuthContext);
  const { food_list } = useContext(CartContext);
  const navigate = useNavigate();

  const fetchOrders = useCallback(async (status = null) => {
    try {
      const response = await orderApi.getUserOrders(status);
      setData(response.data.data || []);
    } catch (error) {
      console.error('Lỗi khi lấy danh sách đơn hàng:', error);
    }
  }, []);

  const confirmCancelOrder = async () => {
    if (!cancelTargetId) return;
    setCancelling(true);
    try {
      const res = await orderApi.cancelOrder(cancelTargetId);
      if (res.data.success) {
        toast.success('Hủy đơn hàng thành công!');
        fetchOrders(FILTER_MAP[activeFilter]);
        if (selectedOrder && selectedOrder.id === cancelTargetId) {
          setSelectedOrder(null);
        }
        setCancelTargetId(null);
      } else {
        toast.error(res.data.message || 'Không thể hủy đơn hàng');
      }
    } catch (error) {
      toast.error(error.response?.data?.message || 'Có lỗi xảy ra khi hủy đơn');
    } finally {
      setCancelling(false);
    }
  };

  const submitComplaint = async (e) => {
    e.preventDefault();
    if (!complaintOrder) return;
    setSendingComplaint(true);
    try {
      const res = await foodApi.createCustomerTicket({
        type: 'complaint',
        orderId: complaintOrder.id,
        subject: complaintForm.subject,
        description: complaintForm.description,
      });
      if (res.data.success) {
        toast.success('Đã gửi khiếu nại đơn hàng tới Super Admin!');
        setComplaintOrder(null);
        setComplaintForm({ subject: '', description: '' });
      }
    } catch (err) {
      toast.error(err.response?.data?.message || 'Gửi khiếu nại thất bại');
    } finally {
      setSendingComplaint(false);
    }
  };

  useEffect(() => {
    if (token) {
      fetchOrders(FILTER_MAP[activeFilter]);
    }
  }, [token, activeFilter, fetchOrders]);

  const getItemImage = (item) => {
    if (item?.image) return item.image;
    const matched = food_list.find((f) => f.id === item?.foodId);
    return matched?.image || null;
  };

  const displayedOrders = useMemo(() => {
    const q = searchQuery.trim().toLowerCase();
    const filtered = data.filter((order) => {
      if (!q) return true;
      const code = `#ord-${String(order.id).padStart(6, '0')}`;
      const matchId = code.includes(q) || String(order.id).includes(q);
      const matchFood = (order.items || []).some((item) =>
        (item.name || item.foodName || '').toLowerCase().includes(q)
      );
      return matchId || matchFood;
    });

    return [...filtered].sort((a, b) => {
      const diff = new Date(b.createdAt) - new Date(a.createdAt);
      return sortOrder === 'newest' ? diff : -diff;
    });
  }, [data, searchQuery, sortOrder]);

  const formatOrderCurrency = (amount, currency) => {
    if (currency === 'vnd') {
      return new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(amount);
    }
    return new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' }).format(amount);
  };

  const getTimelineStepIndex = (status) => {
    const normalized = String(status || '').toLowerCase();
    if (normalized === 'delivered') return 2;
    if (normalized === 'out for delivery') return 1;
    if (normalized === 'food processing') return 0;
    return -1;
  };

  return (
    <div className="max-w-container-max mx-auto px-4 md:px-margin-desktop py-stack-lg flex flex-col md:flex-row gap-gutter mt-20 min-h-[calc(100vh-160px)] relative">
      <ProfileSidebar />

      <main className="flex-grow flex flex-col gap-stack-lg w-full">
        <div className="flex flex-col gap-stack-md">
          <h1 className="font-headline-lg text-headline-lg text-on-background">Lịch sử đơn hàng</h1>

          <div className="flex items-center gap-stack-sm overflow-x-auto pb-2 border-b border-outline-variant hide-scrollbar">
            {[
              { id: 'all', label: 'Tất cả' },
              { id: 'processing', label: 'Đang chuẩn bị' },
              { id: 'delivering', label: 'Đang giao' },
              { id: 'delivered', label: 'Đã nhận' },
              { id: 'cancelled', label: 'Đã hủy' },
            ].map((tab) => (
              <button
                key={tab.id}
                onClick={() => setActiveFilter(tab.id)}
                className={`px-5 py-2 md:py-2.5 rounded-full font-label-md text-label-md whitespace-nowrap transition-colors ${
                  activeFilter === tab.id
                    ? 'bg-primary text-white shadow-sm'
                    : 'bg-surface-container-high text-on-surface-variant hover:bg-surface-variant'
                }`}
              >
                {tab.label}
              </button>
            ))}
          </div>

          <div className="flex flex-col md:flex-row gap-stack-md items-start md:items-center justify-between mt-stack-sm">
            <div className="relative w-full md:w-96">
              <span className="material-symbols-outlined absolute left-4 top-1/2 -translate-y-1/2 text-outline">search</span>
              <input
                value={searchQuery}
                onChange={(e) => setSearchQuery(e.target.value)}
                className="w-full pl-12 pr-4 py-3 bg-white border border-outline-variant rounded-xl focus:outline-none focus:border-primary font-body-md text-body-md"
                placeholder="Tìm kiếm theo mã đơn hoặc tên món..."
                type="text"
              />
            </div>
            <div className="flex items-center gap-3 w-full md:w-auto">
              <span className="text-on-surface-variant font-label-md text-label-md whitespace-nowrap">Sắp xếp:</span>
              <select
                value={sortOrder}
                onChange={(e) => setSortOrder(e.target.value)}
                className="bg-white border border-outline-variant rounded-xl px-4 py-3 font-body-md text-body-md focus:outline-none focus:border-primary cursor-pointer w-full md:w-auto min-w-[160px]"
              >
                <option value="newest">Mới nhất</option>
                <option value="oldest">Cũ nhất</option>
              </select>
            </div>
          </div>
        </div>

        <div className="flex flex-col gap-stack-md mt-2">
          {displayedOrders.length === 0 ? (
            <EmptyState
              icon="receipt_long"
              title="Chưa có đơn hàng nào"
              description={searchQuery ? 'Không tìm thấy đơn hàng khớp với từ khóa của bạn.' : 'Bạn chưa đặt đơn hàng nào trong mục này.'}
              action={<Button onClick={() => navigate('/')}>Khám phá món ngon</Button>}
            />
          ) : (
            displayedOrders.map((order) => {
              const firstItem = order.items && order.items.length > 0 ? order.items[0] : null;
              const imgFile = getItemImage(firstItem);
              const imageUrl = imgFile ? `${url}/images/${imgFile}` : null;
              const itemsText = (order.items || []).map((item) => `${item.name} × ${item.quantity}`).join(', ');
              const dateStr = new Date(order.createdAt).toLocaleDateString('vi-VN', {
                year: 'numeric',
                month: '2-digit',
                day: '2-digit',
                hour: '2-digit',
                minute: '2-digit',
              });

              return (
                <div
                  key={order.id}
                  className="bg-surface-container-lowest border border-outline-variant/50 rounded-2xl p-4 md:p-6 shadow-sm hover:shadow-md transition-shadow"
                >
                  <div className="flex flex-wrap justify-between items-start gap-2 mb-4">
                    <div>
                      <p className="font-headline-md text-[18px] md:text-headline-md text-on-background uppercase">
                        #ORD-{String(order.id).padStart(6, '0')}
                      </p>
                      <p className="text-on-surface-variant font-body-md text-sm mt-1">
                        {dateStr}
                        {order.paymentMethod ? ` • ${String(order.paymentMethod).toUpperCase()}` : ''}
                      </p>
                    </div>
                    <div className="flex flex-wrap items-center gap-2">
                      <StatusIndicator status={order.payment ? 'paid' : 'pending'} type="payment" />
                      <StatusIndicator status={order.status} type="order" />
                    </div>
                  </div>

                  <div className="flex gap-4 items-center py-4 border-y border-outline-variant/30">
                    <div className="w-16 h-16 md:w-20 md:h-20 rounded-lg overflow-hidden flex-shrink-0 bg-surface-container">
                      {imageUrl ? (
                        <img className="w-full h-full object-cover" src={imageUrl} alt="Order item" />
                      ) : (
                        <div className="w-full h-full flex items-center justify-center text-outline">
                          <span className="material-symbols-outlined text-3xl">restaurant</span>
                        </div>
                      )}
                    </div>
                    <div className="flex-grow min-w-0">
                      <h3 className="font-bold text-[16px] md:text-lg text-on-background line-clamp-1">
                        {firstItem ? firstItem.name : 'Đơn hàng Tomato'}
                      </h3>
                      <p className="text-on-surface-variant font-body-md text-sm mt-1 line-clamp-2">{itemsText}</p>
                    </div>
                  </div>

                  <div className="flex flex-col md:flex-row justify-between items-start md:items-center mt-stack-md gap-4">
                    <div>
                      <span className="text-on-surface-variant text-label-sm font-label-sm">Tổng cộng:</span>
                      <p className="text-primary font-bold text-xl">{formatOrderCurrency(order.amount, order.currency)}</p>
                    </div>
                    <div className="flex gap-2 w-full md:w-auto">
                      {order.status === 'Food Processing' && (
                        <Button
                          variant="outline"
                          onClick={() => setCancelTargetId(order.id)}
                          className="flex-1 md:flex-none border-red-500 text-red-600 hover:bg-red-50"
                        >
                          Hủy đơn
                        </Button>
                      )}
                      <Button variant="secondary" onClick={() => setSelectedOrder(order)} className="flex-1 md:flex-none">
                        Chi tiết
                      </Button>
                      <Button
                        variant="outline"
                        onClick={() => {
                          setComplaintOrder(order);
                          setComplaintForm({
                            subject: `Khiếu nại đơn #ORD-${String(order.id).padStart(6, '0')}`,
                            description: '',
                          });
                        }}
                        className="flex-1 md:flex-none"
                      >
                        Khiếu nại
                      </Button>
                      {order.status === 'Delivered' && (
                        <Button onClick={() => navigate('/')} className="flex-1 md:flex-none">
                          Đặt lại
                        </Button>
                      )}
                    </div>
                  </div>
                </div>
              );
            })
          )}
        </div>
      </main>

      {selectedOrder && (
        <div className="fixed inset-0 bg-black/50 z-50 flex items-center justify-center p-4" onClick={() => setSelectedOrder(null)}>
          <div
            className="bg-white rounded-2xl w-full max-w-2xl max-h-[90vh] flex flex-col shadow-2xl"
            onClick={(e) => e.stopPropagation()}
          >
            <div className="flex justify-between items-center p-6 border-b border-outline-variant/30">
              <div>
                <h2 className="text-2xl font-bold text-on-surface">Chi tiết đơn hàng</h2>
                <p className="text-sm font-bold uppercase text-primary mt-0.5">
                  #ORD-{String(selectedOrder.id).padStart(6, '0')}
                </p>
              </div>
              <button
                onClick={() => setSelectedOrder(null)}
                className="text-on-surface-variant hover:text-on-surface transition-colors"
              >
                <span className="material-symbols-outlined text-3xl">close</span>
              </button>
            </div>

            <div className="p-6 overflow-y-auto space-y-6">
              {/* Order Status Timeline */}
              {String(selectedOrder.status).toLowerCase() === 'cancelled' ? (
                <div className="bg-red-50 border border-red-200 rounded-xl p-4 flex items-start gap-3">
                  <span className="material-symbols-outlined text-red-600">cancel</span>
                  <div>
                    <p className="font-bold text-red-700">Đơn hàng đã bị hủy</p>
                    {selectedOrder.cancelReason && (
                      <p className="text-sm text-red-600 mt-0.5">Lý do: {selectedOrder.cancelReason}</p>
                    )}
                    {selectedOrder.cancelledAt && (
                      <p className="text-xs text-red-500 mt-1">
                        Thời gian: {new Date(selectedOrder.cancelledAt).toLocaleString('vi-VN')}
                      </p>
                    )}
                  </div>
                </div>
              ) : (
                <div className="bg-surface-container-low rounded-xl p-4 border border-outline-variant/40">
                  <div className="flex items-center justify-between gap-2 mb-4">
                    <span className="text-xs font-bold uppercase tracking-wider text-on-surface-variant">
                      Tiến trình đơn hàng
                    </span>
                    <div className="flex items-center gap-2">
                      <StatusIndicator status={selectedOrder.payment ? 'paid' : 'pending'} type="payment" />
                      <StatusIndicator status={selectedOrder.status} type="order" />
                    </div>
                  </div>
                  <div className="grid grid-cols-3 gap-2">
                    {TIMELINE_STEPS.map((step, index) => {
                      const currentIdx = getTimelineStepIndex(selectedOrder.status);
                      const isDone = currentIdx >= index;
                      return (
                        <div key={step.key} className="flex flex-col items-center text-center gap-1.5">
                          <div
                            className={`w-10 h-10 rounded-full flex items-center justify-center border-2 transition-colors ${
                              isDone
                                ? 'bg-primary text-white border-primary'
                                : 'bg-white text-outline border-outline-variant'
                            }`}
                          >
                            <span className="material-symbols-outlined text-[18px]">{step.icon}</span>
                          </div>
                          <span
                            className={`text-xs font-semibold ${
                              isDone ? 'text-on-surface' : 'text-on-surface-variant opacity-60'
                            }`}
                          >
                            {step.label}
                          </span>
                        </div>
                      );
                    })}
                  </div>
                </div>
              )}

              {/* Address & Note */}
              <div className="bg-surface-container-lowest p-4 rounded-xl border border-outline-variant/50 space-y-1.5">
                <h3 className="font-bold mb-2 flex items-center gap-2 text-on-surface">
                  <span className="material-symbols-outlined text-primary">location_on</span>
                  Địa chỉ giao hàng
                </h3>
                <p className="text-sm text-on-surface-variant">
                  <span className="font-medium text-on-surface">Người nhận:</span>{' '}
                  {selectedOrder.address?.firstName} {selectedOrder.address?.lastName}
                </p>
                <p className="text-sm text-on-surface-variant">
                  <span className="font-medium text-on-surface">Điện thoại:</span> {selectedOrder.address?.phone}
                </p>
                <p className="text-sm text-on-surface-variant">
                  {selectedOrder.address?.street}, {selectedOrder.address?.city}, {selectedOrder.address?.state},{' '}
                  {selectedOrder.address?.country}
                </p>
                {selectedOrder.note && (
                  <p className="text-sm text-on-surface-variant pt-1 border-t border-outline-variant/30 mt-2">
                    <span className="font-medium text-on-surface">Ghi chú:</span> {selectedOrder.note}
                  </p>
                )}
              </div>

              {/* Items */}
              <div>
                <h3 className="font-bold mb-3 flex items-center gap-2 text-on-surface">
                  <span className="material-symbols-outlined text-primary">restaurant_menu</span>
                  Danh sách món
                </h3>
                <div className="flex flex-col gap-3">
                  {(selectedOrder.items || []).map((item, idx) => {
                    const imgFile = getItemImage(item);
                    return (
                      <div
                        key={idx}
                        className="flex justify-between items-center py-2 border-b border-outline-variant/20 last:border-0"
                      >
                        <div className="flex items-center gap-3">
                          {imgFile && (
                            <img src={`${url}/images/${imgFile}`} className="w-12 h-12 object-cover rounded-md" alt={item.name} />
                          )}
                          <div>
                            <p className="font-medium text-on-surface">{item.name}</p>
                            {item.optionsSummary && (
                              <p className="text-xs text-primary font-medium mt-0.5">{item.optionsSummary}</p>
                            )}
                            <p className="text-sm text-on-surface-variant">Số lượng: {item.quantity}</p>
                          </div>
                        </div>
                        <p className="font-bold text-on-surface">${(item.price * item.quantity).toFixed(2)}</p>
                      </div>
                    );
                  })}
                </div>
              </div>

              {/* Financial Breakdown */}
              <div className="pt-4 border-t border-outline-variant/50 space-y-2 text-sm">
                {selectedOrder.subtotal != null && (
                  <div className="flex justify-between text-on-surface-variant">
                    <span>Tạm tính</span>
                    <span>${Number(selectedOrder.subtotal).toFixed(2)}</span>
                  </div>
                )}
                {selectedOrder.deliveryFee != null && (
                  <div className="flex justify-between text-on-surface-variant">
                    <span>Phí giao hàng</span>
                    <span>${Number(selectedOrder.deliveryFee).toFixed(2)}</span>
                  </div>
                )}
                {selectedOrder.vatAmount != null && (
                  <div className="flex justify-between text-on-surface-variant">
                    <span>VAT (8%)</span>
                    <span>${Number(selectedOrder.vatAmount).toFixed(2)}</span>
                  </div>
                )}
                {Number(selectedOrder.discountAmount) > 0 && (
                  <div className="flex justify-between text-emerald-700 font-semibold">
                    <span>Giảm giá {selectedOrder.voucherCode ? `(${selectedOrder.voucherCode})` : ''}</span>
                    <span>-${Number(selectedOrder.discountAmount).toFixed(2)}</span>
                  </div>
                )}
                <div className="flex justify-between items-center pt-2 border-t border-outline-variant/30">
                  <span className="font-bold text-lg text-on-surface">Tổng thanh toán:</span>
                  <span className="font-bold text-2xl text-primary">
                    {formatOrderCurrency(selectedOrder.amount, selectedOrder.currency)}
                  </span>
                </div>
              </div>
            </div>

            <div className="p-6 border-t border-outline-variant/30 bg-surface-container-lowest rounded-b-2xl flex justify-end gap-3">
              {selectedOrder.status === 'Food Processing' && (
                <Button
                  variant="outline"
                  onClick={() => setCancelTargetId(selectedOrder.id)}
                  className="border-red-500 text-red-600 hover:bg-red-50"
                >
                  Hủy đơn
                </Button>
              )}
              <Button onClick={() => setSelectedOrder(null)}>Đóng</Button>
            </div>
          </div>
        </div>
      )}

      <ConfirmDialog
        open={Boolean(cancelTargetId)}
        title="Xác nhận hủy đơn hàng"
        description="Bạn có chắc chắn muốn hủy đơn hàng này không? Thao tác này không thể hoàn tác."
        confirmText="Hủy đơn hàng"
        cancelText="Giữ lại"
        variant="danger"
        loading={cancelling}
        onConfirm={confirmCancelOrder}
        onCancel={() => {
          if (!cancelling) setCancelTargetId(null);
        }}
      />

      {complaintOrder && (
        <div
          className="fixed inset-0 bg-black/50 z-50 flex items-center justify-center p-4"
          onClick={() => !sendingComplaint && setComplaintOrder(null)}
        >
          <form
            className="bg-white rounded-2xl w-full max-w-lg p-6 space-y-4 shadow-2xl"
            onSubmit={submitComplaint}
            onClick={(e) => e.stopPropagation()}
          >
            <h3 className="text-xl font-bold text-on-surface">
              Khiếu nại đơn #ORD-{String(complaintOrder.id).padStart(6, '0')}
            </h3>
            <input
              className="w-full h-11 px-4 rounded-lg border border-outline-variant"
              required
              value={complaintForm.subject}
              onChange={(e) => setComplaintForm({ ...complaintForm, subject: e.target.value })}
              placeholder="Tiêu đề vấn đề *"
            />
            <textarea
              className="w-full p-4 rounded-lg border border-outline-variant"
              rows={4}
              required
              value={complaintForm.description}
              onChange={(e) => setComplaintForm({ ...complaintForm, description: e.target.value })}
              placeholder="Mô tả chi tiết sự cố (thiếu món, giao trễ, chất lượng...) *"
            />
            <div className="flex justify-end gap-2">
              <Button type="button" variant="outline" onClick={() => setComplaintOrder(null)}>
                Hủy
              </Button>
              <Button type="submit" disabled={sendingComplaint}>
                {sendingComplaint ? 'Đang gửi...' : 'Gửi khiếu nại'}
              </Button>
            </div>
          </form>
        </div>
      )}
    </div>
  );
};

export default MyOrders;
