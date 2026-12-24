# Run from any directory on Windows with Windows PowerShell 5.1 and Node.js.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$temp = Join-Path ([System.IO.Path]::GetTempPath()) ('yash-profile-' + [guid]::NewGuid())
New-Item -ItemType Directory -Path $temp | Out-Null
Add-Type -AssemblyName System.Drawing
Add-Type -Path (Join-Path $PSScriptRoot 'ProfileRenderer.cs') -ReferencedAssemblies System.Drawing
[ProfileRenderer]::Render((Join-Path $temp 'mechanism'), 32)
[ProfileRenderer]::Telemetry((Join-Path $temp 'telemetry'), 24)
node (Join-Path $PSScriptRoot 'encode-gif.js') (Join-Path $temp 'mechanism') (Join-Path $root 'assets\mechanism.gif')
node (Join-Path $PSScriptRoot 'encode-gif.js') (Join-Path $temp 'telemetry') (Join-Path $root 'assets\telemetry.gif')
Write-Output "Intermediate frames: $temp"
