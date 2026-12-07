import React, { useContext, useEffect, useState } from 'react';
import { toast } from 'react-toastify';
import { AuthContext } from '../../Context/AuthContext';
import { foodApi } from '../../api/foodApi';
import { Badge, Button } from '../../components/ui';

const APPROVAL_META = {
    pending: { label: 'Đang chờ Super Admin xét duyệt', variant: 'warning' },
    approved: { label: 'Đã được phê duyệt (Đang hoạt động)', variant: 'success' },
    rejected: { label: 'Hồ sơ bị từ chối', variant: 'error' },
    suspended: { label: 'Đang tạm đình chỉ', variant: 'neutral' },
};

const PartnerApply = () => {
    const { token } = useContext(AuthContext);
    const [existingApp, setExistingApp] = useState(null);
    const [loading, setLoading] = useState(false);
    const [submitting, setSubmitting] = useState(false);
    const [coverFile, setCoverFile] = useState(null);
    const [logoFile, setLogoFile] = useState(null);
    const [form, setForm] = useState({
        name: '',
        description: '',
        address: '',
        province: 'TP. Hồ Chí Minh',
        district: '',
        hours: '08:00-22:00',
        businessLicense: '',
        tags: '',
    });

    useEffect(() => {
        if (!token) return;
        setLoading(true);
        foodApi
            .getMyPartnerApplication()
            .then((res) => {
                if (res.data.success) setExistingApp(res.data.data);
            })
            .catch(() => {})
            .finally(() => setLoading(false));
    }, [token]);

    const handleSubmit = async (e) => {
        e.preventDefault();
        if (!token) {
            toast.error('Vui lòng đăng nhập tài khoản trước khi gửi hồ sơ đối tác');
            return;
        }
        setSubmitting(true);
        try {
            const fd = new FormData();
            Object.entries(form).forEach(([key, val]) => {
                if (key === 'tags') {
                    fd.append(
                        'tags',
                        JSON.stringify(
                            String(val)
                                .split(',')
                                .map((s) => s.trim())
                                .filter(Boolean)
                        )
                    );
                } else {
                    fd.append(key, val);
                }
            });
            if (coverFile) fd.append('image', coverFile);
            if (logoFile) fd.append('logo', logoFile);

            const res = await foodApi.applyPartner(fd);
            if (res.data.success) {
                toast.success(res.data.message);
                setExistingApp(res.data.data);
            }
        } catch (err) {
            toast.error(err.response?.data?.message || 'Gửi hồ sơ thất bại');
        } finally {
            setSubmitting(false);
        }
    };

    return (
        <main className="max-w-3xl mx-auto px-4 md:px-8 py-12 mt-20 min-h-[calc(100vh-200px)]">
            <div className="bg-surface-container-lowest rounded-2xl p-8 md:p-10 shadow-sm border border-outline-variant/30">
                <h1 className="font-headline-lg text-[30px] font-bold text-primary mb-2">
                    Đăng ký Đối tác Nhà hàng Tomato
                </h1>
                <p className="text-on-surface-variant mb-8">
                    Mở gian hàng trên hệ thống giao đồ ăn toàn quốc Tomato. Sau khi Super Admin phê duyệt, tài khoản của bạn sẽ được mở quyền truy cập Merchant Portal.
                </p>

                {!token ? (
                    <div className="p-6 rounded-xl bg-surface-container-low border border-outline-variant text-center">
                        <p className="font-semibold text-on-surface">
                            Vui lòng đăng nhập tài khoản Tomato trước để gửi hồ sơ đăng ký mở quán.
                        </p>
                    </div>
                ) : loading ? (
                    <p className="text-on-surface-variant">Đang kiểm tra trạng thái hồ sơ...</p>
                ) : existingApp ? (
                    <div className="p-6 rounded-xl bg-surface-container-low border border-outline-variant/50 space-y-3">
                        <div className="flex flex-wrap items-center justify-between gap-2">
                            <h2 className="text-xl font-bold text-on-surface">{existingApp.name}</h2>
                            <Badge variant={(APPROVAL_META[existingApp.approvalStatus] || APPROVAL_META.pending).variant}>
                                {(APPROVAL_META[existingApp.approvalStatus] || APPROVAL_META.pending).label}
                            </Badge>
                        </div>
                        <p className="text-sm text-on-surface-variant">
                            Địa chỉ: {existingApp.address} {existingApp.province ? `• ${existingApp.province}` : ''}
                        </p>
                        {existingApp.businessLicense && (
                            <p className="text-sm text-on-surface-variant">GPKD: {existingApp.businessLicense}</p>
                        )}
                        {existingApp.rejectionReason && (
                            <p className="text-sm text-red-600 font-semibold">
                                Lý do từ chối: {existingApp.rejectionReason}
                            </p>
                        )}
                    </div>
                ) : (
                    <form onSubmit={handleSubmit} className="space-y-5">
                        <div className="grid sm:grid-cols-2 gap-4">
                            <div>
                                <label className="block text-sm font-bold mb-1.5">Tên nhà hàng / quán ăn *</label>
                                <input
                                    className="w-full h-11 px-4 rounded-lg border border-outline-variant"
                                    required
                                    value={form.name}
                                    onChange={(e) => setForm({ ...form, name: e.target.value })}
                                    placeholder="VD: Bún Bò Huế Cô Ba"
                                />
                            </div>
                            <div>
                                <label className="block text-sm font-bold mb-1.5">Số Giấy phép kinh doanh</label>
                                <input
                                    className="w-full h-11 px-4 rounded-lg border border-outline-variant"
                                    value={form.businessLicense}
                                    onChange={(e) => setForm({ ...form, businessLicense: e.target.value })}
                                    placeholder="VD: GPKD-0312345678"
                                />
                            </div>
                            <div>
                                <label className="block text-sm font-bold mb-1.5">Tỉnh / Thành phố</label>
                                <input
                                    className="w-full h-11 px-4 rounded-lg border border-outline-variant"
                                    value={form.province}
                                    onChange={(e) => setForm({ ...form, province: e.target.value })}
                                />
                            </div>
                            <div>
                                <label className="block text-sm font-bold mb-1.5">Quận / Huyện</label>
                                <input
                                    className="w-full h-11 px-4 rounded-lg border border-outline-variant"
                                    value={form.district}
                                    onChange={(e) => setForm({ ...form, district: e.target.value })}
                                />
                            </div>
                        </div>

                        <div>
                            <label className="block text-sm font-bold mb-1.5">Địa chỉ chi tiết *</label>
                            <input
                                className="w-full h-11 px-4 rounded-lg border border-outline-variant"
                                required
                                value={form.address}
                                onChange={(e) => setForm({ ...form, address: e.target.value })}
                                placeholder="Số nhà, đường, phường..."
                            />
                        </div>

                        <div>
                            <label className="block text-sm font-bold mb-1.5">Mô tả món đặc trưng & phong cách quán *</label>
                            <textarea
                                className="w-full p-4 rounded-lg border border-outline-variant"
                                rows={3}
                                required
                                value={form.description}
                                onChange={(e) => setForm({ ...form, description: e.target.value })}
                            />
                        </div>

                        <div className="grid sm:grid-cols-2 gap-4">
                            <div>
                                <label className="block text-sm font-bold mb-1.5">Giờ mở cửa</label>
                                <input
                                    className="w-full h-11 px-4 rounded-lg border border-outline-variant"
                                    value={form.hours}
                                    onChange={(e) => setForm({ ...form, hours: e.target.value })}
                                />
                            </div>
                            <div>
                                <label className="block text-sm font-bold mb-1.5">Tags ẩm thực (dấu phẩy)</label>
                                <input
                                    className="w-full h-11 px-4 rounded-lg border border-outline-variant"
                                    placeholder="VD: Cơm Việt, Bún Phở"
                                    value={form.tags}
                                    onChange={(e) => setForm({ ...form, tags: e.target.value })}
                                />
                            </div>
                            <div>
                                <label className="block text-sm font-bold mb-1.5">Ảnh bìa quán</label>
                                <input type="file" accept="image/*" onChange={(e) => setCoverFile(e.target.files?.[0] || null)} />
                            </div>
                            <div>
                                <label className="block text-sm font-bold mb-1.5">Logo quán</label>
                                <input type="file" accept="image/*" onChange={(e) => setLogoFile(e.target.files?.[0] || null)} />
                            </div>
                        </div>

                        <Button type="submit" disabled={submitting}>
                            {submitting ? 'Đang gửi hồ sơ...' : 'Gửi hồ sơ đăng ký Đối tác'}
                        </Button>
                    </form>
                )}
            </div>
        </main>
    );
};

export default PartnerApply;
