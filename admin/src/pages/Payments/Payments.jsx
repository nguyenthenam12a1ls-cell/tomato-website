import React, { useCallback, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { adminApi } from "../../api/adminApi";
import { Badge, Button, DataTable, StatusIndicator } from "../../components/ui";

const Payments = () => {
    const [items, setItems] = useState([]);
    const [summary, setSummary] = useState({
        paidCount: 0,
        pendingCount: 0,
        refundedCount: 0,
        failedCount: 0,
        totalPaidUSD: 0,
    });
    const [loading, setLoading] = useState(true);
    const [search, setSearch] = useState("");
    const [paymentStatus, setPaymentStatus] = useState("");
    const [paymentMethod, setPaymentMethod] = useState("");
    const [page, setPage] = useState(1);
    const [pagination, setPagination] = useState({ totalPages: 1 });
    const [refundTarget, setRefundTarget] = useState(null);
    const [refundForm, setRefundForm] = useState({ reason: "", amount: "" });
    const [refunding, setRefunding] = useState(false);

    const fetchPayments = useCallback(async () => {
        setLoading(true);
        try {
            const res = await adminApi.listPayments({
                page,
                limit: 12,
                search,
                paymentStatus,
                paymentMethod,
            });
            if (res.data.success) {
                setItems(res.data.data.items || []);
                setSummary(
                    res.data.data.summary || {
                        paidCount: 0,
                        pendingCount: 0,
                        refundedCount: 0,
                        failedCount: 0,
                        totalPaidUSD: 0,
                    }
                );
                setPagination(res.data.data.pagination || { totalPages: 1 });
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Không thể tải dữ liệu thanh toán");
        } finally {
            setLoading(false);
        }
    }, [page, search, paymentStatus, paymentMethod]);

    useEffect(() => {
        fetchPayments();
    }, [fetchPayments]);

    const handlePaymentStatusChange = async (orderId, nextStatus) => {
        try {
            const res = await adminApi.updateOrderPaymentStatus(orderId, nextStatus);
            if (res.data.success) {
                toast.success("Cập nhật trạng thái thanh toán thành công");
                fetchPayments();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Không thể cập nhật thanh toán");
        }
    };

    const submitRefund = async (e) => {
        e.preventDefault();
        if (!refundTarget) return;
        setRefunding(true);
        try {
            const res = await adminApi.refundOrder(refundTarget.id, {
                reason: refundForm.reason,
                amount: refundForm.amount ? Number(refundForm.amount) : undefined,
            });
            if (res.data.success) {
                toast.success("Đã hoàn tiền đơn hàng & lưu AuditLog!");
                setRefundTarget(null);
                fetchPayments();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Hoàn tiền thất bại");
        } finally {
            setRefunding(false);
        }
    };

    const formatOrderAmount = (row) => {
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
            label: "Khách hàng",
            render: (row) => (
                <div>
                    <div style={{ fontWeight: 600 }}>
                        {row.address?.firstName} {row.address?.lastName}
                    </div>
                    <div style={{ fontSize: 12, color: "var(--tm-text-muted)" }}>{row.email}</div>
                </div>
            ),
        },
        {
            key: "method",
            label: "Cổng thanh toán",
            render: (row) => (
                <div>
                    <Badge variant="neutral">{String(row.paymentMethod || "cod").toUpperCase()}</Badge>
                    {row.paymentTransactionId && (
                        <div
                            style={{
                                fontSize: 11,
                                color: "var(--tm-text-muted)",
                                marginTop: 4,
                                maxWidth: 160,
                                overflow: "hidden",
                                textOverflow: "ellipsis",
                            }}
                            title={row.paymentTransactionId}
                        >
                            TX: {row.paymentTransactionId}
                        </div>
                    )}
                </div>
            ),
        },
        {
            key: "amount",
            label: "Số tiền",
            render: (row) => (
                <div>
                    <div style={{ fontWeight: 800 }}>{formatOrderAmount(row)}</div>
                    {row.originalAmount != null && (
                        <div style={{ fontSize: 11.5, color: "var(--tm-text-muted)" }}>
                            (${Number(row.originalAmount).toFixed(2)})
                        </div>
                    )}
                </div>
            ),
        },
        {
            key: "paymentStatus",
            label: "Trạng thái",
            render: (row) => (
                <div>
                    <StatusIndicator
                        status={row.paymentStatus || (row.payment ? "paid" : "pending")}
                        type="payment"
                    />
                    {row.refundReason && (
                        <div style={{ fontSize: 11.5, color: "var(--tm-error-text)", marginTop: 3 }}>
                            Hoàn: {row.refundReason}
                        </div>
                    )}
                </div>
            ),
        },
        {
            key: "action",
            label: "Đối soát & Hoàn tiền",
            align: "right",
            render: (row) => (
                <div style={{ display: "flex", justifyContent: "flex-end", gap: 6, flexWrap: "wrap" }}>
                    <select
                        className="tm-select"
                        style={{ maxWidth: 145, padding: "5px 8px", fontSize: 12 }}
                        value={row.paymentStatus || (row.payment ? "paid" : "pending")}
                        onChange={(e) => handlePaymentStatusChange(row.id, e.target.value)}
                    >
                        <option value="pending">Chưa thanh toán</option>
                        <option value="paid">Đã thanh toán</option>
                        <option value="failed">Thất bại</option>
                        <option value="refunded">Hoàn tiền</option>
                    </select>
                    {row.paymentStatus !== "refunded" && (
                        <Button
                            size="sm"
                            variant="danger"
                            onClick={() => {
                                setRefundTarget(row);
                                setRefundForm({
                                    reason: "",
                                    amount: String(row.originalAmount ?? ""),
                                });
                            }}
                        >
                            Hoàn tiền
                        </Button>
                    )}
                </div>
            ),
        },
    ];

    return (
        <div className="tm-page">
            <div className="tm-page-header">
                <div>
                    <h1 className="tm-page-title">Quản lý Giao dịch & Hoàn tiền</h1>
                    <p className="tm-page-subtitle">
                        Theo dõi dòng tiền Stripe, VNPay, COD và thực thi hoàn tiền (kèm Stripe Refund API)
                    </p>
                </div>
            </div>

            <div className="tm-kpi-grid">
                <div className="tm-card tm-kpi-card">
                    <div className="tm-kpi-icon">
                        <span className="material-symbols-outlined">account_balance_wallet</span>
                    </div>
                    <div>
                        <p className="tm-kpi-label">Doanh thu đã thu (USD)</p>
                        <p className="tm-kpi-value">${summary.totalPaidUSD.toFixed(2)}</p>
                    </div>
                </div>
                <div className="tm-card tm-kpi-card">
                    <div className="tm-kpi-icon" style={{ background: "var(--tm-success-bg)", color: "var(--tm-success-text)" }}>
                        <span className="material-symbols-outlined">check_circle</span>
                    </div>
                    <div>
                        <p className="tm-kpi-label">Đã thanh toán</p>
                        <p className="tm-kpi-value">{summary.paidCount}</p>
                    </div>
                </div>
                <div className="tm-card tm-kpi-card">
                    <div className="tm-kpi-icon" style={{ background: "var(--tm-warning-bg)", color: "var(--tm-warning-text)" }}>
                        <span className="material-symbols-outlined">pending_actions</span>
                    </div>
                    <div>
                        <p className="tm-kpi-label">Chờ thanh toán</p>
                        <p className="tm-kpi-value">{summary.pendingCount}</p>
                    </div>
                </div>
                <div className="tm-card tm-kpi-card">
                    <div className="tm-kpi-icon" style={{ background: "var(--tm-info-bg)", color: "var(--tm-info-text)" }}>
                        <span className="material-symbols-outlined">currency_exchange</span>
                    </div>
                    <div>
                        <p className="tm-kpi-label">Hoàn tiền / Lỗi</p>
                        <p className="tm-kpi-value">
                            {summary.refundedCount} / {summary.failedCount}
                        </p>
                    </div>
                </div>
            </div>

            <div className="tm-card tm-toolbar">
                <input
                    className="tm-input"
                    style={{ maxWidth: 300 }}
                    placeholder="Tìm mã đơn, email, tên..."
                    value={search}
                    onChange={(e) => {
                        setPage(1);
                        setSearch(e.target.value);
                    }}
                />
                <select
                    className="tm-select"
                    style={{ maxWidth: 180 }}
                    value={paymentMethod}
                    onChange={(e) => {
                        setPage(1);
                        setPaymentMethod(e.target.value);
                    }}
                >
                    <option value="">Tất cả cổng</option>
                    <option value="stripe">Stripe</option>
                    <option value="vnpay">VNPay</option>
                    <option value="cod">COD</option>
                </select>
                <select
                    className="tm-select"
                    style={{ maxWidth: 190 }}
                    value={paymentStatus}
                    onChange={(e) => {
                        setPage(1);
                        setPaymentStatus(e.target.value);
                    }}
                >
                    <option value="">Tất cả trạng thái</option>
                    <option value="paid">Đã thanh toán</option>
                    <option value="pending">Chưa thanh toán</option>
                    <option value="refunded">Hoàn tiền</option>
                    <option value="failed">Thất bại</option>
                </select>
            </div>

            <DataTable
                columns={columns}
                data={items}
                loading={loading}
                page={page}
                totalPages={pagination.totalPages || 1}
                onPageChange={setPage}
                emptyTitle="Không có giao dịch nào"
            />

            {refundTarget && (
                <div className="tm-dialog-backdrop" onClick={() => !refunding && setRefundTarget(null)}>
                    <form
                        className="tm-dialog"
                        onSubmit={submitRefund}
                        onClick={(e) => e.stopPropagation()}
                    >
                        <h3 style={{ fontWeight: 800, marginBottom: 6 }}>
                            Hoàn tiền đơn #ORD-{String(refundTarget.id).padStart(6, "0")}
                        </h3>
                        <p style={{ fontSize: 13, color: "var(--tm-text-muted)", marginBottom: 14 }}>
                            Phương thức: <strong>{String(refundTarget.paymentMethod || "cod").toUpperCase()}</strong>
                            {refundTarget.paymentMethod === "stripe" && refundTarget.paymentTransactionId
                                ? " (Sẽ gọi Stripe Refund API trực tiếp)"
                                : " (Đối soát hoàn tiền nội bộ + ghi AuditLog)"}
                        </p>
                        <div className="tm-field" style={{ marginBottom: 12 }}>
                            <label>Số tiền hoàn (USD)</label>
                            <input
                                type="number"
                                step="0.01"
                                min="0.01"
                                className="tm-input"
                                value={refundForm.amount}
                                onChange={(e) => setRefundForm({ ...refundForm, amount: e.target.value })}
                            />
                        </div>
                        <div className="tm-field" style={{ marginBottom: 16 }}>
                            <label>Lý do hoàn tiền *</label>
                            <textarea
                                className="tm-textarea"
                                rows={3}
                                required
                                placeholder="VD: Quán giao thiếu món hoặc khách yêu cầu hủy trước khi chế biến..."
                                value={refundForm.reason}
                                onChange={(e) => setRefundForm({ ...refundForm, reason: e.target.value })}
                            />
                        </div>
                        <div style={{ display: "flex", justifyContent: "flex-end", gap: 8 }}>
                            <Button type="button" variant="outline" disabled={refunding} onClick={() => setRefundTarget(null)}>
                                Hủy
                            </Button>
                            <Button type="submit" variant="danger" disabled={refunding}>
                                {refunding ? "Đang hoàn tiền..." : "Xác nhận hoàn tiền"}
                            </Button>
                        </div>
                    </form>
                </div>
            )}
        </div>
    );
};

export default Payments;
