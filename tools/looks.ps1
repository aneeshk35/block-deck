# What pack.ps1 and get-looks.ps1 share. Works in the Windows PowerShell 5.1 that comes with Windows.
# The looks that may be shared are the folders in looks/, each with a "credit" in its theme.json. Their big files aren't in
# git; looks.sha256 names every one of them, so nothing missing, changed or extra gets through.

$Looks = Join-Path (Split-Path $PSScriptRoot) 'looks'
$ListFile = Join-Path $PSScriptRoot 'looks.sha256'
$BigFile = '^(t[0-7]\.(bdl|png|jpg)|wallpaper\.(jpg|png))$'
$SmallFile = '^(theme\.json|thumb\.jpg|[a-z]+\.hlsl)$'
# Someone's own wallpaper, and two videos that are for personal use only. Refused even if a folder with that name turns up.
$Never = 'my-old-setup', 'village-video', 'rock-spires'

function Get-LookIds {
    $ids = @(Get-ChildItem -LiteralPath $Looks -Directory | ForEach-Object { $_.Name })
    foreach ($id in $ids) {
        if ($Never -contains $id) { throw "looks/$id may not be shared. Take it out." }
        $f = Join-Path $Looks "$id\theme.json"
        if (-not (Test-Path -LiteralPath $f)) { throw "looks/$id has no theme.json" }
        $t = [IO.File]::ReadAllText($f) | ConvertFrom-Json
        if (-not $t.credit) { throw "looks/$id has no credit in its theme.json, so nobody knows whether it may be shared" }
        if ($t.video -or $t.mode -eq 'restore') { throw "looks/$id is a video or a saved desktop, not a look to share" }
    }
    $ids
}

function Get-Hash([string]$file) { (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant() }

# "look/file" -> its hash
function Read-List {
    $list = @{}
    foreach ($line in [IO.File]::ReadAllLines($ListFile)) { if ($line -match '^([0-9a-f]{64})  ([a-z0-9-]+/[a-z0-9.]+)$') { $list[$Matches[2]] = $Matches[1] } }
    if ($list.Count -eq 0) { throw 'tools/looks.sha256 is empty' }
    $list
}
