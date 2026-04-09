<<<<<<< HEAD
﻿import React, { useState } from "react";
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
=======
﻿import { useEffect, useMemo, useState } from "react";
import { api } from "./lib/api";
import { createRealtimeConnection } from "./lib/realtime";
import type { AdminSession, AdminUserDto, DashboardDto, ResolutionDto, ShareholderAccessDto } from "./lib/types";
import { MetricGrid } from "./components/MetricGrid";
import { AdminScanner } from "./components/AdminScanner";
import { AdminUserManager } from "./components/AdminUserManager";
import { ForbiddenState } from "./components/ForbiddenState";
import { ProcessBoard } from "./components/ProcessBoard";
import { ShareholderTable } from "./components/ShareholderTable";
import { ResolutionPanel } from "./components/ResolutionPanel";
import { StatusPanels } from "./components/StatusPanels";

const adminSessionKey = "sv_admin_session";

function toggleVoteOption(current: string[], option: string, resolution: ResolutionDto) {
  if (resolution.voteType === "single" || resolution.voteType === "weighted") {
    return [option];
  }

  return current.includes(option)
    ? current.filter((item) => item !== option)
    : [...current, option];
}

export default function App() {
  const params = new URLSearchParams(window.location.search);
  const ticket = params.get("ticket") ?? "";
  const meetingCode = params.get("meeting") ?? "";
  const meetingToken = params.get("token") ?? "";
  const hasShareholderLink = Boolean(ticket && meetingCode && meetingToken);

  const [adminSession, setAdminSession] = useState<AdminSession | null>(() => {
    const raw = localStorage.getItem(adminSessionKey);
    if (!raw) {
      return null;
    }

    try {
      return JSON.parse(raw) as AdminSession;
    } catch {
      localStorage.removeItem(adminSessionKey);
      return null;
    }
  });
  const [dashboard, setDashboard] = useState<DashboardDto | null>(null);
  const [shareholderAccess, setShareholderAccess] = useState<ShareholderAccessDto | null>(null);
  const [selectedCode, setSelectedCode] = useState("");
  const [selectedResolutionId, setSelectedResolutionId] = useState("");
  const [selectedOptions, setSelectedOptions] = useState<string[]>([]);
  const [loginForm, setLoginForm] = useState({ username: "sas", password: "123" });
  const [entryMode, setEntryMode] = useState<"shareholder" | "admin-verify">("shareholder");
  const [adminView, setAdminView] = useState<"overview" | "scanner" | "vote" | "audit" | "users">("overview");
  const [loading, setLoading] = useState(true);
  const [errorMessage, setErrorMessage] = useState("");
  const [loginMessage, setLoginMessage] = useState("");
  const [adminUsers, setAdminUsers] = useState<AdminUserDto[]>([]);

  const isAdmin = adminSession?.roleCode === "ADMIN";
  const isAuditor = adminSession?.roleCode === "AUDITOR";
  const isStaff = Boolean(adminSession && (isAdmin || isAuditor));
  const canManageUsers = isAdmin;
  const canOperateMeeting = isAdmin;
  const canCastAdminVote = isAdmin;
  const canViewAudit = isAdmin || isAuditor;

  function describeError(error: unknown) {
    if (error instanceof Error) {
      if (error.message.includes("Failed to fetch")) {
        return "API backend chua chay hoac frontend khong ket noi duoc toi backend.";
      }

      if (error.message.includes("HTTP 401")) {
        return "Sai tai khoan, mat khau hoac phien admin da het han.";
      }

      if (error.message.includes("HTTP 403")) {
        return "Tai khoan nay khong du quyen thuc hien thao tac.";
      }

      return error.message;
    }

    return "Khong ro loi.";
  }

  async function handleAdminLogin() {
    try {
      setLoginMessage("");
      const response = await api.adminLogin(loginForm);
      const session = {
        adminToken: response.adminToken,
        displayName: response.displayName,
        roleCode: response.roleCode,
      };
      localStorage.setItem(adminSessionKey, JSON.stringify(session));
      setAdminSession(session);

      if (hasShareholderLink && entryMode === "admin-verify") {
        const access = await api.getAdminShareholderAccess(meetingCode, ticket, meetingToken, session.adminToken);
        setShareholderAccess(access);
      } else {
        const nextDashboard = await api.getAdminDashboard(session.adminToken);
        setDashboard(nextDashboard);
        if (session.roleCode === "ADMIN") {
          setAdminUsers(await api.getAdminUsers(session.adminToken));
        } else {
          setAdminUsers([]);
        }
        setSelectedCode((current) => current || nextDashboard.shareholders[0]?.code || "");
        setSelectedResolutionId((current) => current || nextDashboard.resolutions[0]?.id || "");
      }
    } catch (error) {
      resetAdminSession();
      setLoginMessage(describeError(error));
    }
  }

  function resetAdminSession(message?: string) {
    localStorage.removeItem(adminSessionKey);
    setAdminSession(null);
    setDashboard(null);
    setErrorMessage("");
    setLoginMessage(message ?? "");
  }

  async function refresh() {
    try {
      setErrorMessage("");

      if (hasShareholderLink) {
        const next = isStaff && entryMode === "admin-verify" && adminSession
          ? await api.getAdminShareholderAccess(meetingCode, ticket, meetingToken, adminSession.adminToken)
          : await api.getShareholderAccess(meetingCode, ticket, meetingToken);
        setShareholderAccess(next);
        setSelectedResolutionId((current) => current || next.resolutions[0]?.id || "");
        return;
      }

      if (!adminSession?.adminToken || !isStaff) {
        setDashboard(null);
        return;
      }

      const next = await api.getAdminDashboard(adminSession.adminToken);
      setDashboard(next);
      if (adminSession.roleCode === "ADMIN") {
        setAdminUsers(await api.getAdminUsers(adminSession.adminToken));
      } else {
        setAdminUsers([]);
      }
      setSelectedCode((current) => current || next.shareholders[0]?.code || "");
      setSelectedResolutionId((current) => current || next.resolutions[0]?.id || "");
    } catch (error) {
      const message = describeError(error);
      setErrorMessage(message);

      if (!hasShareholderLink) {
        resetAdminSession(`Dashboard loi: ${message}. Moi dang nhap lai.`);
        return;
      }

      if (message.includes("401") || message.includes("403")) {
        resetAdminSession("Phien admin da het han. Moi dang nhap lai.");
      }
    }
  }

  useEffect(() => {
    refresh().finally(() => setLoading(false));
    const connection = createRealtimeConnection(refresh);
    return () => {
      connection.stop().catch(() => undefined);
    };
  }, []);

  const resolutionList = shareholderAccess?.resolutions ?? dashboard?.resolutions ?? [];
  const selectedResolution = useMemo(
    () => resolutionList.find((item) => item.id === selectedResolutionId),
    [resolutionList, selectedResolutionId],
  );

  useEffect(() => {
    setSelectedOptions([]);
  }, [selectedResolutionId]);

  if (loading) {
    return <main className="page-shell">Dang tai he thong voting...</main>;
  }

  if (hasShareholderLink) {
    if (entryMode === "admin-verify" && !isStaff) {
      return (
        <main className="page-shell">
          <section className="card">
            <p className="eyebrow">Ban to chuc</p>
            <h1>Dang nhap de xac thuc QR co dong</h1>
            <p>QR nay dung cho co dong truy cap web va cho ban to chuc quet/xac nhan ngay tai quay.</p>
            {loginMessage ? <p>{loginMessage}</p> : null}
            <div className="stack">
              <input
                className="text-input"
                value={loginForm.username}
                onChange={(event) => setLoginForm((current) => ({ ...current, username: event.target.value }))}
                placeholder="Tai khoan admin"
              />
              <input
                className="text-input"
                type="password"
                value={loginForm.password}
                onChange={(event) => setLoginForm((current) => ({ ...current, password: event.target.value }))}
                placeholder="Mat khau"
              />
              <button className="primary-button" type="button" onClick={handleAdminLogin}>
                Dang nhap admin
              </button>
              <button className="ghost-button" type="button" onClick={() => setEntryMode("shareholder")}>
                Quay ve cong co dong
              </button>
            </div>
          </section>
        </main>
      );
    }

    if (!shareholderAccess) {
      return <main className="page-shell">Khong tim thay quyen truy cap cua co dong.</main>;
    }

    if (isStaff && adminSession && entryMode === "admin-verify") {
      return canOperateMeeting ? (
        <main className="page-shell">
          <section className="card">
            <p className="eyebrow">Xac thuc co dong</p>
            <h1>{shareholderAccess.shareholderName}</h1>
            <p>
              QR co dinh: <strong>{shareholderAccess.ticket}</strong>
            </p>
            <p>
              Ma hop {shareholderAccess.meetingCode} | ID/MST {shareholderAccess.taxCode}
            </p>
            <p>{shareholderAccess.note}</p>
            <div className="hero-actions">
              <button
                className="primary-button"
                type="button"
                onClick={() =>
                  api
                    .approveShareholderAccess(
                      {
                        meetingCode,
                        ticket,
                        meetingToken,
                      },
                      adminSession.adminToken,
                    )
                    .then(setShareholderAccess)
                }
              >
                Xac thuc va mo quyen co dong
              </button>
              <button className="ghost-button" type="button" onClick={() => setEntryMode("shareholder")}>
                Ve cong co dong
              </button>
            </div>
          </section>
        </main>
      ) : (
        <main className="page-shell">
          <ForbiddenState
            title="Khong co quyen xac thuc QR"
            note="Chi tai khoan ADMIN moi duoc check-in va mo quyen co dong."
            onBack={() => setEntryMode("shareholder")}
          />
        </main>
      );
    }

    return (
      <main className="page-shell">
        <section className="mobile-focus card">
          <p className="eyebrow">Cong vao co dong</p>
          <h1>{shareholderAccess.meetingTitle}</h1>
          <div className="mobile-focus__grid">
            <div>
              <span className="mobile-focus__label">Co dong</span>
              <strong>{shareholderAccess.shareholderName}</strong>
              <small>{shareholderAccess.shareholderCode} | ID/MST {shareholderAccess.taxCode}</small>
            </div>
            <div>
              <span className="mobile-focus__label">Quyen bieu quyet</span>
              <strong>{shareholderAccess.votingPercent}%</strong>
              <small>{shareholderAccess.shares.toLocaleString("vi-VN")} co phan</small>
            </div>
          </div>
        </section>

        <section className="card">
          <p className="eyebrow">Trang thai QR</p>
          <h3>{shareholderAccess.accessState}</h3>
          <p>{shareholderAccess.note}</p>
          <div className="hero-actions">
            <button className="ghost-button" type="button" onClick={() => setEntryMode("admin-verify")}>
              Ban to chuc dang nhap de quet/xac thuc
            </button>
          </div>
        </section>

        {shareholderAccess.canVote ? (
          <ResolutionPanel
            resolutions={shareholderAccess.resolutions}
            selectedResolutionId={selectedResolution?.id ?? ""}
            selectedOptions={selectedOptions}
            onChooseResolution={setSelectedResolutionId}
            onToggleOption={(option, resolution) =>
              setSelectedOptions((current) => toggleVoteOption(current, option, resolution))
            }
            onSubmitVote={() =>
              api
                .voteShareholder({
                  ticket,
                  meetingCode,
                  meetingToken,
                  resolutionId: selectedResolution?.id ?? "",
                  selectedOptions,
                })
                .then(setShareholderAccess)
            }
          />
        ) : null}
      </main>
    );
  }

  if (!isStaff) {
    return (
      <main className="page-shell">
        <section className="card">
          <p className="eyebrow">Admin portal</p>
          <h1>Dang nhap dashboard ban to chuc</h1>
          <p>Admin quan ly thong bao hop, quet QR, check-in, mo quyen co dong, theo doi realtime va audit.</p>
          {loginMessage ? <p>{loginMessage}</p> : null}
          <div className="stack">
            <input
              className="text-input"
              value={loginForm.username}
              onChange={(event) => setLoginForm((current) => ({ ...current, username: event.target.value }))}
              placeholder="Tai khoan admin"
            />
            <input
              className="text-input"
              type="password"
              value={loginForm.password}
              onChange={(event) => setLoginForm((current) => ({ ...current, password: event.target.value }))}
              placeholder="Mat khau"
            />
            <button className="primary-button" type="button" onClick={handleAdminLogin}>
              Dang nhap
            </button>
          </div>
        </section>
      </main>
    );
  }

  if (!dashboard) {
    return (
      <main className="page-shell">
        <section className="card">
          <p className="eyebrow">Dashboard admin</p>
          <h1>Khong tai duoc dashboard admin.</h1>
          <p>{errorMessage || "Token cu hoac request dashboard bi loi."}</p>
          <div className="hero-actions">
            <button
              className="ghost-button"
              type="button"
              onClick={() => resetAdminSession("Moi dang nhap lai de tai dashboard.")}
            >
              Dang nhap lai
            </button>
            <button className="primary-button" type="button" onClick={() => refresh()}>
              Thu tai lai
            </button>
          </div>
        </section>
      </main>
    );
  }

  const selectedShareholder =
    dashboard.shareholders.find((item) => item.code === selectedCode) ?? dashboard.shareholders[0];

  return (
    <main className="page-shell">
      <section className="card admin-header">
        <div>
          <p className="eyebrow">SIS ERP SME</p>
          <h1>{dashboard.meeting.title}</h1>
          <p className="hero-copy">
            Ban to chuc quan ly snapshot co dong, sinh QR, check-in, mo quyen vote va theo doi quorum realtime.
          </p>
          {adminSession ? <p className="admin-caption">Dang nhap: {adminSession.displayName} ({adminSession.roleCode})</p> : null}
        </div>
        <div className="header-pills">
          <span className="pill">{dashboard.meeting.meetingCode}</span>
          <span className="pill">{dashboard.meeting.status}</span>
        </div>
        <div className="hero-actions">
          <button className="ghost-button" type="button" onClick={() => resetAdminSession()}>
            Thoat
          </button>
          <button className="primary-button" type="button" onClick={refresh}>
            Dong bo
          </button>
        </div>
      </section>

      <section className="card mobile-focus">
        <p className="eyebrow">Co dong dang thao tac</p>
        <div className="mobile-focus__grid">
          <div>
            <span className="mobile-focus__label">Ho ten</span>
            <strong>{selectedShareholder.fullName}</strong>
            <small>{selectedShareholder.code} | ID/MST {selectedShareholder.taxCode}</small>
          </div>
          <div>
            <span className="mobile-focus__label">Quyen bieu quyet</span>
            <strong>{selectedShareholder.votingPercent}%</strong>
            <small>{selectedShareholder.shares.toLocaleString("vi-VN")} co phan</small>
          </div>
          <div>
            <span className="mobile-focus__label">QR</span>
            <strong>{selectedShareholder.accessTicket}</strong>
            <small>{selectedShareholder.status}</small>
          </div>
        </div>
      </section>

      <nav className="tab-bar">
        <button className={`tab-button${adminView === "overview" ? " tab-button-active" : ""}`} type="button" onClick={() => setAdminView("overview")}>
          Tong quan
        </button>
        <button className={`tab-button${adminView === "scanner" ? " tab-button-active" : ""}`} type="button" onClick={() => setAdminView("scanner")}>
          Quet QR
        </button>
        <button className={`tab-button${adminView === "vote" ? " tab-button-active" : ""}`} type="button" onClick={() => setAdminView("vote")}>
          Vote
        </button>
        <button className={`tab-button${adminView === "audit" ? " tab-button-active" : ""}`} type="button" onClick={() => setAdminView("audit")}>
          Audit
        </button>
        {canManageUsers ? (
          <button className={`tab-button${adminView === "users" ? " tab-button-active" : ""}`} type="button" onClick={() => setAdminView("users")}>
            Users
          </button>
        ) : null}
      </nav>

      {adminView === "overview" ? (
        <>
          <MetricGrid metrics={dashboard.metrics} />
          <ProcessBoard
            meeting={dashboard.meeting}
            importStatus={dashboard.importStatus}
            notifications={dashboard.notifications}
            reports={dashboard.reports}
          />
          <ShareholderTable shareholders={dashboard.shareholders} selectedCode={selectedShareholder.code} onSelect={setSelectedCode} />
        </>
      ) : null}

      {adminView === "scanner" ? (
        canOperateMeeting ? (
          <>
            <AdminScanner
              onApproveTicket={async (payload) => {
                const entry = await api.approveShareholderAccess(payload, adminSession!.adminToken);
                setSelectedCode(entry.shareholderCode);
                await refresh();
              }}
            />
            <section className="card">
              <p className="eyebrow">QR mau hien tai</p>
              <h3>{dashboard.shareholderQr.shareholderCode}</h3>
              <p>{dashboard.shareholderQr.qrPayload}</p>
              <code>{dashboard.shareholderQr.accessToken}</code>
            </section>
          </>
        ) : (
          <ForbiddenState
            title="Khong co quyen van hanh dai hoi"
            note="Chi role ADMIN moi duoc quet QR va mo quyen co dong."
            onBack={() => setAdminView("overview")}
          />
        )
      ) : null}

      {adminView === "vote" ? (
        canCastAdminVote ? (
          <>
            <ShareholderTable shareholders={dashboard.shareholders} selectedCode={selectedShareholder.code} onSelect={setSelectedCode} />
            <ResolutionPanel
              resolutions={dashboard.resolutions}
              selectedResolutionId={selectedResolution?.id ?? ""}
              selectedOptions={selectedOptions}
              onChooseResolution={setSelectedResolutionId}
              onToggleOption={(option, resolution) =>
                setSelectedOptions((current) => toggleVoteOption(current, option, resolution))
              }
              onSubmitVote={() =>
                api
                  .vote(
                    {
                      shareholderCode: selectedShareholder.code,
                      resolutionId: selectedResolution?.id ?? "",
                      selectedOptions,
                    },
                    adminSession!.adminToken,
                  )
                  .then(setDashboard)
              }
            />
          </>
        ) : (
          <ForbiddenState
            title="Khong co quyen thao tac vote"
            note="Chi role ADMIN moi duoc ghi nhan vote tren portal van hanh."
            onBack={() => setAdminView("overview")}
          />
        )
      ) : null}

      {adminView === "audit" ? (
        canViewAudit ? (
          <StatusPanels shareholderQr={dashboard.shareholderQr} timeline={dashboard.timeline} auditLogs={dashboard.auditLogs} />
        ) : (
          <ForbiddenState
            title="Khong co quyen xem audit"
            note="Tai khoan nay khong duoc truy cap khu vuc audit."
            onBack={() => setAdminView("overview")}
          />
        )
      ) : null}

      {adminView === "users" ? (
        canManageUsers ? (
          <AdminUserManager
            users={adminUsers}
            onSave={async (payload) => {
              const next = await api.upsertAdminUser(payload, adminSession!.adminToken);
              setAdminUsers(next);
            }}
          />
        ) : (
          <ForbiddenState
            title="Khong co quyen quan ly user"
            note="Chi role ADMIN moi duoc tao, cap nhat va khoa tai khoan staff."
            onBack={() => setAdminView("overview")}
          />
        )
      ) : null}
    </main>
>>>>>>> f1fa8b683da3614dd98f80693b7e9f0322369df2
  );
}
