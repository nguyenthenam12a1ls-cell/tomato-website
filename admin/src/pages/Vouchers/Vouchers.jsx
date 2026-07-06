import React, { useState, useEffect, useContext } from 'react';
import axios from 'axios';
import { toast } from 'react-toastify';
import { StoreContext } from '../../context/StoreContext';
import './Vouchers.css';

const Vouchers = () => {
    const { url, token } = useContext(StoreContext);
    const [vouchers, setVouchers] = useState([]);
    
    // Form state
    const [formData, setFormData] = useState({
        code: '',
        discount: '',
        discountType: 'percent',
        minOrder: '',
        maxUses: '',
        expiresAt: ''
    });

    const fetchVouchers = async () => {
        try {
            const response = await axios.get(`${url}/api/voucher/list`);
            if (response.data.success) {
                setVouchers(response.data.data);
            }
        } catch (error) {
            toast.error("Không thể tải danh sách Voucher");
        }
    };

    useEffect(() => {
        if (token) {
            fetchVouchers();
        }
    }, [token, url]);

    const handleChange = (e) => {
        const { name, value } = e.target;
        setFormData(prev => ({ ...prev, [name]: value }));
    };

    const handleSubmit = async (e) => {
        e.preventDefault();
        try {
            const response = await axios.post(`${url}/api/voucher/add`, formData, { headers: { token } });
            if (response.data.success) {
                toast.success("Thêm Voucher thành công!");
                setFormData({
                    code: '',
                    discount: '',
                    discountType: 'percent',
                    minOrder: '',
                    maxUses: '',
                    expiresAt: ''
                });
                fetchVouchers(); // Refresh list
            }
        } catch (error) {
            toast.error(error.response?.data?.message || "Lỗi khi thêm Voucher");
        }
    };

    const formatDate = (dateString) => {
        const options = { year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit' };
        return new Date(dateString).toLocaleDateString('vi-VN', options);
    };

    return (
        <div className="vouchers-container">
            <h2 className="vouchers-title">Quản lý Voucher</h2>

            {/* Form Thêm Voucher */}
            <div className="voucher-form">
                <h3>Thêm Mã Giảm Giá Mới</h3>
                <form onSubmit={handleSubmit}>
                    <div className="form-grid">
                        <div className="form-group">
                            <label>Mã Voucher (VD: TET2024)</label>
                            <input type="text" name="code" value={formData.code} onChange={handleChange} required />
                        </div>
                        <div className="form-group">
                            <label>Loại Giảm Giá</label>
                            <select name="discountType" value={formData.discountType} onChange={handleChange}>
                                <option value="percent">Phần Trăm (%)</option>
                                <option value="fixed">Tiền Mặt ($)</option>
                            </select>
                        </div>
                        <div className="form-group">
                            <label>Mức Giảm Giá</label>
                            <input type="number" name="discount" value={formData.discount} onChange={handleChange} required />
                        </div>
                        <div className="form-group">
                            <label>Đơn Tối Thiểu ($)</label>
                            <input type="number" name="minOrder" value={formData.minOrder} onChange={handleChange} required />
                        </div>
                        <div className="form-group">
                            <label>Số Lượt Dùng (Tối đa)</label>
                            <input type="number" name="maxUses" value={formData.maxUses} onChange={handleChange} required />
                        </div>
                        <div className="form-group">
                            <label>Ngày Hết Hạn</label>
                            <input type="datetime-local" name="expiresAt" value={formData.expiresAt} onChange={handleChange} required />
                        </div>
                    </div>
                    <button type="submit" className="add-voucher-btn">Thêm Voucher</button>
                </form>
            </div>

            {/* Danh Sách Voucher */}
            <div className="vouchers-list">
                <h3>Danh Sách Voucher Hiện Có</h3>
                <table className="vouchers-table">
                    <thead>
                        <tr>
                            <th>Mã</th>
                            <th>Mức Giảm</th>
                            <th>Đơn Tối Thiểu</th>
                            <th>Đã Dùng</th>
                            <th>Hết Hạn</th>
                            <th>Trạng Thái</th>
                        </tr>
                    </thead>
                    <tbody>
                        {vouchers.map((voucher) => (
                            <tr key={voucher.id}>
                                <td><strong>{voucher.code}</strong></td>
                                <td>
                                    {voucher.discountType === 'percent' 
                                        ? `${voucher.discount}%` 
                                        : `$${voucher.discount}`}
                                </td>
                                <td>${voucher.minOrder}</td>
                                <td>{voucher.usedCount} / {voucher.maxUses}</td>
                                <td>{formatDate(voucher.expiresAt)}</td>
                                <td className={voucher.isActive ? 'status-active' : 'status-inactive'}>
                                    {voucher.isActive ? 'Hoạt động' : 'Đã khóa'}
                                </td>
                            </tr>
                        ))}
                        {vouchers.length === 0 && (
                            <tr>
                                <td colSpan="6" style={{textAlign: 'center', padding: '20px'}}>Chưa có voucher nào</td>
                            </tr>
                        )}
                    </tbody>
                </table>
            </div>
        </div>
    );
};

export default Vouchers;
