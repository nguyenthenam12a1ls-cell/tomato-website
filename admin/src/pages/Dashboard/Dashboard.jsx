import React, { useState, useEffect, useContext } from 'react';
import './Dashboard.css';
import { StoreContext } from '../../context/StoreContext';
import axios from 'axios';
import { assets } from '../../assets/assets';
import { toast } from 'react-toastify'; 

import {
  Chart as ChartJS,
  CategoryScale,
  LinearScale,
  LineElement,
  PointElement,
  Title,
  Tooltip,
  Legend,
  Filler
} from 'chart.js';
import { Line } from 'react-chartjs-2';

ChartJS.register(CategoryScale, LinearScale, LineElement, PointElement, Title, Tooltip, Legend, Filler);

const currentYear = new Date().getFullYear();
const yearOptions = [
    { value: currentYear, label: `Năm ${currentYear}` },
    { value: currentYear - 1, label: `Năm ${currentYear - 1}` },
    { value: currentYear - 2, label: `Năm ${currentYear - 2}` },
];

const Dashboard = () => {
  const { url, token } = useContext(StoreContext);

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
        backgroundColor: 'rgba(255, 255, 255, 0.9)',
        titleColor: '#333',
        bodyColor: '#ff5e3a',
        borderColor: 'rgba(0,0,0,0.1)',
        borderWidth: 1,
        padding: 12,
        displayColors: false,
        callbacks: {
            label: function(context) {
                let label = context.dataset.label || '';
                if (label) { label += ': '; }
                if (context.parsed.y !== null) {
                    label += new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' }).format(context.parsed.y);
                }
                return label;
            }
        }
      }
    },
    elements: { 
        line: { tension: 0.4, borderWidth: 3 },
        point: { radius: 4, hoverRadius: 6, backgroundColor: '#ff5e3a' }
    },
    scales: {
      x: { 
          grid: { display: false },
          ticks: { font: { family: 'Outfit' } }
      },
      y: { 
        grid: { color: "rgba(0,0,0,0.04)" },
        ticks: { 
            font: { family: 'Outfit' },
            callback: (value) => `$${value}` 
        },
      }
    }
  };

  const fetchStats = async () => {
    try {
        const res = await axios.get(`${url}/api/order/admin/stats`, { 
            headers: { token, 'Cache-Control': 'no-cache' } 
        });
        if (res.data.success) setStats(res.data.data);
        else toast.error("Không thể tải thống kê");
    } catch {
        toast.error("Lỗi API (thống kê)");
    }
  };

  const fetchRecent = async () => {
     try {
        const res = await axios.get(`${url}/api/order/recent`, { 
            headers: { token, 'Cache-Control': 'no-cache' } 
        });
        if (res.data.success) setRecentOrders(res.data.data);
        else toast.error("Không thể tải đơn hàng gần đây");
    } catch {
        toast.error("Lỗi API (đơn hàng gần đây)");
    }
  };

  const fetchChart = async () => {
    try {
        const res = await axios.get(`${url}/api/order/admin/revenue/monthly?year=${selectedYear}`, {
            headers: { token, 'Cache-Control': 'no-cache' } 
        });
        
        if (res.data.success) {
            const apiData = res.data.data;
            const dataObj = {
                labels: apiData.map(d => d.month),
                datasets: [
                    {
                        label: 'Doanh thu',
                        data: apiData.map(d => d.revenue),
                        borderColor: '#ff5e3a',
                        backgroundColor: (context) => {
                            const ctx = context.chart.ctx;
                            const gradient = ctx.createLinearGradient(0, 0, 0, 300);
                            gradient.addColorStop(0, 'rgba(255, 94, 58, 0.4)');
                            gradient.addColorStop(1, 'rgba(255, 94, 58, 0.0)');
                            return gradient;
                        },
                        fill: true,
                    }
                ]
            };
            setChartData(dataObj);
        } else {
            toast.error(res.data.message);
        }
    } catch {
        toast.error("Lỗi API (biểu đồ)");
    }
  };
  
  useEffect(() => { 
      if (token) { 
          fetchStats(); 
          fetchRecent(); 
      } 
  }, [token]);
  
  useEffect(() => { 
      if (token) { 
          Chart.getChart("dashboardChart")?.destroy(); 
          setChartData(null); 
          fetchChart(); 
      } 
  }, [selectedYear, token]); 

  const formatCurrency = n =>
    new Intl.NumberFormat("en-US", { style: "currency", currency: "USD" }).format(n);

  return (
    <div className="dashboard">
      <div className="dashboard-header flex justify-between items-center mb-8">
        <div>
            <h2>Bảng điều khiển</h2>
            <p className="text-gray-500 mt-1">Chào mừng bạn trở lại, Admin!</p>
        </div>
      </div>

      <div className="dashboard-stats">
        <div className="stat-card revenue">
            <div className="stat-icon material-symbols-outlined">payments</div>
            <div className="stat-info">
                <h3>Tổng doanh thu</h3>
                <p>{formatCurrency(stats.totalRevenue)}</p>
            </div>
        </div>
        <div className="stat-card orders">
            <div className="stat-icon material-symbols-outlined">receipt_long</div>
            <div className="stat-info">
                <h3>Tổng đơn hàng</h3>
                <p>{stats.totalOrders}</p>
            </div>
        </div>
        <div className="stat-card users">
            <div className="stat-icon material-symbols-outlined">group</div>
            <div className="stat-info">
                <h3>Tổng người dùng</h3>
                <p>{stats.totalUsers}</p>
            </div>
        </div>
      </div>

      <div className="dashboard-main-content">
        <div className="dashboard-chart">
          <div className="chart-filter-row flex justify-between items-center mb-4">
            <h3 className="text-lg font-bold">Biểu đồ doanh thu</h3>
            <select className="chart-select modern"
              value={selectedYear}
              onChange={e => setSelectedYear(Number(e.target.value))}
            >
              {yearOptions.map(y => (
                <option key={y.value} value={y.value}>{y.label}</option>
              ))}
            </select>
          </div>

          <div className="chart-wrapper">
            {chartData ? (
              <Line id="dashboardChart" options={chartOptions} data={chartData} />
            ) : (
                <div className="flex items-center justify-center h-full text-gray-400">
                    <span className="material-symbols-outlined animate-spin mr-2">sync</span>
                    Đang tải dữ liệu...
                </div>
            )}
          </div>
        </div>

        <div className="dashboard-recent">
          <div className="flex justify-between items-center mb-4">
            <h3>Đơn hàng gần đây</h3>
          </div>
          <div className="recent-orders-list">
              {recentOrders.length > 0 ? recentOrders.map(o => {
                const orderId = o.id;
                return (
                <div key={orderId} className="recent-order-item modern">
                  <div className="recent-order-icon">
                    <span className="material-symbols-outlined">local_shipping</span>
                  </div>
                  <div className="recent-order-info">
                    <p className="recent-order-items" title={o.items.map((i) => `${i.name} x ${i.quantity}`).join(", ")}>
                      {o.items.map((i, idx) =>
                        `${i.name} x ${i.quantity}${idx < o.items.length - 1 ? ", " : ""}`
                      )}
                    </p>
                    <p className="recent-order-user">{o.address.firstName} {o.address.lastName}</p>
                  </div>
                  <div className="recent-order-price">
                    <p className="recent-order-amount">{
                        o.currency === 'vnd' 
                            ? new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(o.amount)
                            : new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' }).format(o.amount)
                    }</p>
                    <span className={`status-badge ${o.status.replace(/\s+/g, '-').toLowerCase()}`}>{o.status}</span>
                  </div>
                </div>
                )
              }) : <p className="text-gray-400 text-center py-4">Không có đơn hàng gần đây.</p>} 
          </div>
        </div>
      </div>
    </div>
  );
};

export default Dashboard;
