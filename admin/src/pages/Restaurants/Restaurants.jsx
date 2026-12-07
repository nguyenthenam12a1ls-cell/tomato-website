import React, { useCallback, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { adminApi } from "../../api/adminApi";
import { Badge, Button, ConfirmDialog, DataTable, StatusIndicator } from "../../components/ui";

const EMPTY_FORM = {
    id: null,
    name: "",
    description: "",
    address: "",
    province: "TP. Hồ Chí Minh",
    district: "",
    latitude: "",
    longitude: "",
    hours: "08:00-22:00",
    deliveryTime: "30-45'",
    deliveryFee: "15k ship",
    categoryMapping: "",
    commissionRate: "15",
    isOpen: true,
    tags: "",
};

const Restaurants = () => {
    const [restaurants, setRestaurants] = useState([]);
    const [users, setUsers] = useState([]);
    const [loading, setLoading] = useState(true);
    const [search, setSearch] = useState("");
    const [editingModal, setEditingModal] = useState(false);
    const [form, setForm] = useState(EMPTY_FORM);
    const [coverFile, setCoverFile] = useState(null);
    const [logoFile, setLogoFile] = useState(null);
    const [saving, setSaving] = useState(false);
    const [ownerModalRestaurant, setOwnerModalRestaurant] = useState(null);
    const [selectedOwnerId, setSelectedOwnerId] = useState("");
    const [deleteTarget, setDeleteTarget] = useState(null);

    const fetchAll = useCallback(async () => {
        setLoading(true);
        try {
            const [restRes, userRes] = await Promise.all([
                adminApi.listRestaurants(),
                adminApi.listUsers({ limit: 100 }),
            ]);
            if (restRes.data.success) setRestaurants(restRes.data.data || []);
            if (userRes.data.success) setUsers(userRes.data.data.items || []);
        } catch {
            toast.error("Không thể tải danh sách nhà hàng");
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        fetchAll();
    }, [fetchAll]);

    const openCreateModal = () => {
        setForm(EMPTY_FORM);
        setCoverFile(null);
        setLogoFile(null);
        setEditingModal(true);
    };

    const openEditModal = (row) => {
        setForm({
            id: row.id,
            name: row.name || "",
            description: row.description || "",
            address: row.address || "",
            province: row.province || "",
            district: row.district || "",
            latitude: row.latitude ?? "",
            longitude: row.longitude ?? "",
            hours: row.hours || "08:00-22:00",
            deliveryTime: row.deliveryTime || "30-45'",
            deliveryFee: row.deliveryFee || "15k ship",
            categoryMapping: row.categoryMapping || "",
            commissionRate: String(row.commissionRate ?? 15),
            isOpen: Boolean(row.isOpen),
            tags: Array.isArray(row.tags) ? row.tags.join(", ") : "",
        });
        setCoverFile(null);
        setLogoFile(null);
        setEditingModal(true);
    };

    const handleSave = async (e) => {
        e.preventDefault();
        setSaving(true);
        try {
            const fd = new FormData();
            if (form.id) fd.append("id", String(form.id));
            fd.append("name", form.name);
            fd.append("description", form.description);
            fd.append("address", form.address);
            fd.append("province", form.province);
            fd.append("district", form.district);
            if (form.latitude !== "") fd.append("latitude", String(form.latitude));
            if (form.longitude !== "") fd.append("longitude", String(form.longitude));
            fd.append("hours", form.hours);
            fd.append("deliveryTime", form.deliveryTime);
            fd.append("deliveryFee", form.deliveryFee);
            fd.append("categoryMapping", form.categoryMapping);
            fd.append("commissionRate", String(form.commissionRate || 15));
            fd.append("isOpen", String(form.isOpen));
            fd.append(
                "tags",
                JSON.stringify(
                    form.tags
                        .split(",")
                        .map((s) => s.trim())
                        .filter(Boolean)
                )
            );
            if (coverFile) fd.append("image", coverFile);
            if (logoFile) fd.append("logo", logoFile);

            const res = form.id
                ? await adminApi.updateRestaurant(fd)
                : await adminApi.addRestaurant(fd);
            if (res.data.success) {
                toast.success(form.id ? "Cập nhật nhà hàng thành công" : "Thêm nhà hàng thành công");
                setEditingModal(false);
                fetchAll();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Lưu nhà hàng thất bại");
        } finally {
            setSaving(false);
        }
    };

    const handleAssignOwner = async () => {
        if (!ownerModalRestaurant) return;
        setSaving(true);
        try {
            const res = await adminApi.assignRestaurantOwner(
                ownerModalRestaurant.id,
                selectedOwnerId || null
            );
            if (res.data.success) {
                toast.success("Cập nhật đối tác quản lý thành công");
                setOwnerModalRestaurant(null);
                fetchAll();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Không thể gán đối tác");
        } finally {
            setSaving(false);
        }
    };

    const handleDelete = async () => {
        if (!deleteTarget) return;
        setSaving(true);
        try {
            const res = await adminApi.removeRestaurant(deleteTarget.id);
            if (res.data.success) {
                toast.success("Đã xóa nhà hàng");
                setDeleteTarget(null);
                fetchAll();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Xóa thất bại");
        } finally {
            setSaving(false);
        }
    };

    const filtered = restaurants.filter((r) => {
        const q = search.trim().toLowerCase();
        if (!q) return true;
        return (
            r.name?.toLowerCase().includes(q) ||
            r.province?.toLowerCase().includes(q) ||
            r.address?.toLowerCase().includes(q)
        );
    });

    const columns = [
        {
            key: "name",
            label: "Nhà hàng",
            render: (row) => (
                <div>
                    <div style={{ fontWeight: 700 }}>{row.name}</div>
                    <div style={{ fontSize: 12, color: "var(--tm-text-muted)" }}>
                        {row.address} {row.province ? `• ${row.province}` : ""}
                    </div>
                </div>
            ),
        },
        {
            key: "owner",
            label: "Chủ sở hữu (Merchant)",
            render: (row) =>
                row.owner ? (
                    <div>
                        <Badge variant="info">{row.owner.name}</Badge>
                        <div style={{ fontSize: 11.5, color: "var(--tm-text-muted)", marginTop: 2 }}>
                            {row.owner.email}
                        </div>
                    </div>
                ) : (
                    <Badge variant="neutral">Chưa gán</Badge>
                ),
        },
        {
            key: "counts",
            label: "Quy mô",
            render: (row) => (
                <div style={{ fontSize: 12.5 }}>
                    <div>Món ăn: <strong>{row._count?.foods ?? 0}</strong></div>
                    <div>Hoa hồng: <strong>{row.commissionRate ?? 15}%</strong></div>
                </div>
            ),
        },
        {
            key: "status",
            label: "Hoạt động",
            render: (row) => (
                <StatusIndicator status={row.isOpen ? "open" : "closed"} type="restaurant" />
            ),
        },
        {
            key: "actions",
            label: "Thao tác",
            align: "right",
            render: (row) => (
                <div style={{ display: "flex", justifyContent: "flex-end", gap: 6, flexWrap: "wrap" }}>
                    <Button
                        size="sm"
                        variant="outline"
                        onClick={() => {
                            setOwnerModalRestaurant(row);
                            setSelectedOwnerId(row.ownerId ? String(row.ownerId) : "");
                        }}
                    >
                        Gán đối tác
                    </Button>
                    <Button size="sm" variant="secondary" onClick={() => openEditModal(row)}>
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
                    <h1 className="tm-page-title">Quản lý Nhà hàng & Đối tác</h1>
                    <p className="tm-page-subtitle">
                        Quản lý thông tin quán ăn, tọa độ giao hàng và liên kết chủ quán Merchant
                    </p>
                </div>
                <Button onClick={openCreateModal}>+ Thêm nhà hàng</Button>
            </div>

            <div className="tm-card tm-toolbar">
                <input
                    className="tm-input"
                    style={{ maxWidth: 340 }}
                    placeholder="Tìm theo tên quán, địa chỉ, tỉnh/thành..."
                    value={search}
                    onChange={(e) => setSearch(e.target.value)}
                />
            </div>

            <DataTable
                columns={columns}
                data={filtered}
                loading={loading}
                emptyTitle="Chưa có nhà hàng nào"
            />

            {editingModal && (
                <div className="tm-dialog-backdrop" onClick={() => !saving && setEditingModal(false)}>
                    <form
                        className="tm-modal-card"
                        onSubmit={handleSave}
                        onClick={(e) => e.stopPropagation()}
                    >
                        <div className="tm-modal-header">
                            <h3 style={{ fontWeight: 800 }}>
                                {form.id ? "Cập nhật nhà hàng" : "Thêm nhà hàng mới"}
                            </h3>
                            <button
                                type="button"
                                onClick={() => setEditingModal(false)}
                                style={{ background: "none", border: "none", cursor: "pointer" }}
                            >
                                <span className="material-symbols-outlined">close</span>
                            </button>
                        </div>

                        <div className="tm-modal-body">
                            <div className="tm-form-grid">
                                <div className="tm-field">
                                    <label>Tên nhà hàng *</label>
                                    <input
                                        className="tm-input"
                                        required
                                        value={form.name}
                                        onChange={(e) => setForm({ ...form, name: e.target.value })}
                                    />
                                </div>
                                <div className="tm-field">
                                    <label>Tỉnh / Thành phố</label>
                                    <input
                                        className="tm-input"
                                        value={form.province}
                                        onChange={(e) => setForm({ ...form, province: e.target.value })}
                                    />
                                </div>
                                <div className="tm-field">
                                    <label>Quận / Huyện</label>
                                    <input
                                        className="tm-input"
                                        value={form.district}
                                        onChange={(e) => setForm({ ...form, district: e.target.value })}
                                    />
                                </div>
                                <div className="tm-field">
                                    <label>Giờ mở cửa</label>
                                    <input
                                        className="tm-input"
                                        value={form.hours}
                                        onChange={(e) => setForm({ ...form, hours: e.target.value })}
                                    />
                                </div>
                            </div>

                            <div className="tm-field">
                                <label>Địa chỉ chi tiết *</label>
                                <input
                                    className="tm-input"
                                    required
                                    value={form.address}
                                    onChange={(e) => setForm({ ...form, address: e.target.value })}
                                />
                            </div>

                            <div className="tm-field">
                                <label>Mô tả *</label>
                                <textarea
                                    className="tm-textarea"
                                    rows={2}
                                    required
                                    value={form.description}
                                    onChange={(e) => setForm({ ...form, description: e.target.value })}
                                />
                            </div>

                            <div className="tm-form-grid">
                                <div className="tm-field">
                                    <label>Vĩ độ (Latitude - để trống tự geocode)</label>
                                    <input
                                        type="number"
                                        step="any"
                                        className="tm-input"
                                        value={form.latitude}
                                        onChange={(e) => setForm({ ...form, latitude: e.target.value })}
                                    />
                                </div>
                                <div className="tm-field">
                                    <label>Kinh độ (Longitude)</label>
                                    <input
                                        type="number"
                                        step="any"
                                        className="tm-input"
                                        value={form.longitude}
                                        onChange={(e) => setForm({ ...form, longitude: e.target.value })}
                                    />
                                </div>
                                <div className="tm-field">
                                    <label>Hoa hồng (%)</label>
                                    <input
                                        type="number"
                                        step="0.5"
                                        className="tm-input"
                                        value={form.commissionRate}
                                        onChange={(e) => setForm({ ...form, commissionRate: e.target.value })}
                                    />
                                </div>
                                <div className="tm-field">
                                    <label>Trạng thái mở cửa</label>
                                    <select
                                        className="tm-select"
                                        value={String(form.isOpen)}
                                        onChange={(e) => setForm({ ...form, isOpen: e.target.value === "true" })}
                                    >
                                        <option value="true">Đang mở cửa</option>
                                        <option value="false">Tạm đóng</option>
                                    </select>
                                </div>
                            </div>

                            <div className="tm-form-grid">
                                <div className="tm-field">
                                    <label>Tags (cách nhau dấu phẩy)</label>
                                    <input
                                        className="tm-input"
                                        placeholder="VD: Cơm Việt, Đồ uống"
                                        value={form.tags}
                                        onChange={(e) => setForm({ ...form, tags: e.target.value })}
                                    />
                                </div>
                                <div className="tm-field">
                                    <label>Danh mục nổi bật</label>
                                    <input
                                        className="tm-input"
                                        placeholder="VD: Salad, Pasta"
                                        value={form.categoryMapping}
                                        onChange={(e) => setForm({ ...form, categoryMapping: e.target.value })}
                                    />
                                </div>
                            </div>

                            <div className="tm-form-grid">
                                <div className="tm-field">
                                    <label>Ảnh bìa nhà hàng</label>
                                    <input
                                        type="file"
                                        accept="image/*"
                                        onChange={(e) => setCoverFile(e.target.files?.[0] || null)}
                                    />
                                </div>
                                <div className="tm-field">
                                    <label>Logo nhà hàng</label>
                                    <input
                                        type="file"
                                        accept="image/*"
                                        onChange={(e) => setLogoFile(e.target.files?.[0] || null)}
                                    />
                                </div>
                            </div>
                        </div>

                        <div className="tm-modal-footer">
                            <Button
                                type="button"
                                variant="outline"
                                disabled={saving}
                                onClick={() => setEditingModal(false)}
                            >
                                Hủy
                            </Button>
                            <Button type="submit" disabled={saving}>
                                {saving ? "Đang lưu..." : "Lưu thông tin"}
                            </Button>
                        </div>
                    </form>
                </div>
            )}

            {ownerModalRestaurant && (
                <div
                    className="tm-dialog-backdrop"
                    onClick={() => !saving && setOwnerModalRestaurant(null)}
                >
                    <div className="tm-dialog" onClick={(e) => e.stopPropagation()}>
                        <h3 style={{ fontWeight: 800, marginBottom: 8 }}>
                            Gán đối tác cho {ownerModalRestaurant.name}
                        </h3>
                        <p style={{ fontSize: 13, color: "var(--tm-text-muted)", marginBottom: 14 }}>
                            Chọn tài khoản quản lý quán ăn này. Nếu tài khoản đang là Khách hàng, hệ thống tự động nâng lên vai trò Đối tác (Merchant).
                        </p>
                        <select
                            className="tm-select"
                            value={selectedOwnerId}
                            onChange={(e) => setSelectedOwnerId(e.target.value)}
                            style={{ marginBottom: 18 }}
                        >
                            <option value="">-- Không gán (Gỡ chủ quán) --</option>
                            {users.map((u) => (
                                <option key={u.id} value={u.id}>
                                    {u.name} ({u.email}) — [{u.role}]
                                </option>
                            ))}
                        </select>
                        <div style={{ display: "flex", justifyContent: "flex-end", gap: 10 }}>
                            <Button
                                variant="outline"
                                disabled={saving}
                                onClick={() => setOwnerModalRestaurant(null)}
                            >
                                Hủy
                            </Button>
                            <Button disabled={saving} onClick={handleAssignOwner}>
                                {saving ? "Đang cập nhật..." : "Xác nhận"}
                            </Button>
                        </div>
                    </div>
                </div>
            )}

            <ConfirmDialog
                open={Boolean(deleteTarget)}
                title="Xác nhận xóa nhà hàng"
                description={`Bạn chắc chắn muốn xóa nhà hàng "${deleteTarget?.name}"?`}
                confirmText="Xóa nhà hàng"
                variant="danger"
                loading={saving}
                onConfirm={handleDelete}
                onCancel={() => !saving && setDeleteTarget(null)}
            />
        </div>
    );
};

export default Restaurants;
