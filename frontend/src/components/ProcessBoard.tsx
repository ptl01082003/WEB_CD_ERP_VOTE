import type {
  ImportStatusDto,
  MeetingOverviewDto,
  NotificationStatusDto,
  ReportExportDto,
} from "../lib/types";

interface Props {
  meeting: MeetingOverviewDto;
  importStatus: ImportStatusDto;
  notifications: NotificationStatusDto[];
  reports: ReportExportDto[];
}

export function ProcessBoard({ meeting, importStatus, notifications, reports }: Props) {
  return (
    <section className="process-grid">
      <article className="card">
        <p className="eyebrow">Dai hoi</p>
        <h3>{meeting.title}</h3>
        <div className="stack">
          <div className="mini-block">
            <strong>{meeting.meetingCode}</strong>
            <span>{meeting.meetingDate}</span>
            <small>{meeting.location}</small>
          </div>
          <div className="mini-block">
            <strong>Trang thai</strong>
            <span>{meeting.status}</span>
          </div>
        </div>
      </article>

      <article className="card">
        <p className="eyebrow">Import VSD</p>
        <h3>{importStatus.snapshotFile}</h3>
        <div className="stack">
          <div className="mini-block">
            <strong>{importStatus.source}</strong>
            <span>{importStatus.importedRows} dong hop le</span>
            <small>{importStatus.invalidRows} dong khong hop le</small>
          </div>
          <div className="mini-block">
            <strong>Imported at</strong>
            <span>{importStatus.importedAt}</span>
            <small>{importStatus.note}</small>
          </div>
        </div>
      </article>

      <article className="card">
        <p className="eyebrow">Thong bao</p>
        <h3>Email / SMS / QR link</h3>
        <div className="stack">
          {notifications.map((item) => (
            <div key={item.channel} className="mini-block">
              <strong>{item.channel}</strong>
              <span>Da gui: {item.sentCount}</span>
              <span>Cho gui: {item.pendingCount}</span>
              <small>{item.lastSentAt} | {item.note}</small>
            </div>
          ))}
        </div>
      </article>

      <article className="card">
        <p className="eyebrow">Bao cao</p>
        <h3>Xuat sau dai hoi</h3>
        <div className="stack">
          {reports.map((item) => (
            <div key={item.name} className="mini-block">
              <strong>{item.name}</strong>
              <span>{item.format} | {item.status}</span>
              <small>{item.note}</small>
            </div>
          ))}
        </div>
      </article>
    </section>
  );
}
