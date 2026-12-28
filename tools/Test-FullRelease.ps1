#requires -Version 7.2
# SPDX-License-Identifier: GPL-3.0-or-later
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Candidate,
    [string]$History,
    [Parameter(Mandatory)][string]$Work
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$tool = Join-Path $PSScriptRoot 'bin\Release\net9.0\ReleaseTool.dll'
if (!(Test-Path -LiteralPath $tool)) { throw 'Build ReleaseTool first.' }
$channel = (Resolve-Path -LiteralPath $Candidate).Path
$original = if ($History) { (Resolve-Path -LiteralPath $History).Path } else { Split-Path -LiteralPath $channel }
if (Test-Path -LiteralPath $Work) { throw 'Use a fresh, empty test location.' }
dotnet $tool verify $channel $original
if ($LASTEXITCODE) { throw 'Expected a verified candidate.' }
$tag = Split-Path $channel -Leaf
$destination = (New-Item -ItemType Directory -Path $Work).FullName
if ($tag -cnotmatch '^resources-[1-9][0-9]*$') { throw 'Unexpected release directory.' }

# Work only on copies of the two signed files. No test creates or needs a signing key.
function Test-CandidateRejection([string]$Name, [string]$Expected, [scriptblock]$Change) {
    $copy = (New-Item -ItemType Directory -Path "$destination\$Name\$tag").FullName
    Copy-Item -LiteralPath "$channel\resources.json","$channel\latest.json" -Destination $copy
    & $Change $copy
    $report = dotnet $tool verify $copy $original 2>&1 | Out-String
    if (!$LASTEXITCODE -or !$report.Contains($Expected)) { throw "Unexpected result in $Name. $report" }
    "PASS $Name"
}

Test-CandidateRejection 'pointer-signature' 'Invalid Aozora catalog signature' {
    param($folder)
    $path = Join-Path $folder 'latest.json'
    $envelope = Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
    $data = [Convert]::FromBase64String($envelope.signature)
    $data[0] = $data[0] -bxor 1
    $envelope.signature = [Convert]::ToBase64String($data)
    [IO.File]::WriteAllText($path, ($envelope | ConvertTo-Json -Compress))
}
Test-CandidateRejection 'catalog-bytes' 'Version descriptor does not match' {
    param($folder)
    [IO.File]::AppendAllText((Join-Path $folder 'resources.json'), ' ')
}
Test-CandidateRejection 'oversize-pointer' 'Version descriptor too large' {
    param($folder)
    [IO.File]::AppendAllText((Join-Path $folder 'latest.json'), (' ' * 65537))
}
Test-CandidateRejection 'missing-pack' '.ldpack' { }
