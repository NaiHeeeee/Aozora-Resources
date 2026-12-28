#requires -Version 7.2
# SPDX-License-Identifier: GPL-3.0-or-later
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $PlayerZip,
    [Parameter(Mandatory)][string[]] $LibraryZip,
    [Parameter(Mandatory)][string] $Destination
)
$ErrorActionPreference = 'Stop'
$player = (Resolve-Path -LiteralPath $PlayerZip).ProviderPath
[string[]]$volumes = foreach ($path in $LibraryZip) { (Resolve-Path -LiteralPath $path).ProviderPath }
$target = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Destination)
dotnet build "$PSScriptRoot\ReleaseTool.csproj" -c Release --nologo -v:q --source $PSScriptRoot | Out-Host
if ($LASTEXITCODE) { throw 'ReleaseTool build failed' }
dotnet "$PSScriptRoot\bin\Release\net9.0\ReleaseTool.dll" portable $player $target @volumes | Out-Host
if ($LASTEXITCODE) { throw 'Portable archive failed' }
Get-Item -LiteralPath $target, "$target.sha256" | Select-Object FullName, Length
