[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $StageDirectory,
    [Parameter(Mandatory)][string] $LegacyToolsRoot,
    [Parameter(Mandatory)][string] $CurrentToolsRoot,
    [Parameter(Mandatory)][string] $LegacyFlRoot,
    [Parameter(Mandatory)][string] $CurrentFlRoot,
    [Parameter(Mandatory)][string] $AuthorProviderRoot,
    [Parameter(Mandatory)][string] $AuthorRegistrationType,
    [Parameter(Mandatory)][string] $AuthorPreviewId,
    [string[]] $EvidenceFiles = @()
)
$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSVersion.Major -lt 7) { throw 'Use pwsh 7.' }
$root = Split-Path -Parent $PSScriptRoot
$stage = [IO.Path]::GetFullPath($StageDirectory)
$dist = [IO.Path]::GetFullPath((Join-Path $root 'dist')) + [IO.Path]::DirectorySeparatorChar
if (-not $stage.StartsWith($dist,[StringComparison]::OrdinalIgnoreCase)) { throw 'StageDirectory must be under this Tools dist.' }
if (Test-Path -LiteralPath $stage) { throw 'A fixed workbench is immutable; choose a new directory.' }
$profiles = [ordered]@{}
$inputs = @()
New-Item -ItemType Directory -Path $stage,(Join-Path $stage 'sources') | Out-Null
foreach ($row in @(@('Legacy08',$LegacyToolsRoot,$LegacyFlRoot),@('Current09',$CurrentToolsRoot,$CurrentFlRoot))) {
    $name,$tools,$fl = $row
    $tools = (Resolve-Path -LiteralPath $tools).Path
    $fl = (Resolve-Path -LiteralPath $fl).Path
    $toolIdentity = Get-Content -LiteralPath (Join-Path $tools 'identity.json') -Raw | ConvertFrom-Json -AsHashtable
    $flIdentity = Get-Content -LiteralPath (Join-Path $fl 'IDENTITY.json') -Raw | ConvertFrom-Json -AsHashtable
    if ($toolIdentity.profile -ne $name -or $flIdentity.profile -ne $name -or $flIdentity.nativeBuild -ne '1.7.5000 rev1275') {
        throw "Profile/build mismatch: $name"
    }
    if ($toolIdentity.ferriteLibNative -ne (Join-Path $fl 'native17/FerriteLib.UiKit.dll') -or
        $toolIdentity.ferriteLibNeutral -ne (Join-Path $fl 'neutral/FerriteLib.UiKit.dll')) { throw 'Tools was not staged against this fixed FL pair.' }
    foreach ($product in @('headless','native17','FerriteLibUiKitTools')) {
        $source = Join-Path $tools $product
        $destination = Join-Path $stage "$name/Tools/$product"
        New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force | Out-Null
        Copy-Item -LiteralPath $source -Destination $destination -Recurse
    }
    foreach ($target in @('neutral','native17','net472')) {
        $source = Join-Path $fl "$target/FerriteLib.UiKit.dll"
        if (Test-Path -LiteralPath $source) {
            $destination = Join-Path $stage "$name/FerriteLib/$target"
            New-Item -ItemType Directory -Path $destination -Force | Out-Null
            Copy-Item -LiteralPath $source -Destination $destination
        }
    }
    $sourceDestination = Join-Path $stage "sources/$name"
    New-Item -ItemType Directory -Path $sourceDestination -Force | Out-Null
    [IO.Compression.ZipFile]::CreateFromDirectory((Join-Path $fl 'source-form'),(Join-Path $sourceDestination 'FerriteLib-source.zip'))
    Copy-Item -LiteralPath (Join-Path $fl 'IDENTITY.json') -Destination (Join-Path $sourceDestination 'FerriteLib-identity.json')
    Copy-Item -LiteralPath (Join-Path $tools 'identity.json') -Destination (Join-Path $sourceDestination 'Tools-identity.json')
    Copy-Item -LiteralPath (Join-Path $fl 'source-form/LICENSE') -Destination (Join-Path $sourceDestination 'FerriteLib-LICENSE')
    $inputs += [ordered]@{profile=$name;tools=$tools;ferriteLib=$fl;toolIdentity=$toolIdentity;flIdentity=$flIdentity}
    $profiles[$name] = [ordered]@{
        nativeServer="$name/Tools/native17/FerriteLib.UiKit.Tools.Native17.dll"
        headlessServer="$name/Tools/headless/FerriteLib.UiKit.Tools.Headless.dll"
        nativeCarrier="$name/FerriteLib/native17/FerriteLib.UiKit.dll"
        neutralCarrier="$name/FerriteLib/neutral/FerriteLib.UiKit.dll"
        defaultPage='tools.components';registrations=@()
    }
}
$author = (Resolve-Path -LiteralPath $AuthorProviderRoot).Path
$authorIdentity = Get-Content -LiteralPath (Join-Path $author 'IDENTITY.json') -Raw | ConvertFrom-Json -AsHashtable
$authorProfile = if ($authorIdentity.ContainsKey('profile')) { $authorIdentity.profile } else { $authorIdentity.preview.profile }
if ($authorProfile -ne 'Legacy08') { throw 'The bundled first author must match Legacy08.' }
$providerDestination = Join-Path $stage 'author/provider'
New-Item -ItemType Directory -Path $providerDestination -Force | Out-Null
foreach ($file in Get-ChildItem -LiteralPath (Join-Path $author 'provider') -File) {
    if ($file.Name -match '^(FerriteLib|Unity|Assembly-CSharp|RimWorld|Waylith)') { throw 'An author must not bundle a carrier or game assets.' }
    if ($file.Extension -in @('.dll','.json','.pdb')) { Copy-Item -LiteralPath $file.FullName -Destination $providerDestination }
}
Copy-Item -LiteralPath (Join-Path $author 'author') -Destination (Join-Path $stage 'author/baseline') -Recurse
Copy-Item -LiteralPath (Join-Path $author 'IDENTITY.json') -Destination (Join-Path $stage 'author/IDENTITY.json')
Copy-Item -LiteralPath (Join-Path $author 'USE-zh.md') -Destination (Join-Path $stage 'author/USE-zh.md')
[IO.Compression.ZipFile]::CreateFromDirectory((Join-Path $author 'source-form'),(Join-Path $stage 'sources/Author-source.zip'))
$profiles.Legacy08.defaultPage = $AuthorPreviewId
if ($authorIdentity.ContainsKey('assembly')) {
    $profiles.Legacy08.registrations = @([ordered]@{assembly=('author/' + $authorIdentity.assembly.Replace('\','/'));type=$AuthorRegistrationType})
} else {
    # C4's complete candidate declares both real author registrations. Never copy its Tools or game pair.
    $profiles.Legacy08.registrations = @($authorIdentity.preview.providers | ForEach-Object {
        [ordered]@{assembly=('author/provider/' + [IO.Path]::GetFileName($_.path));type=$_.type}
    })
    if (-not ($profiles.Legacy08.registrations | Where-Object type -EQ $AuthorRegistrationType)) { throw 'Requested author registration is absent from the complete candidate.' }
}
foreach ($file in @('USE.md','PROTOCOL.md','CAPABILITIES.md','EXPANSION-PLAN.md','VIRTUAL-STAGE.md')) {
    Copy-Item -LiteralPath (Join-Path $root "docs/$file") -Destination (Join-Path $stage $file)
}
Copy-Item -LiteralPath (Join-Path $root 'tools/UiKitTools.Client.psm1') -Destination $stage
Copy-Item -LiteralPath (Join-Path $root 'LICENSE'),(Join-Path $root 'THIRD-PARTY-NOTICES.md') -Destination $stage
Copy-Item -LiteralPath (Join-Path $root 'scripts/Start-UiKitWorkbench.ps1') -Destination $stage
Copy-Item -LiteralPath (Join-Path $CurrentToolsRoot 'source-form.zip') -Destination (Join-Path $stage 'sources/Tools-source.zip')
if ($EvidenceFiles.Count -gt 0) {
    $evidenceDestination = Join-Path $stage 'evidence'
    New-Item -ItemType Directory -Path $evidenceDestination | Out-Null
    foreach ($file in $EvidenceFiles) {
        $sourceFile = Get-Item -LiteralPath $file
        $destinationFile = Join-Path $evidenceDestination $sourceFile.Name
        if (Test-Path -LiteralPath $destinationFile) { throw 'Evidence basenames must be distinct.' }
        Copy-Item -LiteralPath $sourceFile.FullName -Destination $destinationFile
    }
}
[ordered]@{product='FerriteLib UiKit Offline Workbench';nativeBuild='1.7.5000 rev1275';profiles=$profiles} |
    ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $stage 'workbench.json') -Encoding utf8
[ordered]@{product='FerriteLib UiKit Offline Workbench';localOnly=$true;gameAssetsIncluded=$false;
    inputs=$inputs;authorProvider=$author;authorIdentity=$authorIdentity;createdAt=[datetime]::Now.ToString('o')} |
    ConvertTo-Json -Depth 18 | Set-Content -LiteralPath (Join-Path $stage 'identity.json') -Encoding utf8
$stage
