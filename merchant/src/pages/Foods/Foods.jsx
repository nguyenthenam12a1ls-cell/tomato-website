import React, { useCallback, useContext, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { merchantApi } from "../../api/merchantApi";
import { MerchantContext } from "../../context/MerchantContext";
import { Badge, Button, ConfirmDialog, DataTable } from "../../components/ui";

const FALLBACK_CATEGORIES = ["Asian", "European", "Americas", "African", "Oceania", "Salad", "Pure Veg", "Desserts"];

const EMPTY_FORM = {
    id: null,
    name: "",
    description: "",
    price: "",
    category: "Asian",
    stockQuantity: "100",
    isAvailable: "true",
};

const Foods = () => {
    const { url } = useContext(MerchantContext);
    const [foods, setFoods] = useState([]);
    const [categories, setCategories] = useState(FALLBACK_CATEGORIES);
    const [loading, setLoading] = useState(true);
    const [search, setSearch] = useState("");
    const [modalOpen, setModalOpen] = useState(false);
    const [form, setForm] = useState(EMPTY_FORM);
    const [imageFile, setImageFile] = useState(null);
    const [saving, setSaving] = useState(false);
    const [deleteTarget, setDeleteTarget] = useState(null);

    const fetchFoods = useCallback(async () => {
        setLoading(true);
        try {
            const res = await merchantApi.listFoods();
            if (res.data.success) setFoods(res.data.data || []);
        } catch {
            toast.error("Không thể tải thực đơn nhà hàng");
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        fetchFoods();
        merchantApi
            .listCategories()
            .then((res) => {
                if (res.data.success && Array.isArray(res.data.data) && res.data.data.length > 0) {
                    const names = res.data.data.filter((c) => c.isActive !== false).map((c) => c.name);
                    if (names.length > 0) setCategories(names);
                }
            })
            .catch(() => {});
    }, [fetchFoods]);

    const openCreate = () => {
        setForm(EMPTY_FORM);
        setImageFile(null);
        setModalOpen(true);
    };

    const openEdit = (food) => {
        setForm({
            id: food.id,
            name: food.name || "",
            description: food.description || "",
            price: String(food.price ?? ""),
            category: food.category || "Salad",
            stockQuantity: String(food.stockQuantity ?? 0),
            isAvailable: String(food.isAvailable !== false),
        });
        setImageFile(null);
        setModalOpen(true);
    };

    const handleSave = async (e) => {
        e.preventDefault();
        if (!form.id && !imageFile) {
            toast.error("Vui lòng chọn ảnh cho món mới");
            return;
        }
        setSaving(true);
        try {
            const fd = new FormData();
            fd.append("name", form.name);
            fd.append("description", form.description);
            fd.append("price", String(form.price));
            fd.append("category", form.category);
            fd.append("stockQuantity", String(form.stockQuantity));
            fd.append("isAvailable", form.isAvailable);
            if (imageFile) fd.append("image", imageFile);

            const res = form.id
                ? await merchantApi.updateFood(form.id, fd)
                : await merchantApi.createFood(fd);
            if (res.data.success) {
                toast.success(form.id ? "Cập nhật món thành công" : "Thêm món thành công");
                setModalOpen(false);
                fetchFoods();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Lưu món ăn thất bại");
        } finally {
            setSaving(false);
        }
    };

    const toggleAvailable = async (food) => {
        try {
            const res = await merchantApi.updateInventory(food.id, {
                isAvailable: !food.isAvailable,
            });
            if (res.data.success) {
                toast.success("Đã cập nhật trạng thái bán");
                fetchFoods();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Cập nhật thất bại");
        }
    };

    const adjustStock = async (food, nextQty) => {
        try {
            const res = await merchantApi.updateInventory(food.id, {
                stockQuantity: Math.max(0, Number(nextQty) || 0),
            });
            if (res.data.success) {
                toast.success("Đã cập nhật tồn kho");
                fetchFoods();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Không thể cập nhật tồn kho");
        }
    };

    const confirmDelete = async () => {
        if (!deleteTarget) return;
        setSaving(true);
        try {
            const res = await merchantApi.deleteFood(deleteTarget.id);
            if (res.data.success) {
                toast.success("Đã xóa món ăn");
                setDeleteTarget(null);
                fetchFoods();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Xóa thất bại");
        } finally {
            setSaving(false);
        }
    };

    const filtered = foods.filter((f) => {
        const q = search.trim().toLowerCase();
        if (!q) return true;
        return f.name?.toLowerCase().includes(q) || f.category?.toLowerCase().includes(q);
    });

    const columns = [
        {
            key: "food",
            label: "Món ăn",
            render: (row) => (
                <div style={{ display: "flex", alignItems: "center", gap: 10 }}>
                    <img
                        src={`${url}/images/${row.image}`}
                        alt={row.name}
                        style={{ width: 48, height: 48, borderRadius: 10, objectFit: "cover" }}
                    />
                    <div>
                        <div style={{ fontWeight: 700 }}>{row.name}</div>
                        <Badge variant="neutral">{row.category}</Badge>
                    </div>
                </div>
            ),
        },
        {
            key: "price",
            label: "Giá",
            render: (row) => (
                <div>
                    <strong style={{ color: "var(--tm-primary)" }}>
                        ${Number(row.effectivePrice ?? row.price).toFixed(2)}
                    </strong>
                    {row.discountPercent > 0 && (
                        <Badge variant="primary" style={{ marginLeft: 6 }}>
                            -{row.discountPercent}%
                        </Badge>
                    )}
                </div>
            ),
        },
        {
            key: "stock",
            label: "Tồn kho nhanh",
            render: (row) => (
                <div style={{ display: "flex", alignItems: "center", gap: 6 }}>
                    <Button
                        size="sm"
                        variant="outline"
                        onClick={() => adjustStock(row, (row.stockQuantity ?? 0) - 5)}
                    >
                        -5
                    </Button>
                    <strong style={{ minWidth: 32, textAlign: "center" }}>{row.stockQuantity ?? 0}</strong>
                    <Button
                        size="sm"
                        variant="outline"
                        onClick={() => adjustStock(row, (row.stockQuantity ?? 0) + 10)}
                    >
                        +10
                    </Button>
                </div>
            ),
        },
        {
            key: "isAvailable",
            label: "Trạng thái",
            render: (row) => (
                <Button
                    size="sm"
                    variant={row.isAvailable ? "secondary" : "outline"}
                    onClick={() => toggleAvailable(row)}
                >
                    {row.isAvailable ? "Đang mở bán" : "Đang tạm ẩn"}
                </Button>
            ),
        },
        {
            key: "actions",
            label: "Thao tác",
            align: "right",
            render: (row) => (
                <div style={{ display: "flex", justifyContent: "flex-end", gap: 6 }}>
                    <Button size="sm" variant="secondary" onClick={() => openEdit(row)}>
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
                    <h1 className="tm-page-title">Thực đơn & Tồn kho</h1>
                    <p className="tm-page-subtitle">Quản lý món ăn thuộc riêng nhà hàng của bạn</p>
                </div>
                <Button onClick={openCreate}>+ Thêm món mới</Button>
            </div>

            <div className="tm-card tm-toolbar">
                <input
                    className="tm-input"
                    style={{ maxWidth: 320 }}
                    placeholder="Tìm tên món hoặc danh mục..."
                    value={search}
                    onChange={(e) => setSearch(e.target.value)}
                />
            </div>

            <DataTable
                columns={columns}
                data={filtered}
                loading={loading}
                emptyTitle="Quán chưa có món ăn nào"
                emptyDescription="Nhấn '+ Thêm món mới' để đăng món đầu tiên."
            />

            {modalOpen && (
                <div className="tm-dialog-backdrop" onClick={() => !saving && setModalOpen(false)}>
                    <form
                        className="tm-modal-card"
                        onSubmit={handleSave}
                        onClick={(e) => e.stopPropagation()}
                    >
                        <div className="tm-modal-header">
                            <h3 style={{ fontWeight: 800 }}>
                                {form.id ? "Cập nhật món ăn" : "Thêm món ăn mới"}
                            </h3>
                            <Button
                                type="button"
                                size="sm"
                                variant="outline"
                                onClick={() => setModalOpen(false)}
                            >
                                Đóng
                            </Button>
                        </div>

                        <div className="tm-modal-body">
                            <div className="tm-form-grid">
                                <div className="tm-field">
                                    <label>Tên món *</label>
                                    <input
                                        className="tm-input"
                                        required
                                        value={form.name}
                                        onChange={(e) => setForm({ ...form, name: e.target.value })}
                                    />
                                </div>
                                <div className="tm-field">
                                    <label>Danh mục *</label>
                                    <select
                                        className="tm-select"
                                        value={form.category}
                                        onChange={(e) => setForm({ ...form, category: e.target.value })}
                                    >
                                        {categories.map((c) => (
                                            <option key={c} value={c}>
                                                {c}
                                            </option>
                                        ))}
                                    </select>
                                </div>
                                <div className="tm-field">
                                    <label>Giá bán ($) *</label>
                                    <input
                                        className="tm-input"
                                        type="number"
                                        step="0.01"
                                        min="0.1"
                                        required
                                        value={form.price}
                                        onChange={(e) => setForm({ ...form, price: e.target.value })}
                                    />
                                </div>
                                <div className="tm-field">
                                    <label>Số lượng tồn kho</label>
                                    <input
                                        className="tm-input"
                                        type="number"
                                        min="0"
                                        value={form.stockQuantity}
                                        onChange={(e) => setForm({ ...form, stockQuantity: e.target.value })}
                                    />
                                </div>
                            </div>

                            <div className="tm-field">
                                <label>Mô tả món ăn *</label>
                                <textarea
                                    className="tm-textarea"
                                    rows={3}
                                    required
                                    value={form.description}
                                    onChange={(e) => setForm({ ...form, description: e.target.value })}
                                />
                            </div>

                            <div className="tm-form-grid">
                                <div className="tm-field">
                                    <label>Trạng thái</label>
                                    <select
                                        className="tm-select"
                                        value={form.isAvailable}
                                        onChange={(e) => setForm({ ...form, isAvailable: e.target.value })}
                                    >
                                        <option value="true">Đang bán</option>
                                        <option value="false">Tạm ngưng</option>
                                    </select>
                                </div>
                                <div className="tm-field">
                                    <label>{form.id ? "Đổi ảnh món ăn (tùy chọn)" : "Ảnh món ăn *"}</label>
                                    <input
                                        type="file"
                                        accept="image/*"
                                        onChange={(e) => setImageFile(e.target.files?.[0] || null)}
                                    />
                                </div>
                            </div>
                        </div>

                        <div className="tm-modal-footer">
                            <Button
                                type="button"
                                variant="outline"
                                disabled={saving}
                                onClick={() => setModalOpen(false)}
                            >
                                Hủy
                            </Button>
                            <Button type="submit" disabled={saving}>
                                {saving ? "Đang lưu..." : "Lưu món"}
                            </Button>
                        </div>
                    </form>
                </div>
            )}

            <ConfirmDialog
                open={Boolean(deleteTarget)}
                title="Xác nhận xóa món ăn"
                description={`Xóa món "${deleteTarget?.name}" khỏi thực đơn quán?`}
                confirmText="Xóa"
                variant="danger"
                loading={saving}
                onConfirm={confirmDelete}
                onCancel={() => !saving && setDeleteTarget(null)}
            />
        </div>
    );
};

export default Foods;
