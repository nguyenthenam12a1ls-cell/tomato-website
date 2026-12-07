import React, { useCallback, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { adminApi } from "../../api/adminApi";
import { Badge, Button, DataTable } from "../../components/ui";

const STATUS_BADGES = {
    pending: { label: "Chờ duyệt", variant: "warning" },
    approved: { label: "Đã duyệt", variant: "success" },
    rejected: { label: "Từ chối", variant: "error" },
    suspended: { label: "Tạm đình chỉ", variant: "neutral" },
};

const PartnerApprovals = () => {
    const [partners, setPartners] = useState([]);
    const [filter, setFilter] = useState("pending");
    const [loading, setLoading] = useState(true);
    const [rejectModal, setRejectModal] = useState(null);
    const [reason, setReason] = useState("");
    const [processing, setProcessing] = useState(false);

    const fetchPartners = useCallback(async () => {
        setLoading(true);
        try {
            const res = await adminApi.listPartnersByApproval(filter);
            if (res.data.success) setPartners(res.data.data || []);
        } catch {
            toast.error("Không thể tải danh sách hồ sơ đối tác");
        } finally {
            setLoading(false);
        }
    }, [filter]);

    useEffect(() => {
        fetchPartners();
    }, [fetchPartners]);

    const handleDecision = async (restaurantId, decision, rejectionReason = "") => {
        setProcessing(true);
        try {
            const res = await adminApi.reviewPartnerApproval(restaurantId, {
                decision,
                reason: rejectionReason,
            });
            if (res.data.success) {
                toast.success(
                    decision === "approved"
                        ? "Đã phê duyệt đối tác & mở quyền Merchant Portal!"
                        : "Đã cập nhật trạng thái hồ sơ đối tác"
                );
                setRejectModal(null);
                setReason("");
                fetchPartners();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Xử lý thất bại");
        } finally {
            setProcessing(false);
        }
    };

    const columns = [
        {
            key: "name",
            label: "Hồ sơ Nhà hàng",
            render: (row) => (
                <div>
                    <div style={{ fontWeight: 700 }}>{row.name}</div>
                    <div style={{ fontSize: 12, color: "var(--tm-text-muted)" }}>
                        {row.address} {row.province ? `• ${row.province}` : ""}
                    </div>
                    {row.businessLicense && (
                        <div style={{ fontSize: 11.5, color: "var(--tm-primary)", marginTop: 2 }}>
                            GPKD: {row.businessLicense}
                        </div>
                    )}
                </div>
            ),
        },
        {
            key: "owner",
            label: "Chủ đăng ký",
            render: (row) =>
                row.owner ? (
                    <div>
                        <div style={{ fontWeight: 600 }}>{row.owner.name}</div>
                        <div style={{ fontSize: 12, color: "var(--tm-text-muted)" }}>{row.owner.email}</div>
                    </div>
                ) : (
                    <Badge variant="neutral">Chưa gắn User</Badge>
                ),
        },
        {
            key: "approvalStatus",
            label: "Trạng thái duyệt",
            render: (row) => {
                const meta = STATUS_BADGES[row.approvalStatus] || STATUS_BADGES.approved;
                return (
                    <div>
                        <Badge variant={meta.variant}>{meta.label}</Badge>
                        {row.rejectionReason && (
                            <div style={{ fontSize: 11.5, color: "var(--tm-error-text)", marginTop: 3 }}>
                                Lý do: {row.rejectionReason}
                            </div>
                        )}
                    </div>
                );
            },
        },
        {
            key: "actions",
            label: "Phê duyệt",
            align: "right",
            render: (row) => (
                <div style={{ display: "flex", justifyContent: "flex-end", gap: 6, flexWrap: "wrap" }}>
                    {row.approvalStatus !== "approved" && (
                        <Button
                            size="sm"
                            disabled={processing}
                            onClick={() => handleDecision(row.id, "approved")}
                        >
                            Duyệt mở quán
                        </Button>
                    )}
                    {row.approvalStatus === "pending" && (
                        <Button
                            size="sm"
                            variant="danger"
                            disabled={processing}
                            onClick={() => {
                                setRejectModal({ id: row.id, name: row.name, mode: "rejected" });
                                setReason("");
                            }}
                        >
                            Từ chối
                        </Button>
                    )}
                    {row.approvalStatus === "approved" && (
                        <Button
                            size="sm"
                            variant="outline"
                            disabled={processing}
                            onClick={() => {
                                setRejectModal({ id: row.id, name: row.name, mode: "suspended" });
                                setReason("");
                            }}
                        >
                            Tạm đình chỉ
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
                    <h1 className="tm-page-title">Phê duyệt Đối tác Nhà hàng</h1>
                    <p className="tm-page-subtitle">
                        Kiểm tra thông tin hồ sơ đăng ký và cấp quyền truy cập Merchant Portal
                    </p>
                </div>
            </div>

            <div className="tm-card tm-toolbar">
                {[
                    { id: "pending", label: "Chờ duyệt" },
                    { id: "approved", label: "Đã duyệt" },
                    { id: "rejected", label: "Đã từ chối" },
                    { id: "suspended", label: "Tạm đình chỉ" },
                    { id: "", label: "Tất cả" },
                ].map((tab) => (
                    <Button
                        key={tab.id || "all"}
                        size="sm"
                        variant={filter === tab.id ? "primary" : "outline"}
                        onClick={() => setFilter(tab.id)}
                    >
                        {tab.label}
                    </Button>
                ))}
            </div>

            <DataTable
                columns={columns}
                data={partners}
                loading={loading}
                emptyTitle="Không có hồ sơ đối tác nào trong mục này"
            />

            {rejectModal && (
                <div className="tm-dialog-backdrop" onClick={() => !processing && setRejectModal(null)}>
                    <div className="tm-dialog" onClick={(e) => e.stopPropagation()}>
                        <h3 style={{ fontWeight: 800, marginBottom: 8 }}>
                            {rejectModal.mode === "rejected"
                                ? `Từ chối hồ sơ: ${rejectModal.name}`
                                : `Tạm đình chỉ: ${rejectModal.name}`}
                        </h3>
                        <p style={{ fontSize: 13, color: "var(--tm-text-muted)", marginBottom: 12 }}>
                            Nhập lý do để lưu AuditLog và phản hồi tới đối tác:
                        </p>
                        <textarea
                            className="tm-textarea"
                            rows={3}
                            placeholder="VD: Thiếu thông tin giấy phép hoặc địa chỉ chưa hợp lệ..."
                            value={reason}
                            onChange={(e) => setReason(e.target.value)}
                            style={{ marginBottom: 16 }}
                        />
                        <div style={{ display: "flex", justifyContent: "flex-end", gap: 8 }}>
                            <Button variant="outline" disabled={processing} onClick={() => setRejectModal(null)}>
                                Hủy
                            </Button>
                            <Button
                                variant="danger"
                                disabled={processing}
                                onClick={() => handleDecision(rejectModal.id, rejectModal.mode, reason)}
                            >
                                Xác nhận
                            </Button>
                        </div>
                    </div>
                </div>
            )}
        </div>
    );
};

export default PartnerApprovals;
