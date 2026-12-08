import React, { useMemo, useState } from 'react';
import { Button } from '../ui';

const STAR_LABELS = {
    1: 'Rất tệ',
    2: 'Không hài lòng',
    3: 'Bình thường',
    4: 'Hài lòng',
    5: 'Tuyệt vời',
};

const ReviewAvatar = ({ avatar, name, url }) => {
    const [failed, setFailed] = useState(false);

    const resolveSrc = () => {
        if (failed || !avatar) return null;
        if (/^(https?:)?\/\//i.test(avatar) || avatar.startsWith('data:')) {
            return avatar;
        }
        return avatar.startsWith('/') ? `${url}${avatar}` : `${url}/images/${avatar}`;
    };

    const src = resolveSrc();
    if (!src) {
        return <>{name?.[0]?.toUpperCase() || 'K'}</>;
    }

    return (
        <img
            src={src}
            alt={name || 'Avatar'}
            referrerPolicy="no-referrer"
            onError={() => setFailed(true)}
            className="w-full h-full object-cover"
        />
    );
};

const formatReviewDate = (isoString) => {
    if (!isoString) return '';
    const d = new Date(isoString);
    if (Number.isNaN(d.getTime())) return '';
    return d.toLocaleString('vi-VN', {
        day: '2-digit',
        month: '2-digit',
        year: 'numeric',
        hour: '2-digit',
        minute: '2-digit',
    });
};

const StarRow = ({ count, sizeClass = 'text-[16px]' }) => (
    <div className="inline-flex items-center gap-0.5 text-[#f59e0b]">
        {[1, 2, 3, 4, 5].map((star) => (
            <span
                key={star}
                className={`material-symbols-outlined ${sizeClass} ${star <= count ? 'text-[#f59e0b]' : 'text-outline-variant/60'}`}
                style={{ fontVariationSettings: star <= count ? "'FILL' 1" : "'FILL' 0" }}
            >
                star
            </span>
        ))}
    </div>
);

const FoodReviewsSection = ({
    food,
    reviews,
    averageRating,
    url,
    rating,
    setRating,
    comment,
    setComment,
    onSubmitReview,
}) => {
    const [starFilter, setStarFilter] = useState('all'); // 'all' | '5'..'1' | 'with_comment'
    const [sortBy, setSortBy] = useState('newest'); // 'newest' | 'highest' | 'lowest'
    const [showComposer, setShowComposer] = useState(false);
    const [visibleCount, setVisibleCount] = useState(5);

    const distribution = useMemo(() => {
        const counts = { 5: 0, 4: 0, 3: 0, 2: 0, 1: 0 };
        let withComment = 0;
        for (const rv of reviews) {
            const r = Math.min(5, Math.max(1, Math.round(Number(rv.rating) || 0)));
            counts[r] += 1;
            if (rv.comment && rv.comment.trim().length > 0) withComment += 1;
        }
        return { counts, withComment };
    }, [reviews]);

    const filteredReviews = useMemo(() => {
        let list = [...reviews];
        if (starFilter === 'with_comment') {
            list = list.filter((rv) => rv.comment && rv.comment.trim().length > 0);
        } else if (starFilter !== 'all') {
            const target = Number(starFilter);
            list = list.filter((rv) => Math.round(Number(rv.rating) || 0) === target);
        }

        list.sort((a, b) => {
            if (sortBy === 'highest') return Number(b.rating) - Number(a.rating);
            if (sortBy === 'lowest') return Number(a.rating) - Number(b.rating);
            return new Date(b.createdAt || 0).getTime() - new Date(a.createdAt || 0).getTime();
        });
        return list;
    }, [reviews, starFilter, sortBy]);

    const displayedReviews = filteredReviews.slice(0, visibleCount);
    const hasMore = visibleCount < filteredReviews.length;

    const filterChips = [
        { key: 'all', label: `Tất cả (${reviews.length})` },
        { key: '5', label: `5 Sao (${distribution.counts[5]})` },
        { key: '4', label: `4 Sao (${distribution.counts[4]})` },
        { key: '3', label: `3 Sao (${distribution.counts[3]})` },
        { key: '2', label: `2 Sao (${distribution.counts[2]})` },
        { key: '1', label: `1 Sao (${distribution.counts[1]})` },
        { key: 'with_comment', label: `Có bình luận (${distribution.withComment})` },
    ];

    const handleFormSubmit = async (e) => {
        const succeeded = await onSubmitReview(e);
        if (succeeded) {
            setShowComposer(false);
        }
    };

    const filledAvgStars = Math.round(Number(averageRating) || 0);

    return (
        <section
            id="food-reviews"
            className="mt-8 bg-surface-container-lowest rounded-2xl p-6 md:p-8 shadow-sm border border-outline-variant/40"
        >
            {/* Header row */}
            <div className="flex flex-wrap items-center justify-between gap-4 mb-6">
                <div>
                    <h3 className="font-headline-md text-[20px] md:text-[22px] text-on-surface font-bold uppercase tracking-tight">
                        Đánh giá món ăn
                    </h3>
                    <p className="text-sm text-on-surface-variant mt-0.5">
                        Nhận xét thực tế từ khách hàng đã đặt món {food.name}
                    </p>
                </div>

                <div className="flex items-center gap-3">
                    <select
                        value={sortBy}
                        onChange={(e) => setSortBy(e.target.value)}
                        aria-label="Sắp xếp đánh giá"
                        className="h-9 px-3 rounded-lg border border-outline-variant/60 bg-surface-container-lowest text-sm font-medium text-on-surface outline-none focus:border-primary"
                    >
                        <option value="newest">Mới nhất</option>
                        <option value="highest">Điểm cao nhất</option>
                        <option value="lowest">Điểm thấp nhất</option>
                    </select>
                    <Button
                        type="button"
                        size="sm"
                        variant={showComposer ? 'secondary' : 'primary'}
                        onClick={() => setShowComposer((prev) => !prev)}
                    >
                        <span className="material-symbols-outlined text-[18px] mr-1">rate_review</span>
                        {showComposer ? 'Đóng biểu mẫu' : 'Viết đánh giá'}
                    </Button>
                </div>
            </div>

            {/* Shopee / Tiki Overview + Filter Panel */}
            <div className="rounded-xl bg-[#FFF8F5] border border-primary/15 p-5 md:p-6 mb-6 grid grid-cols-1 lg:grid-cols-12 gap-6 items-center">
                {/* Score Summary */}
                <div className="lg:col-span-3 flex flex-col items-start lg:items-center lg:border-r lg:border-primary/15 lg:pr-6">
                    <div className="flex items-baseline gap-1 text-primary">
                        <span className="text-[36px] md:text-[42px] font-extrabold leading-none">
                            {reviews.length > 0 ? averageRating : '0.0'}
                        </span>
                        <span className="text-base font-semibold text-primary/80">trên 5</span>
                    </div>
                    <div className="mt-2">
                        <StarRow count={reviews.length > 0 ? filledAvgStars : 0} sizeClass="text-[20px]" />
                    </div>
                    <p className="text-xs text-on-surface-variant mt-1.5 font-medium">
                        {reviews.length} đánh giá đã xác thực
                    </p>
                </div>

                {/* Star Distribution Bars */}
                <div className="lg:col-span-4 space-y-1.5">
                    {[5, 4, 3, 2, 1].map((star) => {
                        const count = distribution.counts[star];
                        const pct = reviews.length > 0 ? Math.round((count / reviews.length) * 100) : 0;
                        return (
                            <button
                                key={star}
                                type="button"
                                onClick={() => {
                                    setStarFilter(String(star));
                                    setVisibleCount(5);
                                }}
                                className="w-full flex items-center gap-2.5 text-xs group"
                            >
                                <span className="w-9 text-left font-medium text-on-surface-variant group-hover:text-primary flex items-center gap-0.5">
                                    {star}
                                    <span
                                        className="material-symbols-outlined text-[13px] text-[#f59e0b]"
                                        style={{ fontVariationSettings: "'FILL' 1" }}
                                    >
                                        star
                                    </span>
                                </span>
                                <div className="flex-1 h-2 bg-outline-variant/25 rounded-full overflow-hidden">
                                    <div
                                        className="h-full bg-[#f59e0b] rounded-full transition-all duration-300"
                                        style={{ width: `${pct}%` }}
                                    />
                                </div>
                                <span className="w-8 text-right text-on-surface-variant tabular-nums">{count}</span>
                            </button>
                        );
                    })}
                </div>

                {/* Filter Pills */}
                <div className="lg:col-span-5 flex flex-wrap gap-2">
                    {filterChips.map((chip) => {
                        const active = starFilter === chip.key;
                        return (
                            <button
                                key={chip.key}
                                type="button"
                                onClick={() => {
                                    setStarFilter(chip.key);
                                    setVisibleCount(5);
                                }}
                                className={`px-3.5 py-1.5 rounded-lg text-xs md:text-sm font-medium border transition-colors ${
                                    active
                                        ? 'bg-primary text-white border-primary shadow-sm'
                                        : 'bg-white text-on-surface border-outline-variant/50 hover:border-primary hover:text-primary'
                                }`}
                            >
                                {chip.label}
                            </button>
                        );
                    })}
                </div>
            </div>

            {/* Expandable Review Composer */}
            {showComposer && (
                <form
                    onSubmit={handleFormSubmit}
                    className="mb-6 p-5 rounded-xl bg-surface-container-low/70 border border-outline-variant/40"
                >
                    <div className="flex flex-wrap items-center justify-between gap-2 mb-3">
                        <span className="font-bold text-sm text-on-surface">
                            Chất lượng món ăn của bạn thế nào?
                        </span>
                        <div className="flex items-center gap-2">
                            <div className="flex items-center gap-1">
                                {[1, 2, 3, 4, 5].map((star) => (
                                    <button
                                        key={star}
                                        type="button"
                                        onClick={() => setRating(star)}
                                        className="p-0.5 leading-none"
                                        aria-label={`Chọn ${star} sao`}
                                    >
                                        <span
                                            className={`material-symbols-outlined text-[26px] ${
                                                star <= rating ? 'text-[#f59e0b]' : 'text-outline-variant'
                                            }`}
                                            style={{ fontVariationSettings: star <= rating ? "'FILL' 1" : "'FILL' 0" }}
                                        >
                                            star
                                        </span>
                                    </button>
                                ))}
                            </div>
                            <span className="text-xs font-semibold text-primary">
                                {STAR_LABELS[rating]}
                            </span>
                        </div>
                    </div>

                    <textarea
                        rows={3}
                        value={comment}
                        onChange={(e) => setComment(e.target.value)}
                        className="w-full rounded-xl border border-outline-variant bg-surface-container-lowest p-3 text-sm outline-none focus:border-primary"
                        placeholder="Chia sẻ hương vị, phần ăn, đóng gói... (chỉ dành cho khách đã mua món này)"
                        required
                    />

                    <div className="flex justify-end gap-2 mt-3">
                        <Button
                            type="button"
                            size="sm"
                            variant="secondary"
                            onClick={() => setShowComposer(false)}
                        >
                            Hủy
                        </Button>
                        <Button type="submit" size="sm">
                            Gửi đánh giá
                        </Button>
                    </div>
                </form>
            )}

            {/* Vertical Review Feed */}
            {displayedReviews.length > 0 ? (
                <div className="divide-y divide-outline-variant/30">
                    {displayedReviews.map((rv, idx) => (
                        <article key={rv.id || idx} className="py-5 first:pt-2 last:pb-1 flex gap-3.5 md:gap-4">
                            <div className="w-10 h-10 md:w-11 md:h-11 rounded-full bg-surface-variant flex items-center justify-center font-bold text-on-surface-variant overflow-hidden shrink-0">
                                <ReviewAvatar avatar={rv.user?.avatar} name={rv.user?.name} url={url} />
                            </div>

                            <div className="min-w-0 flex-1">
                                <div className="flex flex-wrap items-center gap-2">
                                    <h4 className="font-semibold text-sm text-on-surface">
                                        {rv.user?.name || 'Khách hàng'}
                                    </h4>
                                    <span className="inline-flex items-center gap-1 text-[11px] font-medium text-emerald-700 bg-emerald-50 border border-emerald-200 px-2 py-0.5 rounded-full">
                                        <span
                                            className="material-symbols-outlined text-[13px]"
                                            style={{ fontVariationSettings: "'FILL' 1" }}
                                        >
                                            verified
                                        </span>
                                        Đã mua món
                                    </span>
                                </div>

                                <div className="flex flex-wrap items-center gap-2 mt-1">
                                    <StarRow count={Number(rv.rating) || 0} sizeClass="text-[15px]" />
                                    {rv.createdAt && (
                                        <span className="text-xs text-on-surface-variant">
                                            {formatReviewDate(rv.createdAt)}
                                        </span>
                                    )}
                                </div>

                                <p className="text-xs text-on-surface-variant/80 mt-1">
                                    Món đã đặt: {food.name}
                                    {food.category ? ` · Phân loại: ${food.category}` : ''}
                                </p>

                                <p className="text-sm text-on-surface mt-2.5 leading-relaxed whitespace-pre-line">
                                    {rv.comment}
                                </p>
                            </div>
                        </article>
                    ))}
                </div>
            ) : (
                <div className="py-10 text-center bg-surface-container-low/40 rounded-xl border border-dashed border-outline-variant/40">
                    <span className="material-symbols-outlined text-[36px] text-on-surface-variant/50">
                        reviews
                    </span>
                    <p className="text-on-surface-variant text-sm mt-2">
                        {reviews.length === 0
                            ? 'Chưa có đánh giá nào cho món này. Hãy là người đầu tiên chia sẻ cảm nhận!'
                            : 'Không có đánh giá nào phù hợp với bộ lọc đã chọn.'}
                    </p>
                    {reviews.length > 0 && starFilter !== 'all' && (
                        <button
                            type="button"
                            onClick={() => setStarFilter('all')}
                            className="mt-3 text-xs font-bold text-primary hover:underline"
                        >
                            Xem tất cả {reviews.length} đánh giá
                        </button>
                    )}
                </div>
            )}

            {hasMore && (
                <div className="mt-5 pt-4 border-t border-outline-variant/30 flex justify-center">
                    <Button
                        type="button"
                        variant="secondary"
                        size="sm"
                        onClick={() => setVisibleCount((prev) => prev + 5)}
                    >
                        Xem thêm đánh giá ({filteredReviews.length - visibleCount} còn lại)
                    </Button>
                </div>
            )}
        </section>
    );
};

export default FoodReviewsSection;
