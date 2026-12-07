import React from "react";
import EmptyState from "./EmptyState";
import Button from "./Button";

const DataTable = ({
  columns,
  data = [],
  loading = false,
  emptyTitle = "Không có dữ liệu",
  emptyDescription = "",
  page = 1,
  totalPages = 1,
  onPageChange = null,
  rowKey = (row, idx) => row.id ?? idx,
}) => {
  if (loading) {
    return (
      <div className="tm-card" style={{ padding: 24, textAlign: "center", color: "var(--tm-text-muted)" }}>
        Đang tải dữ liệu...
      </div>
    );
  }

  if (!data || data.length === 0) {
    return <EmptyState title={emptyTitle} description={emptyDescription} />;
  }

  return (
    <div className="tm-card" style={{ overflow: "hidden" }}>
      <div style={{ overflowX: "auto" }}>
        <table style={{ width: "100%", borderCollapse: "collapse", fontSize: 14 }}>
          <thead>
            <tr style={{ background: "var(--tm-surface-low)", borderBottom: "1px solid var(--tm-border-subtle)" }}>
              {columns.map((col) => (
                <th
                  key={col.key}
                  style={{
                    padding: "12px 16px",
                    textAlign: col.align || "left",
                    fontSize: 12,
                    fontWeight: 700,
                    color: "var(--tm-text-muted)",
                    textTransform: "uppercase",
                    letterSpacing: "0.03em",
                    whiteSpace: "nowrap",
                  }}
                >
                  {col.label}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {data.map((row, idx) => (
              <tr
                key={rowKey(row, idx)}
                style={{ borderBottom: "1px solid var(--tm-border-subtle)" }}
              >
                {columns.map((col) => (
                  <td
                    key={col.key}
                    style={{
                      padding: "14px 16px",
                      textAlign: col.align || "left",
                      color: "var(--tm-text)",
                      verticalAlign: "middle",
                    }}
                  >
                    {col.render ? col.render(row) : row[col.key]}
                  </td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {totalPages > 1 && onPageChange && (
        <div
          style={{
            display: "flex",
            justifyContent: "space-between",
            alignItems: "center",
            padding: "12px 16px",
            background: "var(--tm-surface)",
          }}
        >
          <span style={{ fontSize: 13, color: "var(--tm-text-muted)" }}>
            Trang <strong>{page}</strong> / {totalPages}
          </span>
          <div style={{ display: "flex", gap: 8 }}>
            <Button size="sm" variant="outline" disabled={page <= 1} onClick={() => onPageChange(page - 1)}>
              Trước
            </Button>
            <Button size="sm" variant="outline" disabled={page >= totalPages} onClick={() => onPageChange(page + 1)}>
              Sau
            </Button>
          </div>
        </div>
      )}
    </div>
  );
};

export default DataTable;
