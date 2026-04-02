import React from "react";

const meetings = [
  { code: "DHCD-2026", title: "Dai hoi dong co dong thuong nien 2026", date: "2026-04-20 08:30", quorum: 72.4, status: "OPEN" },
  { code: "HDQT-Q2", title: "Hop HDQT quy 2", date: "2026-06-15 09:00", quorum: 0, status: "DRAFT" },
];

export function MeetingsPage() {
  return (
    <section className="panel glass">
      <div className="panel-head">
        <div>
          <h3>Danh sach phien hop</h3>
          <p>DHCD, nghi quyet, tai lieu hop, snapshot khoa va quorum</p>
        </div>
        <div className="toolbar">
          <button className="ghost-btn">Upload tai lieu</button>
          <button className="primary-btn">Tao phien hop</button>
        </div>
      </div>

      <div className="meeting-grid">
        {meetings.map((m) => (
          <div className="meeting-card hover-lift" key={m.code}>
            <div className="meeting-card-top">
              <div>
                <div className="meeting-title">{m.title}</div>
                <div className="meeting-code">{m.code}</div>
              </div>
              <span className={`status-pill ${m.status === "OPEN" ? "success" : "warning"}`}>{m.status}</span>
            </div>

            <div className="meeting-details">
              <div><span>Ngay hop</span><strong>{m.date}</strong></div>
              <div><span>Quorum</span><strong>{m.quorum}%</strong></div>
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
  );
}
