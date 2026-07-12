import React, { useState, useEffect, useContext } from 'react';
import axios from 'axios';
import { toast } from 'react-toastify';
import { StoreContext } from '../../context/StoreContext';

const FlashSales = () => {
    const { url, token } = useContext(StoreContext);
    const [flashSales, setFlashSales] = useState([]);
    const [foods, setFoods] = useState([]);

    // Form state
    const [formData, setFormData] = useState({
        foodId: '',
        discountPercent: '',
        salePrice: '',
        endsAt: ''
    });

    const fetchFlashSales = async () => {
        try {
            const res = await axios.get(`${url}/api/flashsale/list`);
            if (res.data.success) setFlashSales(res.data.data);
        } catch {
            toast.error("Không thể tải danh sách Flash Sale");
        }
    };

    const fetchFoods = async () => {
        try {
            const res = await axios.get(`${url}/api/food/list`);
            if (res.data.success) setFoods(res.data.data);
        } catch {
            toast.error("Không thể tải danh sách món ăn");
        }
    };

    useEffect(() => {
        if (token) {
            fetchFlashSales();
            fetchFoods();
        }
    }, [token, url]);

    const handleChange = (e) => {
        const { name, value } = e.target;
        // Tự động tính salePrice khi chọn món và nhập % giảm
        if (name === 'foodId' || name === 'discountPercent') {
            const newData = { ...formData, [name]: value };
            const food = foods.find(f => String(f.id) === String(name === 'foodId' ? value : formData.foodId));
            const percent = name === 'discountPercent' ? Number(value) : Number(formData.discountPercent);
            if (food && percent) {
                newData.salePrice = (food.price * (1 - percent / 100)).toFixed(2);
            }
            setFormData(newData);
        } else {
            setFormData(prev => ({ ...prev, [name]: value }));
        }
    };

    const handleSubmit = async (e) => {
        e.preventDefault();
        try {
            const res = await axios.post(`${url}/api/flashsale/add`, formData, { headers: { token } });
            if (res.data.success) {
                toast.success("Tạo Flash Sale thành công!");
                setFormData({ foodId: '', discountPercent: '', salePrice: '', endsAt: '' });
                fetchFlashSales();
            }
        } catch (error) {
            toast.error(error.response?.data?.message || "Tạo Flash Sale thất bại!");
        }
    };

    const handleDelete = async (id) => {
        if (!window.confirm("Xóa Flash Sale này?")) return;
        try {
            const res = await axios.delete(`${url}/api/flashsale/${id}`, { headers: { token } });
            if (res.data.success) {
                toast.success("Đã xóa Flash Sale!");
                fetchFlashSales();
            }
        } catch (error) {
            toast.error(error.response?.data?.message || "Xóa thất bại!");
        }
    };

    const inputStyle = {
        width: '100%', padding: '10px 12px', borderRadius: '8px',
        border: '1px solid #ddd', fontSize: '14px', outline: 'none'
    };

    const labelStyle = { fontSize: '13px', fontWeight: '600', color: '#444', marginBottom: '4px', display: 'block' };

    return (
        <div style={{ padding: '24px', maxWidth: '900px' }}>
            <h2 style={{ fontSize: '22px', fontWeight: '700', marginBottom: '24px' }}>⚡ Quản lý Flash Sale</h2>

            {/* Form tạo Flash Sale */}
            <div style={{ background: '#fff', borderRadius: '12px', padding: '24px', boxShadow: '0 2px 8px rgba(0,0,0,0.08)', marginBottom: '32px' }}>
                <h3 style={{ fontWeight: '700', marginBottom: '20px', fontSize: '16px' }}>Tạo Flash Sale mới</h3>
                <form onSubmit={handleSubmit}>
                    <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '16px', marginBottom: '16px' }}>
                        <div>
                            <label style={labelStyle}>Chọn món ăn *</label>
                            <select name="foodId" value={formData.foodId} onChange={handleChange} required style={inputStyle}>
                                <option value="">-- Chọn món ăn --</option>
                                {foods.map(food => (
                                    <option key={food.id} value={food.id}>
                                        {food.name} (${food.price})
                                    </option>
                                ))}
                            </select>
                        </div>
                        <div>
                            <label style={labelStyle}>Mức giảm giá (%) *</label>
                            <input
                                type="number" name="discountPercent" value={formData.discountPercent}
                                onChange={handleChange} placeholder="VD: 30" min="1" max="99"
                                required style={inputStyle}
                            />
                        </div>
                        <div>
                            <label style={labelStyle}>Giá sau giảm ($) *</label>
                            <input
                                type="number" name="salePrice" value={formData.salePrice}
                                onChange={handleChange} placeholder="Tự động tính khi chọn món + %"
                                step="0.01" required style={inputStyle}
                            />
                        </div>
                        <div>
                            <label style={labelStyle}>Kết thúc lúc *</label>
                            <input
                                type="datetime-local" name="endsAt" value={formData.endsAt}
                                onChange={handleChange} required style={inputStyle}
                            />
                        </div>
                    </div>
                    <button type="submit" style={{
                        background: '#ff6b35', color: 'white', border: 'none',
                        padding: '10px 28px', borderRadius: '8px', fontWeight: '700',
                        fontSize: '14px', cursor: 'pointer'
                    }}>
                        ⚡ Tạo Flash Sale
                    </button>
                </form>
            </div>

            {/* Danh sách Flash Sale */}
            <div style={{ background: '#fff', borderRadius: '12px', padding: '24px', boxShadow: '0 2px 8px rgba(0,0,0,0.08)' }}>
                <h3 style={{ fontWeight: '700', marginBottom: '16px', fontSize: '16px' }}>
                    Đang chạy ({flashSales.length})
                </h3>
                {flashSales.length === 0 ? (
                    <p style={{ color: '#999', textAlign: 'center', padding: '32px' }}>
                        Chưa có Flash Sale nào đang hoạt động
                    </p>
                ) : (
                    <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: '14px' }}>
                        <thead>
                            <tr style={{ background: '#f5f5f5' }}>
                                <th style={{ padding: '10px 12px', textAlign: 'left', borderRadius: '8px 0 0 8px' }}>Món ăn</th>
                                <th style={{ padding: '10px 12px', textAlign: 'center' }}>Giảm</th>
                                <th style={{ padding: '10px 12px', textAlign: 'center' }}>Giá gốc</th>
                                <th style={{ padding: '10px 12px', textAlign: 'center' }}>Giá sale</th>
                                <th style={{ padding: '10px 12px', textAlign: 'center' }}>Kết thúc</th>
                                <th style={{ padding: '10px 12px', textAlign: 'center', borderRadius: '0 8px 8px 0' }}>Xóa</th>
                            </tr>
                        </thead>
                        <tbody>
                            {flashSales.map(item => (
                                <tr key={item.id} style={{ borderBottom: '1px solid #f0f0f0' }}>
                                    <td style={{ padding: '12px' }}>
                                        <div style={{ display: 'flex', alignItems: 'center', gap: '10px' }}>
                                            <img src={`${url}/images/${item.food.image}`} alt={item.food.name}
                                                style={{ width: '40px', height: '40px', borderRadius: '8px', objectFit: 'cover' }} />
                                            <span style={{ fontWeight: '600' }}>{item.food.name}</span>
                                        </div>
                                    </td>
                                    <td style={{ padding: '12px', textAlign: 'center' }}>
                                        <span style={{ background: '#ff6b35', color: 'white', padding: '2px 8px', borderRadius: '4px', fontWeight: '700' }}>
                                            -{item.discountPercent}%
                                        </span>
                                    </td>
                                    <td style={{ padding: '12px', textAlign: 'center', textDecoration: 'line-through', color: '#999' }}>
                                        ${Number(item.food.price).toFixed(2)}
                                    </td>
                                    <td style={{ padding: '12px', textAlign: 'center', color: '#ff6b35', fontWeight: '700' }}>
                                        ${Number(item.salePrice).toFixed(2)}
                                    </td>
                                    <td style={{ padding: '12px', textAlign: 'center', color: '#666' }}>
                                        {new Date(item.endsAt).toLocaleString('vi-VN')}
                                    </td>
                                    <td style={{ padding: '12px', textAlign: 'center' }}>
                                        <button onClick={() => handleDelete(item.id)} style={{
                                            background: '#fee2e2', color: '#dc2626', border: 'none',
                                            padding: '6px 14px', borderRadius: '6px', cursor: 'pointer', fontWeight: '600'
                                        }}>Xóa</button>
                                    </td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                )}
            </div>
        </div>
    );
};

export default FlashSales;
