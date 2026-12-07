import React, { useCallback, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { adminApi } from "../../api/adminApi";
import { Badge, Button, DataTable } from "../../components/ui";

const TYPE_META = {
    complaint: { label: "Khiếu nại đơn", variant: "error" },
    violation: { label: "Báo cáo vi phạm", variant: "warning" },
    contact: { label: "Liên hệ", variant: "info" },
};

const STATUS_META = {
    open: { label: "Mới tiếp nhận", variant: "warning" },
    in_review: { label: "Đang xử lý", variant: "info" },
    resolved: { label: "Đã giải quyết", variant: "success" },
    rejected: { label: "Từ chối", variant: "neutral" },
};

const Tickets = () => {
    const [tickets, setTickets] = useState([]);
    const [loading, setLoading] = useState(true);
    const [typeFilter, setTypeFilter] = useState("");
    const [statusFilter, setStatusFilter] = useState("");
    const [search, setSearch] = useState("");
    const [page, setPage] = useState(1);
    const [pagination, setPagination] = useState({ totalPages: 1, total: 0 });
    const [activeTicket, setActiveTicket] = useState(null);
    const [nextStatus, setNextStatus] = useState("resolved");
    const [resolutionNote, setResolutionNote] = useState("");
    const [saving, setSaving] = useState(false);

    const fetchTickets = useCallback(async () => {
        setLoading(true);
        try {
            const res = await adminApi.listTickets({
                page,
                limit: 15,
                type: typeFilter,
                status: statusFilter,
                search,
            });
            if (res.data.success) {
                setTickets(res.data.data.items || []);
                setPagination(res.data.data.pagination || { totalPages: 1, total: 0 });
            }
        } catch {
            toast.error("Không thể tải danh sách khiếu nại & liên hệ");
        } finally {
            setLoading(false);
        }
    }, [page, typeFilter, statusFilter, search]);

    useEffect(() => {
        fetchTickets();
    }, [fetchTickets]);

    const handleResolve = async (e) => {
        e.preventDefault();
        if (!activeTicket) return;
        setSaving(true);
        try {
            const res = await adminApi.resolveTicket(activeTicket.id, {
                status: nextStatus,
                resolutionNote,
            });
            if (res.data.success) {
                toast.success("Cập nhật xử lý thành công");
                setActiveTicket(null);
                fetchTickets();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Xử lý thất bại");
        } finally {
            setSaving(false);
        }
    };

    const columns = [
        {
            key: "type",
            label: "Loại",
            render: (row) => {
                const m = TYPE_META[row.type] || TYPE_META.contact;
                return <Badge variant={m.variant}>{m.label}</Badge>;
            },
        },
        {
            key: "subject",
            label: "Nội dung & Tham chiếu",
            render: (row) => (
                <div>
                    <div style={{ fontWeight: 700 }}>{row.subject}</div>
                    <div style={{ fontSize: 12.5, color: "var(--tm-text-muted)", maxWidth: 360 }}>
                        {row.description}
                    </div>
                    <div style={{ fontSize: 11.5, color: "var(--tm-primary)", marginTop: 3 }}>
                        {row.orderId ? `Đơn #ORD-${String(row.orderId).padStart(6, "0")}` : ""}
                        {row.email ? ` • ${row.email}` : ""}
                    </div>
                </div>
            ),
        },
        {
            key: "status",
            label: "Trạng thái",
            render: (row) => {
                const m = STATUS_META[row.status] || STATUS_META.open;
                return (
                    <div>
                        <Badge variant={m.variant}>{m.label}</Badge>
                        {row.resolutionNote && (
                            <div style={{ fontSize: 11.5, color: "var(--tm-text-muted)", marginTop: 3 }}>
                                Phản hồi: {row.resolutionNote}
                            </div>
                        )}
                    </div>
                );
            },
        },
        {
            key: "createdAt",
            label: "Ngày gửi",
            render: (row) => new Date(row.createdAt).toLocaleString("vi-VN"),
        },
        {
            key: "actions",
            label: "Xử lý",
            align: "right",
            render: (row) => (
                <Button
                    size="sm"
                    variant="secondary"
                    onClick={() => {
                        setActiveTicket(row);
                        setNextStatus(row.status === "open" ? "resolved" : row.status);
                        setResolutionNote(row.resolutionNote || "");
                    }}
                >
                    Xử lý
                </Button>
            ),
        },
    ];

    return (
        <div className="tm-page">
            <div className="tm-page-header">
                <div>
                    <h1 className="tm-page-title">Khiếu nại, Báo cáo Vi phạm & Liên hệ</h1>
                    <p className="tm-page-subtitle">
                        Tiếp nhận và xử lý tập trung các yêu cầu từ khách hàng ({pagination.total} phiếu)
                    </p>
                </div>
            </div>

            <div className="tm-card tm-toolbar">
                <input
                    className="tm-input"
                    style={{ maxWidth: 300 }}
                    placeholder="Tìm tiêu đề, email, nội dung..."
                    value={search}
                    onChange={(e) => {
                        setPage(1);
                        setSearch(e.target.value);
                    }}
                />
                <select
                    className="tm-select"
                    style={{ maxWidth: 185 }}
                    value={typeFilter}
                    onChange={(e) => {
                        setPage(1);
                        setTypeFilter(e.target.value);
                    }}
                >
                    <option value="">Tất cả phân loại</option>
                    <option value="complaint">Khiếu nại đơn hàng</option>
                    <option value="violation">Báo cáo vi phạm</option>
                    <option value="contact">Liên hệ trực tuyến</option>
                </select>
                <select
                    className="tm-select"
                    style={{ maxWidth: 185 }}
                    value={statusFilter}
                    onChange={(e) => {
                        setPage(1);
                        setStatusFilter(e.target.value);
                    }}
                >
                    <option value="">Tất cả trạng thái</option>
                    <option value="open">Mới tiếp nhận</option>
                    <option value="in_review">Đang xử lý</option>
                    <option value="resolved">Đã giải quyết</option>
                    <option value="rejected">Từ chối</option>
                </select>
            </div>

            <DataTable
                columns={columns}
                data={tickets}
                loading={loading}
                page={page}
                totalPages={pagination.totalPages || 1}
                onPageChange={setPage}
                emptyTitle="Chưa có khiếu nại hoặc tin nhắn liên hệ nào"
            />

            {activeTicket && (
                <div className="tm-dialog-backdrop" onClick={() => !saving && setActiveTicket(null)}>
                    <form
                        className="tm-dialog"
                        style={{ maxWidth: 520 }}
                        onSubmit={handleResolve}
                        onClick={(e) => e.stopPropagation()}
                    >
                        <h3 style={{ fontWeight: 800, marginBottom: 6 }}>
                            Xử lý Ticket #{activeTicket.id}
                        </h3>
                        <p style={{ fontSize: 13, color: "var(--tm-text-muted)", marginBottom: 14 }}>
                            {activeTicket.subject} — {activeTicket.description}
                        </p>
                        <div className="tm-field" style={{ marginBottom: 12 }}>
                            <label>Trạng thái mới</label>
                            <select
                                className="tm-select"
                                value={nextStatus}
                                onChange={(e) => setNextStatus(e.target.value)}
                            >
                                <option value="in_review">Đang xử lý</option>
                                <option value="resolved">Đã giải quyết</option>
                                <option value="rejected">Từ chối</option>
                            </select>
                        </div>
                        <div className="tm-field" style={{ marginBottom: 16 }}>
                            <label>Ghi chú phản hồi / kết luận</label>
                            <textarea
                                className="tm-textarea"
                                rows={3}
                                value={resolutionNote}
                                onChange={(e) => setResolutionNote(e.target.value)}
                                placeholder="Nhập hướng giải quyết hoặc phản hồi tới khách hàng..."
                            />
                        </div>
                        <div style={{ display: "flex", justifyContent: "flex-end", gap: 8 }}>
                            <Button type="button" variant="outline" onClick={() => setActiveTicket(null)}>
                                Hủy
                            </Button>
                            <Button type="submit" disabled={saving}>
                                {saving ? "Đang lưu..." : "Lưu kết quả"}
                            </Button>
                        </div>
                    </form>
                </div>
            )}
        </div>
    );
};

export default Tickets;
