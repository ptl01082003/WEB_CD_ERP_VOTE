import { useEffect, useMemo, useRef, useState } from "react";

interface Props {
  onApproveTicket: (payload: { ticket: string; meetingCode: string; meetingToken: string }) => Promise<void>;
}

function extractTicket(raw: string) {
  const cleaned = raw.trim();
  if (!cleaned) {
    return { ticket: "", meetingCode: "", meetingToken: "" };
  }

  try {
    const url = new URL(cleaned);
    return {
      ticket: url.searchParams.get("ticket") ?? cleaned,
      meetingCode: url.searchParams.get("meeting") ?? "",
      meetingToken: url.searchParams.get("token") ?? "",
    };
  } catch {
    return { ticket: cleaned, meetingCode: "", meetingToken: "" };
  }
}

export function AdminScanner({ onApproveTicket }: Props) {
  const videoRef = useRef<HTMLVideoElement | null>(null);
  const [manualValue, setManualValue] = useState("");
  const [cameraReady, setCameraReady] = useState(false);
  const [status, setStatus] = useState("San sang quet QR co dong");

  const detector = useMemo(() => {
    const BarcodeDetectorCtor = (window as Window & { BarcodeDetector?: new (options?: { formats?: string[] }) => { detect: (source: ImageBitmapSource) => Promise<Array<{ rawValue?: string }>> } }).BarcodeDetector;
    if (!BarcodeDetectorCtor) {
      return null;
    }

    return new BarcodeDetectorCtor({ formats: ["qr_code"] });
  }, []);

  useEffect(() => {
    let stream: MediaStream | null = null;
    let timer: number | null = null;
    let active = true;

    async function startCamera() {
      if (!videoRef.current || !detector) {
        setStatus("Trinh duyet khong ho tro scan camera, dung nhap ticket thu cong.");
        return;
      }

      try {
        stream = await navigator.mediaDevices.getUserMedia({
          video: { facingMode: { ideal: "environment" } },
          audio: false,
        });

        if (!active || !videoRef.current) {
          return;
        }

        videoRef.current.srcObject = stream;
        await videoRef.current.play();
        setCameraReady(true);

        timer = window.setInterval(async () => {
          if (!videoRef.current || videoRef.current.readyState < 2) {
            return;
          }

          const codes = await detector.detect(videoRef.current);
          const payload = extractTicket(codes[0]?.rawValue ?? "");
          if (!payload.ticket) {
            return;
          }

          setStatus(`Dang xac thuc ticket ${payload.ticket}`);
          window.clearInterval(timer!);
          await onApproveTicket(payload);
          setStatus(`Da xac thuc xong ticket ${payload.ticket}`);
        }, 900);
      } catch {
        setStatus("Khong mo duoc camera, dung nhap ticket thu cong.");
      }
    }

    startCamera();

    return () => {
      active = false;
      if (timer) {
        window.clearInterval(timer);
      }
      stream?.getTracks().forEach((track) => track.stop());
    };
  }, [detector, onApproveTicket]);

  return (
    <article className="card scanner-card">
      <p className="eyebrow">Quet QR thuc te</p>
      <h3>Camera check-in cho admin</h3>
      <p>{status}</p>

      <video ref={videoRef} className="scanner-video" muted playsInline />
      <small>{cameraReady ? "Dang dung camera sau tren dien thoai." : "Camera chua san sang."}</small>

      <div className="stack">
        <input
          className="text-input"
          value={manualValue}
          onChange={(event) => setManualValue(event.target.value)}
          placeholder="Dan ticket hoac full link QR neu can"
        />
        <button
          className="primary-button"
          type="button"
          onClick={() => onApproveTicket(extractTicket(manualValue))}
        >
          Xac thuc ticket thu cong
        </button>
      </div>
    </article>
  );
}
