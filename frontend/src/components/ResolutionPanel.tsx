import type { ResolutionDto } from "../lib/types";

interface Props {
  resolutions: ResolutionDto[];
  selectedResolutionId: string;
  selectedOptions: string[];
  onChooseResolution: (id: string) => void;
  onToggleOption: (option: string, resolution: ResolutionDto) => void;
  onSubmitVote: () => void;
}

export function ResolutionPanel(props: Props) {
  const resolution =
    props.resolutions.find((item) => item.id === props.selectedResolutionId) ?? props.resolutions[0];

  if (!resolution) {
    return null;
  }

  return (
    <div className="card">
      <div className="section-head">
        <div>
          <p className="eyebrow">Bieu quyet</p>
          <h3>{resolution.title}</h3>
        </div>
        <span className="pill">&gt;= {resolution.approvalThreshold}% thong qua</span>
      </div>

      <div className="chips">
        {props.resolutions.map((item) => (
          <button
            key={item.id}
            type="button"
            className={`chip${item.id === resolution.id ? " chip-active" : ""}`}
            onClick={() => props.onChooseResolution(item.id)}
          >
            {item.code}
          </button>
        ))}
      </div>

      <p className="resolution-description">{resolution.description}</p>
      <div className="option-list">
        {resolution.options.map((option) => {
          // Option layout nay uu tien ngon tay bam tren mobile truoc, desktop tu mo rong sau.
          const active = props.selectedOptions.includes(option);
          return (
            <button
              key={option}
              type="button"
              className={`option-item${active ? " option-item-active" : ""}`}
              onClick={() => props.onToggleOption(option, resolution)}
            >
              <span>{option}</span>
              <small>{resolution.voteType}</small>
            </button>
          );
        })}
      </div>

      <button type="button" className="primary-button" onClick={props.onSubmitVote}>
        Ghi nhan phieu bieu quyet
      </button>
    </div>
  );
}
