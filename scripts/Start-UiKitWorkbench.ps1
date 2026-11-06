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
$arguments = [Collections.Generic.List[string]]::new()
foreach ($value in @($server,'--fl',$carrier,'--page',$(if ($Page) {$Page} else {$selected.defaultPage}),
    '--language',$Language,'--width',$Width.ToString(),'--height',$Height.ToString())) { $arguments.Add($value) }
foreach ($registration in $selected.registrations) {
    $arguments.Add('--registration')
    $arguments.Add((Join-Path $root $registration.assembly) + '::' + $registration.type)
}
if ($Backend -eq 'Native') { $arguments.Add('--game'); $arguments.Add((Resolve-Path -LiteralPath $GameRoot).Path) }
if ($StateDirectory) { $arguments.Add('--state'); $arguments.Add([IO.Path]::GetFullPath($StateDirectory)) }
if ($AuthorDirectory) { $arguments.Add('--author-directory'); $arguments.Add([IO.Path]::GetFullPath($AuthorDirectory)) }
foreach ($flag in @(@($Watch,'--watch'),@($Attach,'--attach'),@($Agent,'--agent'),@($Writable,'--writable'),@($Background,'--background'))) {
    if ($flag[0]) { $arguments.Add($flag[1]) }
}
& dotnet @arguments
exit $LASTEXITCODE
