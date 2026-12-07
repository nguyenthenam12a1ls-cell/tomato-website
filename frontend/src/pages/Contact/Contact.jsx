import React, { useState } from 'react';
import { toast } from 'react-toastify';
import CmsPageRenderer from '../../components/CmsPageRenderer/CmsPageRenderer';
import { foodApi } from '../../api/foodApi';
import { Button } from '../../components/ui';

const Contact = () => {
    const [form, setForm] = useState({ name: '', email: '', subject: '', description: '' });
    const [sending, setSending] = useState(false);

    const handleSubmit = async (e) => {
        e.preventDefault();
        setSending(true);
        try {
            const res = await foodApi.submitPublicContact(form);
            if (res.data.success) {
                toast.success('Đã gửi tin nhắn liên hệ tới quản trị viên Tomato!');
                setForm({ name: '', email: '', subject: '', description: '' });
            }
        } catch (err) {
            toast.error(err.response?.data?.message || 'Gửi liên hệ thất bại');
        } finally {
            setSending(false);
        }
    };

    return (
        <div className="pb-16">
            <CmsPageRenderer
                slug="contact"
                fallbackTitle="Liên hệ & Hỗ trợ"
                fallbackSummary="Kết nối với đội ngũ chăm sóc khách hàng và hợp tác đối tác Tomato."
                fallbackContent="Email hỗ trợ: contact@tomato.vn — Phục vụ 08:00 - 22:00 hằng ngày."
            />

            <section className="max-w-4xl mx-auto px-4 md:px-8 -mt-4">
                <form
                    onSubmit={handleSubmit}
                    className="bg-surface-container-lowest rounded-2xl p-8 shadow-sm border border-outline-variant/30 space-y-4"
                >
                    <h2 className="font-headline-md text-[22px] font-bold text-on-surface">
                        Gửi tin nhắn trực tiếp cho Admin
                    </h2>
                    <div className="grid sm:grid-cols-2 gap-4">
                        <input
                            className="h-11 px-4 rounded-lg border border-outline-variant"
                            required
                            placeholder="Họ và tên *"
                            value={form.name}
                            onChange={(e) => setForm({ ...form, name: e.target.value })}
                        />
                        <input
                            type="email"
                            className="h-11 px-4 rounded-lg border border-outline-variant"
                            required
                            placeholder="Email liên hệ *"
                            value={form.email}
                            onChange={(e) => setForm({ ...form, email: e.target.value })}
                        />
                    </div>
                    <input
                        className="w-full h-11 px-4 rounded-lg border border-outline-variant"
                        required
                        placeholder="Tiêu đề yêu cầu *"
                        value={form.subject}
                        onChange={(e) => setForm({ ...form, subject: e.target.value })}
                    />
                    <textarea
                        className="w-full p-4 rounded-lg border border-outline-variant"
                        rows={4}
                        required
                        placeholder="Nội dung chi tiết..."
                        value={form.description}
                        onChange={(e) => setForm({ ...form, description: e.target.value })}
                    />
                    <Button type="submit" disabled={sending}>
                        {sending ? 'Đang gửi...' : 'Gửi tin nhắn'}
                    </Button>
                </form>
            </section>
        </div>
    );
};

export default Contact;
