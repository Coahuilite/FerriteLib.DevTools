[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $StageDirectory,
    [string] $FerriteLibNeutral,
    [string] $FerriteLibNative,
    [string] $NativeBuildDirectory,
    [string] $BuildDirectory,
    [ValidateSet('All','Offline','Game17')][string] $Product = 'All',
    [string] $CheckDirectory,
    [ValidateSet('Legacy08','Current09')][string] $ToolsProfile = 'Current09',
    [ValidateSet('Release','Dev')][string] $Configuration = 'Release'
)
$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSVersion.Major -lt 7) { throw 'Use pwsh 7.' }
$root = Split-Path -Parent $PSScriptRoot
Import-Module (Join-Path $PSScriptRoot 'Tools.BuildSupport.psm1')
$stage = Resolve-ToolsStageDirectory -Root $root -StageDirectory $StageDirectory
$neutral = if ($FerriteLibNeutral) { (Resolve-Path -LiteralPath $FerriteLibNeutral).Path } else { $null }
$native = if ($FerriteLibNative) { (Resolve-Path -LiteralPath $FerriteLibNative).Path } else { $null }
if ($Product -ne 'Game17' -and -not $neutral) { throw 'Offline/headless staging requires FerriteLibNeutral.' }
$products = @(if ($Product -eq 'Game17') { 'game17' } else { 'headless' })
if ($native -and $Product -ne 'Game17') { $products += @('native17'); if ($Product -eq 'All') { $products += 'game17' } }
if ($Product -eq 'Game17' -and -not $native) { throw 'Game17 requires its explicit native carrier.' }
$buildRoot = if ($BuildDirectory) { [IO.Path]::GetFullPath($BuildDirectory) } else { Join-Path $root 'dist/build' }
foreach ($targetProduct in $products) {
    $build = if ($targetProduct -eq 'native17' -and $NativeBuildDirectory) { $NativeBuildDirectory } else { Join-Path $buildRoot "$Configuration/$ToolsProfile/$targetProduct" }
    if (-not (Test-Path -LiteralPath $build)) { throw "Build $targetProduct first." }
}
New-Item -ItemType Directory -Path $stage | Out-Null
$modRoot = Join-Path $stage 'FerriteLibUiKitTools'
if ($products -contains 'game17') {
    New-Item -ItemType Directory -Path $modRoot | Out-Null
    Copy-Item -LiteralPath (Join-Path $root 'About') -Destination (Join-Path $modRoot 'About') -Recurse
    Copy-Item -LiteralPath (Join-Path $root 'LoadFolders.xml') -Destination $modRoot
}
$identities = @()
foreach ($targetProduct in $products) {
    $target = if ($targetProduct -eq 'game17') { Join-Path $modRoot '1.7/Assemblies' } else { Join-Path $stage $targetProduct }
    New-Item -ItemType Directory -Path $target -Force | Out-Null
    # An allowlist of Tools-owned filenames, not a recursive bin copy.
    $build = if ($targetProduct -eq 'native17' -and $NativeBuildDirectory) { $NativeBuildDirectory } else { Join-Path $buildRoot "$Configuration/$ToolsProfile/$targetProduct" }
    $files = Get-ChildItem -LiteralPath $build -File | Where-Object Name -Like 'FerriteLib.UiKit.Tools*'
    foreach ($file in $files) {
        Copy-Item -LiteralPath $file.FullName -Destination $target
        if ($file.Extension -eq '.dll') {
            $assembly = Read-ToolsAssemblyIdentity -Path $file.FullName
            $identities += [ordered]@{product=$targetProduct;file=$file.Name;bytes=$file.Length;assembly=$assembly.assembly;module=$assembly.module;
                windowShellContract=$assembly.windowShellContract;selectionOutlinePresentation=$assembly.selectionOutlinePresentation;coordinateHitTest=$assembly.coordinateHitTest;ownerSamplingVersion=$assembly.ownerSamplingVersion}
        }
    }
}
Copy-ToolsCompanionFiles -Root $root -Stage $stage
if ($CheckDirectory) {
    New-Item -ItemType Directory -Path (Join-Path $stage 'checks') | Out-Null
    Get-ChildItem -LiteralPath $CheckDirectory -File | Where-Object Extension -In @('.log','.jsonl','.json','.png') | Copy-Item -Destination (Join-Path $stage 'checks')
}
$source = @()
foreach ($folder in @('FerriteLib.UiKit.Tools','FerriteLib.UiKit.Tools.Headless','FerriteLib.UiKit.Tools.Native17','FerriteLib.UiKit.Tools.Game17')) {
    $source += Get-ChildItem -LiteralPath (Join-Path $root "Source/$folder") -Recurse -File | Where-Object FullName -NotMatch '[\\/](bin|obj)[\\/]'
}
$source += Get-ChildItem -LiteralPath (Join-Path $root 'docs') -File
$source += Get-Item -LiteralPath (Join-Path $root 'LICENSE'),(Join-Path $root 'THIRD-PARTY-NOTICES.md'),(Join-Path $root 'AGENTS.md'),(Join-Path $root 'FerriteLib.local.props.example'),(Join-Path $root 'scripts/privacy-audit.ps1')
$source += Get-Item -LiteralPath (Join-Path $root 'README.md'),(Join-Path $root '.gitignore'),(Join-Path $root 'Directory.Build.props'),(Join-Path $root 'LoadFolders.xml'),(Join-Path $root 'About/About.xml'),(Join-Path $root 'tools/UiKitTools.Client.psm1'),(Join-Path $root 'scripts/build-tools.ps1'),(Join-Path $root 'scripts/stage-tools.ps1'),(Join-Path $root 'scripts/Start-UiKitWorkbench.ps1'),(Join-Path $root 'scripts/stage-workbench.ps1')
$source += Get-Item -LiteralPath (Join-Path $root 'scripts/Tools.BuildSupport.psm1'),(Join-Path $root 'tools/UiKitTools.Arguments.psm1')
$source += Get-Item -Force -LiteralPath (Join-Path $root '.gitattributes'),(Join-Path $root 'scripts/repo.config.json'),(Join-Path $root 'scripts/githooks/pre-push')
$source += Get-ChildItem -LiteralPath (Join-Path $root 'scripts/engine') -File
$source += Get-ChildItem -LiteralPath (Join-Path $root 'scripts') -Filter '*.mjs' -File
$zip = [IO.Compression.ZipFile]::Open((Join-Path $stage 'source-form.zip'),[IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($file in $source) {
        $relative = [IO.Path]::GetRelativePath($root,$file.FullName).Replace('\','/')
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$file.FullName,$relative)
    }
} finally { $zip.Dispose() }
$source | ForEach-Object { [IO.Path]::GetRelativePath($root,$_.FullName) } | Set-Content (Join-Path $stage 'source-files.txt')
$head = $null
$sourceChanges = @()
if (Test-Path -LiteralPath (Join-Path $root '.git')) {
    Push-Location $root
    try {
        $headOutput = git rev-parse --verify HEAD 2>$null
        if ($LASTEXITCODE -eq 0) { $head = [string]$headOutput }
        $sourceChanges = @(git status --short)
    } finally { Pop-Location }
}
[ordered]@{product='FerriteLib UiKit Tools';delivery=$Product;products=$products;createdAt=[datetime]::Now.ToString('o');sourceRoot=$root;sourceHead=$head;sourceChanges=$sourceChanges;configuration=$Configuration;profile=$ToolsProfile;ferriteLibNeutral=$neutral;ferriteLibNative=$native;flIncluded=$false;gameAssetsIncluded=$false;assemblies=$identities} | ConvertTo-Json -Depth 12 | Set-Content (Join-Path $stage 'identity.json')
Write-Output $stage
