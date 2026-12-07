import React, { useCallback, useContext, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { StoreContext } from "../../context/StoreContext";
import { adminApi } from "../../api/adminApi";
import { Badge, Button, ConfirmDialog, DataTable } from "../../components/ui";

const FlashSales = () => {
    const { url, token } = useContext(StoreContext);
    const [flashSales, setFlashSales] = useState([]);
    const [foods, setFoods] = useState([]);
    const [loading, setLoading] = useState(true);
    const [deleteTarget, setDeleteTarget] = useState(null);
    const [saving, setSaving] = useState(false);
    const [rotating, setRotating] = useState(false);

    const [formData, setFormData] = useState({
        foodId: "",
        discountPercent: "",
        salePrice: "",
        endsAt: "",
    });

    const fetchData = useCallback(async () => {
        setLoading(true);
        try {
            const [fsRes, foodRes] = await Promise.all([
                adminApi.listFlashSales(),
                adminApi.listFoods(),
            ]);
            if (fsRes.data.success) setFlashSales(fsRes.data.data || []);
            if (foodRes.data.success) setFoods(foodRes.data.data || []);
        } catch {
            toast.error("Không thể tải dữ liệu Flash Sale");
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        if (token) {
            fetchData();
        }
    }, [token, fetchData]);

    const handleChange = (e) => {
        const { name, value } = e.target;
        if (name === "foodId" || name === "discountPercent") {
            const newData = { ...formData, [name]: value };
            const food = foods.find(
                (f) => String(f.id) === String(name === "foodId" ? value : formData.foodId)
            );
            const percent = name === "discountPercent" ? Number(value) : Number(formData.discountPercent);
            if (food && percent) {
                newData.salePrice = (food.price * (1 - percent / 100)).toFixed(2);
            }
            setFormData(newData);
        } else {
            setFormData((prev) => ({ ...prev, [name]: value }));
        }
    };

    const handleSubmit = async (e) => {
        e.preventDefault();
        setSaving(true);
        try {
            const res = await adminApi.addFlashSale(formData);
            if (res.data.success) {
                toast.success("Tạo Flash Sale thành công!");
                setFormData({ foodId: "", discountPercent: "", salePrice: "", endsAt: "" });
                fetchData();
            }
        } catch (error) {
            toast.error(error.response?.data?.message || "Tạo Flash Sale thất bại!");
        } finally {
            setSaving(false);
        }
    };

    const confirmDelete = async () => {
        if (!deleteTarget) return;
        setSaving(true);
        try {
            const res = await adminApi.deleteFlashSale(deleteTarget.id);
            if (res.data.success) {
                toast.success("Đã xóa Flash Sale!");
                setDeleteTarget(null);
                fetchData();
            }
        } catch (error) {
            toast.error(error.response?.data?.message || "Xóa thất bại!");
        } finally {
            setSaving(false);
        }
    };

    const handleRotateRandom = async () => {
        setRotating(true);
        try {
            const res = await adminApi.rotateFlashSales();
            if (res.data.success) {
                toast.success(res.data.message || "Đã xoay vòng đợt Flash Sale ngẫu nhiên 8h!");
                fetchData();
            }
        } catch (error) {
            toast.error(error.response?.data?.message || "Không thể xoay vòng Flash Sale");
        } finally {
            setRotating(false);
        }
    };

    const columns = [
        {
            key: "food",
            label: "Món ăn",
            render: (item) => (
                <div style={{ display: "flex", alignItems: "center", gap: 10 }}>
                    <img
                        src={`${url}/images/${item.food?.image}`}
                        alt={item.food?.name}
                        style={{ width: 42, height: 42, borderRadius: 8, objectFit: "cover" }}
                    />
                    <strong>{item.food?.name}</strong>
                </div>
            ),
        },
        {
            key: "discountPercent",
            label: "Giảm",
            render: (item) => <Badge variant="primary">-{item.discountPercent}%</Badge>,
        },
        {
            key: "originalPrice",
            label: "Giá gốc",
            render: (item) => (
                <span style={{ textDecoration: "line-through", color: "var(--tm-text-muted)" }}>
                    ${Number(item.food?.price || 0).toFixed(2)}
                </span>
            ),
        },
        {
            key: "salePrice",
            label: "Giá Sale",
            render: (item) => (
                <strong style={{ color: "var(--tm-primary)" }}>
                    ${Number(item.salePrice).toFixed(2)}
                </strong>
            ),
        },
        {
            key: "endsAt",
            label: "Kết thúc lúc",
            render: (item) => new Date(item.endsAt).toLocaleString("vi-VN"),
        },
        {
            key: "actions",
            label: "Thao tác",
            align: "right",
            render: (item) => (
                <Button size="sm" variant="danger" onClick={() => setDeleteTarget(item)}>
                    Xóa
                </Button>
            ),
        },
    ];

    return (
        <div className="tm-page">
            <div className="tm-page-header">
                <div>
                    <h1 className="tm-page-title">Quản lý Flash Sale</h1>
                    <p className="tm-page-subtitle">
                        Hệ thống tự động chọn ngẫu nhiên 8 món giảm giá mỗi 8 tiếng (hoặc bạn có thể xoay vòng ngay)
                    </p>
                </div>
                <Button variant="secondary" disabled={rotating} onClick={handleRotateRandom}>
                    {rotating ? "Đang xoay vòng..." : "⚡ Xoay vòng ngẫu nhiên (8h)"}
                </Button>
            </div>

            <form className="tm-card" style={{ padding: 20 }} onSubmit={handleSubmit}>
                <h3 style={{ fontWeight: 700, fontSize: 15, marginBottom: 14 }}>Tạo Flash Sale mới</h3>
                <div className="tm-form-grid">
                    <div className="tm-field">
                        <label>Chọn món ăn *</label>
                        <select
                            className="tm-select"
                            name="foodId"
                            value={formData.foodId}
                            onChange={handleChange}
                            required
                        >
                            <option value="">-- Chọn món ăn --</option>
                            {foods.map((food) => (
                                <option key={food.id} value={food.id}>
                                    {food.name} (${food.price})
                                </option>
                            ))}
                        </select>
                    </div>
                    <div className="tm-field">
                        <label>Mức giảm giá (%) *</label>
                        <input
                            className="tm-input"
                            type="number"
                            name="discountPercent"
                            value={formData.discountPercent}
                            onChange={handleChange}
                            placeholder="VD: 30"
                            min="1"
                            max="99"
                            required
                        />
                    </div>
                    <div className="tm-field">
                        <label>Giá sau giảm ($) *</label>
                        <input
                            className="tm-input"
                            type="number"
                            name="salePrice"
                            value={formData.salePrice}
                            onChange={handleChange}
                            step="0.01"
                            required
                        />
                    </div>
                    <div className="tm-field">
                        <label>Kết thúc lúc *</label>
                        <input
                            className="tm-input"
                            type="datetime-local"
                            name="endsAt"
                            value={formData.endsAt}
                            onChange={handleChange}
                            required
                        />
                    </div>
                </div>
                <div style={{ marginTop: 14 }}>
                    <Button type="submit" disabled={saving}>
                        {saving ? "Đang tạo..." : "Tạo Flash Sale"}
                    </Button>
                </div>
            </form>

            <DataTable
                columns={columns}
                data={flashSales}
                loading={loading}
                emptyTitle="Chưa có Flash Sale nào đang hoạt động"
            />

            <ConfirmDialog
                open={Boolean(deleteTarget)}
                title="Xác nhận xóa Flash Sale"
                description={`Gỡ Flash Sale cho món "${deleteTarget?.food?.name}"?`}
                confirmText="Xóa"
                variant="danger"
                loading={saving}
                onConfirm={confirmDelete}
                onCancel={() => !saving && setDeleteTarget(null)}
            />
        </div>
    );
};

export default FlashSales;
