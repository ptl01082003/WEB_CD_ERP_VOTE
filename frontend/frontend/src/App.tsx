import React, { useMemo, useState } from "react";
import "./styles/modern-admin.css";

type PageKey =
  | "dashboard"
  | "shareholders"
  | "meetings"
  | "checkin"
  | "voting"
  | "audit"
  | "settings";

type Shareholder = {
  id: number;
  code: string;
  name: string;
  mst: string;
  shares: number;
  ratio: number;
  status: "ACTIVE" | "INACTIVE" | "PENDING";
  proxy?: string;
  checkedIn?: boolean;
};

type Resolution = {
  id: string;
  code: string;
  title: string;
  category: string;
  voteType: "single" | "multiple" | "weighted";
  threshold: number;
  status: "OPEN" | "CLOSED";
  agree: number;
  disagree: number;
  abstain: number;
};

type Meeting = {
  id: string;
  title: string;
  code: string;
  date: string;
  status: "DRAFT" | "OPEN" | "CLOSED";
  quorum: number;
};

type AuditLog = {
  time: string;
  action: string;
  detail: string;
  ip: string;
};

const shareholdersSeed: Shareholder[] = [
  { id: 1, code: "CD0001", name: "Nguyen Van An", mst: "0101234567", shares: 1250000, ratio: 12.5, status: "ACTIVE", checkedIn: true },
  { id: 2, code: "CD0002", name: "Tran Thi Binh", mst: "0107654321", shares: 920000, ratio: 9.2, status: "ACTIVE", proxy: "Uy quyen hop le", checkedIn: true },
  { id: 3, code: "CD0003", name: "Le Minh Khang", mst: "0108889999", shares: 650000, ratio: 6.5, status: "PENDING", checkedIn: false },
  { id: 4, code: "CD0004", name: "Pham Gia Huy", mst: "0107771111", shares: 300000, ratio: 3.0, status: "INACTIVE", checkedIn: false },
  { id: 5, code: "CD0005", name: "Cong ty Dau tu ABC", mst: "0312345678", shares: 2210000, ratio: 22.1, status: "ACTIVE", checkedIn: true },
];

const meetingSeed: Meeting[] = [
  { id: "M1", title: "Dai hoi dong co dong thuong nien 2026", code: "DHCD-2026", date: "2026-04-20 08:30", status: "OPEN", quorum: 72.4 },
  { id: "M2", title: "Hop HDQT quy 2", code: "HDQT-Q2", date: "2026-06-15 09:00", status: "DRAFT", quorum: 0 },
];

const resolutionSeed: Resolution[] = [
  {
    id: "R1",
    code: "NQ-01",
    title: "Thong qua bao cao nam va bao cao tai chinh da kiem toan",
    category: "Bao cao nam",
    voteType: "single",
    threshold: 51,
    status: "OPEN",
    agree: 68,
    disagree: 22,
    abstain: 10,
  },
  {
    id: "R2",
    code: "NQ-02",
    title: "Phan phoi loi nhuan va co tuc 15 phan tram tien mat",
    category: "Tai chinh",
    voteType: "weighted",
    threshold: 51,
    status: "OPEN",
    agree: 74,
    disagree: 16,
    abstain: 10,
  },
  {
    id: "R3",
    code: "NQ-03",
    title: "Bau bo sung thanh vien HDQT",
    category: "Nhan su",
    voteType: "multiple",
    threshold: 51,
    status: "OPEN",
    agree: 61,
    disagree: 17,
    abstain: 22,
  },
  {
    id: "R4",
    code: "NQ-04",
    title: "Phat hanh co phieu va tang von dieu le",
    category: "Co phan",
    voteType: "weighted",
    threshold: 65,
    status: "CLOSED",
    agree: 63,
    disagree: 27,
    abstain: 10,
  },
];

const auditSeed: AuditLog[] = [
  { time: "09:00:18", action: "CHECKIN_APPROVED", detail: "CD0001 duoc xac thuc tai kiosk-02", ip: "10.0.0.21" },
  { time: "09:02:44", action: "QR_REPLAY_BLOCKED", detail: "TICKET-00021 bi scan lap, da chan", ip: "10.0.0.31" },
  { time: "09:05:11", action: "VOTE_CAST", detail: "CD0002 vote NQ-02 voi 920000 quyen bieu quyet", ip: "10.0.0.45" },
  { time: "09:07:50", action: "RESOLUTION_OPENED", detail: "Admin mo NQ-03", ip: "10.0.0.10" },
];

function formatNumber(value: number) {
  return new Intl.NumberFormat("vi-VN").format(value);
}

function percentClass(value: number, threshold: number) {
  return value >= threshold ? "success" : "danger";
}

function StatusPill({ children, tone = "neutral" }: { children: React.ReactNode; tone?: "success" | "warning" | "danger" | "info" | "neutral" }) {
  return <span className={`status-pill ${tone}`}>{children}</span>;
}

function Sidebar({ page, onChange }: { page: PageKey; onChange: (next: PageKey) => void }) {
  const items: { key: PageKey; label: string }[] = [
    { key: "dashboard", label: "Tong Quan" },
    { key: "shareholders", label: "Co Dong" },
    { key: "meetings", label: "Phien Hop" },
    { key: "checkin", label: "Check-in QR" },
    { key: "voting", label: "Bieu Quyet" },
    { key: "audit", label: "Nhat Ky Kiem Toan" },
    { key: "settings", label: "Cai Dat" },
  ];

  return (
    <aside className="sidebar">
      <div className="brand">
        <div className="brand-logo">S</div>
        <div>
          <div className="brand-title">SIS ERP</div>
          <div className="brand-sub">Quan Ly Co Dong</div>
        </div>
      </div>

      <div className="sidebar-menu">
        {items.map((item) => (
          <button
            key={item.key}
            className={`menu-item ${page === item.key ? "active" : ""}`}
            onClick={() => onChange(item.key)}
          >
            <span>{item.label}</span>
          </button>
        ))}
      </div>

      <div className="sidebar-footer">
        <div>SIS ERP v2.0</div>
        <div>Voting + QR + Audit</div>
      </div>
    </aside>
  );
}

function Topbar({ title, subtitle }: { title: string; subtitle: string }) {
  return (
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
  );
}

function DashboardPage() {
  const totals = useMemo(() => {
    const active = shareholdersSeed.filter((x) => x.status === "ACTIVE").length;
    const pending = shareholdersSeed.filter((x) => x.status === "PENDING").length;
    const shares = shareholdersSeed.reduce((sum, x) => sum + x.shares, 0);
    const checkins = shareholdersSeed.filter((x) => x.checkedIn).length;
    return { active, pending, shares, checkins };
  }, []);

  return (
    <div className="content-stack">
      <div className="stats-grid">
        <div className="stat-card rise">
          <div className="stat-label">Tong co dong</div>
          <div className="stat-value">{shareholdersSeed.length}</div>
          <div className="stat-meta">{totals.active} dang hoat dong</div>
        </div>
        <div className="stat-card rise delay-1">
          <div className="stat-label">Tong co phan</div>
          <div className="stat-value">{formatNumber(totals.shares)}</div>
          <div className="stat-meta">Tinh theo snapshot cuoc hop</div>
        </div>
        <div className="stat-card rise delay-2">
          <div className="stat-label">Phien dang dien ra</div>
          <div className="stat-value">1</div>
          <div className="stat-meta">{meetingSeed[0].code}</div>
        </div>
        <div className="stat-card rise delay-3">
          <div className="stat-label">Check-in hom nay</div>
          <div className="stat-value">{totals.checkins}</div>
          <div className="stat-meta">Co dong da tham du</div>
        </div>
      </div>

      <div className="grid-2">
        <section className="panel glass">
          <div className="panel-head">
            <div>
              <h3>Phan loai co dong</h3>
              <p>Trang thai van hanh va xac thuc</p>
            </div>
          </div>
          <div className="mini-stats">
            <div className="mini-stat">
              <div className="mini-value success">{totals.active}</div>
              <div className="mini-label">Hoat dong</div>
            </div>
            <div className="mini-stat">
              <div className="mini-value warning">{totals.pending}</div>
              <div className="mini-label">Cho xet duyet</div>
            </div>
            <div className="mini-stat">
              <div className="mini-value danger">{shareholdersSeed.length - totals.active - totals.pending}</div>
              <div className="mini-label">Khong hoat dong</div>
            </div>
          </div>
        </section>

        <section className="panel glass">
          <div className="panel-head">
            <div>
              <h3>Hoat dong gan day</h3>
              <p>Dong bo realtime cho check-in va bieu quyet</p>
            </div>
          </div>
          <div className="activity-list">
            {auditSeed.slice(0, 4).map((log) => (
              <div className="activity-item" key={log.time + log.action}>
                <div className="activity-dot" />
                <div>
                  <div className="activity-title">{log.action}</div>
                  <div className="activity-sub">{log.detail}</div>
                </div>
                <div className="activity-time">{log.time}</div>
              </div>
            ))}
          </div>
        </section>
      </div>

      <section className="panel glass">
        <div className="panel-head">
          <div>
            <h3>Tinh hinh nghi quyet</h3>
            <p>Single / multiple / weighted vote va threshold</p>
          </div>
          <button className="primary-btn">Mo dashboard live</button>
        </div>

        <div className="resolution-grid">
          {resolutionSeed.map((item) => {
            const passed = item.agree >= item.threshold;
            return (
              <div className="resolution-card hover-lift" key={item.id}>
                <div className="resolution-top">
                  <div>
                    <div className="resolution-code">{item.code}</div>
                    <div className="resolution-title">{item.title}</div>
                  </div>
                  <div className="resolution-tags">
                    <StatusPill tone={item.status === "OPEN" ? "success" : "warning"}>
                      {item.status === "OPEN" ? "Dang mo" : "Da dong"}
                    </StatusPill>
                    <StatusPill tone={passed ? "success" : "danger"}>
                      {passed ? "Dat nguong" : "Chua dat"}
                    </StatusPill>
                  </div>
                </div>

                <div className="resolution-meta">
                  <span>{item.category}</span>
                  <span>{item.voteType}</span>
                  <span>Nguong {item.threshold}%</span>
                </div>

                <div className="progress-wrap">
                  <div className="progress-head">
                    <span>Tan thanh {item.agree}%</span>
                    <span className={percentClass(item.agree, item.threshold)}>Muc tieu {item.threshold}%</span>
                  </div>
                  <div className="progress-track">
                    <div className="progress-fill" style={{ width: `${item.agree}%` }} />
                  </div>
                </div>

                <div className="vote-breakdown">
                  <div>Khong tan thanh: {item.disagree}%</div>
                  <div>Trang: {item.abstain}%</div>
                </div>
              </div>
            );
          })}
        </div>
      </section>
    </div>
  );
}

function ShareholdersPage() {
  const [query, setQuery] = useState("");
  const [filter, setFilter] = useState("ALL");

  const rows = shareholdersSeed.filter((item) => {
    const matchQuery =
      item.name.toLowerCase().includes(query.toLowerCase()) ||
      item.code.toLowerCase().includes(query.toLowerCase()) ||
      item.mst.toLowerCase().includes(query.toLowerCase());

    const matchFilter = filter === "ALL" ? true : item.status === filter;
    return matchQuery && matchFilter;
  });

  return (
    <div className="content-stack">
      <section className="panel glass">
        <div className="panel-head">
          <div>
            <h3>Danh sach co dong</h3>
            <p>Quan ly snapshot, ma so thue, co phan, uy quyen, trang thai</p>
          </div>
          <div className="toolbar">
            <button className="ghost-btn">Import VSD</button>
            <button className="ghost-btn">Xuat Excel</button>
            <button className="primary-btn">Them co dong</button>
          </div>
        </div>

        <div className="filters">
          <input
            className="text-input"
            placeholder="Tim theo ten, ma co dong, MST..."
            value={query}
            onChange={(e) => setQuery(e.target.value)}
          />
          <select className="select-input" value={filter} onChange={(e) => setFilter(e.target.value)}>
            <option value="ALL">Tat ca trang thai</option>
            <option value="ACTIVE">Hoat dong</option>
            <option value="PENDING">Cho xet duyet</option>
            <option value="INACTIVE">Khong hoat dong</option>
          </select>
        </div>

        <div className="table-wrap">
          <table className="data-table">
            <thead>
              <tr>
                <th>Co dong</th>
                <th>MST</th>
                <th>Co phan</th>
                <th>Ty le</th>
                <th>Uy quyen</th>
                <th>Trang thai</th>
                <th>Check-in</th>
              </tr>
            </thead>
            <tbody>
              {rows.map((item) => (
                <tr key={item.id}>
                  <td>
                    <div className="cell-title">{item.name}</div>
                    <div className="cell-sub">{item.code}</div>
                  </td>
                  <td>{item.mst}</td>
                  <td>{formatNumber(item.shares)}</td>
                  <td>{item.ratio}%</td>
                  <td>{item.proxy || "-"}</td>
                  <td>
                    <StatusPill tone={item.status === "ACTIVE" ? "success" : item.status === "PENDING" ? "warning" : "danger"}>
                      {item.status}
                    </StatusPill>
                  </td>
                  <td>
                    {item.checkedIn ? <StatusPill tone="success">Da tham du</StatusPill> : <StatusPill tone="neutral">Chua tham du</StatusPill>}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>

          {rows.length === 0 && <div className="empty-state">Khong tim thay co dong nao</div>}
        </div>
      </section>
    </div>
  );
}

function MeetingsPage() {
  return (
    <div className="content-stack">
      <section className="panel glass">
        <div className="panel-head">
          <div>
            <h3>Danh sach phien hop</h3>
            <p>DHCD, HDQT, mo dong nghi quyet, quorum va tai lieu hop</p>
          </div>
          <div className="toolbar">
            <button className="ghost-btn">Upload tai lieu</button>
            <button className="primary-btn">Tao phien hop</button>
          </div>
        </div>

        <div className="meeting-grid">
          {meetingSeed.map((meeting) => (
            <div className="meeting-card hover-lift" key={meeting.id}>
              <div className="meeting-card-top">
                <div>
                  <div className="meeting-title">{meeting.title}</div>
                  <div className="meeting-code">{meeting.code}</div>
                </div>
                <StatusPill tone={meeting.status === "OPEN" ? "success" : meeting.status === "DRAFT" ? "warning" : "neutral"}>
                  {meeting.status}
                </StatusPill>
              </div>

              <div className="meeting-details">
                <div><span>Ngay hop</span><strong>{meeting.date}</strong></div>
                <div><span>Quorum</span><strong>{meeting.quorum}%</strong></div>
                <div><span>Snapshot</span><strong>Da khoa</strong></div>
                <div><span>QR</span><strong>One-time</strong></div>
              </div>

              <div className="meeting-actions">
                <button className="ghost-btn">Chi tiet</button>
                <button className="primary-btn">Quan ly nghi quyet</button>
              </div>
            </div>
          ))}
        </div>
      </section>
    </div>
  );
}

function CheckinPage() {
  const [qr, setQr] = useState('{"token":"abc","hash":"xyz","shareholderId":1,"meetingId":"M1","mst":"0101234567"}');

  return (
    <div className="content-stack">
      <div className="grid-2">
        <section className="panel glass">
          <div className="panel-head">
            <div>
              <h3>Check-in QR Code</h3>
              <p>Xac thuc co dong bang QR one-time va mo quyen vote</p>
            </div>
          </div>

          <div className="scanner-box pulse-soft">
            <div className="scanner-title">Nhap du lieu QR code</div>
            <div className="scanner-sub">QR chua token cong khai + hash xac thuc + meeting code</div>
          </div>

          <div className="form-grid">
            <div>
              <label className="field-label">Phien hop</label>
              <select className="select-input">
                <option>DHCD-2026</option>
                <option>HDQT-Q2</option>
              </select>
            </div>
            <div>
              <label className="field-label">Trang thai scan</label>
              <input className="text-input" value="Ready" readOnly />
            </div>
          </div>

          <div>
            <label className="field-label">Du lieu QR</label>
            <textarea className="textarea-input" rows={6} value={qr} onChange={(e) => setQr(e.target.value)} />
          </div>

          <div className="toolbar">
            <button className="primary-btn">Xac thuc check-in</button>
            <button className="ghost-btn">Mo quyen vote</button>
            <button className="ghost-btn">Chan QR lap</button>
          </div>
        </section>

        <section className="panel glass">
          <div className="panel-head">
            <div>
              <h3>Ket qua xac thuc</h3>
          <p>{"State machine: NEW -> CHECKED_IN -> APPROVED_FOR_VOTE -> VOTED"}</p>
            </div>
          </div>

          <div className="kv-card">
            <div><span>Ma co dong</span><strong>CD0001</strong></div>
            <div><span>Ho ten</span><strong>Nguyen Van An</strong></div>
            <div><span>Co phan</span><strong>1,250,000</strong></div>
            <div><span>Uy quyen</span><strong>Khong</strong></div>
            <div><span>Trang thai</span><strong>Cho xac thuc</strong></div>
            <div><span>Quorum cong them</span><strong>+12.5%</strong></div>
          </div>

          <div className="alert-box">
            Bat buoc backend: unique ticket, log IP/device, chan replay, chi cho vote khi ticket da duoc admin approve.
          </div>
        </section>
      </div>
    </div>
  );
}

function VotingPage() {
  const [selectedMeeting, setSelectedMeeting] = useState("DHCD-2026");
  const [shareholderCode, setShareholderCode] = useState("CD0001");

  return (
    <div className="content-stack">
      <section className="panel glass">
        <div className="panel-head">
          <div>
            <h3>Bieu quyet co dong</h3>
            <p>Ho tro single choice, multiple choice, weighted vote, threshold 51% / 65%</p>
          </div>
          <div className="toolbar">
            <button className="ghost-btn">Mo tat ca nghi quyet</button>
            <button className="primary-btn">Dong bo realtime</button>
          </div>
        </div>

        <div className="filters">
          <select className="select-input" value={selectedMeeting} onChange={(e) => setSelectedMeeting(e.target.value)}>
            <option>DHCD-2026</option>
            <option>HDQT-Q2</option>
          </select>
          <input className="text-input" placeholder="Nhap ma co dong" value={shareholderCode} onChange={(e) => setShareholderCode(e.target.value)} />
        </div>

        <div className="vote-layout">
          {resolutionSeed.map((item) => (
            <div className="vote-card hover-lift" key={item.id}>
              <div className="vote-card-head">
                <div>
                  <div className="resolution-code">{item.code}</div>
                  <div className="resolution-title">{item.title}</div>
                </div>
                <StatusPill tone={item.status === "OPEN" ? "success" : "warning"}>{item.status}</StatusPill>
              </div>

              <div className="vote-card-meta">
                <span>{item.voteType}</span>
                <span>{item.category}</span>
                <span>Nguong {item.threshold}%</span>
              </div>

              {item.voteType === "single" && (
                <div className="choice-grid">
                  <button className="choice-btn active">Tan thanh</button>
                  <button className="choice-btn">Khong tan thanh</button>
                  <button className="choice-btn">Khong y kien</button>
                </div>
              )}

              {item.voteType === "multiple" && (
                <div className="check-list">
                  <label><input type="checkbox" /> Ung vien 01 - Nguyen Van A</label>
                  <label><input type="checkbox" /> Ung vien 02 - Tran Thi B</label>
                  <label><input type="checkbox" /> Ung vien 03 - Le Van C</label>
                </div>
              )}

              {item.voteType === "weighted" && (
                <div className="weighted-box">
                  <div className="weighted-row"><span>Quyen bieu quyet</span><strong>1,250,000</strong></div>
                  <div className="weighted-row"><span>Phuong thuc</span><strong>Tinh theo co phan</strong></div>
                </div>
              )}

              <div className="progress-wrap">
                <div className="progress-head">
                  <span>Tan thanh {item.agree}%</span>
                  <span className={percentClass(item.agree, item.threshold)}>Nguong {item.threshold}%</span>
                </div>
                <div className="progress-track">
                  <div className="progress-fill alt" style={{ width: `${item.agree}%` }} />
                </div>
              </div>

              <div className="meeting-actions">
                <button className="ghost-btn">Luu tam</button>
                <button className="primary-btn">Bo phieu</button>
              </div>
            </div>
          ))}
        </div>
      </section>
    </div>
  );
}

function AuditPage() {
  return (
    <div className="content-stack">
      <section className="panel glass">
        <div className="panel-head">
          <div>
            <h3>Nhat ky kiem toan</h3>
            <p>Luu log check-in, vote, mo nghi quyet, replay block, export va thao tac admin</p>
          </div>
          <div className="toolbar">
            <select className="select-input">
              <option>Tat ca hanh dong</option>
              <option>CHECKIN_APPROVED</option>
              <option>VOTE_CAST</option>
              <option>QR_REPLAY_BLOCKED</option>
            </select>
            <button className="ghost-btn">Xuat log</button>
          </div>
        </div>

        <div className="table-wrap">
          <table className="data-table">
            <thead>
              <tr>
                <th>Thoi gian</th>
                <th>Hanh dong</th>
                <th>Chi tiet</th>
                <th>IP</th>
              </tr>
            </thead>
            <tbody>
              {auditSeed.map((log) => (
                <tr key={log.time + log.action}>
                  <td>{log.time}</td>
                  <td><span className="cell-title">{log.action}</span></td>
                  <td>{log.detail}</td>
                  <td>{log.ip}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <div className="alert-box">
          Bat buoc backend phai co AuditLogs, unique constraint chong double vote, snapshot VSD freeze truoc gio hop, va file uy quyen neu co.
        </div>
      </section>
    </div>
  );
}

function SettingsPage() {
  return (
    <div className="content-stack">
      <div className="settings-grid">
        <div className="setting-card hover-lift">
          <div className="setting-title">Thong tin cong ty</div>
          <div className="setting-sub">Cap nhat ten, dia chi, MST, logo, slogan</div>
        </div>
        <div className="setting-card hover-lift">
          <div className="setting-title">Bao mat va phan quyen</div>
          <div className="setting-sub">JWT, HTTPS, RBAC, staff check-in, auditor</div>
        </div>
        <div className="setting-card hover-lift">
          <div className="setting-title">Thong bao</div>
          <div className="setting-sub">Email/SMS gui QR, log trang thai gui</div>
        </div>
        <div className="setting-card hover-lift">
          <div className="setting-title">Sao luu du lieu</div>
          <div className="setting-sub">Backup, restore, export ket qua hop</div>
        </div>
        <div className="setting-card hover-lift">
          <div className="setting-title">Tai lieu va bieu mau</div>
          <div className="setting-sub">Bao cao, bien ban, nghi quyet, phu luc</div>
        </div>
        <div className="setting-card hover-lift">
          <div className="setting-title">Van hanh realtime</div>
          <div className="setting-sub">SignalR/WebSocket, cache, aggregate, delta event</div>
        </div>
      </div>
    </div>
  );
}

export default function App() {
  const [page, setPage] = useState<PageKey>("dashboard");

  const pageMeta = {
    dashboard: {
      title: "Tong Quan",
      subtitle: "Tong quan he thong co dong, quorum, nghi quyet va hoat dong realtime",
    },
    shareholders: {
      title: "Co Dong",
      subtitle: "Danh sach co dong, ma so thue, co phan, snapshot, uy quyen",
    },
    meetings: {
      title: "Phien Hop",
      subtitle: "Quan ly DHCD, nghi quyet, tai lieu hop va nguong thong qua",
    },
    checkin: {
      title: "Check-in QR",
      subtitle: "Xac thuc tham du bang QR one-time va mo quyen vote",
    },
    voting: {
      title: "Bieu Quyet",
      subtitle: "Bo phieu single/multiple/weighted va cap nhat realtime",
    },
    audit: {
      title: "Nhat Ky Kiem Toan",
      subtitle: "Theo doi toan bo check-in, vote, khoa mo va canh bao replay",
    },
    settings: {
      title: "Cai Dat",
      subtitle: "Bao mat, phan quyen, thong bao, backup va van hanh",
    },
  }[page];

  return (
    <div className="app-shell">
      <Sidebar page={page} onChange={setPage} />
      <main className="main-shell">
        <Topbar title={pageMeta.title} subtitle={pageMeta.subtitle} />

        <div className="page-enter">
          {page === "dashboard" && <DashboardPage />}
          {page === "shareholders" && <ShareholdersPage />}
          {page === "meetings" && <MeetingsPage />}
          {page === "checkin" && <CheckinPage />}
          {page === "voting" && <VotingPage />}
          {page === "audit" && <AuditPage />}
          {page === "settings" && <SettingsPage />}
        </div>
      </main>
    </div>
  );
}
