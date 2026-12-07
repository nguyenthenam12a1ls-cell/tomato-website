import React, { useCallback, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { adminApi } from "../../api/adminApi";
import { Badge, DataTable } from "../../components/ui";

const AuditLogs = () => {
    const [logs, setLogs] = useState([]);
    const [loading, setLoading] = useState(true);
    const [entityFilter, setEntityFilter] = useState("");
    const [search, setSearch] = useState("");
    const [page, setPage] = useState(1);
    const [pagination, setPagination] = useState({ totalPages: 1, total: 0 });

    const fetchLogs = useCallback(async () => {
        setLoading(true);
        try {
            const res = await adminApi.listAuditLogs({
                page,
                limit: 20,
                entity: entityFilter,
                search,
            });
            if (res.data.success) {
                setLogs(res.data.data.items || []);
                setPagination(res.data.data.pagination || { totalPages: 1, total: 0 });
            }
        } catch {
            toast.error("Không thể tải nhật ký hệ thống");
        } finally {
            setLoading(false);
        }
    }, [page, entityFilter, search]);

    useEffect(() => {
        fetchLogs();
    }, [fetchLogs]);

    const columns = [
        {
            key: "createdAt",
            label: "Thời gian",
            render: (row) => (
                <span style={{ fontSize: 12.5, whiteSpace: "nowrap" }}>
                    {new Date(row.createdAt).toLocaleString("vi-VN")}
                </span>
            ),
        },
        {
            key: "actor",
            label: "Người thực hiện",
            render: (row) => (
                <div>
                    <div style={{ fontWeight: 700 }}>{row.actor?.name || `User #${row.actorId || "?"}`}</div>
                    <div style={{ fontSize: 11.5, color: "var(--tm-text-muted)" }}>
                        {row.actor?.email || row.actorRole}
                    </div>
                </div>
            ),
        },
        {
            key: "action",
            label: "Hành động",
            render: (row) => <Badge variant="primary">{row.action}</Badge>,
        },
        {
            key: "entity",
            label: "Đối tượng",
            render: (row) => (
                <span style={{ fontWeight: 600 }}>
                    {row.entity} #{row.entityId}
                </span>
            ),
        },
        {
            key: "metadata",
            label: "Chi tiết thay đổi",
            render: (row) => (
                <code
                    style={{
                        display: "block",
                        maxWidth: 360,
                        fontSize: 11.5,
                        background: "var(--tm-surface-low)",
                        padding: "6px 8px",
                        borderRadius: 6,
                        overflowX: "auto",
                    }}
                >
                    {row.metadata}
                </code>
            ),
        },
    ];

    return (
        <div className="tm-page">
            <div className="tm-page-header">
                <div>
                    <h1 className="tm-page-title">Nhật ký Quản trị (Audit Logs)</h1>
                    <p className="tm-page-subtitle">
                        Theo dõi toàn bộ thao tác thay đổi dữ liệu của Admin và Đối tác ({pagination.total} bản ghi)
                    </p>
                </div>
            </div>

            <div className="tm-card tm-toolbar">
                <input
                    className="tm-input"
                    style={{ maxWidth: 320 }}
                    placeholder="Tìm theo action, entityId, metadata..."
                    value={search}
                    onChange={(e) => {
                        setPage(1);
                        setSearch(e.target.value);
                    }}
                />
                <select
                    className="tm-select"
                    style={{ maxWidth: 200 }}
                    value={entityFilter}
                    onChange={(e) => {
                        setPage(1);
                        setEntityFilter(e.target.value);
                    }}
                >
                    <option value="">Tất cả đối tượng</option>
                    <option value="User">User</option>
                    <option value="Restaurant">Restaurant</option>
                    <option value="Category">Category</option>
                    <option value="Food">Food</option>
                    <option value="Order">Order</option>
                    <option value="Voucher">Voucher</option>
                    <option value="Review">Review</option>
                </select>
            </div>

            <DataTable
                columns={columns}
                data={logs}
                loading={loading}
                page={page}
                totalPages={pagination.totalPages || 1}
                onPageChange={setPage}
                emptyTitle="Chưa có nhật ký thao tác nào"
            />
        </div>
    );
};

export default AuditLogs;
