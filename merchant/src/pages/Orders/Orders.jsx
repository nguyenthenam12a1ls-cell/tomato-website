import React, { useCallback, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { merchantApi } from "../../api/merchantApi";
import { DataTable, StatusIndicator } from "../../components/ui";

const Orders = () => {
    const [orders, setOrders] = useState([]);
    const [loading, setLoading] = useState(true);
    const [statusFilter, setStatusFilter] = useState("");
    const [search, setSearch] = useState("");
    const [page, setPage] = useState(1);
    const [pagination, setPagination] = useState({ totalPages: 1, total: 0 });

    const fetchOrders = useCallback(async () => {
        setLoading(true);
        try {
            const res = await merchantApi.listOrders({
                page,
                limit: 15,
                status: statusFilter,
                search,
            });
            if (res.data.success) {
                setOrders(res.data.data.items || []);
                setPagination(res.data.data.pagination || { totalPages: 1, total: 0 });
            }
        } catch {
            toast.error("Không thể tải danh sách đơn hàng của quán");
        } finally {
            setLoading(false);
        }
    }, [page, statusFilter, search]);

    useEffect(() => {
        fetchOrders();
    }, [fetchOrders]);

    const handleStatusChange = async (orderId, nextStatus) => {
        try {
            const res = await merchantApi.updateOrderStatus(orderId, nextStatus);
            if (res.data.success) {
                toast.success("Cập nhật trạng thái đơn thành công");
                fetchOrders();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Không thể cập nhật trạng thái");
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
            label: "Mã đơn",
            render: (row) => (
                <div>
                    <div style={{ fontWeight: 800, color: "var(--tm-primary)" }}>
                        #ORD-{String(row.id).padStart(6, "0")}
                    </div>
                    <div style={{ fontSize: 12, color: "var(--tm-text-muted)" }}>
                        {new Date(row.createdAt).toLocaleString("vi-VN")}
                    </div>
                </div>
            ),
        },
        {
            key: "customer",
            label: "Khách nhận",
            render: (row) => (
                <div>
                    <div style={{ fontWeight: 600 }}>
                        {row.address?.firstName} {row.address?.lastName}
                    </div>
                    <div style={{ fontSize: 12, color: "var(--tm-text-muted)" }}>{row.address?.phone}</div>
                    <div style={{ fontSize: 12, color: "var(--tm-text-muted)", maxWidth: 220 }}>
                        {row.address?.street}, {row.address?.city}
                    </div>
                    {row.note && (
                        <div style={{ fontSize: 12, color: "var(--tm-primary)", marginTop: 3 }}>
                            Ghi chú: {row.note}
                        </div>
                    )}
                </div>
            ),
        },
        {
            key: "items",
            label: "Chi tiết món",
            render: (row) => (
                <div style={{ fontSize: 12.5 }}>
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
            label: "Xử lý đơn",
            align: "right",
            render: (row) => {
                const locked = row.status === "Delivered" || row.status === "Cancelled";
                return (
                    <div style={{ display: "flex", flexDirection: "column", alignItems: "flex-end", gap: 6 }}>
                        <StatusIndicator status={row.status} type="order" />
                        {!locked && (
                            <select
                                className="tm-select"
                                style={{ maxWidth: 165, padding: "5px 8px", fontSize: 12 }}
                                value={row.status}
                                onChange={(e) => handleStatusChange(row.id, e.target.value)}
                            >
                                <option value="Food Processing">Đang chuẩn bị</option>
                                <option value="Out for delivery">Đang giao hàng</option>
                                <option value="Delivered">Đã giao</option>
                                <option value="Cancelled">Hủy đơn</option>
                            </select>
                        )}
                    </div>
                );
            },
        },
    ];

    return (
        <div className="tm-page">
            <div className="tm-page-header">
                <div>
                    <h1 className="tm-page-title">Đơn hàng Nhà hàng</h1>
                    <p className="tm-page-subtitle">
                        Nhận đơn, chuẩn bị món và cập nhật trạng thái giao cho khách ({pagination.total} đơn)
                    </p>
                </div>
            </div>

            <div className="tm-card tm-toolbar">
                <input
                    className="tm-input"
                    style={{ maxWidth: 320 }}
                    placeholder="Tìm mã đơn, tên khách, SĐT..."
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
                emptyTitle="Chưa có đơn hàng nào thuộc nhà hàng"
            />
        </div>
    );
};

export default Orders;
