# Shared argument vocabulary for the packaged launcher and the stdio client.
# Callers retain their own input validation and process/transport lifetime.
function New-FerriteDevToolsArguments {
    param(
        [string] $ServerDll, [string] $FerriteLibDll,
        [string[]] $Registration = @(), [string] $Documents,
        [string] $AuthorDirectory, [string] $Language = 'zh-Hans',
        [string] $GameRoot, [string] $StateDirectory, [string] $Page,
        [int] $Width, [int] $Height, [switch] $IncludeViewport,
        [switch] $Stage, [int] $TargetWidth = 1920, [int] $TargetHeight = 1080, [float] $UiScale = 1,
        [switch] $Watch, [switch] $Attach, [switch] $Agent,
        [switch] $Writable, [switch] $Background
    )
    $arguments = [Collections.Generic.List[string]]::new()
    foreach ($value in @($ServerDll, '--fl', $FerriteLibDll)) { $arguments.Add($value) }
    foreach ($item in $Registration) { $arguments.Add('--registration'); $arguments.Add($item) }
    if ($Documents) { $arguments.Add('--documents'); $arguments.Add($Documents) }
    if ($AuthorDirectory) { $arguments.Add('--author-directory'); $arguments.Add([IO.Path]::GetFullPath($AuthorDirectory)) }
    $arguments.Add('--language'); $arguments.Add($Language)
    if ($GameRoot) { $arguments.Add('--game'); $arguments.Add($GameRoot) }
    if ($StateDirectory) { $arguments.Add('--state'); $arguments.Add([IO.Path]::GetFullPath($StateDirectory)) }
    if ($IncludeViewport) {
        $arguments.Add('--page'); $arguments.Add($Page)
        $arguments.Add('--width'); $arguments.Add($Width.ToString([Globalization.CultureInfo]::InvariantCulture))
        $arguments.Add('--height'); $arguments.Add($Height.ToString([Globalization.CultureInfo]::InvariantCulture))
    }
    if ($Stage) {
        $arguments.Add('--stage')
        foreach ($pair in @(@('--target-width',$TargetWidth), @('--target-height',$TargetHeight), @('--ui-scale',$UiScale))) {
            $arguments.Add($pair[0]); $arguments.Add($pair[1].ToString([Globalization.CultureInfo]::InvariantCulture))
        }
    }
    foreach ($flag in @(@($Watch,'--watch'), @($Attach,'--attach'), @($Agent,'--agent'), @($Writable,'--writable'), @($Background,'--background'))) {
        if ($flag[0]) { $arguments.Add($flag[1]) }
    }
    $arguments.ToArray()
}
Export-ModuleMember -Function New-FerriteDevToolsArguments
