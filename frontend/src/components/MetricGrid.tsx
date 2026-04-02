import type { MetricDto } from "../lib/types";

interface Props {
  metrics: MetricDto[];
}

export function MetricGrid({ metrics }: Props) {
  return (
    <section className="metrics">
      {metrics.map((metric) => (
        <article key={metric.label} className="card metric-card">
          <p className="eyebrow">{metric.label}</p>
          <strong>{metric.value}</strong>
          <span>{metric.note}</span>
        </article>
      ))}
    </section>
  );
}
