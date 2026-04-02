import React, { useState } from "react";

const resolutions = [
  { code: "NQ-01", title: "Thong qua bao cao nam va bao cao tai chinh da kiem toan", voteType: "single", category: "Bao cao nam", threshold: 51, agree: 68, status: "OPEN" },
  { code: "NQ-02", title: "Phan phoi loi nhuan va co tuc 15 phan tram tien mat", voteType: "weighted", category: "Tai chinh", threshold: 51, agree: 74, status: "OPEN" },
  { code: "NQ-03", title: "Bau bo sung thanh vien HDQT", voteType: "multiple", category: "Nhan su", threshold: 51, agree: 61, status: "OPEN" },
  { code: "NQ-04", title: "Phat hanh co phieu va tang von dieu le", voteType: "weighted", category: "Co phan", threshold: 65, agree: 63, status: "CLOSED" },
];

export function VotingPage() {
  const [meeting, setMeeting] = useState("DHCD-2026");
  const [shareholderCode, setShareholderCode] = useState("CD0001");

  return (
    <section className="panel glass">
      <div className="panel-head">
        <div>
          <h3>Bieu quyet co dong</h3>
          <p>Single choice, multi choice, weighted vote, nguong 51% / 65%</p>
        </div>
        <div className="toolbar">
          <button className="ghost-btn">Mo tat ca nghi quyet</button>
          <button className="primary-btn">Dong bo realtime</button>
        </div>
      </div>

      <div className="filters">
        <select className="select-input" value={meeting} onChange={(e) => setMeeting(e.target.value)}>
          <option>DHCD-2026</option>
          <option>HDQT-Q2</option>
        </select>
        <input
          className="text-input"
          value={shareholderCode}
          onChange={(e) => setShareholderCode(e.target.value)}
          placeholder="Nhap ma co dong"
        />
      </div>

      <div className="vote-layout">
        {resolutions.map((r) => (
          <div className="vote-card hover-lift" key={r.code}>
            <div className="vote-card-head">
              <div>
                <div className="resolution-code">{r.code}</div>
                <div className="resolution-title">{r.title}</div>
              </div>
              <span className={`status-pill ${r.status === "OPEN" ? "success" : "warning"}`}>{r.status}</span>
            </div>

            <div className="vote-card-meta">
              <span>{r.voteType}</span>
              <span>{r.category}</span>
              <span>Nguong {r.threshold}%</span>
            </div>

            {r.voteType === "single" && (
              <div className="choice-grid">
                <button className="choice-btn active">Tan thanh</button>
                <button className="choice-btn">Khong tan thanh</button>
                <button className="choice-btn">Khong y kien</button>
              </div>
            )}

            {r.voteType === "multiple" && (
              <div className="check-list">
                <label><input type="checkbox" /> Ung vien 01 - Nguyen Van A</label>
                <label><input type="checkbox" /> Ung vien 02 - Tran Thi B</label>
                <label><input type="checkbox" /> Ung vien 03 - Le Van C</label>
              </div>
            )}

            {r.voteType === "weighted" && (
              <div className="weighted-box">
                <div className="weighted-row"><span>Quyen bieu quyet</span><strong>1,250,000</strong></div>
                <div className="weighted-row"><span>Phuong thuc</span><strong>Tinh theo co phan</strong></div>
              </div>
            )}

            <div className="progress-wrap">
              <div className="progress-head">
                <span>Tan thanh {r.agree}%</span>
                <span className={r.agree >= r.threshold ? "success" : "danger"}>Nguong {r.threshold}%</span>
              </div>
              <div className="progress-track">
                <div className="progress-fill alt" style={{ width: `${r.agree}%` }} />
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
  );
}
