import React, { useCallback, useContext, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { adminApi } from "../../api/adminApi";
import { StoreContext } from "../../context/StoreContext";
import { Badge, Button, ConfirmDialog } from "../../components/ui";

const MediaLibrary = () => {
    const { url } = useContext(StoreContext);
    const [files, setFiles] = useState([]);
    const [loading, setLoading] = useState(true);
    const [filter, setFilter] = useState("all");
    const [uploading, setUploading] = useState(false);
    const [deleteTarget, setDeleteTarget] = useState(null);
    const [deleting, setDeleting] = useState(false);

    const fetchMedia = useCallback(async () => {
        setLoading(true);
        try {
            const res = await adminApi.listMedia();
            if (res.data.success) setFiles(res.data.data || []);
        } catch {
            toast.error("Không thể tải thư viện Media");
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        fetchMedia();
    }, [fetchMedia]);

    const handleUpload = async (e) => {
        const file = e.target.files?.[0];
        if (!file) return;
        setUploading(true);
        try {
            const fd = new FormData();
            fd.append("image", file);
            const res = await adminApi.uploadMedia(fd);
            if (res.data.success) {
                toast.success("Đã tải ảnh lên thư viện!");
                fetchMedia();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Tải ảnh thất bại");
        } finally {
            setUploading(false);
            e.target.value = "";
        }
    };

    const confirmDelete = async () => {
        if (!deleteTarget) return;
        setDeleting(true);
        try {
            const res = await adminApi.deleteMedia(deleteTarget.filename, false);
            if (res.data.success) {
                toast.success("Đã xóa ảnh khỏi thư mục lưu trữ");
                setDeleteTarget(null);
                fetchMedia();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Không thể xóa ảnh đang được sử dụng");
        } finally {
            setDeleting(false);
        }
    };

    const visibleFiles = files.filter((f) => (filter === "unused" ? f.isUnused : true));
    const unusedCount = files.filter((f) => f.isUnused).length;

    return (
        <div className="tm-page">
            <div className="tm-page-header">
                <div>
                    <h1 className="tm-page-title">Thư viện Media (uploads/)</h1>
                    <p className="tm-page-subtitle">
                        Kiểm tra mức độ sử dụng ảnh trong Món ăn, Nhà hàng, Banner và dọn dẹp file thừa ({unusedCount} ảnh chưa dùng)
                    </p>
                </div>
                <label className="tm-btn tm-btn-primary tm-btn-md" style={{ cursor: "pointer" }}>
                    {uploading ? "Đang tải lên..." : "+ Tải ảnh lên"}
                    <input type="file" accept="image/*" hidden onChange={handleUpload} disabled={uploading} />
                </label>
            </div>

            <div className="tm-card tm-toolbar">
                <Button size="sm" variant={filter === "all" ? "primary" : "outline"} onClick={() => setFilter("all")}>
                    Tất cả ({files.length})
                </Button>
                <Button size="sm" variant={filter === "unused" ? "primary" : "outline"} onClick={() => setFilter("unused")}>
                    Chưa sử dụng ({unusedCount})
                </Button>
            </div>

            {loading ? (
                <div className="tm-card" style={{ padding: 24 }}>Đang quét thư viện Media...</div>
            ) : visibleFiles.length === 0 ? (
                <div className="tm-card" style={{ padding: 36, textAlign: "center", color: "var(--tm-text-muted)" }}>
                    Không có file ảnh nào trong mục này.
                </div>
            ) : (
                <div style={{ display: "grid", gridTemplateColumns: "repeat(auto-fill, minmax(220px, 1fr))", gap: 16 }}>
                    {visibleFiles.map((file) => (
                        <div key={file.filename} className="tm-card" style={{ overflow: "hidden", display: "flex", flexDirection: "column" }}>
                            <div style={{ height: 150, background: "var(--tm-surface-low)", overflow: "hidden" }}>
                                <img
                                    src={`${url}/images/${file.filename}`}
                                    alt={file.filename}
                                    style={{ width: "100%", height: "100%", objectFit: "cover" }}
                                />
                            </div>
                            <div style={{ padding: 12, display: "flex", flexDirection: "column", gap: 6, flexGrow: 1 }}>
                                <div style={{ fontWeight: 700, fontSize: 12.5, wordBreak: "break-all" }}>
                                    {file.filename}
                                </div>
                                <div style={{ fontSize: 11.5, color: "var(--tm-text-muted)" }}>
                                    {(file.sizeBytes / 1024).toFixed(1)} KB
                                </div>
                                <div>
                                    {file.isUnused ? (
                                        <Badge variant="warning">Chưa dùng</Badge>
                                    ) : (
                                        <Badge variant="success">Đang dùng ({file.usedBy.length})</Badge>
                                    )}
                                </div>
                                {file.usedBy.length > 0 && (
                                    <div style={{ fontSize: 11, color: "var(--tm-text-muted)" }}>
                                        {file.usedBy.slice(0, 2).join(" • ")}
                                    </div>
                                )}
                                <div style={{ marginTop: "auto", paddingTop: 8, display: "flex", gap: 6 }}>
                                    <Button
                                        size="sm"
                                        variant="outline"
                                        onClick={() => {
                                            navigator.clipboard?.writeText(file.filename);
                                            toast.info(`Đã chép: ${file.filename}`);
                                        }}
                                    >
                                        Copy tên
                                    </Button>
                                    {file.isUnused && (
                                        <Button size="sm" variant="danger" onClick={() => setDeleteTarget(file)}>
                                            Xóa
                                        </Button>
                                    )}
                                </div>
                            </div>
                        </div>
                    ))}
                </div>
            )}

            <ConfirmDialog
                open={Boolean(deleteTarget)}
                title="Xác nhận xóa file Media"
                description={`Xóa vĩnh viễn file "${deleteTarget?.filename}" khỏi thư mục uploads/?`}
                confirmText="Xóa file"
                variant="danger"
                loading={deleting}
                onConfirm={confirmDelete}
                onCancel={() => !deleting && setDeleteTarget(null)}
            />
        </div>
    );
};

export default MediaLibrary;
