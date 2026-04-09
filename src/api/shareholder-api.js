import { mockShareholders } from "../data/mock-shareholders.js";

async function sha256(input) {
  const bytes = new TextEncoder().encode(input);
  const digest = await crypto.subtle.digest("SHA-256", bytes);
  return Array.from(new Uint8Array(digest))
    .map((item) => item.toString(16).padStart(2, "0"))
    .join("");
}

export class MockShareholderApi {
  async fetchDashboard() {
    const totalShares = mockShareholders.reduce((sum, item) => sum + item.shares, 0);
    const activeCount = mockShareholders.filter((item) => item.status === "ACTIVE").length;
    const totalVoting = mockShareholders.reduce((sum, item) => sum + item.votingPercent, 0);
    const sample = mockShareholders[0];
    const nonce = "OTU-20260402-0001";
    const qrPayload = `${sample.code}|${sample.taxCode}|${nonce}`;
    const hash = await sha256(`${qrPayload}|secret-signature`);

    return {
      metrics: [
        {
          label: "Tong co dong",
          value: String(mockShareholders.length),
          note: "Danh sach hien tai trong bo nho mock",
        },
        {
          label: "Tong co phan",
          value: totalShares.toLocaleString("vi-VN"),
          note: "Gom tat ca nhom so huu",
        },
        {
          label: "Dang hoat dong",
          value: String(activeCount),
          note: "Ho so san sang phuc vu nghiep vu",
        },
        {
          label: "Can dong bo",
          value: String(mockShareholders.length - activeCount),
          note: "Cho noi API C# de doi trang thai",
        },
        {
          label: "Tong quyen vote",
          value: `${totalVoting}%`,
          note: "Dung de doi chieu sau khi chot danh sach",
        },
      ],
      shareholders: mockShareholders,
      security: {
        qrPayload,
        taxCode: sample.taxCode,
        nonce,
        hash,
        expiresIn: "45s",
        authSteps: [
          {
            title: "Transport",
            value: "HTTPS bat buoc",
            note: "Tat ca check-in, cap JWT va gui lenh vote di qua TLS.",
          },
          {
            title: "Access token",
            value: "JWT 5 phut + refresh token ngan",
            note: "Token gan theo session vote va vai tro co dong.",
          },
          {
            title: "One-time gate",
            value: "QR vo hieu hoa sau check-in",
            note: "Hash payload duoc backend C# doi chieu de tranh gian lan.",
          },
        ],
      },
      transport: [
        {
          mode: "WEBSOCKET",
          title: "WebSocket hub",
          note: "Phu hop dashboard phong hop, do tre thap, broadcast thay doi vote.",
          events: [
            {
              at: "2026-04-02 14:02:11",
              title: "Check-in thanh cong",
              description: "CD001 vao phong hop, kich hoat quyen vote 32%.",
            },
            {
              at: "2026-04-02 14:02:25",
              title: "Cap nhat tong phieu",
              description: "Nghi quyet 04A dat 68.4% dong y tren tong co phan hop le.",
            },
          ],
        },
        {
          mode: "FIREBASE",
          title: "Firebase fan-out",
          note: "Phu hop app mobile nhan realtime feed khi nhieu diem cau cung luc.",
          events: [
            {
              at: "2026-04-02 14:03:07",
              title: "Dong bo tablet kiosk",
              description: "Bo dem local day ket qua check-in len feed trung tam.",
            },
            {
              at: "2026-04-02 14:03:30",
              title: "Thong bao vote moi",
              description: "Nguoi dung mobile nhan banner nghi quyet vua mo.",
            },
          ],
        },
      ],
      auditLogs: [
        {
          at: "2026-04-02 14:02:11",
          action: "CHECK_IN_ACCEPTED",
          subject: "CD001 | Nguyen Thi Minh Chau",
          note: "Xac thuc QR one-time hop le, doi chieu MST 0301456789, mo phien vote.",
          traceId: "AUD-CHK-20260402-0001",
        },
        {
          at: "2026-04-02 14:04:42",
          action: "VOTE_CAST",
          subject: "Nghi quyet 04A",
          note: "Ghi nhan 320.000 co phan bo phieu dong y qua JWT session con hieu luc.",
          traceId: "AUD-VOTE-20260402-0008",
        },
        {
          at: "2026-04-02 14:05:02",
          action: "CAP_TABLE_RECONCILED",
          subject: "Tong hop quyen vote",
          note: "Doi soat co phan, quyen vote va so co dong hien dien phuc vu thanh tra.",
          traceId: "AUD-CAP-20260402-0011",
        },
      ],
      mobile: [
        {
          platform: "Flutter",
          title: "Tablet kiosk check-in",
          note: "Tap trung camera scan QR, cache tam khi mat mang va dong bo lai sau.",
          tags: ["Tablet", "Offline queue", "Camera"],
        },
        {
          platform: "React Native",
          title: "Mobile vote cho co dong",
          note: "Nhan push realtime, vote nhanh va xem audit session ca nhan.",
          tags: ["iOS", "Android", "JWT"],
        },
        {
          platform: "Shared design",
          title: "Mot bo UI cho nhieu man hinh",
          note: "Dung chung token mau, flow auth va contract API de giam sai lech.",
          tags: ["Design token", "Shard state", "Reusable"],
        },
      ],
    };
  }
}
