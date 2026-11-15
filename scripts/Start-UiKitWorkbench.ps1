[CmdletBinding()]
param(
    [string] $PackageRoot = $PSScriptRoot,
    [ValidateSet('Legacy08','Current09')][string] $Profile = 'Legacy08',
    [ValidateSet('Native','Headless')][string] $Backend = 'Native',
    [string] $GameRoot,
    [string] $StateDirectory,
    [string] $AuthorDirectory,
    [string] $Page,
    [ValidateSet('zh-Hans','en')][string] $Language = 'zh-Hans',
    [ValidateRange(320,4096)][int] $Width = 1320,
    [ValidateRange(240,4096)][int] $Height = 900,
    [switch] $Stage,
    [int] $TargetWidth = 1920,
    [int] $TargetHeight = 1080,
    [float] $UiScale = 1,
    [switch] $Watch,
    [switch] $Attach,
    [switch] $Agent,
    [switch] $Writable,
    [switch] $Background
)
$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSVersion.Major -lt 7) { throw 'Use pwsh 7.' }
$root = (Resolve-Path -LiteralPath $PackageRoot).Path
$manifest = Get-Content -LiteralPath (Join-Path $root 'workbench.json') -Raw | ConvertFrom-Json -AsHashtable
$selected = $manifest.profiles[$Profile]
if (-not $selected) { throw "No packaged profile: $Profile" }
if ($Backend -eq 'Native' -and (-not $GameRoot -or -not $StateDirectory)) {
    throw 'Native requires the exact local GameRoot and an explicit isolated StateDirectory.'
}
if ($Attach -and -not $StateDirectory) { throw 'Attach requires an isolated StateDirectory.' }
if ($Watch -and -not $AuthorDirectory) { throw 'Watch requires an explicit editable AuthorDirectory.' }
$server = Join-Path $root $(if ($Backend -eq 'Native') { $selected.nativeServer } else { $selected.headlessServer })
$carrier = Join-Path $root $(if ($Backend -eq 'Native') { $selected.nativeCarrier } else { $selected.neutralCarrier })
# Both the source checkout and the staged package carry the same argument helper.
$moduleRoot = if (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'UiKitTools.Arguments.psm1')) { $PSScriptRoot } else { Join-Path (Split-Path -Parent $PSScriptRoot) 'tools' }
Import-Module (Join-Path $moduleRoot 'UiKitTools.Arguments.psm1')
$options = @{
    ServerDll = $server; FerriteLibDll = $carrier
    Registration = @($selected.registrations | ForEach-Object { (Join-Path $root $_.assembly) + '::' + $_.type })
    Page = $(if ($Page) { $Page } else { $selected.defaultPage })
    Language = $Language; Width = $Width; Height = $Height; IncludeViewport = $true
    StateDirectory = $StateDirectory; AuthorDirectory = $AuthorDirectory
    Watch = $Watch; Attach = $Attach; Agent = $Agent; Writable = $Writable; Background = $Background
    Stage = $Stage; TargetWidth = $TargetWidth; TargetHeight = $TargetHeight; UiScale = $UiScale
}
if ($Backend -eq 'Native') { $options.GameRoot = (Resolve-Path -LiteralPath $GameRoot).Path }
$arguments = @(New-UiKitToolsArguments @options)
& dotnet @arguments
exit $LASTEXITCODE
