#!/bin/sh
set -eu

root="$(cd "$(dirname "$0")/.." && pwd)"

cd "$root/backend"
exec dotnet run --project "$root/backend/tools/Laneforge.BenchmarkReport/Laneforge.BenchmarkReport.csproj" -- "$@"
