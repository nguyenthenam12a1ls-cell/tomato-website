import React, { useEffect, useRef, useState } from "react";

const StickyMenuNav = ({ sections = [] }) => {
    const [activeId, setActiveId] = useState(sections[0]?.id || "");
    const navRef = useRef(null);
    const pillRefs = useRef(new Map());

    useEffect(() => {
        if (sections.length === 0) return;
        if (!sections.some((s) => s.id === activeId)) {
            setActiveId(sections[0].id);
        }
    }, [sections, activeId]);

    useEffect(() => {
        if (sections.length === 0) return undefined;

        const observer = new IntersectionObserver(
            (entries) => {
                const visible = entries
                    .filter((entry) => entry.isIntersecting)
                    .sort((a, b) => a.boundingClientRect.top - b.boundingClientRect.top);
                if (visible.length > 0) {
                    setActiveId(visible[0].target.id);
                }
            },
            {
                rootMargin: "-145px 0px -60% 0px",
                threshold: [0.05, 0.25],
            }
        );

        for (const sec of sections) {
            const el = document.getElementById(sec.id);
            if (el) observer.observe(el);
        }

        return () => observer.disconnect();
    }, [sections]);

    useEffect(() => {
        const pill = pillRefs.current.get(activeId);
        if (pill && navRef.current) {
            pill.scrollIntoView({ behavior: "smooth", inline: "center", block: "nearest" });
        }
    }, [activeId]);

    const scrollToSection = (sectionId) => {
        setActiveId(sectionId);
        const target = document.getElementById(sectionId);
        if (!target) return;
        const offsetTop = target.getBoundingClientRect().top + window.scrollY - 144;
        window.scrollTo({ top: Math.max(0, offsetTop), behavior: "smooth" });
    };

    if (sections.length === 0) return null;

    return (
        <div className="sticky top-20 z-20 -mx-2 px-2 py-2.5 bg-background/95 backdrop-blur-md border-b border-outline-variant/40">
            <div ref={navRef} className="flex gap-2 overflow-x-auto hide-scrollbar">
                {sections.map((sec) => {
                    const isActive = activeId === sec.id;
                    return (
                        <button
                            key={sec.id}
                            ref={(node) => {
                                if (node) pillRefs.current.set(sec.id, node);
                                else pillRefs.current.delete(sec.id);
                            }}
                            type="button"
                            onClick={() => scrollToSection(sec.id)}
                            className={`inline-flex items-center gap-1.5 px-4 py-1.5 rounded-full text-label-sm font-bold whitespace-nowrap border transition-all ${
                                isActive
                                    ? "bg-primary text-on-primary border-primary shadow-sm"
                                    : "bg-surface-container-lowest text-on-surface-variant border-outline-variant/70 hover:bg-surface-container-low"
                            }`}
                        >
                            {sec.icon && (
                                <span className="material-symbols-outlined text-[15px]">{sec.icon}</span>
                            )}
                            <span>{sec.label}</span>
                            {typeof sec.count === "number" && (
                                <span
                                    className={`text-[11px] px-1.5 py-0.2 rounded-full ${
                                        isActive ? "bg-white/20 text-white" : "bg-surface-container text-on-surface-variant"
                                    }`}
                                >
                                    {sec.count}
                                </span>
                            )}
                        </button>
                    );
                })}
            </div>
        </div>
    );
};

export default StickyMenuNav;
