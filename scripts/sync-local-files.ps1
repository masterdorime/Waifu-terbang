<#
.SYNOPSIS
    Copies gitignored, local-only files into a git worktree.

.DESCRIPTION
    A git worktree checks out TRACKED files only. Anything gitignored — including
    opencode.json, which holds the model config and an API key — simply does not
    exist there. A fresh worktree therefore starts with no editor config.

    Run this once after creating a worktree.

.PARAMETER Destination
    Path to the worktree root (the folder containing Game/ and docs/).

.EXAMPLE
    .\scripts\sync-local-files.ps1 -Destination "C:\Users\TRISTAN\.local\share\opencode\worktree\<id>\<name>"
#>
param(
    [Parameter(Mandatory = $true)]
    [string]$Destination
)

$repoRoot = Split-Path -Parent $PSScriptRoot

# Add any future gitignored local file here.
$localFiles = @(
    "opencode.json"   # model/editor config — contains credentials, must never be committed
)

if (-not (Test-Path $Destination)) {
    Write-Error "Destination not found: $Destination"
    exit 1
}

foreach ($rel in $localFiles) {
    $src = Join-Path $repoRoot $rel
    $dst = Join-Path $Destination $rel

    if (-not (Test-Path $src)) {
        Write-Warning "Not present in this checkout, skipped: $rel"
        continue
    }

    Copy-Item $src $dst -Force
    Write-Host "Copied $rel"
}

Write-Host ""
Write-Host "Done. These files are gitignored by design — do not add them to version control."
