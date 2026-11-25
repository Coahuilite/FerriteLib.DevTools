#requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$FerriteLibNeutral,
    [Parameter(Mandatory)][string]$Layout,
    [switch]$Json
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$diagnostics = [Collections.Generic.List[object]]::new()
$report = [ordered]@{ status = 'unavailable'; layout = $Layout; carrier = $FerriteLibNeutral
    api = $null; mvid = $null; source = $null; containersChecked = 0
    checks = @('layout.parse', 'container.attributes', 'style.declaration'); diagnostics = $diagnostics }

function Add-Diagnostic($severity, $rule, $location, $message, $fix) {
    $diagnostics.Add([ordered]@{ severity = $severity; rule = $rule; location = $location; message = $message; fix = $fix })
}

function Test-Element($spec, [string]$parent) {
    $segment = if ($spec.Id) { $spec.Id } else { $spec.Kind }
    $path = if ($parent) { "$parent/$segment" } else { $segment }
    if ($isContainer.Invoke($null, @($spec.Kind))) {
        $report.containersChecked++
        try { $null = $attributes.Invoke($compiler, @($spec, $path, $true)) }
        catch {
            $cause = $_.Exception.GetBaseException()
            if ($cause.GetType().FullName -ne 'FerriteLib.UiKit.Kernel.UiContractException') { throw }
            Add-Diagnostic error container.attributes $path $cause.Message 'Correct the named container attribute or its value at this element.'
        }
    }
    foreach ($child in $spec.Children) { Test-Element $child $path }
}

try {
    $report.carrier = (Get-Item -LiteralPath $FerriteLibNeutral).FullName
    $assembly = [Reflection.Assembly]::LoadFrom($report.carrier)
    if ($assembly.Location -ne $report.carrier -or $assembly.GetName().Name -cne 'FerriteLib.UiKit') {
        throw 'Expected the selected FerriteLib.UiKit assembly. Use a fresh pwsh process.'
    }
    $report.mvid = $assembly.ManifestModule.ModuleVersionId.ToString()
    $version = [FerriteLib.UiKit.Kernel.FerriteLibVersion]::Api
    $report.api = $version.ToString()
    if ($version.Major -ne 0 -or $version.Minor -ne 9) { throw "Unsupported UiKit API $version. Select a Current09 neutral DLL." }
    if ($assembly.GetReferencedAssemblies().Name -match '^(Assembly-CSharp|UnityEngine)(\.|$)') { throw 'Select the neutral carrier for the offline parser.' }
    $type = $assembly.GetType('FerriteLib.UiKit.Kernel.UiDefinitionCompiler', $true)
    $specType = $assembly.GetType('FerriteLib.UiKit.Kernel.UiElementSpec', $true)
    $readerType = $assembly.GetType('FerriteLib.UiKit.Kernel.IUiBindingAccess', $true)
    $ctor = $type.GetConstructor('Instance,NonPublic', $null, [type[]]@([string], $readerType), $null)
    $attributes = $type.GetMethod('ValidateAttributes', 'Instance,NonPublic', $null, [type[]]@($specType, [string], [bool]), $null)
    $isContainer = $type.GetMethod('IsContainerKind', 'Static,NonPublic', $null, [type[]]@([string]), $null)
    if (!$ctor -or !$attributes -or !$isContainer) { throw 'This carrier lacks the supported Current09 container validator.' }

    $report.layout = (Get-Item -LiteralPath $Layout).FullName
    try { $manifest = [FerriteLib.UiKit.Kernel.UiLayoutManifest]::ParseFile($report.layout) }
    catch {
        $cause = $_.Exception
        while ($cause.InnerException -and $cause -isnot [FormatException]) { $cause = $cause.InnerException }
        if ($cause -isnot [FormatException]) { throw }
        $location = if ($cause.Message -match 'at line (\d+)(?:, position (\d+))?') { $Matches[0] }
                    elseif ($cause.Message -match " at '([^']+)'" ) { $Matches[1] }
                    else { $report.layout }
        Add-Diagnostic error layout.parse $location $cause.Message 'Correct the indicated XML declaration, ID or template reference, then rerun.'
        $manifest = $null
    }
    if ($null -ne $manifest) {
        $report.source = $manifest.Source
        $compiler = $ctor.Invoke(@($manifest.Source, $null))
        foreach ($root in $manifest.Roots) { Test-Element $root '' }
        foreach ($template in $manifest.Templates.Values) { Test-Element $template '<Templates>' }
        foreach ($issue in $manifest.Styles.Issues) {
            Add-Diagnostic warning style.declaration ("<Styles> " + $issue.ElementPath).Trim() $issue.Message 'Correct the indicated embedded style declaration and check the appearance again.'
        }
    }
    $exitCode = if ($diagnostics.Count) { 1 } else { 0 }
    $report.status = if ($exitCode) { 'findings' } else { 'ok' }
} catch {
    Add-Diagnostic error input $null $_.Exception.GetBaseException().Message 'Check the file paths and use the matching Current09 neutral DLL in a fresh pwsh process.'
    $exitCode = 2
}
if ($Json) { $report | ConvertTo-Json -Depth 6 }
else {
    Write-Output ("{0}  {1}  UiKit API {2} ({3})  {4} container declarations" -f $report.status, $report.layout, $report.api, $report.mvid, $report.containersChecked)
    foreach ($d in $diagnostics) { Write-Output ("[{0}] {1} {2}: {3} {4}" -f $d.severity, $d.rule, $d.location, $d.message, $d.fix) }
}
exit $exitCode
