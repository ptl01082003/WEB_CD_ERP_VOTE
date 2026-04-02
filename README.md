# SIS ERP SME Voting

Ban moi duoc build lai theo tai lieu va quy trinh dai hoi co dong:

- dong bo snapshot co dong tu VSD
- gui QR ca nhan
- check-in one-time
- mo quyen vote
- voting weighted theo so co phan
- dashboard realtime
- audit log phuc vu phap ly

## Cau truc

- `frontend/`: React + TypeScript + Vite
- `backend/ShareholderVoting.Api`: ASP.NET Core + SignalR

## Quy trinh da map vao he thong

1. Import danh sach co dong hop le tu snapshot VSD
2. Sinh QR code one-time theo `MST + nonce + hash`
3. Check-in xac nhan tham du
4. Mo quyen vote theo tung nghi quyet
5. Tinh quyen bieu quyet theo co phan
6. Day ket qua len dashboard realtime
7. Ghi audit log check-in, vote, quorum

## Frontend

FE duoc build sat nghiep vu:

- dashboard tong quan quorum va co phan
- danh sach co dong
- panel vote cho `single`, `multiple`, `weighted`
- khung QR / hash xac thuc
- timeline realtime
- audit trail

## Backend

BE hien tai la skeleton chay duoc de FE noi vao:

- `POST /api/admin/login`
- `GET /api/admin/dashboard`
- `GET /api/entry/{ticket}`
- `GET /api/admin/tickets/{ticket}`
- `POST /api/admin/tickets/{ticket}/approve`
- `POST /api/check-in/{shareholderCode}`
- `POST /api/admin/vote`
- `POST /api/entry/vote`
- `SignalR hub /hubs/dashboard`

Du lieu dang chay duoc theo 2 cach:

- `InMemorySnapshotRepository`: demo nhanh
- `SqlSnapshotRepository`: doc SQL Server that khi anh cap connection string

## Flow QR moi

- Moi co dong co `1 QR co dinh` duoc map ra `ticket`
- QR do la 1 link web: `http://localhost:5173/?ticket=...`
- Neu co dong mo link: vao man hinh guest rieng
- Neu ban to chuc muon dung cung link do: bam che do admin va dang nhap
- Sau khi admin xac thuc ticket, guest moi duoc vote
- Di tu link ticket chi vao man hinh ticket do, khong vao dashboard tong

## Noi SQL that

1. Dien connection string vao:

`D:\WEB_CD_ERP_VOTE\backend\ShareholderVoting.Api\appsettings.json`

2. Bat:

`"UseSqlRepository": true`

3. Neu schema DB cua anh khac script mau, sua query trong:

- `DataSource:ShareholderQuery`
- `DataSource:ResolutionQuery`
- `DataSource:ResolutionOptionQuery`

## Cach chay

### Backend

```powershell
cd D:\WEB_CD_ERP_VOTE\backend\ShareholderVoting.Api
dotnet run
```

API mac dinh chay tai `http://localhost:5050`.

### Frontend

```powershell
cd D:\WEB_CD_ERP_VOTE\frontend
npm install
npm run dev
```

Frontend mac dinh chay tai `http://localhost:5173` va proxy sang backend.

## Ghi chu

- Tai lieu `.docx` da duoc doc va flow da dua vao source moi.
- Project cu dang con trong root do file bi khoa o muc he thong, nhung bo moi da duoc tach rieng trong `frontend/` va `backend/`.
- Neu anh muon, buoc tiep theo toi se thay mock data bang repository SQL Server that va them JWT/auth/check-in token hoan chinh.
