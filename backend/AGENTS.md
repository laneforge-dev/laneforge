# Backend

Rules for `backend/`. Root [`AGENTS.md`](../AGENTS.md) also applies.

Run from `backend/` so `global.json` selects the pinned SDK:

- Build: `rtk dotnet build Laneforge.slnx`
- Test: `rtk bypass dotnet test --solution Laneforge.slnx`
- Add migration: `rtk dotnet run --project tools/Laneforge.Migrations -- add <Name>`
- Check migrations: `rtk dotnet run --project tools/Laneforge.Migrations -- check`
- Native AOT sidecar: `rtk sh ../scripts/build-sidecar.sh` (Windows: `rtk pwsh -File ../scripts/build-sidecar.ps1`)

Read [backend architecture and C# conventions](../docs/agents/backend.md) before backend work.
