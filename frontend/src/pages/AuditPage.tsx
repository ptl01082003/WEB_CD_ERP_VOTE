import React from "react";

const auditLogs = [
  { time: "09:00:18", action: "CHECKIN_APPROVED", detail: "CD0001 duoc xac thuc tai kiosk-02", ip: "10.0.0.21" },
  { time: "09:02:44", action: "QR_REPLAY_BLOCKED", detail: "TICKET-00021 bi scan lap va da chan", ip: "10.0.0.31" },
  { time: "09:05:11", action: "VOTE_CAST", detail: "CD0002 vote NQ-02 voi 920000 quyen bieu quyet", ip: "10.0.0.45" },
  { time: "09:07:50", action: "RESOLUTION_OPENED", detail: "Admin mo NQ-03", ip: "10.0.0.10" },
];

export function AuditPage() {
  return (
    <section className="panel glass">
      <div className="panel-head">
        <div>
          <h3>Nhat ky kiem toan</h3>
          <p>Luu log check-in, vote, replay block, export va thao tac admin</p>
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
            {auditLogs.map((log) => (
              <tr key={log.time + log.action}>
                <td>{log.time}</td>
                <td><div className="cell-title">{log.action}</div></td>
                <td>{log.detail}</td>
                <td>{log.ip}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <div className="alert-box">
        Bat buoc backend co AuditLogs, unique constraint chong double vote, snapshot VSD freeze, luu file uy quyen.
      </div>
    </section>
  );
}
