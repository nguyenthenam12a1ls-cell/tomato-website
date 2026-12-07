import React, { useCallback, useContext, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { merchantApi } from "../../api/merchantApi";
import { MerchantContext } from "../../context/MerchantContext";
import {
    Chart as ChartJS,
    CategoryScale,
    LinearScale,
    LineElement,
    PointElement,
    Title,
    Tooltip,
    Legend,
    Filler,
} from "chart.js";
import { Line } from "react-chartjs-2";

ChartJS.register(CategoryScale, LinearScale, LineElement, PointElement, Title, Tooltip, Legend, Filler);

const currentYear = new Date().getFullYear();

const Dashboard = () => {
    const { restaurant } = useContext(MerchantContext);
    const [year, setYear] = useState(currentYear);
    const [analytics, setAnalytics] = useState({
        summary: {
            totalOrders: 0,
            processingOrders: 0,
            deliveringOrders: 0,
            deliveredOrders: 0,
            cancelledOrders: 0,
            totalFoods: 0,
            totalRevenueUSD: 0,
        },
        monthlyRevenue: [],
        topDishes: [],
    });

    const loadAnalytics = useCallback(async () => {
        try {
            const res = await merchantApi.getAnalytics(year);
            if (res.data.success) setAnalytics(res.data.data);
        } catch {
            toast.error("Không thể tải thống kê nhà hàng");
        }
    }, [year]);

    useEffect(() => {
        loadAnalytics();
    }, [loadAnalytics]);

    const chartData = {
        labels: analytics.monthlyRevenue.map((m) => m.month),
        datasets: [
            {
                label: "Doanh thu ($)",
                data: analytics.monthlyRevenue.map((m) => m.revenue),
                borderColor: "#b61a09",
                backgroundColor: "rgba(182, 26, 9, 0.12)",
                fill: true,
                tension: 0.35,
            },
        ],
    };

    const { summary } = analytics;

    return (
        <div className="tm-page">
            <div className="tm-page-header">
                <div>
                    <h1 className="tm-page-title">
                        Tổng quan {restaurant?.name ? `— ${restaurant.name}` : "Nhà hàng"}
                    </h1>
                    <p className="tm-page-subtitle">Theo dõi đơn hàng, món bán chạy và doanh thu của riêng quán</p>
                </div>
                <select
                    className="tm-select"
                    style={{ maxWidth: 140 }}
                    value={year}
                    onChange={(e) => setYear(Number(e.target.value))}
                >
                    {[currentYear, currentYear - 1, currentYear - 2].map((y) => (
                        <option key={y} value={y}>
                            Năm {y}
                        </option>
                    ))}
                </select>
            </div>

            <div className="tm-kpi-grid">
                <div className="tm-card tm-kpi-card">
                    <div className="tm-kpi-icon">
                        <span className="material-symbols-outlined">payments</span>
                    </div>
                    <div>
                        <p className="tm-kpi-label">Doanh thu quán (USD)</p>
                        <p className="tm-kpi-value">${summary.totalRevenueUSD.toFixed(2)}</p>
                    </div>
                </div>
                <div className="tm-card tm-kpi-card">
                    <div className="tm-kpi-icon" style={{ background: "var(--tm-warning-bg)", color: "var(--tm-warning-text)" }}>
                        <span className="material-symbols-outlined">skillet</span>
                    </div>
                    <div>
                        <p className="tm-kpi-label">Đang chuẩn bị / Giao</p>
                        <p className="tm-kpi-value">
                            {summary.processingOrders + summary.deliveringOrders}
                        </p>
                    </div>
                </div>
                <div className="tm-card tm-kpi-card">
                    <div className="tm-kpi-icon" style={{ background: "var(--tm-success-bg)", color: "var(--tm-success-text)" }}>
                        <span className="material-symbols-outlined">task_alt</span>
                    </div>
                    <div>
                        <p className="tm-kpi-label">Đơn đã giao</p>
                        <p className="tm-kpi-value">{summary.deliveredOrders}</p>
                    </div>
                </div>
                <div className="tm-card tm-kpi-card">
                    <div className="tm-kpi-icon" style={{ background: "var(--tm-info-bg)", color: "var(--tm-info-text)" }}>
                        <span className="material-symbols-outlined">restaurant_menu</span>
                    </div>
                    <div>
                        <p className="tm-kpi-label">Số món thực đơn</p>
                        <p className="tm-kpi-value">{summary.totalFoods}</p>
                    </div>
                </div>
            </div>

            <div style={{ display: "grid", gridTemplateColumns: "minmax(0, 1.6fr) minmax(0, 1fr)", gap: 20 }}>
                <div className="tm-card" style={{ padding: 20 }}>
                    <h3 style={{ fontWeight: 800, fontSize: 16, marginBottom: 14 }}>
                        Biểu đồ Doanh thu năm {year}
                    </h3>
                    <div style={{ height: 300 }}>
                        <Line
                            data={chartData}
                            options={{
                                responsive: true,
                                maintainAspectRatio: false,
                                plugins: { legend: { display: false } },
                            }}
                        />
                    </div>
                </div>

                <div className="tm-card" style={{ padding: 20 }}>
                    <h3 style={{ fontWeight: 800, fontSize: 16, marginBottom: 14 }}>Món bán chạy nhất</h3>
                    {analytics.topDishes.length === 0 ? (
                        <p style={{ color: "var(--tm-text-muted)", fontSize: 13.5 }}>Chưa có dữ liệu đơn hàng.</p>
                    ) : (
                        <div style={{ display: "flex", flexDirection: "column", gap: 10 }}>
                            {analytics.topDishes.map((dish, idx) => (
                                <div
                                    key={dish.foodName}
                                    style={{
                                        display: "flex",
                                        justifyContent: "space-between",
                                        alignItems: "center",
                                        padding: "10px 12px",
                                        background: "var(--tm-surface-low)",
                                        borderRadius: 10,
                                    }}
                                >
                                    <span style={{ fontWeight: 700, fontSize: 13.5 }}>
                                        #{idx + 1} {dish.foodName}
                                    </span>
                                    <strong style={{ color: "var(--tm-primary)" }}>
                                        {dish.totalQuantity} phần
                                    </strong>
                                </div>
                            ))}
                        </div>
                    )}
                </div>
            </div>
        </div>
    );
};

export default Dashboard;
