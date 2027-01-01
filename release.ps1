<#
.SYNOPSIS
Builds, packages and optionally publishes a Deft Hands release.

.DESCRIPTION
Without -Publish: sets the version in Plugin.cs, AssemblyInfo.cs and thunderstore.toml,
asking which part to bump when -Version is omitted, then builds the mod and packages the
GitHub and Thunderstore zips into bin/Publish. CHANGELOG.md must already have a section
for the version. The Thunderstore package gets README.md with the Keevi Fixes link pointing to
its Thunderstore page instead of GitHub, and each showcase video replaced by its animated WebP,
since Thunderstore shows no videos; that copy exists only while the package is built.

With -Publish: builds and packages the current version, then creates the GitHub release
and uploads the package to Thunderstore, skipping whichever of the two already has this
version, so a failed publish can simply be re-run. Requires a clean working tree whose HEAD
is pushed to origin/master, and a Thunderstore token in bin/thunderstore.token or the
THUNDERSTORE_TOKEN environment variable.

.PARAMETER Version
Version to release, in major.minor.patch form. Ignored with -Publish.

.PARAMETER Publish
Publishes the current version instead of setting a new one.

.PARAMETER Yes
Skips the confirmation prompt before publishing.

.EXAMPLE
.\release.ps1
.\release.ps1 -Version 1.1.0
.\release.ps1 -Publish
#>
[CmdletBinding()]
param(
    [string]$Version,
    [switch]$Publish,
    [switch]$Yes
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$Root = $PSScriptRoot
$PluginFile = Join-Path $Root 'Plugin.cs'
$AssemblyInfoFile = Join-Path $Root 'Properties\AssemblyInfo.cs'
$TomlFile = Join-Path $Root 'Thunderstore\thunderstore.toml'
$ChangelogFile = Join-Path $Root 'CHANGELOG.md'
$ProjectFile = Join-Path $Root 'DeftHands.csproj'
$BuiltDll = Join-Path $Root 'bin\Release\DeftHands.dll'
$BuiltDocs = Join-Path $Root 'bin\Release\DeftHands.xml'
$ReadmeFile = Join-Path $Root 'README.md'
$LicenseFile = Join-Path $Root 'LICENSE'
$ApiFile = Join-Path $Root 'Api\DeftHandsApi.cs'
$ThunderstoreReadmeFile = Join-Path $Root 'bin\Thunderstore\README.md'
$PublishDir = Join-Path $Root 'bin\Publish'
$TokenFile = Join-Path $Root 'bin\thunderstore.token'

$GitHubRepo = 'KeeviDev/SailwindDeftHands'
$GitHubAccount = 'KeeviDev'
$ReleaseBranch = 'master'
$ThunderstorePackage = 'Keevi-DeftHands'

$ThunderstoreLinks = [ordered]@{
    'https://github.com/KeeviDev/SailwindKeeviFixes' = 'https://thunderstore.io/c/sailwind/p/Keevi/KeeviFixes/'
}

$Attachments = 'https://github.com/user-attachments/assets/'
$ThunderstoreVideos = [ordered]@{
    "${Attachments}8a8e2b88-665e-4eac-9bf8-0687093ce38b" = @("${Attachments}45beaf6c-327d-4d44-b98f-9a91cc4abad9", 'Mouse rotation')
    "${Attachments}d027433b-863d-4843-82c2-3b11dbc63bcb" = @("${Attachments}d4e9baf3-70f7-47c8-9570-6cc061d9d1c1", 'Extended small items rotation')
    "${Attachments}28d2deea-64f0-4a98-9a29-e2ce27f3e684" = @("${Attachments}199abb54-5a3b-4f51-ae25-73cae4fb0119", 'Reworked item placement on furniture')
    "${Attachments}95cb774e-72c4-4675-8cfc-b8b77351ba58" = @("${Attachments}54aa11d8-cd3f-4e1b-978b-fc054464dfd0", 'Improved wall attachment system')
    "${Attachments}4a704c85-ac99-4b65-8965-8bd6be769b8a" = @("${Attachments}6454fc6e-a93a-45ba-af1e-3f6587d02aa3", 'Compass course alignment')
}

$VersionPatterns = [ordered]@{
    $PluginFile       = '(PLUGIN_VERSION\s*=\s*")(\d+\.\d+\.\d+)(")'
    $AssemblyInfoFile = '(Assembly(?:File)?Version\(")(\d+\.\d+\.\d+)(\.\d+"\))'
    $TomlFile         = '(?m)(^versionNumber\s*=\s*")(\d+\.\d+\.\d+)(")'
}

<#
.SYNOPSIS
Runs an external program attached directly to the console, so programs that redraw progress
in place keep working. Waits only for the program itself, not for background processes it
leaves running, such as the compiler server MSBuild starts and keeps alive for ten minutes.
Throws if it exits with a non-zero code; the error names only the program and its subcommand,
never the remaining arguments.
#>
function Invoke-Checked {
    param([string]$FilePath, [string[]]$Arguments)

    $quotedArguments = $Arguments | ForEach-Object {
        if ($_ -eq '' -or $_ -match '[\s"]') { '"' + $_.Replace('"', '\"') + '"' } else { $_ }
    }
    $process = Start-Process -FilePath (Get-Command $FilePath).Source -ArgumentList $quotedArguments -NoNewWindow -PassThru
    # Opening the handle now keeps the exit code readable once the process has exited.
    $null = $process.Handle
    $process.WaitForExit()

    if ($process.ExitCode -ne 0) {
        throw "'$(Split-Path -Leaf $FilePath) $($Arguments[0])' failed with exit code $($process.ExitCode)."
    }
}

function Test-CommandSucceeds {
    param([string]$FilePath, [string[]]$Arguments)

    $previousPreference = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        & $FilePath @Arguments *> $null
    }
    finally {
        $ErrorActionPreference = $previousPreference
    }
    return $LASTEXITCODE -eq 0
}

function Get-FileVersions {
    param([string]$Path)

    $text = [IO.File]::ReadAllText($Path)
    $found = [regex]::Matches($text, $VersionPatterns[$Path])
    if ($found.Count -eq 0) {
        throw "No version found in $Path."
    }
    return $found | ForEach-Object { $_.Groups[2].Value }
}

function Get-CurrentVersion {
    return @(Get-FileVersions $PluginFile)[0]
}

function Assert-VersionsInSync {
    param([string]$Expected)

    foreach ($path in $VersionPatterns.Keys) {
        foreach ($found in Get-FileVersions $path) {
            if ($found -ne $Expected) {
                throw "$path has version $found, expected $Expected. Run .\release.ps1 -Version $Expected first."
            }
        }
    }
}

function Set-VersionInFile {
    param([string]$Path, [string]$NewVersion)

    $bytes = [IO.File]::ReadAllBytes($Path)
    $hasBom = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
    $text = [IO.File]::ReadAllText($Path)
    $updated = [regex]::Replace($text, $VersionPatterns[$Path], '${1}' + $NewVersion + '${3}')
    [IO.File]::WriteAllText($Path, $updated, (New-Object Text.UTF8Encoding($hasBom)))
}

function Read-BumpedVersion {
    param([string]$Current)

    $parts = $Current.Split('.') | ForEach-Object { [int]$_ }
    $options = [ordered]@{
        '1' = @('major', "$($parts[0] + 1).0.0")
        '2' = @('minor', "$($parts[0]).$($parts[1] + 1).0")
        '3' = @('patch', "$($parts[0]).$($parts[1]).$($parts[2] + 1)")
    }

    Write-Host "Current version: $Current"
    foreach ($key in $options.Keys) {
        Write-Host ("  {0}) {1,-5} -> {2}" -f $key, $options[$key][0], $options[$key][1])
    }

    $choice = Read-Host 'Which part to bump? [1-3]'
    if (-not $options.Contains($choice)) {
        throw 'No version part selected.'
    }
    return $options[$choice][1]
}

<#
.SYNOPSIS
Returns the body of a version's CHANGELOG.md section, in Keep a Changelog format
("## [1.2.0] - 2026-01-31"), without its heading or the link references at the end of the file.
.OUTPUTS
The section text, or $null if the changelog has no section for the version.
#>
function Get-ChangelogSection {
    param([string]$ForVersion)

    $headingPattern = '^##\s+\[' + [regex]::Escape($ForVersion) + '\]'
    $sectionEndPattern = '^##\s|^\[[^\]]+\]:\s'

    $lines = [IO.File]::ReadAllLines($ChangelogFile)
    $start = -1
    for ($i = 0; $i -lt $lines.Length; $i++) {
        if ($lines[$i] -match $headingPattern) {
            $start = $i
            break
        }
    }
    if ($start -lt 0) {
        return $null
    }

    $section = New-Object Collections.Generic.List[string]
    for ($i = $start + 1; $i -lt $lines.Length -and $lines[$i] -notmatch $sectionEndPattern; $i++) {
        $section.Add($lines[$i])
    }
    return ($section -join "`n").Trim()
}

function Get-RequiredChangelogSection {
    param([string]$ForVersion)

    $section = Get-ChangelogSection $ForVersion
    if (-not $section) {
        throw "CHANGELOG.md has no '## [$ForVersion] - YYYY-MM-DD' section. Add one first."
    }
    return $section
}

<#
.SYNOPSIS
Throws unless README.md names the API version DeftHandsApi.ApiVersion gives.
#>
function Assert-ApiVersionInReadme {
    $code = [regex]::Match([IO.File]::ReadAllText($ApiFile), 'int\s+ApiVersion\s*=>\s*(\d+)')
    $readme = [regex]::Match([IO.File]::ReadAllText($ReadmeFile), 'Current API version:\s*(\d+)')
    if (-not $code.Success) {
        throw "No ApiVersion found in $ApiFile."
    }
    if (-not $readme.Success) {
        throw "README.md has no 'Current API version' line."
    }
    if ($code.Groups[1].Value -ne $readme.Groups[1].Value) {
        throw "README.md says API version $($readme.Groups[1].Value), DeftHandsApi.ApiVersion is $($code.Groups[1].Value)."
    }
}

function Invoke-Build {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    $msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
    if (-not $msbuild) {
        throw 'MSBuild not found.'
    }

    Write-Host 'Building...'
    Invoke-Checked $msbuild @($ProjectFile, '/nologo', '/v:minimal', '/t:Rebuild', '/p:Configuration=Release')
}

function Get-Tcli {
    $command = Get-Command tcli -ErrorAction SilentlyContinue
    if ($command) {
        return $command.Source
    }

    $toolPath = Join-Path $env:USERPROFILE '.dotnet\tools\tcli.exe'
    if (Test-Path $toolPath) {
        return $toolPath
    }
    throw 'tcli not found. Install it with: dotnet tool install -g tcli'
}

<#
.SYNOPSIS
Writes the readme the Thunderstore package is built from: README.md with each GitHub link in
$ThunderstoreLinks replaced by its Thunderstore page, and each video in $ThunderstoreVideos,
a link on a line of its own, replaced by its animated image. Links deeper into a repository,
such as its releases, are left as they are. Throws when a video line has no image, since
Thunderstore would show it as a bare link. New-Packages deletes the file once the package is
built.
#>
function New-ThunderstoreReadme {
    $text = [IO.File]::ReadAllText($ReadmeFile)
    foreach ($gitHubUrl in $ThunderstoreLinks.Keys) {
        $pattern = [regex]::Escape($gitHubUrl) + '/?(?![\w./-])'
        $text = [regex]::Replace($text, $pattern, $ThunderstoreLinks[$gitHubUrl])
    }

    foreach ($videoUrl in $ThunderstoreVideos.Keys) {
        $imageUrl, $title = $ThunderstoreVideos[$videoUrl]
        $pattern = '(?m)^[ \t]*' + [regex]::Escape($videoUrl) + '[ \t]*(?=\r?$)'
        $text = [regex]::Replace($text, $pattern, "![$title]($imageUrl)")
    }

    $videoLine = [regex]::Match($text, '(?m)^[ \t]*' + [regex]::Escape($Attachments) + '\S+[ \t]*\r?$')
    if ($videoLine.Success) {
        throw "README.md has a video with no Thunderstore image: $($videoLine.Value.Trim()). Add it to `$ThunderstoreVideos."
    }

    New-Item -ItemType Directory -Force (Split-Path -Parent $ThunderstoreReadmeFile) | Out-Null
    [IO.File]::WriteAllText($ThunderstoreReadmeFile, $text, (New-Object Text.UTF8Encoding($false)))
}

<#
.SYNOPSIS
Packages the built mod into the GitHub and Thunderstore zips.
.OUTPUTS
A hashtable with the GitHub and Thunderstore zip paths.
#>
function New-Packages {
    param([string]$ForVersion)

    New-Item -ItemType Directory -Force $PublishDir | Out-Null

    $gitHubZip = Join-Path $PublishDir "DeftHands-$ForVersion.zip"
    Remove-Item $gitHubZip -ErrorAction SilentlyContinue
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::Open($gitHubZip, 'Create')
    try {
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $BuiltDll, 'DeftHands/DeftHands.dll') | Out-Null
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $BuiltDocs, 'DeftHands/DeftHands.xml') | Out-Null
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $LicenseFile, 'DeftHands/LICENSE') | Out-Null
    }
    finally {
        $zip.Dispose()
    }

    $thunderstoreZip = Join-Path $PublishDir "$ThunderstorePackage-$ForVersion.zip"
    Remove-Item $thunderstoreZip -ErrorAction SilentlyContinue
    New-ThunderstoreReadme
    try {
        Invoke-Checked (Get-Tcli) @('build', '--config-path', $TomlFile, '--package-version', $ForVersion)
    }
    finally {
        Remove-Item (Split-Path -Parent $ThunderstoreReadmeFile) -Recurse -Force -ErrorAction SilentlyContinue
    }

    return @{ GitHub = $gitHubZip; Thunderstore = $thunderstoreZip }
}

function Get-ThunderstoreToken {
    if ($env:THUNDERSTORE_TOKEN) {
        return $env:THUNDERSTORE_TOKEN
    }
    if (Test-Path $TokenFile) {
        return ([IO.File]::ReadAllText($TokenFile)).Trim()
    }
    throw "No Thunderstore token: put it in $TokenFile or the THUNDERSTORE_TOKEN environment variable."
}

<#
.SYNOPSIS
Checks that the local release commit matches what's on GitHub and that gh uses the right account.
.OUTPUTS
The HEAD commit hash.
#>
function Assert-ReadyToPublish {
    $account = (& gh api user --jq .login)
    if ($account -ne $GitHubAccount) {
        throw "gh is logged in as '$account', expected '$GitHubAccount'. Run: gh auth switch -u $GitHubAccount"
    }

    if (& git -C $Root status --porcelain) {
        throw 'The working tree has uncommitted changes. Commit and push them first.'
    }

    Invoke-Checked git @('-C', $Root, 'fetch', '-q', 'origin')
    $head = (& git -C $Root rev-parse HEAD)
    $remoteHead = (& git -C $Root rev-parse "origin/$ReleaseBranch")
    if ($head -ne $remoteHead) {
        throw "HEAD is not origin/$ReleaseBranch. Check out $ReleaseBranch and push it first."
    }

    Get-ThunderstoreToken | Out-Null
    return $head
}

<#
.SYNOPSIS
Returns the commit the version's tag points to on origin, or $null if there's no such tag.
#>
function Get-RemoteTagCommit {
    param([string]$ForVersion)

    $tagPattern = '\srefs/tags/v' + [regex]::Escape($ForVersion) + '(\^\{\})?$'
    $refs = @(& git -C $Root ls-remote --tags origin | Where-Object { $_ -match $tagPattern })
    if ($refs.Count -eq 0) {
        return $null
    }

    $peeled = $refs | Where-Object { $_ -match '\^\{\}$' } | Select-Object -First 1
    $ref = if ($peeled) { $peeled } else { $refs[0] }
    return ($ref -split '\s+')[0]
}

<#
.SYNOPSIS
Returns whether the version's GitHub release already exists. Throws if its tag exists but
points to a different commit than the one being released.
#>
function Test-GitHubReleaseExists {
    param([string]$ForVersion, [string]$ReleaseCommit)

    $tagCommit = Get-RemoteTagCommit $ForVersion
    if (-not $tagCommit) {
        return $false
    }
    if ($tagCommit -ne $ReleaseCommit) {
        throw "Tag v$ForVersion already exists on origin at a different commit ($tagCommit)."
    }
    return Test-CommandSucceeds gh @('release', 'view', "v$ForVersion", '--repo', $GitHubRepo)
}

function Test-ThunderstoreVersionExists {
    param([string]$ForVersion)

    $namespace, $name = $ThunderstorePackage.Split('-', 2)
    $url = "https://thunderstore.io/api/experimental/package/$namespace/$name/$ForVersion/"
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    try {
        Invoke-WebRequest -Uri $url -UseBasicParsing | Out-Null
        return $true
    }
    catch [Net.WebException] {
        if ($_.Exception.Response -and [int]$_.Exception.Response.StatusCode -eq 404) {
            return $false
        }
        throw
    }
}

function Publish-GitHubRelease {
    param([string]$ForVersion, [string]$ReleaseCommit, [string]$ZipPath, [string]$Notes)

    $notesFile = [IO.Path]::GetTempFileName()
    try {
        [IO.File]::WriteAllText($notesFile, $Notes, (New-Object Text.UTF8Encoding($false)))
        Invoke-Checked gh @('release', 'create', "v$ForVersion", $ZipPath,
            '--repo', $GitHubRepo, '--target', $ReleaseCommit,
            '--title', "Deft Hands $ForVersion", '--notes-file', $notesFile)
    }
    finally {
        Remove-Item $notesFile -ErrorAction SilentlyContinue
    }
}

<#
.SYNOPSIS
Uploads the package to Thunderstore, passing the token through the environment so it never
appears on a command line or in an error message.
#>
function Publish-Thunderstore {
    param([string]$ZipPath)

    $previousToken = $env:TCLI_AUTH_TOKEN
    $env:TCLI_AUTH_TOKEN = Get-ThunderstoreToken
    try {
        Invoke-Checked (Get-Tcli) @('publish', '--config-path', $TomlFile, '--file', $ZipPath)
    }
    finally {
        $env:TCLI_AUTH_TOKEN = $previousToken
    }
}

if ($Publish) {
    $releaseVersion = Get-CurrentVersion
    Assert-VersionsInSync $releaseVersion
    Assert-ApiVersionInReadme
    $notes = Get-RequiredChangelogSection $releaseVersion
    $releaseCommit = Assert-ReadyToPublish

    $needsGitHub = -not (Test-GitHubReleaseExists $releaseVersion $releaseCommit)
    $needsThunderstore = -not (Test-ThunderstoreVersionExists $releaseVersion)
    $targets = @()
    if ($needsGitHub) { $targets += "GitHub ($GitHubRepo)" }
    if ($needsThunderstore) { $targets += "Thunderstore ($ThunderstorePackage)" }
    if ($targets.Count -eq 0) {
        Write-Host "v$releaseVersion is already published on GitHub and Thunderstore."
        return
    }

    Invoke-Build
    $packages = New-Packages $releaseVersion

    if (-not $Yes) {
        $answer = Read-Host "Publish v$releaseVersion to $($targets -join ' and ')? [y/N]"
        if ($answer -notmatch '^(y|yes)$') {
            Write-Host 'Cancelled.'
            return
        }
    }

    if ($needsGitHub) {
        Publish-GitHubRelease $releaseVersion $releaseCommit $packages.GitHub $notes
    }
    if ($needsThunderstore) {
        Publish-Thunderstore $packages.Thunderstore
    }
    Write-Host "Published v$releaseVersion to $($targets -join ' and ')."
}
else {
    if (-not $Version) {
        $Version = Read-BumpedVersion (Get-CurrentVersion)
    }
    if ($Version -notmatch '^\d+\.\d+\.\d+$') {
        throw "'$Version' is not a major.minor.patch version."
    }

    Get-RequiredChangelogSection $Version | Out-Null
    Assert-ApiVersionInReadme
    foreach ($path in $VersionPatterns.Keys) {
        Set-VersionInFile $path $Version
    }

    Invoke-Build
    $packages = New-Packages $Version

    Write-Host ''
    Write-Host "Packaged v${Version}:"
    Write-Host "  $($packages.GitHub)"
    Write-Host "  $($packages.Thunderstore)"
    Write-Host "Next: review and commit the changes, push $ReleaseBranch, then run .\release.ps1 -Publish"
}
