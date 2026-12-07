import React, { useCallback, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { adminApi } from "../../api/adminApi";
import { Badge, Button, ConfirmDialog, DataTable } from "../../components/ui";

const EMPTY_FAQ = {
    id: null,
    question: "",
    answer: "",
    category: "Giao hàng",
    orderIndex: 0,
    status: "published",
};

const CmsFaqs = () => {
    const [faqs, setFaqs] = useState([]);
    const [loading, setLoading] = useState(true);
    const [form, setForm] = useState(EMPTY_FAQ);
    const [saving, setSaving] = useState(false);
    const [deleteTarget, setDeleteTarget] = useState(null);

    const fetchFaqs = useCallback(async () => {
        setLoading(true);
        try {
            const res = await adminApi.listCmsFaqs();
            if (res.data.success) setFaqs(res.data.data || []);
        } catch {
            toast.error("Không thể tải danh sách FAQ");
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        fetchFaqs();
    }, [fetchFaqs]);

    const handleSubmit = async (e) => {
        e.preventDefault();
        setSaving(true);
        try {
            const payload = {
                question: form.question,
                answer: form.answer,
                category: form.category,
                orderIndex: Number(form.orderIndex) || 0,
                status: form.status,
            };
            const res = form.id
                ? await adminApi.updateCmsFaq(form.id, payload)
                : await adminApi.createCmsFaq(payload);
            if (res.data.success) {
                toast.success(form.id ? "Cập nhật FAQ thành công" : "Thêm FAQ thành công");
                setForm(EMPTY_FAQ);
                fetchFaqs();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Lưu FAQ thất bại");
        } finally {
            setSaving(false);
        }
    };

    const toggleStatus = async (row) => {
        const nextStatus = row.status === "published" ? "draft" : "published";
        try {
            const res = await adminApi.updateCmsFaq(row.id, { status: nextStatus });
            if (res.data.success) {
                toast.success("Cập nhật trạng thái FAQ thành công");
                fetchFaqs();
            }
        } catch {
            toast.error("Cập nhật thất bại");
        }
    };

    const confirmDelete = async () => {
        if (!deleteTarget) return;
        setSaving(true);
        try {
            const res = await adminApi.deleteCmsFaq(deleteTarget.id);
            if (res.data.success) {
                toast.success("Đã xóa FAQ");
                setDeleteTarget(null);
                fetchFaqs();
            }
        } catch {
            toast.error("Xóa thất bại");
        } finally {
            setSaving(false);
        }
    };

    const columns = [
        { key: "orderIndex", label: "Thứ tự" },
        {
            key: "question",
            label: "Câu hỏi & Trả lời",
            render: (row) => (
                <div>
                    <div style={{ fontWeight: 700 }}>{row.question}</div>
                    <div style={{ fontSize: 12.5, color: "var(--tm-text-muted)", maxWidth: 420 }}>
                        {row.answer}
                    </div>
                </div>
            ),
        },
        { key: "category", label: "Nhóm", render: (row) => <Badge variant="info">{row.category}</Badge> },
        {
            key: "status",
            label: "Trạng thái",
            render: (row) => (
                <Badge variant={row.status === "published" ? "success" : "warning"}>
                    {row.status === "published" ? "Published" : "Draft"}
                </Badge>
            ),
        },
        {
            key: "actions",
            label: "Thao tác",
            align: "right",
            render: (row) => (
                <div style={{ display: "flex", justifyContent: "flex-end", gap: 6 }}>
                    <Button size="sm" variant="outline" onClick={() => toggleStatus(row)}>
                        {row.status === "published" ? "Ẩn (Draft)" : "Publish"}
                    </Button>
                    <Button
                        size="sm"
                        variant="secondary"
                        onClick={() =>
                            setForm({
                                id: row.id,
                                question: row.question,
                                answer: row.answer,
                                category: row.category || "Chung",
                                orderIndex: row.orderIndex ?? 0,
                                status: row.status || "published",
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
                    <h1 className="tm-page-title">Quản lý Hỏi đáp (FAQ CMS)</h1>
                    <p className="tm-page-subtitle">
                        Đồng bộ tự động lên Trang FAQ khách hàng và Trợ lý Tomato Assistant
                    </p>
                </div>
                <Button
                    variant="outline"
                    onClick={() =>
                        adminApi.seedCms().then(() => {
                            toast.success("Đã nạp FAQ mặc định");
                            fetchFaqs();
                        })
                    }
                >
                    Nạp FAQ mặc định
                </Button>
            </div>

            <form className="tm-card" style={{ padding: 20 }} onSubmit={handleSubmit}>
                <h3 style={{ fontWeight: 700, fontSize: 15, marginBottom: 14 }}>
                    {form.id ? `Chỉnh sửa FAQ #${form.id}` : "Thêm câu hỏi mới"}
                </h3>
                <div className="tm-form-grid">
                    <div className="tm-field">
                        <label>Câu hỏi *</label>
                        <input
                            className="tm-input"
                            required
                            value={form.question}
                            onChange={(e) => setForm({ ...form, question: e.target.value })}
                        />
                    </div>
                    <div className="tm-field">
                        <label>Nhóm chủ đề</label>
                        <input
                            className="tm-input"
                            value={form.category}
                            onChange={(e) => setForm({ ...form, category: e.target.value })}
                        />
                    </div>
                    <div className="tm-field">
                        <label>Thứ tự</label>
                        <input
                            type="number"
                            className="tm-input"
                            value={form.orderIndex}
                            onChange={(e) => setForm({ ...form, orderIndex: e.target.value })}
                        />
                    </div>
                    <div className="tm-field">
                        <label>Trạng thái</label>
                        <select
                            className="tm-select"
                            value={form.status}
                            onChange={(e) => setForm({ ...form, status: e.target.value })}
                        >
                            <option value="published">Published</option>
                            <option value="draft">Draft</option>
                        </select>
                    </div>
                </div>
                <div className="tm-field" style={{ marginTop: 12 }}>
                    <label>Câu trả lời *</label>
                    <textarea
                        className="tm-textarea"
                        rows={3}
                        required
                        value={form.answer}
                        onChange={(e) => setForm({ ...form, answer: e.target.value })}
                    />
                </div>
                <div style={{ display: "flex", gap: 10, marginTop: 14 }}>
                    <Button type="submit" disabled={saving}>
                        {form.id ? "Cập nhật FAQ" : "Thêm FAQ"}
                    </Button>
                    {form.id && (
                        <Button type="button" variant="outline" onClick={() => setForm(EMPTY_FAQ)}>
                            Hủy sửa
                        </Button>
                    )}
                </div>
            </form>

            <DataTable
                columns={columns}
                data={faqs}
                loading={loading}
                emptyTitle="Chưa có FAQ nào"
            />

            <ConfirmDialog
                open={Boolean(deleteTarget)}
                title="Xác nhận xóa FAQ"
                description={`Xóa câu hỏi "${deleteTarget?.question}"?`}
                confirmText="Xóa"
                variant="danger"
                loading={saving}
                onConfirm={confirmDelete}
                onCancel={() => !saving && setDeleteTarget(null)}
            />
        </div>
    );
};

export default CmsFaqs;
