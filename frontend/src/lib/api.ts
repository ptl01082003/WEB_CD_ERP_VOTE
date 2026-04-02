import type {
  AdminLoginCommand,
  AdminLoginResponse,
  AdminUserDto,
  ApproveShareholderAccessCommand,
  DashboardDto,
  ShareholderAccessDto,
  ShareholderVoteCommand,
  UpsertAdminUserCommand,
  VoteCommand,
} from "./types";

const jsonHeaders = {
  "Content-Type": "application/json",
};

async function parse<T>(response: Response): Promise<T> {
  // Gom xu ly loi HTTP vao 1 cho de component khong phai lap lai logic.
  if (!response.ok) {
    throw new Error(`HTTP ${response.status}`);
  }

  return response.json() as Promise<T>;
}

export const api = {
  adminLogin(payload: AdminLoginCommand): Promise<AdminLoginResponse> {
    return fetch("/api/admin/login", {
      method: "POST",
      headers: jsonHeaders,
      body: JSON.stringify(payload),
    }).then(parse<AdminLoginResponse>);
  },
  getAdminDashboard(adminToken: string): Promise<DashboardDto> {
    return fetch("/api/admin/dashboard", {
      headers: {
        "X-Admin-Token": adminToken,
      },
    }).then(parse<DashboardDto>);
  },
  getAdminUsers(adminToken: string): Promise<AdminUserDto[]> {
    return fetch("/api/admin/users", {
      headers: {
        "X-Admin-Token": adminToken,
      },
    }).then(parse<AdminUserDto[]>);
  },
  upsertAdminUser(payload: UpsertAdminUserCommand, adminToken: string): Promise<AdminUserDto[]> {
    return fetch("/api/admin/users", {
      method: "POST",
      headers: {
        ...jsonHeaders,
        "X-Admin-Token": adminToken,
      },
      body: JSON.stringify(payload),
    }).then(parse<AdminUserDto[]>);
  },
  getShareholderAccess(meetingCode: string, ticket: string, meetingToken: string): Promise<ShareholderAccessDto> {
    const params = new URLSearchParams({ meetingCode, ticket, token: meetingToken });
    return fetch(`/api/shareholder/access?${params.toString()}`).then(parse<ShareholderAccessDto>);
  },
  getAdminShareholderAccess(meetingCode: string, ticket: string, meetingToken: string, adminToken: string): Promise<ShareholderAccessDto> {
    const params = new URLSearchParams({ meetingCode, ticket, token: meetingToken });
    return fetch(`/api/admin/shareholder-access?${params.toString()}`, {
      headers: {
        "X-Admin-Token": adminToken,
      },
    }).then(parse<ShareholderAccessDto>);
  },
  approveShareholderAccess(payload: ApproveShareholderAccessCommand, adminToken: string): Promise<ShareholderAccessDto> {
    return fetch("/api/admin/shareholder-access/approve", {
      method: "POST",
      headers: {
        ...jsonHeaders,
        "X-Admin-Token": adminToken,
      },
      body: JSON.stringify(payload),
    }).then(parse<ShareholderAccessDto>);
  },
  checkIn(shareholderCode: string, adminToken: string): Promise<DashboardDto> {
    // Check-in tra ve dashboard moi ngay sau khi cap nhat quorum.
    return fetch(`/api/check-in/${shareholderCode}`, {
      method: "POST",
      headers: {
        ...jsonHeaders,
        "X-Admin-Token": adminToken,
      },
    }).then(parse<DashboardDto>);
  },
  vote(payload: VoteCommand, adminToken: string): Promise<DashboardDto> {
    // Vote xong cung lay lai dashboard de mobile khong phai tu ghep state ket qua.
    return fetch("/api/admin/vote", {
      method: "POST",
      headers: {
        ...jsonHeaders,
        "X-Admin-Token": adminToken,
      },
      body: JSON.stringify(payload),
    }).then(parse<DashboardDto>);
  },
  voteShareholder(payload: ShareholderVoteCommand): Promise<ShareholderAccessDto> {
    return fetch("/api/shareholder/vote", {
      method: "POST",
      headers: jsonHeaders,
      body: JSON.stringify(payload),
    }).then(parse<ShareholderAccessDto>);
  },
};
