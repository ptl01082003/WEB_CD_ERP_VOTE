import type { AuditLogDto, ShareholderQrDto, TimelineDto } from "../lib/types";

interface Props {
  shareholderQr: ShareholderQrDto;
  timeline: TimelineDto[];
  auditLogs: AuditLogDto[];
}

export function StatusPanels({ shareholderQr, timeline, auditLogs }: Props) {
  return (
    <section className="triple-grid">
      <article className="card">
        <p className="eyebrow">QR co dong</p>
        <h3>{shareholderQr.shareholderCode}</h3>
        <p>{shareholderQr.qrPayload}</p>
        <p>Ma hop: {shareholderQr.meetingCode}</p>
        <p>Ma dinh danh: {shareholderQr.taxCode}</p>
        <code>{shareholderQr.accessToken}</code>
      </article>

      <article className="card">
        <p className="eyebrow">Realtime dashboard</p>
        <h3>SignalR / WebSocket</h3>
        <div className="stack">
          {timeline.map((item) => (
            <div key={`${item.at}-${item.title}`} className="mini-block">
              <strong>{item.title}</strong>
              <span>{item.description}</span>
              <small>{item.at}</small>
            </div>
          ))}
        </div>
      </article>

      <article className="card">
        <p className="eyebrow">Audit trail</p>
        <h3>Check-in, vote, quorum</h3>
        <div className="stack">
          {auditLogs.map((item) => (
            <div key={item.traceId} className="mini-block">
              <strong>{item.action}</strong>
              <span>{item.actor}</span>
              <span>{item.note}</span>
              <small>{item.at}</small>
            </div>
          ))}
        </div>
      </article>
    </section>
  );
}
