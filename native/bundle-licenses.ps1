param([Parameter(Mandatory)][string]$Output)
$ErrorActionPreference = 'Stop'
$metadata = cargo metadata --locked --format-version 1 --filter-platform x86_64-pc-windows-msvc
if ($LASTEXITCODE -ne 0) { throw 'Could not list Rust dependencies.' }

$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('Third-party licenses for campus_connect_core.dll')
foreach ($package in ($metadata | ConvertFrom-Json).packages | Where-Object source | Sort-Object name, version) {
    $lines.Add('')
    $lines.Add("===== $($package.name) $($package.version) ($($package.license)) =====")
    $directory = Split-Path -Parent $package.manifest_path
    $notices = @(Get-ChildItem -LiteralPath $directory -File | Where-Object Name -match '^(LICENSE|COPYING|NOTICE)' | Sort-Object Name)
    if ($notices.Count -eq 0) { throw "No license files found for $($package.name)." }
    foreach ($notice in $notices) {
        $lines.Add($notice.Name)
        $lines.Add((Get-Content -LiteralPath $notice.FullName -Raw -Encoding UTF8))
    }
}
[IO.File]::WriteAllLines($Output, $lines, [Text.Encoding]::UTF8)
