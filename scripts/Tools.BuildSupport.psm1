# Local build/stage mechanics; product selection remains in each public entry.
if ($PSVersionTable.PSVersion.Major -lt 7) { throw 'Use pwsh 7.' }

function Invoke-ToolsBuild {
    param([string[]] $Arguments, [string] $Product, [string[]] $ExtraArguments = @())
    & dotnet @Arguments @ExtraArguments
    if ($LASTEXITCODE -ne 0) { throw "$Product product build failed." }
}

function Resolve-ToolsStageDirectory {
    param([string] $Root, [string] $StageDirectory, [switch] $Workbench)
    $stage = [IO.Path]::GetFullPath($StageDirectory)
    $dist = [IO.Path]::GetFullPath((Join-Path $Root 'dist')).TrimEnd('\','/') + [IO.Path]::DirectorySeparatorChar
    if (-not $stage.StartsWith($dist, [StringComparison]::OrdinalIgnoreCase)) {
        if ($Workbench) { throw 'StageDirectory must be under this Tools dist.' }
        throw 'StageDirectory must be a new directory under this Tools repository dist.'
    }
    if (Test-Path -LiteralPath $stage) {
        if ($Workbench) { throw 'A fixed workbench is immutable; choose a new directory.' }
        throw 'A fixed stage is immutable. Choose a new StageDirectory.'
    }
    $stage
}

function Copy-ToolsCompanionFiles {
    param([string] $Root, [string] $Stage)
    foreach ($file in @('USE.md','PROTOCOL.md','CAPABILITIES.md','EXPANSION-PLAN.md','VIRTUAL-STAGE.md')) {
        Copy-Item -LiteralPath (Join-Path $Root "docs/$file") -Destination (Join-Path $Stage $file)
    }
    foreach ($file in @('LICENSE','THIRD-PARTY-NOTICES.md','tools/UiKitTools.Client.psm1','tools/UiKitTools.Arguments.psm1')) {
        Copy-Item -LiteralPath (Join-Path $Root $file) -Destination $Stage
    }
}

function Read-ToolsAssemblyIdentity {
    param([string] $Path)
    # Load only in a short-lived pwsh child, never hold a build input in the caller.
    $start = [Diagnostics.ProcessStartInfo]::new((Join-Path $PSHOME $(if ($IsWindows) { 'pwsh.exe' } else { 'pwsh' })))
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    $start.Environment['UIKIT_TOOLS_IDENTITY_INPUT'] = $Path
    $code = @'
$ErrorActionPreference="Stop"
$a=[Reflection.Assembly]::LoadFile($env:UIKIT_TOOLS_IDENTITY_INPUT)
$t=$a.GetType("FerriteLib.UiKit.Tools.ToolsCompatibility")
$window=$null; $selection=$null; $hit=$null; $owner=$null
if($t) {
    $f=$t.GetField("WindowShellContract"); if($f){$window=$f.GetRawConstantValue()}
    $f=$t.GetField("SelectionOutlinePresentation"); if($f){$selection=$f.GetRawConstantValue()}
    $f=$t.GetField("CoordinateHitTest"); if($f){$hit=$f.GetRawConstantValue()}
    $f=$t.GetField("OwnerSamplingVersion"); if($f){$owner=$f.GetRawConstantValue()}
}
@{assembly=$a.FullName;module=$a.ManifestModule.ModuleVersionId.ToString();windowShellContract=$window;selectionOutlinePresentation=$selection;coordinateHitTest=$hit;ownerSamplingVersion=$owner} | ConvertTo-Json -Compress
'@
    foreach ($argument in @('-NoProfile','-NonInteractive','-Command', $code)) {
        $start.ArgumentList.Add($argument)
    }
    $process = [Diagnostics.Process]::Start($start)
    try {
        $output = $process.StandardOutput.ReadToEndAsync()
        $errorOutput = $process.StandardError.ReadToEndAsync()
        $process.WaitForExit()
        if ($process.ExitCode -ne 0) { throw "Assembly identity failed (exit $($process.ExitCode)): $($errorOutput.Result)" }
        $output.Result | ConvertFrom-Json -AsHashtable
    } finally { $process.Dispose() }
}
Export-ModuleMember -Function Invoke-ToolsBuild, Resolve-ToolsStageDirectory, Copy-ToolsCompanionFiles, Read-ToolsAssemblyIdentity
