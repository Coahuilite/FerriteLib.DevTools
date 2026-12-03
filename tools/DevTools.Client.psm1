# Local agent client. This module contains no scenario runner or assertions.
Set-StrictMode -Version Latest
Import-Module (Join-Path $PSScriptRoot 'DevTools.Arguments.psm1') -Scope Local

function Start-FerriteDevTools {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string] $ServerDll,
        [Parameter(Mandatory)][string] $FerriteLibDll,
        [string[]] $Registration = @(),
        [string] $Documents,
        [string] $AuthorDirectory,
        [ValidateSet('zh-Hans','en')][string] $Language = 'zh-Hans',
        [switch] $Watch,
        [switch] $Attach,
        [switch] $Background,
        [string] $GameRoot,
        [string] $StateDirectory,
        [string] $Page = 'tools.components',
        [ValidateRange(320,4096)][int] $Width = 1120,
        [ValidateRange(240,4096)][int] $Height = 760,
        [switch] $Stage,
        [int] $TargetWidth = 1920,
        [int] $TargetHeight = 1080,
        [float] $UiScale = 1,
        [switch] $Writable
    )
    $start = [System.Diagnostics.ProcessStartInfo]::new('dotnet')
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardInput = $true
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    $registrations = @($Registration | ForEach-Object {
        $address = $_ -split '::', 2
        if ($address.Count -ne 2) { throw 'Registration requires <author.dll>::<qualified-type>.' }
        (Resolve-Path -LiteralPath $address[0]).Path + '::' + $address[1]
    })
    if ($Attach -and -not $StateDirectory) { throw 'Attach requires an explicit isolated StateDirectory.' }
    if ($GameRoot -and -not $StateDirectory) { throw 'Native preview requires an explicit isolated StateDirectory.' }
    $options = @{
        ServerDll = (Resolve-Path -LiteralPath $ServerDll).Path
        FerriteLibDll = (Resolve-Path -LiteralPath $FerriteLibDll).Path
        Registration = $registrations; Language = $Language
        AuthorDirectory = $AuthorDirectory; StateDirectory = $StateDirectory
        Page = $Page; Width = $Width; Height = $Height
        IncludeViewport = [bool]($GameRoot -or $PSBoundParameters.ContainsKey('Page'))
        Agent = [bool]$GameRoot; Watch = $Watch; Attach = $Attach
        Background = $Background; Writable = $Writable
        Stage = $Stage; TargetWidth = $TargetWidth; TargetHeight = $TargetHeight; UiScale = $UiScale
    }
    if ($Documents) { $options.Documents = (Resolve-Path -LiteralPath $Documents).Path }
    if ($GameRoot) { $options.GameRoot = (Resolve-Path -LiteralPath $GameRoot).Path }
    foreach ($argument in (New-FerriteDevToolsArguments @options)) { $start.ArgumentList.Add($argument) }
    $process = [System.Diagnostics.Process]::Start($start)
    [pscustomobject]@{
        Process = $process
        Transport = 'stdio'
        Reader = $process.StandardOutput
        Writer = $process.StandardInput
        PendingRead = $null
        LastRequestId = ''
        StandardError = $process.StandardError.ReadToEndAsync()
    }
}

function Invoke-FerriteDevTools {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)] $Connection,
        [Parameter(Mandatory)][string] $Method,
        [hashtable] $Parameters = @{},
        [string] $Id = [guid]::NewGuid().ToString('N'),
        [ValidateRange(1, 120000)][int] $TimeoutMs = 10000
    )
    if ($null -ne $Connection.PendingRead) {
        throw 'A prior response is pending. Use Receive-FerriteDevTools before sending another request; do not replay the operation.'
    }
    $message = @{ jsonrpc = '2.0'; id = $Id; method = $Method; params = $Parameters } | ConvertTo-Json -Depth 24 -Compress
    $Connection.LastRequestId = $Id
    $Connection.Writer.WriteLine($message)
    $Connection.Writer.Flush()
    $Connection.PendingRead = $Connection.Reader.ReadLineAsync()
    Receive-FerriteDevTools -Connection $Connection -TimeoutMs $TimeoutMs
}

function Receive-FerriteDevTools {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)] $Connection,
        [ValidateRange(1, 120000)][int] $TimeoutMs = 10000
    )
    if ($null -eq $Connection.PendingRead) { throw 'No response is pending.' }
    if (-not $Connection.PendingRead.Wait($TimeoutMs)) {
        throw "Timed out awaiting transport JSON-RPC id $($Connection.LastRequestId); this did not cancel the action or prove it has not executed. Use Receive-FerriteDevTools to read the pending response, then query requests/result with the original action requestId. Do not replay, reconnect to recover an action, or substitute a US OperationId."
    }
    $line = $Connection.PendingRead.Result
    $Connection.PendingRead = $null
    if ($null -eq $line) {
        $diagnostic = if ($Connection.StandardError.IsCompleted) { $Connection.StandardError.Result } else { '' }
        throw "Tools stream closed awaiting transport JSON-RPC id $($Connection.LastRequestId). An unreceived action result is unknown, not cancelled; inspect actual business state and do not replay under a new requestId or connection. $diagnostic"
    }
    $response = $line | ConvertFrom-Json -AsHashtable -Depth 32
    if ($response.id -ne $Connection.LastRequestId) { throw 'Unexpected response id; stop this connection rather than replaying an operation.' }
    $response
}

function Get-FerriteDevToolsHit {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)] $Connection,
        [Parameter(Mandatory)][int] $HostId,
        [Parameter(Mandatory)][ValidateSet('HostWindow','Desktop')][string] $Space,
        [Parameter(Mandatory)][float] $X,
        [Parameter(Mandatory)][float] $Y
    )
    if (-not [float]::IsFinite($X) -or -not [float]::IsFinite($Y)) { throw 'Coordinates must be finite.' }
    # Never connect, capture, retarget, select or retry as a side effect of reading a point.
    $info = Invoke-FerriteDevTools $Connection tools/info
    if ($info.ContainsKey('error')) { return $info }
    if (-not $info.result.ContainsKey('coordinateHitTest') -or $info.result.coordinateHitTest -ne 1) { throw 'This Tools build does not expose coordinate-hit v1. Use its explicit paired build.' }
    if ($Space -eq 'HostWindow') {
        return Invoke-FerriteDevTools $Connection targets/hit-test @{host=$HostId;x=$X;y=$Y}
    }
    $stage = Invoke-FerriteDevTools $Connection stage/read
    if ($stage.ContainsKey('error')) { return $stage }
    Invoke-FerriteDevTools $Connection stage/hit-test @{host=$HostId;x=$X;y=$Y;
        targetRevision=$stage.result.targetRevision;viewRevision=$stage.result.viewRevision}
}

function Select-FerriteDevToolsHit {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)] $Connection,
        [Parameter(Mandatory)][int] $HostId,
        [Parameter(Mandatory)][float] $X,
        [Parameter(Mandatory)][float] $Y
    )
    if (-not [float]::IsFinite($X) -or -not [float]::IsFinite($Y)) { throw 'Coordinates must be finite.' }
    # Explicit write, desktop framebuffer pixels. Stale/nonhit leaves selection intact.
    $stage = Invoke-FerriteDevTools $Connection stage/read
    if ($stage.ContainsKey('error')) { return $stage }
    Invoke-FerriteDevTools $Connection stage/select-at @{host=$HostId;x=$X;y=$Y;
        targetRevision=$stage.result.targetRevision;viewRevision=$stage.result.viewRevision}
}

function Stop-FerriteDevTools {
    [CmdletBinding()]
    param([Parameter(Mandatory)] $Connection)
    if ($Connection.Transport -eq 'pipe') {
        $Connection.Pipe.Dispose()
        return # Detach only. Never close the human-owned preview window.
    }
    # EOF closes unattempted pending requests and disposes owned resources; completed business is not undone.
    # Never kill a user process or close another pane.
    $Connection.Process.StandardInput.Close()
    if (-not $Connection.Process.WaitForExit(10000)) {
        Write-Warning 'Tools has not exited yet. Its process is retained; no unrelated process was terminated.'
    }
}

function Find-FerriteDevTools {
    [CmdletBinding()]
    param([Parameter(Mandatory)][string] $StateDirectory)
    Get-ChildItem -LiteralPath $StateDirectory -Filter '*.session.json' -File | ForEach-Object {
        $state = Get-Content -LiteralPath $_.FullName -Raw | ConvertFrom-Json -AsHashtable
        if ($state.product -eq 'FerriteLib DevTools' -and $state.state -ne 'closed') {
            $state.descriptor = $_.FullName
            [pscustomobject]$state
        }
    }
}

function Connect-FerriteDevTools {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string] $Descriptor,
        [switch] $Writable,
        [ValidateRange(1,120000)][int] $TimeoutMs = 10000
    )
    # Re-read discovery on every attach/reconnect; never retain opaque target IDs across connections.
    $expected = Get-Content -LiteralPath $Descriptor -Raw | ConvertFrom-Json -AsHashtable
    if ($expected.product -ne 'FerriteLib DevTools' -or $expected.state -eq 'closed' -or -not $expected.currentUserOnly) {
        throw 'This is not a live current-user Tools descriptor. Rediscover the preview.'
    }
    $pipe = [IO.Pipes.NamedPipeClientStream]::new('.', $expected.pipe, [IO.Pipes.PipeDirection]::InOut,
        [IO.Pipes.PipeOptions]::Asynchronous -bor [IO.Pipes.PipeOptions]::CurrentUserOnly)
    try {
        $pipe.Connect($TimeoutMs)
        $connection = [pscustomobject]@{
            Process = $null; Pipe = $pipe; Transport = 'pipe'
            Reader = [IO.StreamReader]::new($pipe, [Text.UTF8Encoding]::new($false), $false, 4096, $true)
            Writer = [IO.StreamWriter]::new($pipe, [Text.UTF8Encoding]::new($false), 4096, $true)
            PendingRead = $null; LastRequestId = ''; StandardError = [Threading.Tasks.Task]::FromResult('')
            Descriptor = [IO.Path]::GetFullPath($Descriptor)
        }
        $reply = Invoke-FerriteDevTools $connection tools/info -TimeoutMs $TimeoutMs
        $actual = $reply.result
        if ($reply.ContainsKey('error') -or $actual.process -ne $expected.process -or $actual.session -ne $expected.session -or
            $actual.profile -ne $expected.profile -or $actual.ferriteLibModule -ne $expected.ferriteLibModule -or
            $actual.capability -ne $expected.capability) { throw 'Preview identity differs from discovery; no write was attempted.' }
        if ($Writable) {
            $claim = Invoke-FerriteDevTools $connection session/claim @{
                session=$actual.session; profile=$actual.profile; ferriteLibModule=$actual.ferriteLibModule
            } -TimeoutMs $TimeoutMs
            if ($claim.ContainsKey('error')) { throw $claim.error.message }
        }
        $connection
    } catch { $pipe.Dispose(); throw }
}

Export-ModuleMember -Function Start-FerriteDevTools, Connect-FerriteDevTools, Find-FerriteDevTools, Invoke-FerriteDevTools, Receive-FerriteDevTools, Stop-FerriteDevTools, Get-FerriteDevToolsHit, Select-FerriteDevToolsHit
