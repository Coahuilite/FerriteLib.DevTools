[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $FerriteLibNeutral,
    [string] $FerriteLibNative,
    [string] $RimWorld17Dir,
    [string] $NativeOutputDirectory,
    [ValidateSet('Legacy08','Current09')][string] $ToolsProfile = 'Current09',
    [ValidateSet('Release','Dev')][string] $Configuration = 'Release'
)
$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSVersion.Major -lt 7) { throw 'Use pwsh 7; Windows PowerShell 5 is not supported.' }
$root = Split-Path -Parent $PSScriptRoot
Import-Module (Join-Path $PSScriptRoot 'Tools.BuildSupport.psm1')
$neutral = (Resolve-Path -LiteralPath $FerriteLibNeutral).Path
Push-Location $root
try {
    Invoke-ToolsBuild -Product Headless -Arguments @(
        'build','Source/FerriteLib.UiKit.Tools.Headless/FerriteLib.UiKit.Tools.Headless.csproj','-c',$Configuration,
        "-p:ToolsProfile=$ToolsProfile", "-p:FerriteLibInput=$neutral", '--nologo', '-v:minimal')
    if ($FerriteLibNative) {
        $native = (Resolve-Path -LiteralPath $FerriteLibNative).Path
        $game = (Resolve-Path -LiteralPath $RimWorld17Dir).Path
        $tools = Join-Path $root "dist/build/$Configuration/$ToolsProfile/tools/FerriteLib.UiKit.Tools.dll"
        foreach ($product in @('Native17','Game17')) {
            [string[]] $outputArguments = @()
            if ($product -eq 'Native17' -and $NativeOutputDirectory) { $outputArguments = @("-p:OutputPath=$([IO.Path]::GetFullPath($NativeOutputDirectory))/") }
            Invoke-ToolsBuild -Product $product -Arguments (@(
                'build', "Source/FerriteLib.UiKit.Tools.$product/FerriteLib.UiKit.Tools.$product.csproj", '-c', $Configuration,
                "-p:ToolsProfile=$ToolsProfile", "-p:FerriteLibInput=$native", "-p:ToolsInput=$tools", "-p:RimWorld17Dir=$game",
                '--nologo', '-v:minimal') + $outputArguments)
        }
    }
} finally { Pop-Location }
