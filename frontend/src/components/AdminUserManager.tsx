import { useState } from "react";
import type { AdminUserDto, UpsertAdminUserCommand } from "../lib/types";

interface Props {
  users: AdminUserDto[];
  onSave: (payload: UpsertAdminUserCommand) => Promise<void>;
}

export function AdminUserManager({ users, onSave }: Props) {
  const [form, setForm] = useState<UpsertAdminUserCommand>({
    username: "",
    displayName: "",
    password: "",
    roleCode: "ADMIN",
    isActive: true,
  });

  return (
    <section className="triple-grid">
      <article className="card">
        <p className="eyebrow">Tai khoan staff</p>
        <h3>Tao / cap nhat user</h3>
        <div className="stack">
          <input
            className="text-input"
            value={form.username}
            onChange={(event) => setForm((current) => ({ ...current, username: event.target.value }))}
            placeholder="Username"
          />
          <input
            className="text-input"
            value={form.displayName}
            onChange={(event) => setForm((current) => ({ ...current, displayName: event.target.value }))}
            placeholder="Ten hien thi"
          />
          <input
            className="text-input"
            type="password"
            value={form.password}
            onChange={(event) => setForm((current) => ({ ...current, password: event.target.value }))}
            placeholder="Mat khau"
          />
          <select
            className="text-input"
            value={form.roleCode}
            onChange={(event) => setForm((current) => ({ ...current, roleCode: event.target.value }))}
          >
            <option value="ADMIN">ADMIN</option>
            <option value="AUDITOR">AUDITOR</option>
          </select>
          <label className="switch-row">
            <input
              type="checkbox"
              checked={form.isActive}
              onChange={(event) => setForm((current) => ({ ...current, isActive: event.target.checked }))}
            />
            <span>Kich hoat tai khoan</span>
          </label>
          <button
            className="primary-button"
            type="button"
            onClick={() =>
              onSave(form).then(() =>
                setForm({
                  username: "",
                  displayName: "",
                  password: "",
                  roleCode: "ADMIN",
                  isActive: true,
                }))
            }
          >
            Luu user
          </button>
        </div>
      </article>

      <article className="card admin-users-card">
        <p className="eyebrow">Phan quyen</p>
        <h3>Danh sach user admin/staff</h3>
        <div className="stack">
          {users.map((user) => (
            <div key={user.adminUserId} className="mini-block">
              <strong>{user.displayName}</strong>
              <span>{user.username}</span>
              <span>{user.roleCode}</span>
              <small>{user.isActive ? "Dang hoat dong" : "Da khoa"}</small>
            </div>
          ))}
        </div>
      </article>
    </section>
  );
}
