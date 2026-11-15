[CmdletBinding()]
param(
    [string] $FerriteLibNeutral,
    [string] $FerriteLibNative,
    [string] $RimWorld17Dir,
    [string] $NativeOutputDirectory,
    [ValidateSet('All','Offline','Game17')][string] $Product = 'All',
    [string] $OutputDirectory,
    [switch] $WindowShell,
    [switch] $CoordinateHitTest,
    [switch] $OwnerSampling,
    [ValidateSet('Legacy08','Current09')][string] $ToolsProfile = 'Current09',
    [ValidateSet('Release','Dev')][string] $Configuration = 'Release'
)
$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSVersion.Major -lt 7) { throw 'Use pwsh 7; Windows PowerShell 5 is not supported.' }
$root = Split-Path -Parent $PSScriptRoot
Import-Module (Join-Path $PSScriptRoot 'Tools.BuildSupport.psm1')
$buildRoot = if ($OutputDirectory) { [IO.Path]::GetFullPath($OutputDirectory) } else { Join-Path $root 'dist/build' }
$common = @(if ($OutputDirectory) { "-p:ToolsBuildRoot=$buildRoot" })
if ($OwnerSampling) {
    if ($ToolsProfile -ne 'Current09' -or -not $OutputDirectory) { throw 'OwnerSampling requires Current09 and an independent OutputDirectory.' }
    $common += '-p:ToolsOwnerSampling=true'
}
if ($CoordinateHitTest) {
    if (-not $WindowShell) { throw 'CoordinateHitTest requires explicit WindowShell; use a new output root and its paired v2 carrier.' }
    $common += '-p:ToolsCoordinateHitTest=true'
}
if ($WindowShell) {
    if ($ToolsProfile -ne 'Current09') { throw 'WindowShell requires Current09 and the explicitly paired shell-v1 carrier.' }
    if (-not $OutputDirectory) { throw 'WindowShell requires an independent OutputDirectory; do not replace the old carrier build.' }
    $common += '-p:ToolsWindowShell=true'
}
Push-Location $root
try {
    if ($Product -ne 'Game17') {
        $neutral = (Resolve-Path -LiteralPath $FerriteLibNeutral).Path
        Invoke-ToolsBuild -Product Headless -Arguments @(
            'build','Source/FerriteLib.UiKit.Tools.Headless/FerriteLib.UiKit.Tools.Headless.csproj','-c',$Configuration,
            "-p:ToolsProfile=$ToolsProfile", "-p:FerriteLibInput=$neutral", '--nologo', '-v:minimal') -ExtraArguments $common
    }
    if ($Product -eq 'Game17' -and -not $FerriteLibNative) { throw 'Game17 requires FerriteLibNative and RimWorld17Dir; it does not require a neutral carrier or offline host.' }
    if ($FerriteLibNative) {
        $native = (Resolve-Path -LiteralPath $FerriteLibNative).Path
        $game = (Resolve-Path -LiteralPath $RimWorld17Dir).Path
        $tools = Join-Path $buildRoot "$Configuration/$ToolsProfile/tools/FerriteLib.UiKit.Tools.dll"
        if ($Product -eq 'Game17') {
            Invoke-ToolsBuild -Product Tools -Arguments (@('build','Source/FerriteLib.UiKit.Tools/FerriteLib.UiKit.Tools.csproj','-c',$Configuration,"-p:ToolsProfile=$ToolsProfile","-p:FerriteLibInput=$native",'--nologo','-v:minimal') + $common)
        }
        $products = switch ($Product) { 'All' { @('Native17','Game17') }; 'Offline' { @('Native17') }; 'Game17' { @('Game17') } }
        foreach ($target in $products) {
            [string[]] $outputArguments = @()
            if ($target -eq 'Native17' -and $NativeOutputDirectory) { $outputArguments = @("-p:OutputPath=$([IO.Path]::GetFullPath($NativeOutputDirectory))/") }
            Invoke-ToolsBuild -Product $target -Arguments (@(
                'build', "Source/FerriteLib.UiKit.Tools.$target/FerriteLib.UiKit.Tools.$target.csproj", '-c', $Configuration,
                "-p:ToolsProfile=$ToolsProfile", "-p:FerriteLibInput=$native", "-p:ToolsInput=$tools", "-p:RimWorld17Dir=$game",
                '--nologo', '-v:minimal') + $common + $outputArguments)
        }
    }
} finally { Pop-Location }
