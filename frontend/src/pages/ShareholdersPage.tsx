import React, { useMemo, useState } from "react";

const seed = [
  { code: "CD0001", name: "Nguyen Van An", mst: "0101234567", shares: 1250000, ratio: 12.5, proxy: "-", status: "ACTIVE", checkedIn: true },
  { code: "CD0002", name: "Tran Thi Binh", mst: "0107654321", shares: 920000, ratio: 9.2, proxy: "Uy quyen hop le", status: "ACTIVE", checkedIn: true },
  { code: "CD0003", name: "Le Minh Khang", mst: "0108889999", shares: 650000, ratio: 6.5, proxy: "-", status: "PENDING", checkedIn: false },
  { code: "CD0004", name: "Pham Gia Huy", mst: "0107771111", shares: 300000, ratio: 3.0, proxy: "-", status: "INACTIVE", checkedIn: false },
];

function fmt(n: number) {
  return new Intl.NumberFormat("vi-VN").format(n);
}

export function ShareholdersPage() {
  const [query, setQuery] = useState("");
  const [status, setStatus] = useState("ALL");

  const rows = useMemo(() => {
    return seed.filter((item) => {
      const okQuery =
        item.name.toLowerCase().includes(query.toLowerCase()) ||
        item.code.toLowerCase().includes(query.toLowerCase()) ||
        item.mst.toLowerCase().includes(query.toLowerCase());
      const okStatus = status === "ALL" ? true : item.status === status;
      return okQuery && okStatus;
    });
  }, [query, status]);

  return (
    <section className="panel glass">
      <div className="panel-head">
        <div>
          <h3>Danh sach co dong</h3>
          <p>Quan ly MST, co phan, uy quyen, trang thai va check-in</p>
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
        <select className="select-input" value={status} onChange={(e) => setStatus(e.target.value)}>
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
              <tr key={item.code}>
                <td>
                  <div className="cell-title">{item.name}</div>
                  <div className="cell-sub">{item.code}</div>
                </td>
                <td>{item.mst}</td>
                <td>{fmt(item.shares)}</td>
                <td>{item.ratio}%</td>
                <td>{item.proxy}</td>
                <td>
                  <span className={`status-pill ${item.status === "ACTIVE" ? "success" : item.status === "PENDING" ? "warning" : "danger"}`}>
                    {item.status}
                  </span>
                </td>
                <td>
                  <span className={`status-pill ${item.checkedIn ? "success" : "neutral"}`}>
                    {item.checkedIn ? "Da tham du" : "Chua tham du"}
                  </span>
                </td>
              </tr>
            ))}
          </tbody>
        </table>

        {rows.length === 0 && <div className="empty-state">Khong tim thay co dong nao</div>}
      </div>
    </section>
  );
}
