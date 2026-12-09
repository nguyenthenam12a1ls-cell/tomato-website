import React, { useCallback, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { adminApi } from "../../api/adminApi";
import { Badge, Button, DataTable, StatusIndicator } from "../../components/ui";

const Orders = () => {
    const [orders, setOrders] = useState([]);
    const [loading, setLoading] = useState(true);
    const [search, setSearch] = useState("");
    const [statusFilter, setStatusFilter] = useState("");
    const [page, setPage] = useState(1);
    const [pagination, setPagination] = useState({ totalPages: 1, total: 0 });
    const [selectedOrder, setSelectedOrder] = useState(null);

    const fetchOrders = useCallback(async () => {
        setLoading(true);
        try {
            const res = await adminApi.listOrders({
                page,
                limit: 12,
                search,
                status: statusFilter,
            });
            if (res.data.success) {
                setOrders(res.data.data.items || []);
                setPagination(res.data.data.pagination || { totalPages: 1, total: 0 });
            }
        } catch {
            toast.error("Không thể tải danh sách đơn hàng");
        } finally {
            setLoading(false);
        }
    }, [page, search, statusFilter]);

    useEffect(() => {
        fetchOrders();
    }, [fetchOrders]);

    const handleStatusChange = async (orderId, nextStatus) => {
        try {
            const res = await adminApi.updateOrderStatus(orderId, nextStatus);
            if (res.data.success) {
                toast.success("Cập nhật trạng thái đơn hàng thành công");
                fetchOrders();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Cập nhật trạng thái thất bại");
        }
    };

    const formatAmount = (row) => {
        if (row.currency === "vnd") {
            return new Intl.NumberFormat("vi-VN", { style: "currency", currency: "VND" }).format(
                row.amount || 0
            );
        }
        return `$${Number(row.amount || 0).toFixed(2)}`;
    };

    const columns = [
        {
            key: "id",
            label: "Đơn hàng",
            render: (row) => (
                <div>
                    <div style={{ fontWeight: 800, color: "var(--tm-primary)" }}>
                        #ORD-{String(row.id).padStart(6, "0")}
                    </div>
                    <div style={{ fontSize: 12, color: "var(--tm-text-muted)" }}>
                        {new Date(row.createdAt).toLocaleString("vi-VN")}
                    </div>
                    {row.restaurant?.name && (
                        <div style={{ marginTop: 4 }}>
                            <Badge variant="info">{row.restaurant.name}</Badge>
                        </div>
                    )}
                </div>
            ),
        },
        {
            key: "customer",
            label: "Khách hàng",
            render: (row) => (
                <div>
                    <div style={{ fontWeight: 600 }}>
                        {row.address?.firstName} {row.address?.lastName}
                    </div>
                    <div style={{ fontSize: 12, color: "var(--tm-text-muted)" }}>{row.address?.phone}</div>
                    <div style={{ fontSize: 12, color: "var(--tm-text-muted)", maxWidth: 220 }}>
                        {row.address?.street}, {row.address?.city}
                    </div>
                </div>
            ),
        },
        {
            key: "items",
            label: "Món đặt",
            render: (row) => (
                <div style={{ fontSize: 12.5, maxWidth: 240 }}>
                    {(row.items || []).map((i, idx) => (
                        <div key={idx}>
                            {i.name} × <strong>{i.quantity}</strong>
                        </div>
                    ))}
                </div>
            ),
        },
        {
            key: "amount",
            label: "Thanh toán",
            render: (row) => (
                <div>
                    <div style={{ fontWeight: 800, marginBottom: 4 }}>{formatAmount(row)}</div>
                    <StatusIndicator
                        status={row.paymentStatus || (row.payment ? "paid" : "pending")}
                        type="payment"
                    />
                </div>
            ),
        },
        {
            key: "status",
            label: "Trạng thái đơn",
            render: (row) => (
                <div style={{ display: "flex", flexDirection: "column", gap: 6, minWidth: 165 }}>
                    <StatusIndicator status={row.status} type="order" />
                    <select
                        className="tm-select"
                        style={{ padding: "5px 8px", fontSize: 12 }}
                        value={row.status}
                        onChange={(e) => handleStatusChange(row.id, e.target.value)}
                    >
                        <option value="Food Processing">Đang chuẩn bị</option>
                        <option value="Out for delivery">Đang giao hàng</option>
                        <option value="Delivered">Đã giao</option>
                        <option value="Cancelled">Đã hủy</option>
                    </select>
                </div>
            ),
        },
        {
            key: "detail",
            label: "",
            align: "right",
            render: (row) => (
                <Button size="sm" variant="outline" onClick={() => setSelectedOrder(row)}>
                    Chi tiết
                </Button>
            ),
        },
    ];

    return (
        <div className="tm-page">
            <div className="tm-page-header">
                <div>
                    <h1 className="tm-page-title">Quản lý Đơn hàng</h1>
                    <p className="tm-page-subtitle">
                        Theo dõi, điều phối và cập nhật trạng thái đơn hàng toàn hệ thống ({pagination.total} đơn)
                    </p>
                </div>
            </div>

            <div className="tm-card tm-toolbar">
                <input
                    className="tm-input"
                    style={{ maxWidth: 320 }}
                    placeholder="Tìm mã đơn, email, tên khách, SĐT..."
                    value={search}
                    onChange={(e) => {
                        setPage(1);
                        setSearch(e.target.value);
                    }}
                />
                <select
                    className="tm-select"
                    style={{ maxWidth: 200 }}
                    value={statusFilter}
                    onChange={(e) => {
                        setPage(1);
                        setStatusFilter(e.target.value);
                    }}
                >
                    <option value="">Tất cả trạng thái</option>
                    <option value="Food Processing">Đang chuẩn bị</option>
                    <option value="Out for delivery">Đang giao hàng</option>
                    <option value="Delivered">Đã giao</option>
                    <option value="Cancelled">Đã hủy</option>
                </select>
            </div>

            <DataTable
                columns={columns}
                data={orders}
                loading={loading}
                page={page}
                totalPages={pagination.totalPages || 1}
                onPageChange={setPage}
                emptyTitle="Chưa có đơn hàng nào"
            />

            {selectedOrder && (
                <div className="tm-dialog-backdrop" onClick={() => setSelectedOrder(null)}>
                    <div className="tm-modal-card" onClick={(e) => e.stopPropagation()}>
                        <div className="tm-modal-header">
                            <div>
                                <h3 style={{ fontWeight: 800 }}>
                                    Chi tiết #ORD-{String(selectedOrder.id).padStart(6, "0")}
                                </h3>
                                <p style={{ fontSize: 12, color: "var(--tm-text-muted)" }}>
                                    Cổng: {String(selectedOrder.paymentMethod || "cod").toUpperCase()}
                                </p>
                            </div>
                            <Button size="sm" variant="outline" onClick={() => setSelectedOrder(null)}>
                                Đóng
                            </Button>
                        </div>
                        <div className="tm-modal-body">
                            <div style={{ display: "flex", gap: 8, flexWrap: "wrap" }}>
                                <StatusIndicator status={selectedOrder.status} type="order" />
                                <StatusIndicator
                                    status={selectedOrder.paymentStatus || (selectedOrder.payment ? "paid" : "pending")}
                                    type="payment"
                                />
                            </div>
                            <div className="tm-card" style={{ padding: 14, background: "var(--tm-surface-low)" }}>
                                <strong>Giao đến:</strong> {selectedOrder.address?.firstName}{" "}
                                {selectedOrder.address?.lastName} ({selectedOrder.address?.phone})
                                <div style={{ fontSize: 13, color: "var(--tm-text-muted)", marginTop: 4 }}>
                                    {selectedOrder.address?.street}, {selectedOrder.address?.state},{" "}
                                    {selectedOrder.address?.city}
                                </div>
                                {selectedOrder.note && (
                                    <div style={{ fontSize: 13, marginTop: 6 }}>
                                        <strong>Ghi chú:</strong> {selectedOrder.note}
                                    </div>
                                )}
                            </div>
                            <div>
                                <h4 style={{ fontWeight: 700, marginBottom: 8 }}>Danh sách món</h4>
                                {(selectedOrder.items || []).map((item, idx) => (
                                    <div
                                        key={idx}
                                        style={{
                                            display: "flex",
                                            justifyContent: "space-between",
                                            padding: "8px 0",
                                            borderBottom: "1px solid var(--tm-border-subtle)",
                                        }}
                                    >
                                        <div>
                                            <span>
                                                {item.name} × {item.quantity}
                                            </span>
                                            {item.optionsSummary && (
                                                <div style={{ fontSize: '11px', color: '#b61a09', marginTop: '2px' }}>
                                                    {item.optionsSummary}
                                                </div>
                                            )}
                                        </div>
                                        <strong>${(Number(item.price) * Number(item.quantity)).toFixed(2)}</strong>
                                    </div>
                                ))}
                            </div>
                            <div style={{ fontSize: 13.5, display: "flex", flexDirection: "column", gap: 4 }}>
                                <div style={{ display: "flex", justifyContent: "space-between" }}>
                                    <span>Tạm tính</span>
                                    <span>${Number(selectedOrder.subtotal || 0).toFixed(2)}</span>
                                </div>
                                <div style={{ display: "flex", justifyContent: "space-between" }}>
                                    <span>Phí giao hàng + VAT</span>
                                    <span>
                                        ${(Number(selectedOrder.deliveryFee || 0) + Number(selectedOrder.vatAmount || 0)).toFixed(2)}
                                    </span>
                                </div>
                                {Number(selectedOrder.discountAmount) > 0 && (
                                    <div style={{ display: "flex", justifyContent: "space-between", color: "var(--tm-success-text)" }}>
                                        <span>Giảm giá ({selectedOrder.voucherCode})</span>
                                        <span>-${Number(selectedOrder.discountAmount).toFixed(2)}</span>
                                    </div>
                                )}
                                <div style={{ display: "flex", justifyContent: "space-between", fontWeight: 800, fontSize: 16, paddingTop: 6 }}>
                                    <span>Tổng cộng</span>
                                    <span style={{ color: "var(--tm-primary)" }}>{formatAmount(selectedOrder)}</span>
                                </div>
                            </div>
                        </div>
                    </div>
                </div>
            )}
        </div>
    );
};

export default Orders;
