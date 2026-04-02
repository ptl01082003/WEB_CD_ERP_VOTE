interface Props {
  title: string;
  note: string;
  onBack?: () => void;
}

export function ForbiddenState({ title, note, onBack }: Props) {
  return (
    <section className="card">
      <p className="eyebrow">403</p>
      <h2>{title}</h2>
      <p>{note}</p>
      {onBack ? (
        <div className="hero-actions">
          <button className="ghost-button" type="button" onClick={onBack}>
            Quay lai
          </button>
        </div>
      ) : null}
    </section>
  );
}
