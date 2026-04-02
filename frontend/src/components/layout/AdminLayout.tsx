import React from "react";

export type PageKey =
  | "dashboard"
  | "shareholders"
  | "meetings"
  | "checkin"
  | "voting"
  | "audit"
  | "settings";

type Props = {
  page: PageKey;
  onChangePage: (page: PageKey) => void;
  title: string;
  subtitle: string;
  children: React.ReactNode;
};

const menuItems: { key: PageKey; label: string; hint: string }[] = [
  { key: "dashboard", label: "Tong Quan", hint: "KPI + Quorum + Live" },
  { key: "shareholders", label: "Co Dong", hint: "Snapshot + Co phan" },
  { key: "meetings", label: "Phien Hop", hint: "DHCD + Tai lieu + NQ" },
  { key: "checkin", label: "Check-in QR", hint: "QR one-time + xac thuc" },
  { key: "voting", label: "Bieu Quyet", hint: "Single / Multiple / Weighted" },
  { key: "audit", label: "Nhat Ky Kiem Toan", hint: "Audit + Replay block" },
  { key: "settings", label: "Cai Dat", hint: "JWT + Email + Backup" },
];

export function AdminLayout({ page, onChangePage, title, subtitle, children }: Props) {
  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="brand">
          <div className="brand-logo">S</div>
          <div>
            <div className="brand-title">SIS ERP</div>
            <div className="brand-sub">Quan Ly Co Dong</div>
          </div>
        </div>

        <div className="sidebar-menu">
          {menuItems.map((item) => (
            <button
              key={item.key}
              className={`menu-item ${page === item.key ? "active" : ""}`}
              onClick={() => onChangePage(item.key)}
            >
              <div className="menu-text-wrap">
                <span className="menu-label">{item.label}</span>
                <span className="menu-hint">{item.hint}</span>
              </div>
            </button>
          ))}
        </div>

        <div className="sidebar-footer">
          <div>SIS ERP v2.0</div>
          <div>QR + Voting + Audit + Realtime</div>
        </div>
      </aside>

      <main className="main-shell">
        <header className="topbar">
          <div>
            <div className="page-path">{title}</div>
            <h1 className="page-title">{title}</h1>
            <div className="page-subtitle">{subtitle}</div>
          </div>

          <div className="topbar-actions">
            <button className="ghost-btn">Realtime</button>
            <button className="ghost-btn">Export</button>
            <div className="admin-badge">
              <div className="avatar">A</div>
              <span>Admin</span>
            </div>
          </div>
        </header>

        <div className="page-enter">{children}</div>
      </main>
    </div>
  );
}
