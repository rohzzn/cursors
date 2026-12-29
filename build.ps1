<#
  Builds bin\Cursors.exe: a .NET Framework 4.8 executable with everything in it, the packs too
  (the runtime ships with Windows 10 and 11, so nothing needs to be installed to run it).

  Needs a Roslyn C# compiler, from Visual Studio or the VS Build Tools.
  Usage:  powershell -ExecutionPolicy Bypass -File build.ps1 [-Run] [-Package]
          -Package also writes the two files of a release to dist\: Cursors.exe, and the same in a zip for the update
          key of version 2.0.0, which only knows zips.
#>
param([switch]$Run, [switch]$Package)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

function Find-Csc {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (Test-Path $vswhere) {
        $found = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Roslyn\csc.exe' | Select-Object -First 1
        if ($found) { return $found }
    }
    $candidates = Get-ChildItem "${env:ProgramFiles}\Microsoft Visual Studio", "${env:ProgramFiles(x86)}\Microsoft Visual Studio" `
        -Recurse -Filter csc.exe -ErrorAction SilentlyContinue | Where-Object { $_.FullName -like '*\Roslyn\csc.exe' }
    return ($candidates | Sort-Object FullName -Descending | Select-Object -First 1).FullName
}

$csc = Find-Csc
if (-not $csc) { throw 'Roslyn csc.exe not found. Install "Visual Studio Build Tools" (MSBuild workload), or build Cursors.csproj with the .NET SDK.' }

$fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (-not (Test-Path $fw)) { $fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319' }

$icon = Join-Path $root 'Cursors.ico'
if (-not (Test-Path $icon)) { & (Join-Path $root 'tools\make-logo.ps1') }

$out = Join-Path $root 'bin'
New-Item -ItemType Directory -Force $out | Out-Null

$refs = 'mscorlib', 'System', 'System.Core', 'System.Drawing', 'System.Windows.Forms',
        'System.IO.Compression', 'System.IO.Compression.FileSystem', 'System.Web.Extensions', 'Microsoft.VisualBasic' |
        ForEach-Object { "/r:$fw\$_.dll" }
$sources = Get-ChildItem (Join-Path $root 'src') -Filter *.cs | ForEach-Object FullName
# The letters go into the exe when they're there (see fonts\README.md). Without them it uses Windows' own.
$fonts = @(Get-ChildItem (Join-Path $root 'fonts') -Filter *.ttf | ForEach-Object { "/resource:$($_.FullName),$($_.Name)" })
if (-not $fonts) { Write-Warning 'No font in fonts\, so this build uses Segoe UI (see fonts\README.md).' }

# So do the pictures of the packet it comes in (made by tools\packet).
$packet = Get-ChildItem (Join-Path $root 'packet') -Filter *.jpg | Sort-Object Name | ForEach-Object { "/resource:$($_.FullName),packet/$($_.Name)" }

# And the library in packs\ (rebuilt by tools\build-packs.ps1), as one zip. Everything in it gets the same date, so
# that the same files always make the same exe.
$packs = Join-Path $root 'packs'
if (-not (Test-Path (Join-Path $packs 'NOTICE.md'))) { throw 'packs\ is missing; run tools\build-packs.ps1 first.' }
New-Item -ItemType Directory -Force (Join-Path $root 'obj') | Out-Null
$library = Join-Path $root 'obj\packs.zip'
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$files = [IO.Directory]::GetFiles($packs, '*', 'AllDirectories')
[Array]::Sort($files, [StringComparer]::Ordinal)
$zip = New-Object IO.Compression.ZipArchive([IO.File]::Create($library), [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($file in $files) {
        $entry = $zip.CreateEntry($file.Substring($packs.Length + 1).Replace('\', '/'), [IO.Compression.CompressionLevel]::Optimal)
        $entry.LastWriteTime = New-Object DateTimeOffset(2026, 1, 1, 0, 0, 0, [TimeSpan]::Zero)
        $bytes = [IO.File]::ReadAllBytes($file)
        $to = $entry.Open()
        $to.Write($bytes, 0, $bytes.Length)
        $to.Dispose()
    }
}
finally { $zip.Dispose() }

& $csc /nologo /noconfig /nostdlib+ /target:winexe /platform:anycpu /optimize+ /debug- /deterministic+ /unsafe+ `
    /langversion:latest /warn:4 /nowarn:1591 `
    "/out:$out\Cursors.exe" "/win32manifest:$root\app.manifest" "/win32icon:$icon" `
    @refs @fonts @packet "/resource:$library,packs.zip" @sources
if ($LASTEXITCODE -ne 0) { throw "Build failed ($LASTEXITCODE)" }

$size = [math]::Round((Get-Item "$out\Cursors.exe").Length / 1MB)
Write-Host "Built $out\Cursors.exe ($size MB)"

if ($Package) {
    $version = [Diagnostics.FileVersionInfo]::GetVersionInfo("$out\Cursors.exe").ProductVersion
    if (-not $version) { throw 'Cursors.exe has no version (see src\AssemblyInfo.cs).' }

    $dist = Join-Path $root 'dist'
    $stage = Join-Path $dist "Cursors-$version"
    if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
    New-Item -ItemType Directory -Force $stage | Out-Null
    Copy-Item "$out\Cursors.exe" $dist
    Copy-Item "$out\Cursors.exe" $stage
    foreach ($doc in 'LICENSE', 'README.md', 'CHANGELOG.md') { Copy-Item (Join-Path $root $doc) $stage }

    $zip = Join-Path $dist "Cursors-$version-windows.zip"
    if (Test-Path $zip) { Remove-Item $zip -Force }
    [IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip, [IO.Compression.CompressionLevel]::Optimal, $true)
    foreach ($file in (Join-Path $dist 'Cursors.exe'), $zip) {
        $hash = (Get-FileHash $file -Algorithm SHA256).Hash.ToLowerInvariant()
        Write-Host "Packaged $file ($([math]::Round((Get-Item $file).Length / 1MB, 1)) MB), SHA-256 $hash"
    }
}

if ($Run) { Start-Process "$out\Cursors.exe" }
