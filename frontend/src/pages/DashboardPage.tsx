import React from "react";

const resolutions = [
  { code: "NQ-01", title: "Thong qua bao cao nam va bao cao tai chinh da kiem toan", agree: 68, disagree: 22, abstain: 10, threshold: 51, status: "Dang mo" },
  { code: "NQ-02", title: "Phan phoi loi nhuan va co tuc 15 phan tram tien mat", agree: 74, disagree: 16, abstain: 10, threshold: 51, status: "Dang mo" },
  { code: "NQ-03", title: "Bau bo sung thanh vien HDQT", agree: 61, disagree: 17, abstain: 22, threshold: 51, status: "Dang mo" },
  { code: "NQ-04", title: "Phat hanh co phieu va tang von dieu le", agree: 63, disagree: 27, abstain: 10, threshold: 65, status: "Da dong" },
];

const logs = [
  { time: "09:00:18", action: "CHECKIN_APPROVED", detail: "CD0001 duoc xac thuc tai kiosk-02" },
  { time: "09:02:44", action: "QR_REPLAY_BLOCKED", detail: "TICKET-00021 bi scan lap va da chan" },
  { time: "09:05:11", action: "VOTE_CAST", detail: "CD0002 vote NQ-02 voi 920000 quyen bieu quyet" },
  { time: "09:07:50", action: "RESOLUTION_OPENED", detail: "Admin mo NQ-03" },
];

export function DashboardPage() {
  return (
    <div className="content-stack">
      <div className="stats-grid">
        <div className="stat-card rise">
          <div className="stat-label">Tong co dong</div>
          <div className="stat-value">328</div>
          <div className="stat-meta">312 dang hoat dong</div>
        </div>
        <div className="stat-card rise delay-1">
          <div className="stat-label">Tong co phan</div>
          <div className="stat-value">184.5M</div>
          <div className="stat-meta">Tinh theo snapshot chot quyen</div>
        </div>
        <div className="stat-card rise delay-2">
          <div className="stat-label">Quorum hien tai</div>
          <div className="stat-value">72.4%</div>
          <div className="stat-meta">Dat nguong tien hanh hop</div>
        </div>
        <div className="stat-card rise delay-3">
          <div className="stat-label">Check-in hom nay</div>
          <div className="stat-value">241</div>
          <div className="stat-meta">Tang theo realtime</div>
        </div>
      </div>

      <div className="grid-2">
        <section className="panel glass">
          <div className="panel-head">
            <div>
              <h3>Phan loai co dong</h3>
              <p>Trang thai van hanh va xac thuc tham du</p>
            </div>
          </div>
          <div className="mini-stats">
            <div className="mini-stat">
              <div className="mini-value success">312</div>
              <div className="mini-label">Hoat dong</div>
            </div>
            <div className="mini-stat">
              <div className="mini-value warning">11</div>
              <div className="mini-label">Cho xet duyet</div>
            </div>
            <div className="mini-stat">
              <div className="mini-value danger">5</div>
              <div className="mini-label">Khong hoat dong</div>
            </div>
          </div>
        </section>

        <section className="panel glass">
          <div className="panel-head">
            <div>
              <h3>Hoat dong gan day</h3>
              <p>Dong bo realtime check-in va vote</p>
            </div>
          </div>

          <div className="activity-list">
            {logs.map((log) => (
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
          {resolutions.map((r) => {
            const passed = r.agree >= r.threshold;
            return (
              <div className="resolution-card hover-lift" key={r.code}>
                <div className="resolution-top">
                  <div>
                    <div className="resolution-code">{r.code}</div>
                    <div className="resolution-title">{r.title}</div>
                  </div>
                  <div className="resolution-tags">
                    <span className={`status-pill ${r.status === "Dang mo" ? "success" : "warning"}`}>{r.status}</span>
                    <span className={`status-pill ${passed ? "success" : "danger"}`}>{passed ? "Dat nguong" : "Chua dat"}</span>
                  </div>
                </div>

                <div className="resolution-meta">
                  <span>Nguong {r.threshold}%</span>
                  <span>Tinh theo quyen bieu quyet</span>
                </div>

                <div className="progress-wrap">
                  <div className="progress-head">
                    <span>Tan thanh {r.agree}%</span>
                    <span className={passed ? "success" : "danger"}>Target {r.threshold}%</span>
                  </div>
                  <div className="progress-track">
                    <div className="progress-fill" style={{ width: `${r.agree}%` }} />
                  </div>
                </div>

                <div className="vote-breakdown">
                  <div>Khong tan thanh: {r.disagree}%</div>
                  <div>Trang: {r.abstain}%</div>
                </div>
              </div>
            );
          })}
        </div>
      </section>
    </div>
  );
}
