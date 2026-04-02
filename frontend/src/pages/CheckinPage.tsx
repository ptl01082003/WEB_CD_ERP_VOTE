import React, { useState } from "react";

export function CheckinPage() {
  const [qr, setQr] = useState('{"token":"abc","hash":"xyz","shareholderId":1,"meetingId":"DHCD-2026","mst":"0101234567"}');

  return (
    <div className="grid-2">
      <section className="panel glass">
        <div className="panel-head">
          <div>
            <h3>Check-in QR Code</h3>
            <p>Xac thuc QR one-time, mo quyen vote, chan replay</p>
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
            <p>State machine: NEW -&gt; CHECKED_IN -&gt; APPROVED_FOR_VOTE -&gt; VOTED</p>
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
          Bat buoc backend: ticket unique, log IP/device, chan replay, chi cho vote khi ticket da approve.
        </div>
      </section>
    </div>
  );
}

