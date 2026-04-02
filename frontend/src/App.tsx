import React, { useState } from "react";
import "./styles/admin-theme.css";
import { AdminLayout, PageKey } from "./components/layout/AdminLayout";
import { DashboardPage } from "./pages/DashboardPage";
import { ShareholdersPage } from "./pages/ShareholdersPage";
import { MeetingsPage } from "./pages/MeetingsPage";
import { CheckinPage } from "./pages/CheckinPage";
import { VotingPage } from "./pages/VotingPage";
import { AuditPage } from "./pages/AuditPage";
import { SettingsPage } from "./pages/SettingsPage";

export default function App() {
  const [page, setPage] = useState<PageKey>("dashboard");

  const pageMeta: Record<PageKey, { title: string; subtitle: string }> = {
    dashboard: {
      title: "Tong Quan",
      subtitle: "Tong quan he thong co dong, quorum, nghi quyet va hoat dong realtime",
    },
    shareholders: {
      title: "Co Dong",
      subtitle: "Danh sach co dong, MST, co phan, uy quyen va trang thai",
    },
    meetings: {
      title: "Phien Hop",
      subtitle: "Quan ly DHCD, nghi quyet, tai lieu hop va snapshot",
    },
    checkin: {
      title: "Check-in QR",
      subtitle: "Xac thuc QR one-time, check-in va mo quyen vote",
    },
    voting: {
      title: "Bieu Quyet",
      subtitle: "Single choice, multiple choice, weighted vote, threshold 51% / 65%",
    },
    audit: {
      title: "Nhat Ky Kiem Toan",
      subtitle: "Luu log check-in, vote, replay block va thao tac admin",
    },
    settings: {
      title: "Cai Dat",
      subtitle: "Bao mat, phan quyen, thong bao, backup va realtime",
    },
  };

  return (
    <AdminLayout
      page={page}
      onChangePage={setPage}
      title={pageMeta[page].title}
      subtitle={pageMeta[page].subtitle}
    >
      {page === "dashboard" && <DashboardPage />}
      {page === "shareholders" && <ShareholdersPage />}
      {page === "meetings" && <MeetingsPage />}
      {page === "checkin" && <CheckinPage />}
      {page === "voting" && <VotingPage />}
      {page === "audit" && <AuditPage />}
      {page === "settings" && <SettingsPage />}
    </AdminLayout>
  );
}
