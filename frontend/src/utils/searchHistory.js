const STORAGE_KEY = 'tomato_search_history_v1';
const MAX_HISTORY_ITEMS = 10;

export const loadSearchHistory = () => {
    try {
        const raw = localStorage.getItem(STORAGE_KEY);
        if (!raw) return [];
        const parsed = JSON.parse(raw);
        if (!Array.isArray(parsed)) return [];
        return parsed.filter((item) => typeof item === 'string' && item.trim().length > 0).slice(0, MAX_HISTORY_ITEMS);
    } catch {
        return [];
    }
};

export const addSearchHistoryTerm = (term) => {
    const clean = String(term || '').trim();
    if (clean.length < 2) return loadSearchHistory();

    const existing = loadSearchHistory();
    const deduped = [
        clean,
        ...existing.filter((item) => item.toLowerCase() !== clean.toLowerCase()),
    ].slice(0, MAX_HISTORY_ITEMS);

    try {
        localStorage.setItem(STORAGE_KEY, JSON.stringify(deduped));
    } catch {
        // Ignore storage quota errors
    }
    return deduped;
};

export const removeSearchHistoryTerm = (term) => {
    const clean = String(term || '').trim().toLowerCase();
    const next = loadSearchHistory().filter((item) => item.toLowerCase() !== clean);
    try {
        localStorage.setItem(STORAGE_KEY, JSON.stringify(next));
    } catch {
        // Ignore storage quota errors
    }
    return next;
};

export const clearSearchHistory = () => {
    try {
        localStorage.removeItem(STORAGE_KEY);
    } catch {
        // Ignore storage quota errors
    }
    return [];
};
