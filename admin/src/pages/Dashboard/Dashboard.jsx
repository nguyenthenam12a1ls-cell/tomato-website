import React, { useCallback, useContext, useEffect, useState } from "react";
import { StoreContext } from "../../context/StoreContext";
import { adminApi } from "../../api/adminApi";
import { toast } from "react-toastify";
import { StatusIndicator } from "../../components/ui";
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
const yearOptions = [
    { value: currentYear, label: `Năm ${currentYear}` },
    { value: currentYear - 1, label: `Năm ${currentYear - 1}` },
    { value: currentYear - 2, label: `Năm ${currentYear - 2}` },
];

const Dashboard = () => {
    const { token } = useContext(StoreContext);

    const [stats, setStats] = useState({ totalOrders: 0, totalRevenue: 0, totalUsers: 0 });
    const [recentOrders, setRecentOrders] = useState([]);
    const [chartData, setChartData] = useState(null);
    const [selectedYear, setSelectedYear] = useState(currentYear);

    const chartOptions = {
        responsive: true,
        maintainAspectRatio: false,
        plugins: {
            legend: { display: false },
            tooltip: {
                backgroundColor: "#ffffff",
                titleColor: "#271815",
                bodyColor: "#b61a09",
                borderColor: "#e4beb7",
                borderWidth: 1,
                padding: 12,
                displayColors: false,
                callbacks: {
                    label: (context) =>
                        `Doanh thu: ${new Intl.NumberFormat("en-US", {
                            style: "currency",
                            currency: "USD",
                        }).format(context.parsed.y ?? 0)}`,
                },
            },
        },
        elements: {
            line: { tension: 0.35, borderWidth: 3 },
            point: { radius: 4, hoverRadius: 6, backgroundColor: "#b61a09" },
        },
        scales: {
            x: { grid: { display: false } },
            y: {
                grid: { color: "rgba(39, 24, 21, 0.06)" },
                ticks: { callback: (value) => `$${value}` },
            },
        },
    };

    const fetchChart = useCallback(async () => {
        try {
            const res = await adminApi.getMonthlyRevenue(selectedYear);
            if (res.data.success) {
                const apiData = res.data.data || [];
                setChartData({
                    labels: apiData.map((d) => d.month),
                    datasets: [
                        {
                            label: "Doanh thu",
                            data: apiData.map((d) => d.revenue),
                            borderColor: "#b61a09",
                            backgroundColor: "rgba(182, 26, 9, 0.12)",
                            fill: true,
                        },
                    ],
                });
            }
        } catch {
            toast.error("Không thể tải dữ liệu biểu đồ");
        }
    }, [selectedYear]);

    useEffect(() => {
        if (!token) return;
        const loadOverview = async () => {
            try {
                const [statsRes, recentRes] = await Promise.all([
                    adminApi.getStats(),
                    adminApi.getRecentOrders(),
                ]);
                if (statsRes.data.success) setStats(statsRes.data.data);
                if (recentRes.data.success) setRecentOrders(recentRes.data.data || []);
            } catch {
                toast.error("Không thể tải số liệu tổng quan");
            }
        };
        loadOverview();
    }, [token]);

    useEffect(() => {
        if (token) {
            ChartJS.getChart("dashboardChart")?.destroy();
            setChartData(null);
            fetchChart();
        }
    }, [selectedYear, token, fetchChart]);

    const formatOrderCurrency = (amount, currency) => {
        if (currency === "vnd") {
            return new Intl.NumberFormat("vi-VN", { style: "currency", currency: "VND" }).format(
                amount || 0
            );
        }
        return new Intl.NumberFormat("en-US", { style: "currency", currency: "USD" }).format(
            amount || 0
        );
    };

    return (
        <div className="tm-page">
            <div className="tm-page-header">
                <div>
                    <h1 className="tm-page-title">Tổng quan Hệ thống</h1>
                    <p className="tm-page-subtitle">Theo dõi doanh thu, đơn hàng và tăng trưởng toàn sàn Tomato</p>
                </div>
            </div>

            <div className="tm-kpi-grid">
                <div className="tm-card tm-kpi-card">
                    <div className="tm-kpi-icon">
                        <span className="material-symbols-outlined">payments</span>
                    </div>
                    <div>
                        <p className="tm-kpi-label">Tổng doanh thu</p>
                        <p className="tm-kpi-value">{formatOrderCurrency(stats.totalRevenue, "usd")}</p>
                    </div>
                </div>
                <div className="tm-card tm-kpi-card">
                    <div className="tm-kpi-icon" style={{ background: "var(--tm-info-bg)", color: "var(--tm-info-text)" }}>
                        <span className="material-symbols-outlined">receipt_long</span>
                    </div>
                    <div>
                        <p className="tm-kpi-label">Tổng đơn hàng</p>
                        <p className="tm-kpi-value">{stats.totalOrders}</p>
                    </div>
                </div>
                <div className="tm-card tm-kpi-card">
                    <div className="tm-kpi-icon" style={{ background: "var(--tm-success-bg)", color: "var(--tm-success-text)" }}>
                        <span className="material-symbols-outlined">group</span>
                    </div>
                    <div>
                        <p className="tm-kpi-label">Tổng người dùng</p>
                        <p className="tm-kpi-value">{stats.totalUsers}</p>
                    </div>
                </div>
            </div>

            <div style={{ display: "grid", gridTemplateColumns: "minmax(0, 1.6fr) minmax(0, 1fr)", gap: 20 }}>
                <div className="tm-card" style={{ padding: 20 }}>
                    <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: 16 }}>
                        <h3 style={{ fontWeight: 800, fontSize: 16 }}>Biểu đồ Doanh thu</h3>
                        <select
                            className="tm-select"
                            style={{ maxWidth: 140, padding: "6px 10px" }}
                            value={selectedYear}
                            onChange={(e) => setSelectedYear(Number(e.target.value))}
                        >
                            {yearOptions.map((y) => (
                                <option key={y.value} value={y.value}>
                                    {y.label}
                                </option>
                            ))}
                        </select>
                    </div>
                    <div style={{ height: 320 }}>
                        {chartData ? (
                            <Line id="dashboardChart" options={chartOptions} data={chartData} />
                        ) : (
                            <div style={{ height: "100%", display: "flex", alignItems: "center", justifyContent: "center", color: "var(--tm-text-muted)" }}>
                                Đang tải dữ liệu biểu đồ...
                            </div>
                        )}
                    </div>
                </div>

                <div className="tm-card" style={{ padding: 20 }}>
                    <h3 style={{ fontWeight: 800, fontSize: 16, marginBottom: 16 }}>Đơn hàng gần đây</h3>
                    <div style={{ display: "flex", flexDirection: "column", gap: 10 }}>
                        {recentOrders.length === 0 ? (
                            <p style={{ color: "var(--tm-text-muted)", fontSize: 13.5 }}>Chưa có đơn hàng gần đây.</p>
                        ) : (
                            recentOrders.map((o) => (
                                <div
                                    key={o.id}
                                    style={{
                                        display: "flex",
                                        justifyContent: "space-between",
                                        alignItems: "center",
                                        gap: 10,
                                        padding: "10px 12px",
                                        borderRadius: 10,
                                        background: "var(--tm-surface-low)",
                                    }}
                                >
                                    <div style={{ minWidth: 0 }}>
                                        <div style={{ fontWeight: 700, fontSize: 13, overflow: "hidden", textOverflow: "ellipsis", whiteSpace: "nowrap" }}>
                                            {(o.items || []).map((i) => `${i.name} × ${i.quantity}`).join(", ")}
                                        </div>
                                        <div style={{ fontSize: 12, color: "var(--tm-text-muted)" }}>
                                            {o.address?.firstName} {o.address?.lastName}
                                        </div>
                                    </div>
                                    <div style={{ textAlign: "right", flexShrink: 0 }}>
                                        <div style={{ fontWeight: 800, fontSize: 13.5 }}>
                                            {formatOrderCurrency(o.amount, o.currency)}
                                        </div>
                                        <StatusIndicator status={o.status} type="order" />
                                    </div>
                                </div>
                            ))
                        )}
                    </div>
                </div>
            </div>
        </div>
    );
};

export default Dashboard;
