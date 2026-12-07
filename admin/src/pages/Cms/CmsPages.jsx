import React, { useCallback, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { adminApi } from "../../api/adminApi";
import { Badge, Button, ConfirmDialog, DataTable } from "../../components/ui";

const EMPTY_PAGE = {
    id: null,
    slug: "",
    title: "",
    summary: "",
    content: "",
    status: "draft",
    publishedAt: "",
    seoTitle: "",
    seoDescription: "",
};

const toDateTimeLocal = (val) => {
    if (!val) return "";
    const d = new Date(val);
    if (Number.isNaN(d.getTime())) return "";
    const offset = d.getTimezoneOffset() * 60000;
    return new Date(d.getTime() - offset).toISOString().slice(0, 16);
};

const CmsPages = () => {
    const [pages, setPages] = useState([]);
    const [loading, setLoading] = useState(true);
    const [modalOpen, setModalOpen] = useState(false);
    const [form, setForm] = useState(EMPTY_PAGE);
    const [saving, setSaving] = useState(false);
    const [deleteTarget, setDeleteTarget] = useState(null);

    const fetchPages = useCallback(async () => {
        setLoading(true);
        try {
            const res = await adminApi.listCmsPages();
            if (res.data.success) setPages(res.data.data || []);
        } catch {
            toast.error("Không thể tải danh sách trang CMS");
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        fetchPages();
    }, [fetchPages]);

    const handleSeed = async () => {
        try {
            await adminApi.seedCms();
            toast.success("Đã nạp các trang nội dung mặc định");
            fetchPages();
        } catch {
            toast.error("Nạp dữ liệu thất bại");
        }
    };

    const openEdit = (row) => {
        setForm({
            id: row.id,
            slug: row.slug || "",
            title: row.title || "",
            summary: row.summary || "",
            content: row.content || "",
            status: row.status || "published",
            publishedAt: toDateTimeLocal(row.publishedAt),
            seoTitle: row.seoTitle || "",
            seoDescription: row.seoDescription || "",
        });
        setModalOpen(true);
    };

    const handleSubmit = async (e) => {
        e.preventDefault();
        setSaving(true);
        try {
            const payload = {
                slug: form.slug,
                title: form.title,
                summary: form.summary,
                content: form.content,
                status: form.status,
                publishedAt: form.publishedAt ? new Date(form.publishedAt).toISOString() : null,
                seoTitle: form.seoTitle,
                seoDescription: form.seoDescription,
            };
            const res = form.id
                ? await adminApi.updateCmsPage(form.id, payload)
                : await adminApi.createCmsPage(payload);
            if (res.data.success) {
                toast.success(form.id ? "Cập nhật trang thành công" : "Tạo trang mới thành công");
                setModalOpen(false);
                fetchPages();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Lưu trang thất bại");
        } finally {
            setSaving(false);
        }
    };

    const toggleStatus = async (row) => {
        const nextStatus = row.status === "published" ? "draft" : "published";
        try {
            const res = await adminApi.updateCmsPage(row.id, { status: nextStatus });
            if (res.data.success) {
                toast.success(`Đã chuyển sang trạng thái ${nextStatus}`);
                fetchPages();
            }
        } catch {
            toast.error("Đổi trạng thái thất bại");
        }
    };

    const confirmDelete = async () => {
        if (!deleteTarget) return;
        setSaving(true);
        try {
            const res = await adminApi.deleteCmsPage(deleteTarget.id);
            if (res.data.success) {
                toast.success("Đã xóa trang");
                setDeleteTarget(null);
                fetchPages();
            }
        } catch {
            toast.error("Xóa thất bại");
        } finally {
            setSaving(false);
        }
    };

    const columns = [
        {
            key: "title",
            label: "Trang nội dung",
            render: (row) => (
                <div>
                    <div style={{ fontWeight: 700 }}>{row.title}</div>
                    <div style={{ fontSize: 12, color: "var(--tm-primary)" }}>/{row.slug}</div>
                </div>
            ),
        },
        {
            key: "status",
            label: "Xuất bản",
            render: (row) => (
                <div>
                    <Badge variant={row.status === "published" ? "success" : "warning"}>
                        {row.status === "published" ? "Published" : "Draft"}
                    </Badge>
                    {row.publishedAt && (
                        <div style={{ fontSize: 11.5, color: "var(--tm-text-muted)", marginTop: 3 }}>
                            Hẹn: {new Date(row.publishedAt).toLocaleString("vi-VN")}
                        </div>
                    )}
                </div>
            ),
        },
        {
            key: "updatedAt",
            label: "Cập nhật",
            render: (row) => new Date(row.updatedAt).toLocaleString("vi-VN"),
        },
        {
            key: "actions",
            label: "Thao tác",
            align: "right",
            render: (row) => (
                <div style={{ display: "flex", justifyContent: "flex-end", gap: 6 }}>
                    <Button size="sm" variant="outline" onClick={() => toggleStatus(row)}>
                        {row.status === "published" ? "Về Draft" : "Publish"}
                    </Button>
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
                    <h1 className="tm-page-title">Quản lý Trang nội dung (CMS Pages)</h1>
                    <p className="tm-page-subtitle">
                        Quản lý Giới thiệu, Chính sách Vận chuyển, Bảo mật, Liên hệ kèm Draft/Published và hẹn giờ đăng
                    </p>
                </div>
                <div style={{ display: "flex", gap: 8 }}>
                    <Button variant="outline" onClick={handleSeed}>
                        Nạp trang mặc định
                    </Button>
                    <Button
                        onClick={() => {
                            setForm(EMPTY_PAGE);
                            setModalOpen(true);
                        }}
                    >
                        + Tạo trang mới
                    </Button>
                </div>
            </div>

            <DataTable
                columns={columns}
                data={pages}
                loading={loading}
                emptyTitle="Chưa có trang CMS nào"
                emptyDescription="Nhấn 'Nạp trang mặc định' để khởi tạo Về chúng tôi, Vận chuyển, Bảo mật, Liên hệ."
            />

            {modalOpen && (
                <div className="tm-dialog-backdrop" onClick={() => !saving && setModalOpen(false)}>
                    <form
                        className="tm-modal-card"
                        style={{ maxWidth: 780 }}
                        onSubmit={handleSubmit}
                        onClick={(e) => e.stopPropagation()}
                    >
                        <div className="tm-modal-header">
                            <h3 style={{ fontWeight: 800 }}>
                                {form.id ? `Chỉnh sửa trang: /${form.slug}` : "Tạo trang nội dung mới"}
                            </h3>
                            <Button type="button" size="sm" variant="outline" onClick={() => setModalOpen(false)}>
                                Đóng
                            </Button>
                        </div>
                        <div className="tm-modal-body">
                            <div className="tm-form-grid">
                                <div className="tm-field">
                                    <label>Tiêu đề trang *</label>
                                    <input
                                        className="tm-input"
                                        required
                                        value={form.title}
                                        onChange={(e) => setForm({ ...form, title: e.target.value })}
                                    />
                                </div>
                                <div className="tm-field">
                                    <label>Slug đường dẫn * (VD: about-us)</label>
                                    <input
                                        className="tm-input"
                                        required
                                        value={form.slug}
                                        onChange={(e) => setForm({ ...form, slug: e.target.value })}
                                    />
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
                                    <label>Thời gian xuất bản (để trống = đăng ngay)</label>
                                    <input
                                        type="datetime-local"
                                        className="tm-input"
                                        value={form.publishedAt}
                                        onChange={(e) => setForm({ ...form, publishedAt: e.target.value })}
                                    />
                                </div>
                            </div>

                            <div className="tm-field">
                                <label>Tóm tắt ngắn</label>
                                <input
                                    className="tm-input"
                                    value={form.summary}
                                    onChange={(e) => setForm({ ...form, summary: e.target.value })}
                                />
                            </div>

                            <div className="tm-field">
                                <label>Nội dung trang * (Hỗ trợ tiêu đề ## và danh sách gạch đầu dòng -)</label>
                                <textarea
                                    className="tm-textarea"
                                    rows={10}
                                    required
                                    value={form.content}
                                    onChange={(e) => setForm({ ...form, content: e.target.value })}
                                />
                            </div>

                            <div className="tm-form-grid">
                                <div className="tm-field">
                                    <label>SEO Title</label>
                                    <input
                                        className="tm-input"
                                        value={form.seoTitle}
                                        onChange={(e) => setForm({ ...form, seoTitle: e.target.value })}
                                    />
                                </div>
                                <div className="tm-field">
                                    <label>SEO Description</label>
                                    <input
                                        className="tm-input"
                                        value={form.seoDescription}
                                        onChange={(e) => setForm({ ...form, seoDescription: e.target.value })}
                                    />
                                </div>
                            </div>
                        </div>
                        <div className="tm-modal-footer">
                            <Button type="button" variant="outline" onClick={() => setModalOpen(false)}>
                                Hủy
                            </Button>
                            <Button type="submit" disabled={saving}>
                                {saving ? "Đang lưu..." : "Lưu trang CMS"}
                            </Button>
                        </div>
                    </form>
                </div>
            )}

            <ConfirmDialog
                open={Boolean(deleteTarget)}
                title="Xác nhận xóa trang"
                description={`Xóa trang "/${deleteTarget?.slug}"?`}
                confirmText="Xóa"
                variant="danger"
                loading={saving}
                onConfirm={confirmDelete}
                onCancel={() => !saving && setDeleteTarget(null)}
            />
        </div>
    );
};

export default CmsPages;
