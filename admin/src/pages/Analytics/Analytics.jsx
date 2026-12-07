import React, { useCallback, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { adminApi } from "../../api/adminApi";
import { Button, DataTable } from "../../components/ui";
import {
    Chart as ChartJS,
    CategoryScale,
    LinearScale,
    BarElement,
    Title,
    Tooltip,
    Legend,
} from "chart.js";
import { Bar } from "react-chartjs-2";

ChartJS.register(CategoryScale, LinearScale, BarElement, Title, Tooltip, Legend);

const currentYear = new Date().getFullYear();

const Analytics = () => {
    const [year, setYear] = useState(currentYear);
    const [loading, setLoading] = useState(true);
    const [data, setData] = useState({
        summary: {
            totalOrders: 0,
            deliveredOrders: 0,
            cancelledOrders: 0,
            cancellationRatePercent: 0,
            grossRevenueUSD: 0,
            platformCommissionUSD: 0,
        },
        quarterlyRevenue: [],
        revenueByRestaurant: [],
        topDishes: [],
    });

    const loadAnalytics = useCallback(async () => {
        setLoading(true);
        try {
            const res = await adminApi.getBusinessAnalytics(year);
            if (res.data.success) setData(res.data.data);
        } catch {
            toast.error("Không thể tải báo cáo phân tích kinh doanh");
        } finally {
            setLoading(false);
        }
    }, [year]);

    useEffect(() => {
        loadAnalytics();
    }, [loadAnalytics]);

    const exportCsv = () => {
        const headers = ["Restaurant ID", "Restaurant Name", "Commission %", "Total Orders", "Delivered", "Cancelled", "GMV (USD)", "Commission Earned (USD)"];
        const rows = (data.revenueByRestaurant || []).map((r) => [
            r.restaurantId,
            `"${String(r.restaurantName).replace(/"/g, '""')}"`,
            r.commissionRate,
            r.totalOrders,
            r.deliveredOrders,
            r.cancelledOrders,
            r.gmvUSD,
            r.commissionEarnedUSD,
        ]);
        const csv = [headers.join(","), ...rows.map((r) => r.join(","))].join("\n");
        const blob = new Blob([csv], { type: "text/csv;charset=utf-8;" });
        const link = document.createElement("a");
        link.href = URL.createObjectURL(blob);
        link.download = `tomato-analytics-${year}.csv`;
        link.click();
    };

    const barData = {
        labels: (data.quarterlyRevenue || []).map((q) => q.quarter),
        datasets: [
            {
                label: "Doanh thu quý (USD)",
                data: (data.quarterlyRevenue || []).map((q) => q.revenueUSD),
                backgroundColor: "#b61a09",
                borderRadius: 8,
            },
        ],
    };

    const columns = [
        { key: "restaurantName", label: "Nhà hàng đối tác", render: (r) => <strong>{r.restaurantName}</strong> },
        { key: "totalOrders", label: "Tổng đơn" },
        { key: "deliveredOrders", label: "Đã giao" },
        { key: "cancelledOrders", label: "Đã hủy" },
        { key: "commissionRate", label: "Chiết khấu", render: (r) => `${r.commissionRate}%` },
        { key: "gmvUSD", label: "Doanh số GMV", render: (r) => `$${Number(r.gmvUSD).toFixed(2)}` },
        {
            key: "commissionEarnedUSD",
            label: "Hoa hồng sàn thu",
            align: "right",
            render: (r) => (
                <strong style={{ color: "var(--tm-primary)" }}>
                    ${Number(r.commissionEarnedUSD).toFixed(2)}
                </strong>
            ),
        },
    ];

    const { summary } = data;

    return (
        <div className="tm-page">
            <div className="tm-page-header">
                <div>
                    <h1 className="tm-page-title">Báo cáo Kinh doanh & Hoa hồng Sàn</h1>
                    <p className="tm-page-subtitle">
                        Thống kê GMV, doanh thu hoa hồng theo từng đối tác, tỷ lệ hủy đơn và món bán chạy
                    </p>
                </div>
                <div style={{ display: "flex", gap: 10 }}>
                    <select
                        className="tm-select"
                        style={{ maxWidth: 130 }}
                        value={year}
                        onChange={(e) => setYear(Number(e.target.value))}
                    >
                        {[currentYear, currentYear - 1, currentYear - 2].map((y) => (
                            <option key={y} value={y}>
                                Năm {y}
                            </option>
                        ))}
                    </select>
                    <Button variant="outline" onClick={exportCsv}>
                        Xuất CSV
                    </Button>
                </div>
            </div>

            <div className="tm-kpi-grid">
                <div className="tm-card tm-kpi-card">
                    <div className="tm-kpi-icon">
                        <span className="material-symbols-outlined">paid</span>
                    </div>
                    <div>
                        <p className="tm-kpi-label">Tổng GMV ({year})</p>
                        <p className="tm-kpi-value">${summary.grossRevenueUSD.toFixed(2)}</p>
                    </div>
                </div>
                <div className="tm-card tm-kpi-card">
                    <div className="tm-kpi-icon" style={{ background: "var(--tm-success-bg)", color: "var(--tm-success-text)" }}>
                        <span className="material-symbols-outlined">account_balance</span>
                    </div>
                    <div>
                        <p className="tm-kpi-label">Hoa hồng sàn thu</p>
                        <p className="tm-kpi-value">${summary.platformCommissionUSD.toFixed(2)}</p>
                    </div>
                </div>
                <div className="tm-card tm-kpi-card">
                    <div className="tm-kpi-icon" style={{ background: "var(--tm-info-bg)", color: "var(--tm-info-text)" }}>
                        <span className="material-symbols-outlined">local_shipping</span>
                    </div>
                    <div>
                        <p className="tm-kpi-label">Đơn giao thành công</p>
                        <p className="tm-kpi-value">
                            {summary.deliveredOrders} / {summary.totalOrders}
                        </p>
                    </div>
                </div>
                <div className="tm-card tm-kpi-card">
                    <div className="tm-kpi-icon" style={{ background: "var(--tm-error-bg)", color: "var(--tm-error-text)" }}>
                        <span className="material-symbols-outlined">cancel</span>
                    </div>
                    <div>
                        <p className="tm-kpi-label">Tỷ lệ hủy đơn</p>
                        <p className="tm-kpi-value">{summary.cancellationRatePercent}%</p>
                    </div>
                </div>
            </div>

            <div style={{ display: "grid", gridTemplateColumns: "minmax(0, 1.4fr) minmax(0, 1fr)", gap: 20 }}>
                <div className="tm-card" style={{ padding: 20 }}>
                    <h3 style={{ fontWeight: 800, fontSize: 16, marginBottom: 14 }}>
                        Doanh thu theo Quý ({year})
                    </h3>
                    <div style={{ height: 260 }}>
                        <Bar
                            data={barData}
                            options={{
                                responsive: true,
                                maintainAspectRatio: false,
                                plugins: { legend: { display: false } },
                            }}
                        />
                    </div>
                </div>

                <div className="tm-card" style={{ padding: 20 }}>
                    <h3 style={{ fontWeight: 800, fontSize: 16, marginBottom: 14 }}>
                        Top món bán chạy toàn sàn
                    </h3>
                    {data.topDishes.length === 0 ? (
                        <p style={{ color: "var(--tm-text-muted)", fontSize: 13.5 }}>Chưa có dữ liệu bán hàng.</p>
                    ) : (
                        <div style={{ display: "flex", flexDirection: "column", gap: 8 }}>
                            {data.topDishes.map((dish, idx) => (
                                <div
                                    key={dish.foodName}
                                    style={{
                                        display: "flex",
                                        justifyContent: "space-between",
                                        padding: "8px 12px",
                                        background: "var(--tm-surface-low)",
                                        borderRadius: 8,
                                        fontSize: 13.5,
                                    }}
                                >
                                    <span>
                                        <strong>#{idx + 1}</strong> {dish.foodName}
                                    </span>
                                    <strong style={{ color: "var(--tm-primary)" }}>{dish.totalQuantity} phần</strong>
                                </div>
                            ))}
                        </div>
                    )}
                </div>
            </div>

            <DataTable
                columns={columns}
                data={data.revenueByRestaurant}
                loading={loading}
                emptyTitle="Chưa có dữ liệu nhà hàng trong năm đã chọn"
            />
        </div>
    );
};

export default Analytics;
