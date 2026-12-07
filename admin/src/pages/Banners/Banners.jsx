import React, { useCallback, useContext, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { adminApi } from "../../api/adminApi";
import { StoreContext } from "../../context/StoreContext";
import { Badge, Button, ConfirmDialog, DataTable } from "../../components/ui";

const EMPTY_BANNER = {
    id: null,
    title: "",
    subtitle: "",
    ctaText: "",
    link: "",
    position: "home_top",
    status: "published",
    publishedAt: "",
    expiresAt: "",
    orderIndex: "0",
    isActive: true,
};

const toDateTimeLocal = (val) => {
    if (!val) return "";
    const d = new Date(val);
    if (Number.isNaN(d.getTime())) return "";
    const offset = d.getTimezoneOffset() * 60000;
    return new Date(d.getTime() - offset).toISOString().slice(0, 16);
};

const Banners = () => {
    const { url } = useContext(StoreContext);
    const [banners, setBanners] = useState([]);
    const [loading, setLoading] = useState(true);
    const [form, setForm] = useState(EMPTY_BANNER);
    const [imageFile, setImageFile] = useState(null);
    const [saving, setSaving] = useState(false);
    const [deleteTarget, setDeleteTarget] = useState(null);

    const fetchBanners = useCallback(async () => {
        setLoading(true);
        try {
            const res = await adminApi.listBanners();
            if (res.data.success) setBanners(res.data.data || []);
        } catch {
            toast.error("Không thể tải danh sách banner");
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        fetchBanners();
    }, [fetchBanners]);

    const handleSubmit = async (e) => {
        e.preventDefault();
        if (!form.id && !imageFile) {
            toast.error("Vui lòng chọn ảnh banner");
            return;
        }
        setSaving(true);
        try {
            const fd = new FormData();
            fd.append("title", form.title);
            fd.append("subtitle", form.subtitle);
            fd.append("ctaText", form.ctaText);
            fd.append("link", form.link);
            fd.append("position", form.position);
            fd.append("status", form.status);
            if (form.publishedAt) fd.append("publishedAt", new Date(form.publishedAt).toISOString());
            else fd.append("publishedAt", "");
            if (form.expiresAt) fd.append("expiresAt", new Date(form.expiresAt).toISOString());
            else fd.append("expiresAt", "");
            fd.append("orderIndex", String(form.orderIndex || 0));
            fd.append("isActive", String(form.isActive));
            if (imageFile) fd.append("image", imageFile);

            const res = form.id
                ? await adminApi.updateBanner(form.id, fd)
                : await adminApi.createBanner(fd);
            if (res.data.success) {
                toast.success(form.id ? "Cập nhật banner thành công" : "Thêm banner thành công");
                setForm(EMPTY_BANNER);
                setImageFile(null);
                fetchBanners();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Lưu banner thất bại");
        } finally {
            setSaving(false);
        }
    };

    const toggleActive = async (row) => {
        try {
            const fd = new FormData();
            fd.append("isActive", String(!row.isActive));
            const res = await adminApi.updateBanner(row.id, fd);
            if (res.data.success) {
                toast.success("Đã đổi trạng thái hiển thị banner");
                fetchBanners();
            }
        } catch {
            toast.error("Không thể cập nhật banner");
        }
    };

    const confirmDelete = async () => {
        if (!deleteTarget) return;
        setSaving(true);
        try {
            const res = await adminApi.deleteBanner(deleteTarget.id);
            if (res.data.success) {
                toast.success("Đã xóa banner");
                setDeleteTarget(null);
                fetchBanners();
            }
        } catch {
            toast.error("Xóa banner thất bại");
        } finally {
            setSaving(false);
        }
    };

    const columns = [
        {
            key: "image",
            label: "Hình ảnh",
            render: (row) => (
                <img
                    src={`${url}/images/${row.image}`}
                    alt={row.title}
                    style={{ width: 96, height: 48, objectFit: "cover", borderRadius: 8 }}
                />
            ),
        },
        {
            key: "title",
            label: "Tiêu đề & Liên kết",
            render: (row) => (
                <div>
                    <div style={{ fontWeight: 700 }}>{row.title}</div>
                    {row.subtitle && (
                        <div style={{ fontSize: 12, color: "var(--tm-text-muted)" }}>{row.subtitle}</div>
                    )}
                    <div style={{ fontSize: 11.5, color: "var(--tm-primary)" }}>
                        {row.link || "Không có liên kết"}
                    </div>
                </div>
            ),
        },
        {
            key: "position",
            label: "Vị trí",
            render: (row) => <Badge variant="info">{row.position}</Badge>,
        },
        {
            key: "status",
            label: "Xuất bản",
            render: (row) => (
                <div style={{ display: "flex", flexDirection: "column", gap: 4 }}>
                    <Badge variant={row.status === "draft" ? "warning" : row.isActive ? "success" : "neutral"}>
                        {row.status === "draft" ? "Draft" : row.isActive ? "Published" : "Đang ẩn"}
                    </Badge>
                    {row.publishedAt && (
                        <span style={{ fontSize: 11, color: "var(--tm-text-muted)" }}>
                            Từ: {new Date(row.publishedAt).toLocaleDateString("vi-VN")}
                        </span>
                    )}
                </div>
            ),
        },
        {
            key: "actions",
            label: "Thao tác",
            align: "right",
            render: (row) => (
                <div style={{ display: "flex", justifyContent: "flex-end", gap: 6 }}>
                    <Button size="sm" variant="outline" onClick={() => toggleActive(row)}>
                        {row.isActive ? "Ẩn" : "Hiện"}
                    </Button>
                    <Button
                        size="sm"
                        variant="secondary"
                        onClick={() => {
                            setForm({
                                id: row.id,
                                title: row.title || "",
                                subtitle: row.subtitle || "",
                                ctaText: row.ctaText || "",
                                link: row.link || "",
                                position: row.position || "home_top",
                                status: row.status || "published",
                                publishedAt: toDateTimeLocal(row.publishedAt),
                                expiresAt: toDateTimeLocal(row.expiresAt),
                                orderIndex: String(row.orderIndex ?? 0),
                                isActive: Boolean(row.isActive),
                            });
                            setImageFile(null);
                        }}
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
                    <h1 className="tm-page-title">Quản lý Banner Quảng cáo (CMS)</h1>
                    <p className="tm-page-subtitle">
                        Hỗ trợ Draft/Published và hẹn lịch bắt đầu/kết thúc tự động trên Trang chủ
                    </p>
                </div>
            </div>

            <form className="tm-card" style={{ padding: 20 }} onSubmit={handleSubmit}>
                <h3 style={{ fontWeight: 700, fontSize: 15, marginBottom: 14 }}>
                    {form.id ? `Chỉnh sửa Banner #${form.id}` : "Thêm Banner mới"}
                </h3>
                <div className="tm-form-grid">
                    <div className="tm-field">
                        <label>Tiêu đề banner *</label>
                        <input
                            className="tm-input"
                            required
                            value={form.title}
                            onChange={(e) => setForm({ ...form, title: e.target.value })}
                            placeholder="VD: Siêu tiệc cuối tuần - Giảm đến 30%"
                        />
                    </div>
                    <div className="tm-field">
                        <label>Phụ đề ngắn</label>
                        <input
                            className="tm-input"
                            value={form.subtitle}
                            onChange={(e) => setForm({ ...form, subtitle: e.target.value })}
                            placeholder="VD: Áp dụng cho mọi nhà hàng đối tác"
                        />
                    </div>
                    <div className="tm-field">
                        <label>Nhãn nút CTA</label>
                        <input
                            className="tm-input"
                            value={form.ctaText}
                            onChange={(e) => setForm({ ...form, ctaText: e.target.value })}
                            placeholder="VD: Khám phá ngay"
                        />
                    </div>
                    <div className="tm-field">
                        <label>Đường dẫn khi click (Link)</label>
                        <input
                            className="tm-input"
                            value={form.link}
                            onChange={(e) => setForm({ ...form, link: e.target.value })}
                            placeholder="VD: /vouchers hoặc /restaurants"
                        />
                    </div>
                    <div className="tm-field">
                        <label>Vị trí hiển thị</label>
                        <select
                            className="tm-select"
                            value={form.position}
                            onChange={(e) => setForm({ ...form, position: e.target.value })}
                        >
                            <option value="home_top">Trang chủ — Khuyến mãi nổi bật</option>
                            <option value="home_popup">Trang chủ — Popup ưu đãi</option>
                            <option value="category_banner">Trang danh mục</option>
                        </select>
                    </div>
                    <div className="tm-field">
                        <label>Trạng thái xuất bản</label>
                        <select
                            className="tm-select"
                            value={form.status}
                            onChange={(e) => setForm({ ...form, status: e.target.value })}
                        >
                            <option value="published">Published (Công khai)</option>
                            <option value="draft">Draft (Bản nháp)</option>
                        </select>
                    </div>
                    <div className="tm-field">
                        <label>Lịch bắt đầu hiển thị</label>
                        <input
                            type="datetime-local"
                            className="tm-input"
                            value={form.publishedAt}
                            onChange={(e) => setForm({ ...form, publishedAt: e.target.value })}
                        />
                    </div>
                    <div className="tm-field">
                        <label>Lịch tự động ẩn</label>
                        <input
                            type="datetime-local"
                            className="tm-input"
                            value={form.expiresAt}
                            onChange={(e) => setForm({ ...form, expiresAt: e.target.value })}
                        />
                    </div>
                    <div className="tm-field">
                        <label>Thứ tự ưu tiên</label>
                        <input
                            className="tm-input"
                            type="number"
                            value={form.orderIndex}
                            onChange={(e) => setForm({ ...form, orderIndex: e.target.value })}
                        />
                    </div>
                    <div className="tm-field">
                        <label>{form.id ? "Thay ảnh mới (tùy chọn)" : "Ảnh banner *"}</label>
                        <input
                            type="file"
                            accept="image/*"
                            onChange={(e) => setImageFile(e.target.files?.[0] || null)}
                        />
                    </div>
                </div>
                <div style={{ display: "flex", gap: 10, marginTop: 14 }}>
                    <Button type="submit" disabled={saving}>
                        {saving ? "Đang lưu..." : form.id ? "Cập nhật banner" : "Tạo banner"}
                    </Button>
                    {form.id && (
                        <Button
                            type="button"
                            variant="outline"
                            onClick={() => {
                                setForm(EMPTY_BANNER);
                                setImageFile(null);
                            }}
                        >
                            Hủy sửa
                        </Button>
                    )}
                </div>
            </form>

            <DataTable
                columns={columns}
                data={banners}
                loading={loading}
                emptyTitle="Chưa có banner nào"
                emptyDescription="Khách hàng sẽ thấy banner quảng bá mặc định cho đến khi bạn thêm banner mới."
            />

            <ConfirmDialog
                open={Boolean(deleteTarget)}
                title="Xác nhận xóa banner"
                description={`Xóa banner "${deleteTarget?.title}"?`}
                confirmText="Xóa"
                variant="danger"
                loading={saving}
                onConfirm={confirmDelete}
                onCancel={() => !saving && setDeleteTarget(null)}
            />
        </div>
    );
};

export default Banners;
