import React, { useEffect, useState } from 'react';
import { foodApi } from '../../api/foodApi';

const renderFormattedContent = (content = '') => {
    const blocks = String(content).split(/\n\n+/);
    return blocks.map((block, idx) => {
        const trimmed = block.trim();
        if (!trimmed) return null;

        if (trimmed.startsWith('## ')) {
            return (
                <h2
                    key={idx}
                    className="font-headline-md text-[22px] md:text-[24px] font-bold text-on-surface border-b border-outline-variant/30 pb-2 pt-3"
                >
                    {trimmed.replace(/^##\s+/, '')}
                </h2>
            );
        }

        const lines = trimmed.split('\n').map((l) => l.trim()).filter(Boolean);
        if (lines.every((l) => l.startsWith('- '))) {
            return (
                <ul
                    key={idx}
                    className="space-y-2.5 list-disc pl-6 bg-surface-container-low p-5 rounded-xl border border-outline-variant/30"
                >
                    {lines.map((line, lineIdx) => (
                        <li key={lineIdx} className="text-on-surface leading-relaxed">
                            {line.replace(/^-\s+/, '')}
                        </li>
                    ))}
                </ul>
            );
        }

        return (
            <p key={idx} className="text-[16px] md:text-[17px] text-on-surface leading-relaxed whitespace-pre-line">
                {trimmed}
            </p>
        );
    });
};

const CmsPageRenderer = ({ slug, fallbackTitle, fallbackSummary = '', fallbackContent = '' }) => {
    const [page, setPage] = useState(null);
    const [loading, setLoading] = useState(true);

    useEffect(() => {
        let active = true;
        setLoading(true);
        foodApi
            .getCmsPage(slug)
            .then((res) => {
                if (active && res.data.success && res.data.data) {
                    setPage(res.data.data);
                }
            })
            .catch(() => {})
            .finally(() => {
                if (active) setLoading(false);
            });
        return () => {
            active = false;
        };
    }, [slug]);

    const title = page?.title || fallbackTitle;
    const summary = page?.summary || fallbackSummary;
    const content = page?.content || fallbackContent;

    return (
        <main className="max-w-4xl mx-auto px-4 md:px-8 py-12 mt-20">
            <div className="bg-surface-container-lowest rounded-2xl p-8 md:p-12 shadow-sm border border-outline-variant/30">
                <div className="mb-10 text-center">
                    <h1 className="font-headline-lg text-[32px] md:text-[36px] font-bold text-primary mb-3">
                        {title}
                    </h1>
                    {summary && (
                        <p className="text-on-surface-variant max-w-2xl mx-auto text-body-md">{summary}</p>
                    )}
                    {page?.updatedAt && (
                        <p className="text-xs text-on-surface-variant italic mt-2">
                            Cập nhật: {new Date(page.updatedAt).toLocaleDateString('vi-VN')}
                        </p>
                    )}
                    <div className="w-24 h-1 bg-primary mx-auto rounded-full mt-4"></div>
                </div>

                {loading && !page ? (
                    <div className="space-y-4 animate-pulse">
                        <div className="h-5 bg-surface-container rounded w-3/4"></div>
                        <div className="h-5 bg-surface-container rounded w-full"></div>
                        <div className="h-5 bg-surface-container rounded w-5/6"></div>
                    </div>
                ) : (
                    <div className="space-y-5">{renderFormattedContent(content)}</div>
                )}
            </div>
        </main>
    );
};

export default CmsPageRenderer;
