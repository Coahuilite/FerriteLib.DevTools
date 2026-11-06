[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $StageDirectory,
    [Parameter(Mandatory)][string] $FerriteLibNeutral,
    [string] $FerriteLibNative,
    [string] $NativeBuildDirectory,
    [string] $CheckDirectory,
    [ValidateSet('Legacy08','Current09')][string] $ToolsProfile = 'Current09',
    [ValidateSet('Release','Dev')][string] $Configuration = 'Release'
)
$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSVersion.Major -lt 7) { throw 'Use pwsh 7.' }
$root = Split-Path -Parent $PSScriptRoot
$stage = [IO.Path]::GetFullPath($StageDirectory)
$dist = [IO.Path]::GetFullPath((Join-Path $root 'dist')) + [IO.Path]::DirectorySeparatorChar
if (-not $stage.StartsWith($dist,[StringComparison]::OrdinalIgnoreCase)) { throw 'StageDirectory must be a new directory under this Tools repository dist.' }
if (Test-Path -LiteralPath $stage) { throw 'A fixed stage is immutable. Choose a new StageDirectory.' }
$neutral = (Resolve-Path -LiteralPath $FerriteLibNeutral).Path
$native = if ($FerriteLibNative) { (Resolve-Path -LiteralPath $FerriteLibNative).Path } else { $null }
$products = @('headless')
if ($native) { $products += @('native17','game17') }
foreach ($product in $products) {
    $build = if ($product -eq 'native17' -and $NativeBuildDirectory) { $NativeBuildDirectory } else { Join-Path $root "dist/build/$Configuration/$ToolsProfile/$product" }
    if (-not (Test-Path -LiteralPath $build)) { throw "Build $product first." }
}
New-Item -ItemType Directory -Path $stage | Out-Null
$modRoot = Join-Path $stage 'FerriteLibUiKitTools'
if ($native) {
    New-Item -ItemType Directory -Path $modRoot | Out-Null
    Copy-Item -LiteralPath (Join-Path $root 'About') -Destination (Join-Path $modRoot 'About') -Recurse
    Copy-Item -LiteralPath (Join-Path $root 'LoadFolders.xml') -Destination $modRoot
}
$identities = @()
foreach ($product in $products) {
    $target = if ($product -eq 'game17') { Join-Path $modRoot '1.7/Assemblies' } else { Join-Path $stage $product }
    New-Item -ItemType Directory -Path $target -Force | Out-Null
    # An allowlist of Tools-owned filenames, not a recursive bin copy.
    $build = if ($product -eq 'native17' -and $NativeBuildDirectory) { $NativeBuildDirectory } else { Join-Path $root "dist/build/$Configuration/$ToolsProfile/$product" }
    $files = Get-ChildItem -LiteralPath $build -File | Where-Object Name -Like 'FerriteLib.UiKit.Tools*'
    foreach ($file in $files) {
        Copy-Item -LiteralPath $file.FullName -Destination $target
        if ($file.Extension -eq '.dll') {
            $assembly = [Reflection.Assembly]::LoadFile($file.FullName)
            $identities += [ordered]@{product=$product;file=$file.Name;bytes=$file.Length;assembly=$assembly.FullName;module=$assembly.ManifestModule.ModuleVersionId.ToString()}
        }
    }
}
Copy-Item -LiteralPath (Join-Path $root 'docs/USE.md') -Destination (Join-Path $stage 'USE.md')
Copy-Item -LiteralPath (Join-Path $root 'docs/PROTOCOL.md') -Destination (Join-Path $stage 'PROTOCOL.md')
Copy-Item -LiteralPath (Join-Path $root 'docs/CAPABILITIES.md') -Destination (Join-Path $stage 'CAPABILITIES.md')
Copy-Item -LiteralPath (Join-Path $root 'docs/EXPANSION-PLAN.md') -Destination (Join-Path $stage 'EXPANSION-PLAN.md')
Copy-Item -LiteralPath (Join-Path $root 'docs/VIRTUAL-STAGE.md') -Destination (Join-Path $stage 'VIRTUAL-STAGE.md')
Copy-Item -LiteralPath (Join-Path $root 'LICENSE'),(Join-Path $root 'THIRD-PARTY-NOTICES.md') -Destination $stage
Copy-Item -LiteralPath (Join-Path $root 'tools/UiKitTools.Client.psm1') -Destination $stage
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
$zip = [IO.Compression.ZipFile]::Open((Join-Path $stage 'source-form.zip'),[IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($file in $source) {
        $relative = [IO.Path]::GetRelativePath($root,$file.FullName).Replace('\','/')
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$file.FullName,$relative)
    }
} finally { $zip.Dispose() }
$source | ForEach-Object { [IO.Path]::GetRelativePath($root,$_.FullName) } | Set-Content (Join-Path $stage 'source-files.txt')
$head = $null
if (Test-Path -LiteralPath (Join-Path $root '.git')) {
    Push-Location $root
    try {
        $headOutput = git rev-parse --verify HEAD 2>$null
        if ($LASTEXITCODE -eq 0) { $head = [string]$headOutput }
    } finally { Pop-Location }
}
[ordered]@{product='FerriteLib UiKit Tools';createdAt=[datetime]::Now.ToString('o');sourceRoot=$root;sourceHead=$head;configuration=$Configuration;profile=$ToolsProfile;ferriteLibNeutral=$neutral;ferriteLibNative=$native;flIncluded=$false;gameAssetsIncluded=$false;assemblies=$identities} | ConvertTo-Json -Depth 12 | Set-Content (Join-Path $stage 'identity.json')
Write-Output $stage
