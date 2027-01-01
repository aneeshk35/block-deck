<#
For building BlockDeck yourself. The big picture files of the looks aren't in git, so this takes them out of a release zip
you downloaded (the full one has every look, the lite one a few) and puts complete looks where your own build finds them:

  powershell -ExecutionPolicy Bypass -File tools\get-looks.ps1 -Zip <BlockDeck-...-windows-x64.zip> -To <folder with your BlockDeck.exe>\themes

Only files that are named in looks.sha256, with the right hash, are taken. Looks that are already there are refreshed;
anything else in the folder is left alone.
#>
param([Parameter(Mandatory)][string]$Zip, [Parameter(Mandatory)][string]$To)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'looks.ps1')
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem

$Zip = (Resolve-Path -LiteralPath $Zip).ProviderPath
[void](New-Item -ItemType Directory -Force $To)
$To = (Resolve-Path -LiteralPath $To).ProviderPath
$ids = @(Get-LookIds)
$list = Read-List
$got = 0
$a = [IO.Compression.ZipFile]::OpenRead($Zip)
try {
    $in = @{}
    foreach ($e in $a.Entries) { $in[$e.FullName.Replace('\', '/')] = $e }
    foreach ($id in $ids) {
        $big = @($list.Keys | Where-Object { $_.StartsWith("$id/") })
        $there = @($big | Where-Object { $in.ContainsKey("BlockDeck/themes/$_") })
        if ($there.Count -eq 0) { continue }
        if ($there.Count -ne $big.Count) { throw "The zip has only part of $id. Is it from this version?" }
        $dir = Join-Path $To $id
        [void](New-Item -ItemType Directory -Force $dir)
        foreach ($name in $big) {
            $f = Join-Path $dir $name.Split('/')[1]
            [IO.Compression.ZipFileExtensions]::ExtractToFile($in["BlockDeck/themes/$name"], "$f.part", $true)
            if ((Get-Hash "$f.part") -ne $list[$name]) { Remove-Item -LiteralPath "$f.part"; throw "$name in the zip isn't the one this version needs" }
            Move-Item -LiteralPath "$f.part" $f -Force
        }
        $from = Join-Path $Looks $id
        if ($from -ne $dir) { Get-ChildItem -LiteralPath $from -File | Where-Object { $_.Name -match $SmallFile } | Copy-Item -Destination $dir -Force }
        $got++
    }
} finally { $a.Dispose() }
if ($got -eq 0) { throw 'There are no looks in that zip.' }
"$got looks are in $To"
