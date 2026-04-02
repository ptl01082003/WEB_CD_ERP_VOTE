import React from "react";

export function SettingsPage() {
  return (
    <div className="settings-grid">
      <div className="setting-card hover-lift">
        <div className="setting-title">Thong tin cong ty</div>
        <div className="setting-sub">Ten, dia chi, MST, logo, banner, slogan</div>
      </div>
      <div className="setting-card hover-lift">
        <div className="setting-title">Bao mat va phan quyen</div>
        <div className="setting-sub">JWT, HTTPS, RBAC, admin, check-in staff, auditor</div>
      </div>
      <div className="setting-card hover-lift">
        <div className="setting-title">Thong bao</div>
        <div className="setting-sub">Email/SMS gui QR, log trang thai gui, mau thu moi hop</div>
      </div>
      <div className="setting-card hover-lift">
        <div className="setting-title">Sao luu du lieu</div>
        <div className="setting-sub">Backup, restore, export ket qua, bien ban, danh sach tham du</div>
      </div>
      <div className="setting-card hover-lift">
        <div className="setting-title">Tai lieu va bieu mau</div>
        <div className="setting-sub">Tai lieu hop, nghi quyet, phu luc, bao cao tai chinh</div>
      </div>
      <div className="setting-card hover-lift">
        <div className="setting-title">Van hanh realtime</div>
        <div className="setting-sub">SignalR/WebSocket, cache, aggregate, delta event</div>
      </div>
    </div>
  );
}
