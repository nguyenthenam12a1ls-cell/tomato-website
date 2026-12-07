import React, { useCallback, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { adminApi } from "../../api/adminApi";
import { Badge, Button, ConfirmDialog, DataTable, StatusIndicator } from "../../components/ui";

const ROLE_LABELS = {
    user: { label: "Khách hàng", variant: "neutral" },
    merchant: { label: "Đối tác (Merchant)", variant: "info" },
    admin: { label: "Quản trị (Admin)", variant: "primary" },
};

const Users = () => {
    const [users, setUsers] = useState([]);
    const [loading, setLoading] = useState(true);
    const [search, setSearch] = useState("");
    const [roleFilter, setRoleFilter] = useState("");
    const [statusFilter, setStatusFilter] = useState("");
    const [page, setPage] = useState(1);
    const [pagination, setPagination] = useState({ totalPages: 1, total: 0 });
    const [blockTarget, setBlockTarget] = useState(null);
    const [processing, setProcessing] = useState(false);

    const fetchUsers = useCallback(async () => {
        setLoading(true);
        try {
            const res = await adminApi.listUsers({
                page,
                limit: 12,
                search,
                role: roleFilter,
                status: statusFilter,
            });
            if (res.data.success) {
                setUsers(res.data.data.items || []);
                setPagination(res.data.data.pagination || { totalPages: 1, total: 0 });
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Không thể tải danh sách người dùng");
        } finally {
            setLoading(false);
        }
    }, [page, search, roleFilter, statusFilter]);

    useEffect(() => {
        fetchUsers();
    }, [fetchUsers]);

    const handleRoleChange = async (userId, newRole) => {
        try {
            const res = await adminApi.updateUserRole(userId, newRole);
            if (res.data.success) {
                toast.success("Cập nhật vai trò thành công");
                fetchUsers();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Không thể cập nhật vai trò");
        }
    };

    const confirmToggleStatus = async () => {
        if (!blockTarget) return;
        const nextStatus = blockTarget.status === "blocked" ? "active" : "blocked";
        setProcessing(true);
        try {
            const res = await adminApi.updateUserStatus(blockTarget.id, nextStatus);
            if (res.data.success) {
                toast.success(
                    nextStatus === "blocked" ? "Đã khóa tài khoản" : "Đã mở khóa tài khoản"
                );
                setBlockTarget(null);
                fetchUsers();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Thao tác thất bại");
        } finally {
            setProcessing(false);
        }
    };

    const columns = [
        {
            key: "user",
            label: "Người dùng",
            render: (row) => (
                <div>
                    <div style={{ fontWeight: 700 }}>{row.name}</div>
                    <div style={{ fontSize: 12, color: "var(--tm-text-muted)" }}>{row.email}</div>
                    {row.phone && (
                        <div style={{ fontSize: 11.5, color: "var(--tm-text-muted)" }}>{row.phone}</div>
                    )}
                </div>
            ),
        },
        {
            key: "role",
            label: "Vai trò",
            render: (row) => {
                const meta = ROLE_LABELS[row.role] || ROLE_LABELS.user;
                return (
                    <div style={{ display: "flex", flexDirection: "column", gap: 6, maxWidth: 185 }}>
                        <Badge variant={meta.variant}>{meta.label}</Badge>
                        <select
                            className="tm-select"
                            style={{ padding: "5px 8px", fontSize: 12 }}
                            value={row.role}
                            onChange={(e) => handleRoleChange(row.id, e.target.value)}
                        >
                            <option value="user">Khách hàng</option>
                            <option value="merchant">Đối tác (Merchant)</option>
                            <option value="admin">Quản trị (Admin)</option>
                        </select>
                    </div>
                );
            },
        },
        {
            key: "restaurant",
            label: "Nhà hàng sở hữu",
            render: (row) =>
                row.restaurant ? (
                    <Badge variant="info">{row.restaurant.name}</Badge>
                ) : (
                    <span style={{ fontSize: 12.5, color: "var(--tm-text-muted)" }}>—</span>
                ),
        },
        {
            key: "stats",
            label: "Hoạt động",
            render: (row) => (
                <div style={{ fontSize: 12.5 }}>
                    <div>Đơn hàng: <strong>{row._count?.orders ?? 0}</strong></div>
                    <div>Đánh giá: <strong>{row._count?.reviews ?? 0}</strong></div>
                </div>
            ),
        },
        {
            key: "status",
            label: "Trạng thái",
            render: (row) => <StatusIndicator status={row.status} type="user" />,
        },
        {
            key: "actions",
            label: "Thao tác",
            align: "right",
            render: (row) => (
                <Button
                    size="sm"
                    variant={row.status === "blocked" ? "outline" : "danger"}
                    onClick={() => setBlockTarget(row)}
                >
                    {row.status === "blocked" ? "Mở khóa" : "Khóa"}
                </Button>
            ),
        },
    ];

    return (
        <div className="tm-page">
            <div className="tm-page-header">
                <div>
                    <h1 className="tm-page-title">Quản lý Tài khoản & Đối tác</h1>
                    <p className="tm-page-subtitle">
                        Phân quyền Khách hàng, Đối tác nhà hàng và Quản trị viên ({pagination.total} tài khoản)
                    </p>
                </div>
            </div>

            <div className="tm-card tm-toolbar">
                <input
                    className="tm-input"
                    style={{ maxWidth: 320 }}
                    placeholder="Tìm theo tên, email hoặc SĐT..."
                    value={search}
                    onChange={(e) => {
                        setPage(1);
                        setSearch(e.target.value);
                    }}
                />
                <select
                    className="tm-select"
                    style={{ maxWidth: 190 }}
                    value={roleFilter}
                    onChange={(e) => {
                        setPage(1);
                        setRoleFilter(e.target.value);
                    }}
                >
                    <option value="">Tất cả vai trò</option>
                    <option value="user">Khách hàng</option>
                    <option value="merchant">Đối tác</option>
                    <option value="admin">Admin</option>
                </select>
                <select
                    className="tm-select"
                    style={{ maxWidth: 180 }}
                    value={statusFilter}
                    onChange={(e) => {
                        setPage(1);
                        setStatusFilter(e.target.value);
                    }}
                >
                    <option value="">Tất cả trạng thái</option>
                    <option value="active">Đang hoạt động</option>
                    <option value="blocked">Đã khóa</option>
                </select>
            </div>

            <DataTable
                columns={columns}
                data={users}
                loading={loading}
                page={page}
                totalPages={pagination.totalPages || 1}
                onPageChange={setPage}
                emptyTitle="Không tìm thấy tài khoản phù hợp"
            />

            <ConfirmDialog
                open={Boolean(blockTarget)}
                title={blockTarget?.status === "blocked" ? "Mở khóa tài khoản" : "Khóa tài khoản người dùng"}
                description={
                    blockTarget?.status === "blocked"
                        ? `Cho phép "${blockTarget?.email}" đăng nhập lại hệ thống?`
                        : `Khóa tài khoản "${blockTarget?.email}"? Người dùng sẽ bị từ chối mọi yêu cầu API.`
                }
                confirmText={blockTarget?.status === "blocked" ? "Mở khóa" : "Khóa tài khoản"}
                variant={blockTarget?.status === "blocked" ? "primary" : "danger"}
                loading={processing}
                onConfirm={confirmToggleStatus}
                onCancel={() => !processing && setBlockTarget(null)}
            />
        </div>
    );
};

export default Users;
