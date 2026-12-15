# Run in PowerShell after configuring and building the x64 OpenXR target.
[CmdletBinding()]
param(
    [string] $BuildDir = (Join-Path $PSScriptRoot '..\build-vr'),
    [string] $Destination = (Join-Path $PSScriptRoot '..\build-release'),
    [ValidateSet('RelWithDebInfo','Release')] [string] $Configuration = 'RelWithDebInfo'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$cache = Get-Content -LiteralPath (Join-Path $BuildDir 'CMakeCache.txt')
foreach ($setting in 'RACERS_OPENXR:BOOL=ON','CMAKE_GENERATOR_PLATFORM:INTERNAL=x64','DYNAMIC_LOADER:BOOL=OFF') {
    if ($cache -notcontains $setting) { throw "Expected $setting in CMakeCache.txt" }
}
$vs = ($cache -match '^CMAKE_GENERATOR_INSTANCE:INTERNAL=').Substring('CMAKE_GENERATOR_INSTANCE:INTERNAL='.Length)
$msbuild = Join-Path $vs 'MSBuild\Current\Bin\MSBuild.exe'
$crt = Get-Item -Path "$vs\VC\Redist\MSVC\14.*\x64\Microsoft.VC143.CRT" |
    Sort-Object { [version]$_.Parent.Parent.Name } -Descending | Select-Object -First 1
if (!$crt) { throw 'Install the Visual Studio 2022 x64 C++ redistributable files.' }
& $msbuild "$root\launcher\RacersVR.csproj" /nologo /v:minimal /p:UseSharedCompilation=false
if ($LASTEXITCODE) { throw 'Launcher build failed.' }

# Never archive an existing game or build directory. Only copy named release files.
$stage = Join-Path $BuildDir ('package-' + [guid]::NewGuid().ToString('N'))
$bin = New-Item -ItemType Directory -Path "$stage\bin" -Force
$notices = New-Item -ItemType Directory -Path "$stage\licenses"
Copy-Item -LiteralPath "$root\launcher\bin\RacersVR.exe","$root\launcher\PLAY.txt" -Destination $stage
foreach ($file in 'LEGORacers.exe','GolDP.dll','SDL3.dll') {
    Copy-Item -LiteralPath "$BuildDir\$Configuration\$file" -Destination $bin.FullName
}
foreach ($file in 'msvcp140.dll','vcruntime140.dll','vcruntime140_1.dll') {
    Copy-Item -LiteralPath (Join-Path $crt.FullName $file) -Destination $bin.FullName
}
$sdl = "$BuildDir\_deps\sdl3-src"
$xr = "$BuildDir\_deps\openxr_sdk-src"
Copy-Item -LiteralPath "$root\LICENSE" -Destination "$notices\Racers-LGPL-3.0.txt"
Copy-Item -LiteralPath "$root\3rdparty\miniaudio\LICENSE" -Destination "$notices\miniaudio.txt"
Copy-Item -LiteralPath "$sdl\LICENSE.txt" -Destination "$notices\SDL3.txt"
Copy-Item -LiteralPath "$sdl\src\hidapi\LICENSE-orig.txt" -Destination "$notices\HIDAPI.txt"
Copy-Item -LiteralPath "$sdl\src\video\yuv2rgb\LICENSE" -Destination "$notices\yuv2rgb.txt"
Copy-Item -LiteralPath "$sdl\src\hidapi\LICENSE-gpl3.txt" -Destination "$notices\GPL-3.0.txt"
Copy-Item -LiteralPath "$xr\LICENSE" -Destination "$notices\OpenXR.txt"
Copy-Item -LiteralPath "$xr\src\external\jsoncpp\LICENSE" -Destination "$notices\JsonCpp.txt"
Copy-Item -LiteralPath "$root\launcher\NOTICES.txt" -Destination $notices.FullName
New-Item -ItemType Directory -Path $Destination -Force | Out-Null
$zip = Join-Path $Destination 'LEGO-Racers-VR-Windows-x64.zip'
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($stage, "$stage.zip")
Copy-Item -LiteralPath "$stage.zip" -Destination $zip -Force
Get-FileHash -LiteralPath $zip -Algorithm SHA256 | Format-List
