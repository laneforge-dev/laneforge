# Backend

Rules for `backend/`. Root [`AGENTS.md`](../AGENTS.md) also applies.

Run from `backend/` so `global.json` selects the pinned SDK:

- Build: `rtk dotnet build Laneforge.slnx`
- Test: `rtk bypass dotnet test --solution Laneforge.slnx`
- Native AOT sidecar: `rtk sh ../scripts/build-sidecar.sh` (Windows: `rtk pwsh -File ../scripts/build-sidecar.ps1`)

Read [backend architecture and C# conventions](../docs/agents/backend.md) before backend work.
