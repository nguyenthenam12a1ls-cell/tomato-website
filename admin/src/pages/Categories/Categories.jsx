import React, { useCallback, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { adminApi } from "../../api/adminApi";
import { Badge, Button, ConfirmDialog, DataTable } from "../../components/ui";

const Categories = () => {
    const [categories, setCategories] = useState([]);
    const [loading, setLoading] = useState(true);
    const [form, setForm] = useState({ id: null, name: "", slug: "", description: "", orderIndex: 0 });
    const [saving, setSaving] = useState(false);
    const [deleteTarget, setDeleteTarget] = useState(null);

    const fetchCategories = useCallback(async () => {
        setLoading(true);
        try {
            const res = await adminApi.listCategories();
            if (res.data.success) setCategories(res.data.data || []);
        } catch {
            toast.error("Không thể tải danh mục");
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        fetchCategories();
    }, [fetchCategories]);

    const handleSeed = async () => {
        try {
            const res = await adminApi.seedCategories();
            if (res.data.success) {
                toast.success("Đã đồng bộ 8 danh mục chuẩn");
                fetchCategories();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Đồng bộ thất bại");
        }
    };

    const handleSubmit = async (e) => {
        e.preventDefault();
        setSaving(true);
        try {
            const payload = {
                name: form.name,
                slug: form.slug || undefined,
                description: form.description,
                orderIndex: Number(form.orderIndex) || 0,
            };
            const res = form.id
                ? await adminApi.updateCategory(form.id, payload)
                : await adminApi.createCategory(payload);
            if (res.data.success) {
                toast.success(form.id ? "Cập nhật danh mục thành công" : "Tạo danh mục thành công");
                setForm({ id: null, name: "", slug: "", description: "", orderIndex: 0 });
                fetchCategories();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Lưu danh mục thất bại");
        } finally {
            setSaving(false);
        }
    };

    const handleToggleActive = async (row) => {
        try {
            const res = await adminApi.updateCategory(row.id, { isActive: !row.isActive });
            if (res.data.success) {
                toast.success("Cập nhật trạng thái danh mục thành công");
                fetchCategories();
            }
        } catch {
            toast.error("Cập nhật thất bại");
        }
    };

    const handleDelete = async () => {
        if (!deleteTarget) return;
        setSaving(true);
        try {
            const res = await adminApi.deleteCategory(deleteTarget.id);
            if (res.data.success) {
                toast.success("Đã xóa danh mục");
                setDeleteTarget(null);
                fetchCategories();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Xóa thất bại");
        } finally {
            setSaving(false);
        }
    };

    const columns = [
        { key: "orderIndex", label: "Thứ tự" },
        {
            key: "name",
            label: "Tên danh mục",
            render: (row) => (
                <div>
                    <div style={{ fontWeight: 700 }}>{row.name}</div>
                    <div style={{ fontSize: 12, color: "var(--tm-text-muted)" }}>/{row.slug}</div>
                </div>
            ),
        },
        { key: "description", label: "Mô tả" },
        {
            key: "isActive",
            label: "Trạng thái",
            render: (row) => (
                <Badge variant={row.isActive ? "success" : "neutral"}>
                    {row.isActive ? "Hiển thị" : "Đang ẩn"}
                </Badge>
            ),
        },
        {
            key: "actions",
            label: "Thao tác",
            align: "right",
            render: (row) => (
                <div style={{ display: "flex", justifyContent: "flex-end", gap: 6 }}>
                    <Button size="sm" variant="outline" onClick={() => handleToggleActive(row)}>
                        {row.isActive ? "Ẩn" : "Hiện"}
                    </Button>
                    <Button
                        size="sm"
                        variant="secondary"
                        onClick={() =>
                            setForm({
                                id: row.id,
                                name: row.name,
                                slug: row.slug,
                                description: row.description || "",
                                orderIndex: row.orderIndex || 0,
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
                    <h1 className="tm-page-title">Quản lý Danh mục Món ăn</h1>
                    <p className="tm-page-subtitle">Chuẩn hóa nhóm món trên toàn hệ thống</p>
                </div>
                <Button variant="outline" onClick={handleSeed}>
                    Đồng bộ 8 danh mục chuẩn
                </Button>
            </div>

            <form className="tm-card" style={{ padding: 20 }} onSubmit={handleSubmit}>
                <h3 style={{ fontWeight: 700, fontSize: 15, marginBottom: 14 }}>
                    {form.id ? `Chỉnh sửa danh mục #${form.id}` : "Thêm danh mục mới"}
                </h3>
                <div className="tm-form-grid">
                    <div className="tm-field">
                        <label>Tên danh mục *</label>
                        <input
                            className="tm-input"
                            required
                            value={form.name}
                            onChange={(e) => setForm({ ...form, name: e.target.value })}
                            placeholder="VD: Noodles"
                        />
                    </div>
                    <div className="tm-field">
                        <label>Slug (tự tạo nếu để trống)</label>
                        <input
                            className="tm-input"
                            value={form.slug}
                            onChange={(e) => setForm({ ...form, slug: e.target.value })}
                            placeholder="VD: noodles"
                        />
                    </div>
                    <div className="tm-field">
                        <label>Mô tả</label>
                        <input
                            className="tm-input"
                            value={form.description}
                            onChange={(e) => setForm({ ...form, description: e.target.value })}
                        />
                    </div>
                    <div className="tm-field">
                        <label>Thứ tự hiển thị</label>
                        <input
                            type="number"
                            className="tm-input"
                            value={form.orderIndex}
                            onChange={(e) => setForm({ ...form, orderIndex: e.target.value })}
                        />
                    </div>
                </div>
                <div style={{ display: "flex", gap: 10, marginTop: 14 }}>
                    <Button type="submit" disabled={saving}>
                        {form.id ? "Cập nhật danh mục" : "Thêm danh mục"}
                    </Button>
                    {form.id && (
                        <Button
                            type="button"
                            variant="outline"
                            onClick={() => setForm({ id: null, name: "", slug: "", description: "", orderIndex: 0 })}
                        >
                            Hủy sửa
                        </Button>
                    )}
                </div>
            </form>

            <DataTable
                columns={columns}
                data={categories}
                loading={loading}
                emptyTitle="Chưa có danh mục nào trong database"
                emptyDescription="Nhấn 'Đồng bộ 8 danh mục chuẩn' để khởi tạo nhanh."
            />

            <ConfirmDialog
                open={Boolean(deleteTarget)}
                title="Xác nhận xóa danh mục"
                description={`Xóa danh mục "${deleteTarget?.name}"?`}
                confirmText="Xóa"
                variant="danger"
                loading={saving}
                onConfirm={handleDelete}
                onCancel={() => !saving && setDeleteTarget(null)}
            />
        </div>
    );
};

export default Categories;
