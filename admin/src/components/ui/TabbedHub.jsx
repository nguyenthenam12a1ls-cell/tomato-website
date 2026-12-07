import React from "react";
import { useLocation, useNavigate } from "react-router-dom";

const TabbedHub = ({ tabs = [], children }) => {
    const navigate = useNavigate();
    const { pathname } = useLocation();

    const activeTab =
        tabs.find(
            (tab) =>
                pathname === tab.path ||
                tab.matchPrefixes?.some((prefix) => pathname.startsWith(prefix))
        ) || tabs[0];

    return (
        <div className="tm-hub-wrapper">
            <div className="tm-hub-tabs" role="tablist">
                {tabs.map((tab) => {
                    const isActive = activeTab?.key === tab.key;
                    return (
                        <button
                            key={tab.key}
                            type="button"
                            role="tab"
                            aria-selected={isActive}
                            onClick={() => navigate(tab.path)}
                            className={`tm-hub-tab ${isActive ? "active" : ""}`}
                        >
                            {tab.icon && (
                                <span className="material-symbols-outlined tm-hub-tab-icon">
                                    {tab.icon}
                                </span>
                            )}
                            <span>{tab.label}</span>
                        </button>
                    );
                })}
            </div>
            <div className="tm-hub-content">{children ?? activeTab?.element}</div>
        </div>
    );
};

export default TabbedHub;
