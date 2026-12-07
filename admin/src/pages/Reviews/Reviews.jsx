import React, { useCallback, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { adminApi } from "../../api/adminApi";
import { Badge, Button, ConfirmDialog, DataTable } from "../../components/ui";

const Reviews = () => {
    const [reviews, setReviews] = useState([]);
    const [loading, setLoading] = useState(true);
    const [search, setSearch] = useState("");
    const [ratingFilter, setRatingFilter] = useState("");
    const [page, setPage] = useState(1);
    const [pagination, setPagination] = useState({ totalPages: 1, total: 0 });
    const [deleteTarget, setDeleteTarget] = useState(null);
    const [deleting, setDeleting] = useState(false);

    const fetchReviews = useCallback(async () => {
        setLoading(true);
        try {
            const res = await adminApi.listReviews({
                page,
                limit: 12,
                search,
                rating: ratingFilter,
            });
            if (res.data.success) {
                setReviews(res.data.data.items || []);
                setPagination(res.data.data.pagination || { totalPages: 1, total: 0 });
            }
        } catch {
            toast.error("Không thể tải danh sách đánh giá");
        } finally {
            setLoading(false);
        }
    }, [page, search, ratingFilter]);

    useEffect(() => {
        fetchReviews();
    }, [fetchReviews]);

    const handleDelete = async () => {
        if (!deleteTarget) return;
        setDeleting(true);
        try {
            const res = await adminApi.deleteReview(deleteTarget.id);
            if (res.data.success) {
                toast.success("Đã xóa đánh giá");
                setDeleteTarget(null);
                fetchReviews();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Xóa đánh giá thất bại");
        } finally {
            setDeleting(false);
        }
    };

    const columns = [
        {
            key: "food",
            label: "Món ăn / Nhà hàng",
            render: (row) => (
                <div>
                    <div style={{ fontWeight: 700 }}>{row.food?.name || `Food #${row.foodId}`}</div>
                    <div style={{ fontSize: 12, color: "var(--tm-text-muted)" }}>
                        {row.food?.restaurant?.name || "Hệ thống"}
                    </div>
                </div>
            ),
        },
        {
            key: "user",
            label: "Người đánh giá",
            render: (row) => (
                <div>
                    <div style={{ fontWeight: 600 }}>{row.user?.name || "Ẩn danh"}</div>
                    <div style={{ fontSize: 12, color: "var(--tm-text-muted)" }}>{row.user?.email}</div>
                </div>
            ),
        },
        {
            key: "rating",
            label: "Điểm",
            render: (row) => (
                <Badge variant={row.rating >= 4 ? "success" : row.rating === 3 ? "warning" : "error"}>
                    {row.rating} / 5 ★
                </Badge>
            ),
        },
        {
            key: "comment",
            label: "Nội dung",
            render: (row) => (
                <p style={{ maxWidth: 340, fontSize: 13.5, lineHeight: 1.45 }}>{row.comment}</p>
            ),
        },
        {
            key: "createdAt",
            label: "Thời gian",
            render: (row) => (
                <span style={{ fontSize: 12, color: "var(--tm-text-muted)" }}>
                    {new Date(row.createdAt).toLocaleString("vi-VN")}
                </span>
            ),
        },
        {
            key: "actions",
            label: "Thao tác",
            align: "right",
            render: (row) => (
                <Button size="sm" variant="danger" onClick={() => setDeleteTarget(row)}>
                    Xóa
                </Button>
            ),
        },
    ];

    return (
        <div className="tm-page">
            <div className="tm-page-header">
                <div>
                    <h1 className="tm-page-title">Kiểm duyệt Đánh giá</h1>
                    <p className="tm-page-subtitle">
                        Tổng hợp và xử lý đánh giá vi phạm trên toàn nền tảng ({pagination.total} đánh giá)
                    </p>
                </div>
            </div>

            <div className="tm-card tm-toolbar">
                <input
                    className="tm-input"
                    style={{ maxWidth: 320 }}
                    placeholder="Tìm nội dung, tên món, khách hàng..."
                    value={search}
                    onChange={(e) => {
                        setPage(1);
                        setSearch(e.target.value);
                    }}
                />
                <select
                    className="tm-select"
                    style={{ maxWidth: 180 }}
                    value={ratingFilter}
                    onChange={(e) => {
                        setPage(1);
                        setRatingFilter(e.target.value);
                    }}
                >
                    <option value="">Tất cả số sao</option>
                    {[5, 4, 3, 2, 1].map((s) => (
                        <option key={s} value={s}>
                            {s} sao
                        </option>
                    ))}
                </select>
            </div>

            <DataTable
                columns={columns}
                data={reviews}
                loading={loading}
                page={page}
                totalPages={pagination.totalPages || 1}
                onPageChange={setPage}
                emptyTitle="Chưa có đánh giá nào"
            />

            <ConfirmDialog
                open={Boolean(deleteTarget)}
                title="Xóa đánh giá vi phạm"
                description="Đánh giá này sẽ bị xóa vĩnh viễn và được ghi lại trong Nhật ký hệ thống."
                confirmText="Xóa đánh giá"
                variant="danger"
                loading={deleting}
                onConfirm={handleDelete}
                onCancel={() => !deleting && setDeleteTarget(null)}
            />
        </div>
    );
};

export default Reviews;
