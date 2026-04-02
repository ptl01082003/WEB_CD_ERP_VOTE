import type { ShareholderDto } from "../lib/types";

interface Props {
  shareholders: ShareholderDto[];
  selectedCode: string;
  onSelect: (code: string) => void;
}

export function ShareholderTable({ shareholders, selectedCode, onSelect }: Props) {
  return (
    <div className="card">
      <div className="section-head">
        <div>
          <p className="eyebrow">Danh sach chot quyen</p>
          <h3>Co dong tham gia dai hoi</h3>
        </div>
      </div>

      <div className="table-head">
        <span>Ma</span>
        <span>Co dong</span>
        <span>MST</span>
        <span>Co phan</span>
        <span>Uy quyen</span>
        <span>Trang thai</span>
      </div>

      <div className="table-body">
        {shareholders.map((item) => (
          // Mỗi row là một "command card" để thao tác trên mobile dễ hơn bảng desktop thuần.
          <button
            key={item.id}
            type="button"
            className={`table-row${item.code === selectedCode ? " table-row-active" : ""}`}
            onClick={() => onSelect(item.code)}
          >
            <span>{item.code}</span>
            <span>
              <strong>{item.fullName}</strong>
              <small>{item.votingPercent}% quyen bieu quyet | QR {item.accessTicket}</small>
            </span>
            <span>{item.taxCode}</span>
            <span>{item.shares.toLocaleString("vi-VN")}</span>
            <span>{item.proxyStatus}</span>
            <span>{item.status}</span>
          </button>
        ))}
      </div>
    </div>
  );
}
