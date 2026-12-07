import React, { useCallback, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { merchantApi } from "../../api/merchantApi";
import { Badge, DataTable } from "../../components/ui";

const Reviews = () => {
    const [reviews, setReviews] = useState([]);
    const [loading, setLoading] = useState(true);
    const [page, setPage] = useState(1);
    const [pagination, setPagination] = useState({ totalPages: 1, total: 0 });

    const fetchReviews = useCallback(async () => {
        setLoading(true);
        try {
            const res = await merchantApi.listReviews({ page, limit: 15 });
            if (res.data.success) {
                setReviews(res.data.data.items || []);
                setPagination(res.data.data.pagination || { totalPages: 1, total: 0 });
            }
        } catch {
            toast.error("Không thể tải đánh giá từ khách hàng");
        } finally {
            setLoading(false);
        }
    }, [page]);

    useEffect(() => {
        fetchReviews();
    }, [fetchReviews]);

    const columns = [
        {
            key: "food",
            label: "Món ăn",
            render: (row) => <strong>{row.food?.name || `Food #${row.foodId}`}</strong>,
        },
        {
            key: "user",
            label: "Khách hàng",
            render: (row) => row.user?.name || "Khách",
        },
        {
            key: "rating",
            label: "Đánh giá",
            render: (row) => (
                <Badge variant={row.rating >= 4 ? "success" : row.rating === 3 ? "warning" : "error"}>
                    {row.rating} / 5 ★
                </Badge>
            ),
        },
        { key: "comment", label: "Nhận xét" },
        {
            key: "createdAt",
            label: "Ngày tạo",
            render: (row) => new Date(row.createdAt).toLocaleString("vi-VN"),
        },
    ];

    return (
        <div className="tm-page">
            <div className="tm-page-header">
                <div>
                    <h1 className="tm-page-title">Đánh giá từ Khách hàng</h1>
                    <p className="tm-page-subtitle">
                        Tổng hợp nhận xét của khách về các món ăn thuộc quán ({pagination.total} đánh giá)
                    </p>
                </div>
            </div>

            <DataTable
                columns={columns}
                data={reviews}
                loading={loading}
                page={page}
                totalPages={pagination.totalPages || 1}
                onPageChange={setPage}
                emptyTitle="Chưa có đánh giá nào cho quán của bạn"
            />
        </div>
    );
};

export default Reviews;
