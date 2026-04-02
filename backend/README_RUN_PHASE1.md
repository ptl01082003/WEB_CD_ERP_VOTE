# AGM Backend Rewrite - Phase 1

This backend rewrite ships the production-oriented core flow for:
- admin JWT auth
- meeting create + state transitions
- import shareholder rows
- freeze shareholder snapshot
- generate stateful tickets + signed HMAC token
- shareholder portal resolve `/api/ci?t=TOKEN`
- admin scanner check-in `/api/checkin`
- quorum snapshots + SignalR realtime
- Swagger/OpenAPI
- Redis-ready cache/idempotency foundation
- Docker local/dev with API + SQL Server + Redis

Target framework: `net10.0`
