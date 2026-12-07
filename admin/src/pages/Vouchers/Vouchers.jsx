import React, { useCallback, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { adminApi } from "../../api/adminApi";
import { Badge, Button, ConfirmDialog, DataTable } from "../../components/ui";

const EMPTY_VOUCHER = {
    id: null,
    code: "",
    discount: "",
    discountType: "percent",
    minOrder: "0",
    maxUses: "100",
    expiresAt: "",
};

const toDateTimeLocal = (val) => {
    if (!val) return "";
    const d = new Date(val);
    if (Number.isNaN(d.getTime())) return "";
    const offset = d.getTimezoneOffset() * 60000;
    return new Date(d.getTime() - offset).toISOString().slice(0, 16);
};

const Vouchers = () => {
    const [vouchers, setVouchers] = useState([]);
    const [loading, setLoading] = useState(true);
    const [deleteTarget, setDeleteTarget] = useState(null);
    const [saving, setSaving] = useState(false);
    const [formData, setFormData] = useState(EMPTY_VOUCHER);

    const fetchVouchers = useCallback(async () => {
        setLoading(true);
        try {
            const response = await adminApi.listVouchers();
            if (response.data.success) {
                setVouchers(response.data.data || []);
            }
        } catch {
            toast.error("Không thể tải danh sách Voucher");
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        fetchVouchers();
    }, [fetchVouchers]);

    const handleChange = (e) => {
        const { name, value } = e.target;
        setFormData((prev) => ({ ...prev, [name]: value }));
    };

    const handleSubmit = async (e) => {
        e.preventDefault();
        setSaving(true);
        try {
            const response = formData.id
                ? await adminApi.updateVoucher(formData.id, formData)
                : await adminApi.addVoucher(formData);
            if (response.data.success) {
                toast.success(formData.id ? "Cập nhật Voucher thành công!" : "Thêm Voucher thành công!");
                setFormData(EMPTY_VOUCHER);
                fetchVouchers();
            }
        } catch (error) {
            toast.error(error.response?.data?.message || "Lỗi khi lưu Voucher");
        } finally {
            setSaving(false);
        }
    };

    const handleToggle = async (voucher) => {
        try {
            const res = await adminApi.toggleVoucher(voucher.id);
            if (res.data.success) {
                toast.success(
                    res.data.data.isActive ? "Đã kích hoạt voucher" : "Đã tạm khóa voucher"
                );
                fetchVouchers();
            }
        } catch (error) {
            toast.error(error.response?.data?.message || "Không thể đổi trạng thái");
        }
    };

    const confirmDelete = async () => {
        if (!deleteTarget) return;
        setSaving(true);
        try {
            const res = await adminApi.deleteVoucher(deleteTarget.id);
            if (res.data.success) {
                toast.success("Đã xóa voucher");
                setDeleteTarget(null);
                fetchVouchers();
            }
        } catch (error) {
            toast.error(error.response?.data?.message || "Xóa voucher thất bại");
        } finally {
            setSaving(false);
        }
    };

    const columns = [
        {
            key: "code",
            label: "Mã Voucher",
            render: (row) => <strong style={{ color: "var(--tm-primary)" }}>{row.code}</strong>,
        },
        {
            key: "discount",
            label: "Mức giảm",
            render: (row) => (
                <Badge variant="primary">
                    {row.discountType === "percent" ? `${row.discount}%` : `$${row.discount}`}
                </Badge>
            ),
        },
        {
            key: "minOrder",
            label: "Đơn tối thiểu",
            render: (row) => `$${row.minOrder}`,
        },
        {
            key: "usage",
            label: "Đã dùng",
            render: (row) => `${row.usedCount} / ${row.maxUses}`,
        },
        {
            key: "expiresAt",
            label: "Hết hạn",
            render: (row) => new Date(row.expiresAt).toLocaleString("vi-VN"),
        },
        {
            key: "isActive",
            label: "Trạng thái",
            render: (row) => {
                const isExpired = new Date(row.expiresAt) < new Date();
                if (isExpired) return <Badge variant="warning">Hết hạn</Badge>;
                return (
                    <Badge variant={row.isActive ? "success" : "error"}>
                        {row.isActive ? "Hoạt động" : "Đã khóa"}
                    </Badge>
                );
            },
        },
        {
            key: "actions",
            label: "Thao tác",
            align: "right",
            render: (row) => (
                <div style={{ display: "flex", justifyContent: "flex-end", gap: 6 }}>
                    <Button size="sm" variant="outline" onClick={() => handleToggle(row)}>
                        {row.isActive ? "Khóa" : "Mở"}
                    </Button>
                    <Button
                        size="sm"
                        variant="secondary"
                        onClick={() =>
                            setFormData({
                                id: row.id,
                                code: row.code || "",
                                discount: String(row.discount ?? ""),
                                discountType: row.discountType || "percent",
                                minOrder: String(row.minOrder ?? 0),
                                maxUses: String(row.maxUses ?? 100),
                                expiresAt: toDateTimeLocal(row.expiresAt),
                            })
                        }
                    >
                        Sửa
                    </Button>
                    <Button size="sm" variant="danger" onClick={() => setDeleteTarget(row)}>
                        Xóa
                    </Button>
                </div>
            ),
        },
    ];

    return (
        <div className="tm-page">
            <div className="tm-page-header">
                <div>
                    <h1 className="tm-page-title">Quản lý Mã giảm giá (Vouchers)</h1>
                    <p className="tm-page-subtitle">Tạo, chỉnh sửa, bật/tắt và theo dõi lượt sử dụng voucher toàn sàn</p>
                </div>
            </div>

            <form className="tm-card" style={{ padding: 20 }} onSubmit={handleSubmit}>
                <h3 style={{ fontWeight: 700, fontSize: 15, marginBottom: 14 }}>
                    {formData.id ? `Chỉnh sửa Voucher #${formData.code}` : "Thêm Mã Giảm Giá Mới"}
                </h3>
                <div className="tm-form-grid">
                    <div className="tm-field">
                        <label>Mã Voucher *</label>
                        <input
                            className="tm-input"
                            type="text"
                            name="code"
                            placeholder="VD: TOMATO20"
                            value={formData.code}
                            onChange={handleChange}
                            required
                        />
                    </div>
                    <div className="tm-field">
                        <label>Loại giảm giá</label>
                        <select
                            className="tm-select"
                            name="discountType"
                            value={formData.discountType}
                            onChange={handleChange}
                        >
                            <option value="percent">Phần trăm (%)</option>
                            <option value="fixed">Số tiền cố định ($)</option>
                        </select>
                    </div>
                    <div className="tm-field">
                        <label>Mức giảm *</label>
                        <input
                            className="tm-input"
                            type="number"
                            name="discount"
                            step="0.01"
                            value={formData.discount}
                            onChange={handleChange}
                            required
                        />
                    </div>
                    <div className="tm-field">
                        <label>Đơn tối thiểu ($)</label>
                        <input
                            className="tm-input"
                            type="number"
                            name="minOrder"
                            value={formData.minOrder}
                            onChange={handleChange}
                            required
                        />
                    </div>
                    <div className="tm-field">
                        <label>Số lượt dùng tối đa</label>
                        <input
                            className="tm-input"
                            type="number"
                            name="maxUses"
                            value={formData.maxUses}
                            onChange={handleChange}
                            required
                        />
                    </div>
                    <div className="tm-field">
                        <label>Ngày hết hạn *</label>
                        <input
                            className="tm-input"
                            type="datetime-local"
                            name="expiresAt"
                            value={formData.expiresAt}
                            onChange={handleChange}
                            required
                        />
                    </div>
                </div>
                <div style={{ display: "flex", gap: 10, marginTop: 14 }}>
                    <Button type="submit" disabled={saving}>
                        {saving ? "Đang lưu..." : formData.id ? "Cập nhật Voucher" : "Thêm Voucher"}
                    </Button>
                    {formData.id && (
                        <Button type="button" variant="outline" onClick={() => setFormData(EMPTY_VOUCHER)}>
                            Hủy sửa
                        </Button>
                    )}
                </div>
            </form>

            <DataTable
                columns={columns}
                data={vouchers}
                loading={loading}
                emptyTitle="Chưa có voucher nào"
            />

            <ConfirmDialog
                open={Boolean(deleteTarget)}
                title="Xác nhận xóa voucher"
                description={`Xóa mã giảm giá "${deleteTarget?.code}"?`}
                confirmText="Xóa"
                variant="danger"
                loading={saving}
                onConfirm={confirmDelete}
                onCancel={() => !saving && setDeleteTarget(null)}
            />
        </div>
    );
};

export default Vouchers;
