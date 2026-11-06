# Local agent client. This module contains no scenario runner or assertions.
Set-StrictMode -Version Latest

function Start-UiKitTools {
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
        [switch] $Writable
    )
    $start = [System.Diagnostics.ProcessStartInfo]::new('dotnet')
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardInput = $true
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    $start.ArgumentList.Add((Resolve-Path -LiteralPath $ServerDll).Path)
    $start.ArgumentList.Add('--fl')
    $start.ArgumentList.Add((Resolve-Path -LiteralPath $FerriteLibDll).Path)
    foreach ($item in $Registration) {
        $start.ArgumentList.Add('--registration')
        $address = $item -split '::', 2
        if ($address.Count -ne 2) { throw 'Registration requires <author.dll>::<qualified-type>.' }
        $start.ArgumentList.Add((Resolve-Path -LiteralPath $address[0]).Path + '::' + $address[1])
    }
    if ($Documents) { $start.ArgumentList.Add('--documents'); $start.ArgumentList.Add((Resolve-Path -LiteralPath $Documents).Path) }
    if ($AuthorDirectory) { $start.ArgumentList.Add('--author-directory'); $start.ArgumentList.Add([IO.Path]::GetFullPath($AuthorDirectory)) }
    $start.ArgumentList.Add('--language'); $start.ArgumentList.Add($Language)
    if ($Watch) { $start.ArgumentList.Add('--watch') }
    if ($Background) { $start.ArgumentList.Add('--background') }
    if ($Attach) {
        if (-not $StateDirectory) { throw 'Attach requires an explicit isolated StateDirectory.' }
        $start.ArgumentList.Add('--attach')
    }
    if ($StateDirectory) { $start.ArgumentList.Add('--state'); $start.ArgumentList.Add([IO.Path]::GetFullPath($StateDirectory)) }
    if ($GameRoot) {
        if (-not $StateDirectory) { throw 'Native preview requires an explicit isolated StateDirectory.' }
        $start.ArgumentList.Add('--agent')
        $start.ArgumentList.Add('--game'); $start.ArgumentList.Add((Resolve-Path -LiteralPath $GameRoot).Path)
        $start.ArgumentList.Add('--page'); $start.ArgumentList.Add($Page)
        $start.ArgumentList.Add('--width'); $start.ArgumentList.Add($Width.ToString([Globalization.CultureInfo]::InvariantCulture))
        $start.ArgumentList.Add('--height'); $start.ArgumentList.Add($Height.ToString([Globalization.CultureInfo]::InvariantCulture))
    }
    elseif ($PSBoundParameters.ContainsKey('Page')) {
        $start.ArgumentList.Add('--page'); $start.ArgumentList.Add($Page)
        $start.ArgumentList.Add('--width'); $start.ArgumentList.Add($Width.ToString([Globalization.CultureInfo]::InvariantCulture))
        $start.ArgumentList.Add('--height'); $start.ArgumentList.Add($Height.ToString([Globalization.CultureInfo]::InvariantCulture))
    }
    if ($Writable) { $start.ArgumentList.Add('--writable') }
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

function Invoke-UiKitTools {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)] $Connection,
        [Parameter(Mandatory)][string] $Method,
        [hashtable] $Parameters = @{},
        [string] $Id = [guid]::NewGuid().ToString('N'),
        [ValidateRange(1, 120000)][int] $TimeoutMs = 10000
    )
    if ($null -ne $Connection.PendingRead) {
        throw 'A prior response is pending. Use Receive-UiKitTools before sending another request; do not replay the operation.'
    }
    $message = @{ jsonrpc = '2.0'; id = $Id; method = $Method; params = $Parameters } | ConvertTo-Json -Depth 24 -Compress
    $Connection.LastRequestId = $Id
    $Connection.Writer.WriteLine($message)
    $Connection.Writer.Flush()
    $Connection.PendingRead = $Connection.Reader.ReadLineAsync()
    Receive-UiKitTools -Connection $Connection -TimeoutMs $TimeoutMs
}

function Receive-UiKitTools {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)] $Connection,
        [ValidateRange(1, 120000)][int] $TimeoutMs = 10000
    )
    if ($null -eq $Connection.PendingRead) { throw 'No response is pending.' }
    if (-not $Connection.PendingRead.Wait($TimeoutMs)) {
        throw "Timed out awaiting JSON-RPC $($Connection.LastRequestId). Receive the pending response, then query requests/result with the same action requestId; no action was retried."
    }
    $line = $Connection.PendingRead.Result
    $Connection.PendingRead = $null
    if ($null -eq $line) {
        $diagnostic = if ($Connection.StandardError.IsCompleted) { $Connection.StandardError.Result } else { '' }
        throw "Tools stream closed. $diagnostic"
    }
    $response = $line | ConvertFrom-Json -AsHashtable -Depth 32
    if ($response.id -ne $Connection.LastRequestId) { throw 'Unexpected response id; stop this connection rather than replaying an operation.' }
    $response
}

function Stop-UiKitTools {
    [CmdletBinding()]
    param([Parameter(Mandatory)] $Connection)
    if ($Connection.Transport -eq 'pipe') {
        $Connection.Pipe.Dispose()
        return # Detach only. Never close the human-owned preview window.
    }
    # EOF allows the Tools owner to cancel queued requests and dispose its own resources.
    # Never kill a user process or close another pane.
    $Connection.Process.StandardInput.Close()
    if (-not $Connection.Process.WaitForExit(10000)) {
        Write-Warning 'Tools has not exited yet. Its process is retained; no unrelated process was terminated.'
    }
}

function Find-UiKitTools {
    [CmdletBinding()]
    param([Parameter(Mandatory)][string] $StateDirectory)
    Get-ChildItem -LiteralPath $StateDirectory -Filter '*.session.json' -File | ForEach-Object {
        $state = Get-Content -LiteralPath $_.FullName -Raw | ConvertFrom-Json -AsHashtable
        if ($state.product -eq 'FerriteLib UiKit Tools' -and $state.state -ne 'closed') {
            $state.descriptor = $_.FullName
            [pscustomobject]$state
        }
    }
}

function Connect-UiKitTools {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string] $Descriptor,
        [switch] $Writable,
        [ValidateRange(1,120000)][int] $TimeoutMs = 10000
    )
    # Re-read discovery on every attach/reconnect; never retain opaque target IDs across connections.
    $expected = Get-Content -LiteralPath $Descriptor -Raw | ConvertFrom-Json -AsHashtable
    if ($expected.product -ne 'FerriteLib UiKit Tools' -or $expected.state -eq 'closed' -or -not $expected.currentUserOnly) {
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
        $reply = Invoke-UiKitTools $connection tools/info -TimeoutMs $TimeoutMs
        $actual = $reply.result
        if ($reply.ContainsKey('error') -or $actual.process -ne $expected.process -or $actual.session -ne $expected.session -or
            $actual.profile -ne $expected.profile -or $actual.ferriteLibModule -ne $expected.ferriteLibModule -or
            $actual.capability -ne $expected.capability) { throw 'Preview identity differs from discovery; no write was attempted.' }
        if ($Writable) {
            $claim = Invoke-UiKitTools $connection session/claim @{
                session=$actual.session; profile=$actual.profile; ferriteLibModule=$actual.ferriteLibModule
            } -TimeoutMs $TimeoutMs
            if ($claim.ContainsKey('error')) { throw $claim.error.message }
        }
        $connection
    } catch { $pipe.Dispose(); throw }
}

Export-ModuleMember -Function Start-UiKitTools, Connect-UiKitTools, Find-UiKitTools, Invoke-UiKitTools, Receive-UiKitTools, Stop-UiKitTools
