param([Parameter(Mandatory=$true)][string]$Package)
$ErrorActionPreference = 'Stop'
$outer = Join-Path $Package 'Tabbed.Start.exe'
$inner = Join-Path $Package 'app\Tabbed.Start.exe'
if (@(Get-ChildItem -LiteralPath $Package -Force).Count -ne 2 -or
    !(Test-Path -LiteralPath $outer -PathType Leaf) -or
    !(Test-Path -LiteralPath $inner -PathType Leaf)) { throw 'Expected only Tabbed.Start.exe and app' }
if (Get-ChildItem -LiteralPath $Package -Filter '*.flag' -File -Force -Recurse) {
    throw 'Unexpected marker in portable distribution'
}
$version = (Get-Item -LiteralPath $outer).VersionInfo
if ($version.Comments -cne 'Tabbed.Start:show-v2;side-v1' -or
    $version.FileMajorPart -ne 2 -or !$version.ProductName.StartsWith('Tabbed Start ')) {
    throw 'The external launcher does not advertise the Side Taskbar contract'
}
if ((Get-Item -LiteralPath $inner).VersionInfo.Comments -ceq $version.Comments) {
    throw 'The internal executable must not advertise the external launcher contract'
}
Write-Output "$($version.ProductName) $($version.Comments)"
