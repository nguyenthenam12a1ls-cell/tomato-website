import React, { useEffect, useState } from 'react';
import { foodApi } from '../../api/foodApi';
import { faqData } from '../../components/Chatbot/faqData';

const Faq = () => {
    const [faqs, setFaqs] = useState([]);
    const [loading, setLoading] = useState(true);
    const [openIdx, setOpenIdx] = useState(0);

    useEffect(() => {
        foodApi
            .getCmsFaqs()
            .then((res) => {
                if (res.data.success && Array.isArray(res.data.data) && res.data.data.length > 0) {
                    setFaqs(res.data.data);
                } else {
                    setFaqs(faqData);
                }
            })
            .catch(() => {
                setFaqs(faqData);
            })
            .finally(() => setLoading(false));
    }, []);

    return (
        <main className="max-w-4xl mx-auto px-4 md:px-8 py-12 mt-20 min-h-[calc(100vh-200px)]">
            <div className="bg-surface-container-lowest rounded-2xl p-8 md:p-12 shadow-sm border border-outline-variant/30">
                <div className="mb-10 text-center">
                    <h1 className="font-headline-lg text-[32px] md:text-[36px] font-bold text-primary mb-3">
                        Câu hỏi thường gặp (FAQ)
                    </h1>
                    <p className="text-on-surface-variant text-body-md">
                        Giải đáp nhanh về giao hàng, thanh toán, voucher và quản lý đơn hàng.
                    </p>
                    <div className="w-24 h-1 bg-primary mx-auto rounded-full mt-4"></div>
                </div>

                {loading ? (
                    <div className="space-y-3 animate-pulse">
                        {[1, 2, 3, 4].map((i) => (
                            <div key={i} className="h-14 bg-surface-container rounded-xl"></div>
                        ))}
                    </div>
                ) : (
                    <div className="space-y-3">
                        {faqs.map((item, idx) => {
                            const isOpen = openIdx === idx;
                            return (
                                <div
                                    key={item.id ?? idx}
                                    className="rounded-xl border border-outline-variant/40 bg-surface-container-low overflow-hidden"
                                >
                                    <button
                                        type="button"
                                        onClick={() => setOpenIdx(isOpen ? -1 : idx)}
                                        className="w-full px-5 py-4 text-left flex items-center justify-between gap-4 font-bold text-on-surface"
                                    >
                                        <span>{item.question}</span>
                                        <span className="material-symbols-outlined text-primary">
                                            {isOpen ? 'expand_less' : 'expand_more'}
                                        </span>
                                    </button>
                                    {isOpen && (
                                        <div className="px-5 pb-4 text-on-surface-variant text-body-md leading-relaxed border-t border-outline-variant/20 pt-3 bg-white">
                                            {item.answer}
                                        </div>
                                    )}
                                </div>
                            );
                        })}
                    </div>
                )}
            </div>
        </main>
    );
};

export default Faq;
