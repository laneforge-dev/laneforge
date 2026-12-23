[CmdletBinding()]
param([switch]$Clear)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$timeoutSeconds = 180
$dataDir = Join-Path $HOME '.laneforge-dev\data'

if ($Clear -and (Test-Path $dataDir)) {
  Write-Output "Clearing the development data in $dataDir..."
  Remove-Item -Recurse -Force $dataDir
}
New-Item -ItemType Directory -Force -Path $dataDir | Out-Null

& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'update-pnpm.ps1')

if (-not ('LaneforgeDevHost' -as [type])) {
  Add-Type -TypeDefinition @'
using System;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading;

public sealed class LaneforgeDevHost
{
    private static readonly Regex Handshake = new Regex("^\\{\"port\":([0-9]+)\\}");
    private readonly Process process;
    private readonly object gate = new object();
    private int port;

    public LaneforgeDevHost(ProcessStartInfo info)
    {
        process = new Process();
        process.StartInfo = info;
        process.OutputDataReceived += (sender, e) => Write(e.Data);
        process.ErrorDataReceived += (sender, e) => Write(e.Data);
        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
    }

    public int Id { get { return process.Id; } }

    public int Port { get { return Volatile.Read(ref port); } }

    public bool HasExited { get { return process.HasExited; } }

    public void CloseInput()
    {
        try { process.StandardInput.Close(); } catch (Exception) { }
    }

    public bool WaitForExit(int milliseconds)
    {
        return process.WaitForExit(milliseconds);
    }

    private void Write(string line)
    {
        if (line == null) return;
        lock (gate) { Console.WriteLine("[host] " + line); }
        var match = Handshake.Match(line);
        if (match.Success) Interlocked.CompareExchange(ref port, int.Parse(match.Groups[1].Value), 0);
    }
}
'@
}

$bytes = New-Object byte[] 32
$random = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$random.GetBytes($bytes)
$random.Dispose()
$token = -join ($bytes | ForEach-Object { $_.ToString('x2') })

$workdir = Join-Path ([System.IO.Path]::GetTempPath()) ('laneforge-dev-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $workdir | Out-Null

$savedPort = $env:LANEFORGE_DEV_HOST_PORT
$savedToken = $env:LANEFORGE_TOKEN
$devHost = $null
$exitCode = 0

try {
  $triple = (& rustc -vV | Where-Object { $_ -like 'host: *' }) -replace '^host: ', ''
  if (-not (Test-Path (Join-Path $root "desktop\shell\binaries\laneforge-host-$triple.exe"))) {
    Write-Output 'Sidecar binary missing (Tauri needs it to compile), building it once...'
    & (Join-Path $PSScriptRoot 'build-sidecar.ps1')
    if ($LASTEXITCODE -ne 0) { throw 'Sidecar build failed.' }
  }

  Write-Output 'Starting Laneforge server...'
  $info = New-Object System.Diagnostics.ProcessStartInfo
  $info.FileName = 'dotnet'
  $info.Arguments = 'run --project "' + (Join-Path $root 'backend\src\Laneforge.Server\Laneforge.Server.csproj') + '"'
  $info.WorkingDirectory = Join-Path $root 'backend'
  $info.UseShellExecute = $false
  $info.CreateNoWindow = $true
  $info.RedirectStandardInput = $true
  $info.RedirectStandardOutput = $true
  $info.RedirectStandardError = $true
  $info.EnvironmentVariables['LANEFORGE_DATA_DIR'] = $dataDir
  $info.EnvironmentVariables['LANEFORGE_TOKEN'] = $token
  $devHost = New-Object LaneforgeDevHost -ArgumentList $info

  $elapsed = 0
  while ($devHost.Port -eq 0) {
    if ($devHost.HasExited) { throw 'Laneforge server exited before it was ready.' }
    if ($elapsed -ge $timeoutSeconds) { throw "Laneforge server was not ready after ${timeoutSeconds}s." }
    Start-Sleep -Seconds 1
    $elapsed++
  }
  $port = $devHost.Port

  Write-Output "Laneforge server ready on 127.0.0.1:$port, starting the Tauri app..."
  $env:LANEFORGE_DEV_HOST_PORT = "$port"
  $env:LANEFORGE_TOKEN = $token
  Push-Location (Join-Path $root 'desktop\ui')
  try {
    & pnpm tauri dev
    $exitCode = $LASTEXITCODE
  }
  finally {
    Pop-Location
  }
}
catch {
  [Console]::Error.WriteLine($_.Exception.Message)
  $exitCode = 1
}
finally {
  $env:LANEFORGE_DEV_HOST_PORT = $savedPort
  $env:LANEFORGE_TOKEN = $savedToken
  if ($devHost) {
    $devHost.CloseInput()
    if (-not $devHost.WaitForExit(5000)) {
      & taskkill /T /F /PID $devHost.Id 2>&1 | Out-Null
      $devHost.WaitForExit(5000) | Out-Null
    }
  }
  Remove-Item -Recurse -Force -ErrorAction SilentlyContinue $workdir
}

exit $exitCode
