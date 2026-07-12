import React, { useContext, useEffect, useState } from 'react';
import { AuthContext } from '../../Context/AuthContext';
import axios from 'axios';
import ProfileSidebar from '../../components/ProfileSidebar/ProfileSidebar';
import { useNavigate } from 'react-router-dom';
import { toast } from 'react-toastify';

const MyOrders = () => {
  const [data, setData] = useState([]);
  const [activeFilter, setActiveFilter] = useState('all');
  const [selectedOrder, setSelectedOrder] = useState(null);
  const { url, token } = useContext(AuthContext);
  const navigate = useNavigate();

  const filterMap = {
    'all': null,
    'processing': 'Food Processing',
    'delivered': 'Delivered',
    'cancelled': 'Cancelled',
  };

  const fetchOrders = async (status = null) => {
    try {
      const response = await axios.post(url + "/api/order/userorders", { status }, { headers: { token } });
      setData(response.data.data.sort((a, b) => new Date(b.createdAt) - new Date(a.createdAt)));
    } catch (error) {
      console.error("Lỗi khi lấy danh sách đơn hàng:", error);
    }
  };

  const handleCancelOrder = async (orderId) => {
    if (!window.confirm("Bạn có chắc chắn muốn hủy đơn hàng này không?")) return;
    try {
      const res = await axios.post(url + `/api/order/${orderId}/cancel`, {}, { headers: { token } });
      if (res.data.success) {
        toast.success("Hủy đơn thành công!");
        fetchOrders(filterMap[activeFilter]);
        if(selectedOrder && selectedOrder.id === orderId) {
            setSelectedOrder(null);
        }
      } else {
        toast.error(res.data.message);
      }
    } catch (error) {
        toast.error(error.response?.data?.message || "Có lỗi xảy ra");
    }
  };

  useEffect(() => {
    if (token) {
      fetchOrders(filterMap[activeFilter]);
    }
  }, [token, activeFilter]);

  return (
    <div className="max-w-container-max mx-auto px-4 md:px-margin-desktop py-stack-lg flex flex-col md:flex-row gap-gutter mt-20 min-h-[calc(100vh-160px)] relative">

      {/* Sidebar Navigation */}
      <ProfileSidebar />

      {/* Main Content (Order History) */}
      <main className="flex-grow flex flex-col gap-stack-lg w-full">
        <div className="flex flex-col gap-stack-md">
          <h1 className="font-headline-lg text-headline-lg text-on-background">Lịch sử đơn hàng</h1>

          {/* Filter Tabs */}
          <div className="flex items-center gap-stack-sm overflow-x-auto pb-2 border-b border-outline-variant hide-scrollbar">
            {[
              { id: 'all', label: 'Tất cả' },
              { id: 'processing', label: 'Đang xử lý' },
              { id: 'delivered', label: 'Đã nhận' },
              { id: 'cancelled', label: 'Đã hủy' }
            ].map(tab => (
              <button 
                key={tab.id}
                onClick={() => setActiveFilter(tab.id)}
                className={`px-6 py-2 md:py-3 rounded-full font-label-md text-label-md whitespace-nowrap transition-colors ${
                  activeFilter === tab.id 
                    ? 'bg-primary text-white shadow-md' 
                    : 'bg-surface-container-high text-on-surface-variant hover:bg-surface-variant'
                }`}
              >
                {tab.label}
              </button>
            ))}
          </div>

          {/* Search & Sort */}
          <div className="flex flex-col md:flex-row gap-stack-md items-start md:items-center justify-between mt-stack-sm">
            <div className="relative w-full md:w-96">
              <span className="material-symbols-outlined absolute left-4 top-1/2 -translate-y-1/2 text-outline">search</span>
              <input className="w-full pl-12 pr-4 py-3 bg-white border border-outline-variant rounded-xl focus:outline-none focus:border-secondary-container font-body-md text-body-md" placeholder="Tìm kiếm theo mã đơn hoặc tên món..." type="text" />
            </div>
            <div className="flex items-center gap-3 w-full md:w-auto">
              <span className="text-on-surface-variant font-label-md text-label-md whitespace-nowrap">Sắp xếp:</span>
              <select className="bg-white border border-outline-variant rounded-xl px-4 py-3 font-body-md text-body-md focus:outline-none focus:border-secondary-container cursor-pointer w-full md:w-auto min-w-[160px]">
                <option>Mới nhất</option>
                <option>Cũ nhất</option>
              </select>
            </div>
          </div>
        </div>

        {/* Order List */}
        <div className="flex flex-col gap-stack-md mt-4">
          {data.length === 0 ? (
            <div className="flex flex-col items-center justify-center py-20 text-center bg-surface-container-lowest rounded-2xl border border-outline-variant/30">
              <span className="material-symbols-outlined text-6xl text-outline mb-4">receipt_long</span>
              <h3 className="font-headline-md text-xl text-on-surface mb-2">Chưa có đơn hàng nào</h3>
              <p className="text-on-surface-variant mb-6">Bạn chưa đặt đơn hàng nào trong mục này.</p>
              <button onClick={() => navigate('/')} className="px-6 py-3 bg-primary text-white rounded-xl font-bold hover:opacity-90">Khám phá món ngon</button>
            </div>
          ) : (
            data.map((order, index) => {
              const firstItem = order.items && order.items.length > 0 ? order.items[0] : null;
              const imageUrl = firstItem?.image ? `${url}/images/${firstItem.image}` : null;
              const itemsText = order.items.map(item => `${item.name} x ${item.quantity}`).join(', ');
              
              const isProcessing = order.status === 'Food Processing';
              const isDelivered = order.status === 'Delivered';
              
              let statusStyle = 'border-outline text-on-surface-variant bg-surface-container';
              let statusText = order.status;
              
              if (isProcessing) {
                statusStyle = 'border-orange-200 text-orange-700 bg-orange-50';
                statusText = 'Đang xử lý';
              } else if (isDelivered) {
                statusStyle = 'border-green-200 text-green-700 bg-green-50';
                statusText = 'Đã giao';
              } else if (order.status === 'Cancelled') {
                statusStyle = 'border-red-200 text-red-700 bg-red-50';
                statusText = 'Đã hủy';
              }

              const dateStr = new Date(order.createdAt).toLocaleDateString('vi-VN', {
                year: 'numeric', month: '2-digit', day: '2-digit',
                hour: '2-digit', minute:'2-digit'
              });

              const formatOrderCurrency = (amount, currency) => {
                  if (currency === 'vnd') {
                      return new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(amount);
                  }
                  return new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' }).format(amount);
              };

              return (
                <div key={index} className="bg-surface-container-lowest border border-outline-variant/50 rounded-2xl p-4 md:p-6 shadow-sm hover:shadow-md transition-shadow">
                  <div className="flex justify-between items-start mb-4">
                    <div>
                      <p className="font-headline-md text-[18px] md:text-headline-md text-on-background uppercase">#ORD-{String(order.id).padStart(6, '0')}</p>
                      <p className="text-on-surface-variant font-body-md text-sm mt-1">{dateStr}</p>
                    </div>
                    <span className={`px-3 md:px-4 py-1.5 rounded-full font-label-md text-[11px] md:text-label-sm border ${statusStyle} flex items-center gap-1.5`}>
                      {isProcessing && <span className="w-2 h-2 rounded-full bg-orange-500 animate-pulse"></span>}
                      {statusText}
                    </span>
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
                    <div className="flex-grow">
                      <h3 className="font-bold text-[16px] md:text-lg text-on-background line-clamp-1">{firstItem ? firstItem.name : "Đơn hàng Tomato"}</h3>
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
                          <button onClick={() => handleCancelOrder(order.id)} className="flex-1 md:flex-none px-4 md:px-6 py-2.5 rounded-xl border border-red-500 text-red-500 font-label-md text-label-md hover:bg-red-50 transition-colors whitespace-nowrap">Hủy đơn</button>
                      )}
                      {order.status === 'Delivered' ? (
                        <button onClick={() => navigate('/')} className="flex-1 md:flex-none px-4 md:px-6 py-2.5 rounded-xl bg-primary text-on-primary font-label-md text-label-md shadow-sm hover:opacity-90 transition-opacity whitespace-nowrap">Mua lại</button>
                      ) : (
                        <button onClick={() => setSelectedOrder(order)} className="flex-1 md:flex-none px-4 md:px-6 py-2.5 rounded-xl bg-primary text-on-primary font-label-md text-label-md shadow-sm hover:opacity-90 transition-opacity whitespace-nowrap">Chi tiết</button>
                      )}
                    </div>
                  </div>
                </div>
              );
            })
          )}
        </div>
      </main>

      {/* Order Details Modal */}
      {selectedOrder && (
        <div className="fixed inset-0 bg-black/50 z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-2xl w-full max-w-2xl max-h-[90vh] flex flex-col shadow-2xl animate-fade-in">
            <div className="flex justify-between items-center p-6 border-b border-outline-variant/30">
              <h2 className="text-2xl font-bold text-on-surface">Chi tiết đơn hàng</h2>
              <button onClick={() => setSelectedOrder(null)} className="text-on-surface-variant hover:text-on-surface transition-colors">
                <span className="material-symbols-outlined text-3xl">close</span>
              </button>
            </div>
            
            <div className="p-6 overflow-y-auto">
              <div className="flex justify-between items-start mb-6">
                <div>
                  <p className="text-on-surface-variant mb-1">Mã đơn hàng</p>
                  <p className="font-bold text-lg uppercase text-primary">#ORD-{String(selectedOrder.id).padStart(6, '0')}</p>
                </div>
                <div className="text-right">
                  <p className="text-on-surface-variant mb-1">Trạng thái</p>
                  <p className="font-bold text-on-surface">{selectedOrder.status === 'Food Processing' ? 'Đang xử lý' : (selectedOrder.status === 'Delivered' ? 'Đã giao' : 'Đã hủy')}</p>
                </div>
              </div>

              <div className="bg-surface-container-lowest p-4 rounded-xl border border-outline-variant/50 mb-6">
                <h3 className="font-bold mb-3 flex items-center gap-2 text-on-surface"><span className="material-symbols-outlined text-primary">location_on</span> Địa chỉ giao hàng</h3>
                <p className="text-on-surface-variant"><span className="font-medium text-on-surface">Người nhận:</span> {selectedOrder.address?.firstName} {selectedOrder.address?.lastName}</p>
                <p className="text-on-surface-variant"><span className="font-medium text-on-surface">Điện thoại:</span> {selectedOrder.address?.phone}</p>
                <p className="text-on-surface-variant mt-1">{selectedOrder.address?.street}, {selectedOrder.address?.city}, {selectedOrder.address?.state}, {selectedOrder.address?.country}</p>
              </div>

              <div>
                <h3 className="font-bold mb-3 flex items-center gap-2 text-on-surface"><span className="material-symbols-outlined text-primary">restaurant_menu</span> Danh sách món</h3>
                <div className="flex flex-col gap-3">
                  {selectedOrder.items.map((item, idx) => (
                    <div key={idx} className="flex justify-between items-center py-2 border-b border-outline-variant/20 last:border-0">
                      <div className="flex items-center gap-3">
                        {item.image && <img src={`${url}/images/${item.image}`} className="w-12 h-12 object-cover rounded-md" alt={item.name} />}
                        <div>
                          <p className="font-medium">{item.name}</p>
                          <p className="text-sm text-on-surface-variant">Số lượng: {item.quantity}</p>
                        </div>
                      </div>
                      <p className="font-bold">${(item.price * item.quantity).toFixed(2)}</p>
                    </div>
                  ))}
                </div>
              </div>
              
              <div className="mt-6 pt-4 border-t border-outline-variant/50 flex justify-between items-center">
                <span className="font-bold text-lg">Tổng thanh toán:</span>
                <span className="font-bold text-2xl text-primary">{
                    selectedOrder.currency === 'vnd' 
                        ? new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(selectedOrder.amount)
                        : new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' }).format(selectedOrder.amount)
                }</span>
              </div>
            </div>
            
            <div className="p-6 border-t border-outline-variant/30 bg-surface-container-lowest rounded-b-2xl flex justify-end gap-3">
              {selectedOrder.status === 'Food Processing' && (
                <button onClick={() => handleCancelOrder(selectedOrder.id)} className="px-6 py-2.5 rounded-xl border border-red-500 text-red-500 font-bold hover:bg-red-50 transition-colors">Hủy đơn</button>
              )}
              <button onClick={() => setSelectedOrder(null)} className="px-6 py-2.5 rounded-xl bg-primary text-white font-bold hover:bg-primary/90 transition-colors">Đóng</button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};

export default MyOrders;