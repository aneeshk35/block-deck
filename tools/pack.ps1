<#
Builds the downloads of a release into dist/:
  BlockDeck-<version>-windows-x64.zip        every look
  BlockDeck-<version>-lite-windows-x64.zip   a few looks, much smaller
  SHA256SUMS.txt

  powershell -ExecutionPolicy Bypass -File tools\pack.ps1 -App <BlockDeck.exe> -Live <BlockDeckLive.exe> -Themes <folder with the full looks>

Only looks that are in looks/ go in, and only the files a look needs: never a state.json, cache, log or anyone's own
pictures. -Themes is only read. After changing a look's big files, run it once with -NewList to note their new hashes.
#>
param(
    [Parameter(Mandatory)][string]$App,
    [Parameter(Mandatory)][string]$Live,
    [Parameter(Mandatory)][string]$Themes,
    [string]$Version,
    [string]$Out,
    [string[]]$Lite = @('orbit', 'skylands', 'cloudsea', 'neon-city', 'misty-peaks', 'lake-louise'),
    [switch]$NewList
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'looks.ps1')
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem

$root = Split-Path $PSScriptRoot
if (-not $Out) { $Out = Join-Path $root 'dist' }
if (-not $Version) { $Version = ([xml][IO.File]::ReadAllText((Join-Path $root 'app\GlassWidgets.Windows\GlassWidgets.Windows.csproj'))).SelectSingleNode('//Version').InnerText }
if ($Version -notmatch '^\d+\.\d+\.\d+(-[a-z0-9.]+)?$') { throw "That's not a version: $Version" }
$App, $Live, $Themes = $App, $Live, $Themes | ForEach-Object { (Resolve-Path -LiteralPath $_).ProviderPath }
$ids = @(Get-LookIds)

if ($NewList) {
    $lines = foreach ($id in $ids) { Get-ChildItem -LiteralPath (Join-Path $Themes $id) -File | Where-Object { $_.Name -match $BigFile } | Sort-Object Name | ForEach-Object { "$(Get-Hash $_.FullName)  $id/$($_.Name)" } }
    [IO.File]::WriteAllText($ListFile, ($lines -join "`n") + "`n")
}
$list = Read-List
foreach ($name in $list.Keys) { if ($ids -notcontains $name.Split('/')[0]) { throw "looks.sha256 has $name, which isn't in looks/" } }
foreach ($id in $Lite) { if ($ids -notcontains $id) { throw "There is no look called $id" } }

# What goes where: path in the zip -> file on disk
$top = [ordered]@{ 'BlockDeck.exe' = $App; 'BlockDeckLive.exe' = $Live; 'app.ico' = "$root\live\app.ico"; 'README.txt' = "$PSScriptRoot\README.txt"; 'CREDITS.md' = "$root\CREDITS.md" }
if (Test-Path -LiteralPath "$root\LICENSE") { $top['LICENSE'] = "$root\LICENSE" } else { Write-Warning 'There is no LICENSE file yet, so the zips have none.' }
foreach ($f in $top.Values) { if (-not (Test-Path -LiteralPath $f -PathType Leaf)) { throw "Missing: $f" } }

$looksIn = @{}
foreach ($id in $ids) {
    $files = [ordered]@{}
    Get-ChildItem -LiteralPath (Join-Path $Looks $id) -File | Where-Object { $_.Name -match $SmallFile } | ForEach-Object { $files["themes/$id/$($_.Name)"] = $_.FullName }
    $big = @($list.Keys | Where-Object { $_.StartsWith("$id/") } | Sort-Object)
    if (-not ($big -match '/wallpaper\.')) { throw "looks.sha256 has no wallpaper for $id" }
    foreach ($name in $big) {
        $f = Join-Path $Themes ($name.Replace('/', '\'))
        if (-not (Test-Path -LiteralPath $f)) { throw "Missing: $f" }
        if ((Get-Hash $f) -ne $list[$name]) { throw "$f isn't the file that belongs to this look (see -NewList)" }
        $files["themes/$name"] = $f
    }
    $looksIn[$id] = $files
}

function Write-Zip([string]$zip, [string[]]$which) {
    $part = "$zip.part"
    $stream = [IO.File]::Create($part)
    try {
        $a = New-Object IO.Compression.ZipArchive $stream, ([IO.Compression.ZipArchiveMode]::Create)
        try {
            $all = [ordered]@{}
            foreach ($k in $top.Keys) { $all[$k] = $top[$k] }
            foreach ($id in ($which | Sort-Object)) { foreach ($k in $looksIn[$id].Keys) { $all[$k] = $looksIn[$id][$k] } }
            foreach ($k in $all.Keys) {
                # Layers and pictures are packed already; trying again only takes time.
                $level = if ($k -match '\.(bdl|jpg|png)$') { [IO.Compression.CompressionLevel]::NoCompression } else { [IO.Compression.CompressionLevel]::Optimal }
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($a, $all[$k], "BlockDeck/$k", $level)
            }
        } finally { $a.Dispose() }
    } finally { $stream.Dispose() }
    if ((Get-Item -LiteralPath $part).Length -ge 2GB) { Remove-Item -LiteralPath $part; throw "$zip is over GitHub's limit of 2 GB per file" }
    Move-Item -LiteralPath $part $zip -Force
    "{0}  {1} looks, {2:n0} MB" -f (Split-Path $zip -Leaf), $which.Count, ((Get-Item -LiteralPath $zip).Length / 1MB)
}

[void](New-Item -ItemType Directory -Force $Out)
$Out = (Resolve-Path -LiteralPath $Out).ProviderPath
$zips = "BlockDeck-$Version-windows-x64.zip", "BlockDeck-$Version-lite-windows-x64.zip"
Write-Zip (Join-Path $Out $zips[0]) $ids
Write-Zip (Join-Path $Out $zips[1]) $Lite
[IO.File]::WriteAllText((Join-Path $Out 'SHA256SUMS.txt'), (($zips | ForEach-Object { "$(Get-Hash (Join-Path $Out $_))  $_" }) -join "`n") + "`n")
