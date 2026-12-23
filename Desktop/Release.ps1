$ErrorActionPreference = 'Stop'

$desktop = $PSScriptRoot
$repo = Split-Path -Parent $desktop
$projectName = 'DarkBlue.csproj'
[xml]$project = Get-Content -LiteralPath (Join-Path $desktop $projectName) -Raw
$versionNodes = @($project.SelectNodes('/Project/PropertyGroup/Version'))
if ($versionNodes.Count -ne 1 -or $versionNodes[0].InnerText.Trim() -notmatch '^\d+\.\d+\.\d+$') {
    throw "$projectName must contain exactly one stable X.Y.Z Version."
}
$version = $versionNodes[0].InnerText.Trim()
$packageName = "DarkBluE-Schnitt-$version"
$zipName = "$packageName-Windows-x64.zip"
$destination = Join-Path $desktop $zipName
if (Test-Path -LiteralPath $destination) {
    throw "Release already exists: $destination"
}

$workspace = Join-Path ([System.IO.Path]::GetTempPath()) "darkblue-release-$([Guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Path $workspace | Out-Null
try {
    $buildDesktop = Join-Path $workspace 'Desktop'
    $buildDemo = Join-Path $workspace 'Demo'
    $package = Join-Path $workspace $packageName
    foreach ($directory in @($buildDesktop, $buildDemo, $package)) {
        New-Item -ItemType Directory -Path $directory | Out-Null
    }

    foreach ($pattern in @('*.cs', '*.xaml', '*.cpp', '*.h', $projectName, 'Build.cmd', 'CHANGELOG.txt', 'DarkBlue.ico')) {
        foreach ($file in Get-ChildItem -LiteralPath $desktop -File -Filter $pattern) {
            Copy-Item -LiteralPath $file.FullName -Destination $buildDesktop
        }
    }
    foreach ($name in @('Licht.mp4', 'Orbit.mp4', 'Puls.wav', 'Bass.wav')) {
        Copy-Item -LiteralPath (Join-Path (Join-Path $repo 'Demo') $name) -Destination $buildDemo
    }

    Copy-Item -LiteralPath (Join-Path $repo 'LICENSE') -Destination $workspace
    Push-Location -LiteralPath $buildDesktop
    try {
        & cmd.exe /d /c Build.cmd
        if ($LASTEXITCODE -ne 0) {
            throw "Build.cmd failed with exit code $LASTEXITCODE."
        }
    }
    finally {
        Pop-Location
    }

    $output = Join-Path $buildDesktop 'out'
    if (-not (Test-Path -LiteralPath (Join-Path $output 'DarkBlue.exe') -PathType Leaf)) {
        throw 'The fresh build did not produce out\DarkBlue.exe.'
    }
    foreach ($file in Get-ChildItem -LiteralPath $output -File -Recurse -Force) {
        $relative = $file.FullName.Substring($output.Length + 1)
        if (($relative -split '[\\/]') -contains 'tools' -or
            $file.Extension -eq '.pdb' -or $file.Name -in @('ffmpeg.exe', 'ffprobe.exe')) {
            continue
        }
        $target = Join-Path $package $relative
        $parent = Split-Path -Parent $target
        if (-not (Test-Path -LiteralPath $parent)) {
            New-Item -ItemType Directory -Path $parent -Force | Out-Null
        }
        Copy-Item -LiteralPath $file.FullName -Destination $target
    }
    Copy-Item -LiteralPath (Join-Path $desktop 'README.md') -Destination $package
    Copy-Item -LiteralPath (Join-Path $repo 'LICENSE') -Destination $package

    $dotnetRoot = Split-Path -Parent (Get-Command dotnet.exe).Source
    Copy-Item -LiteralPath (Join-Path $dotnetRoot 'LICENSE.txt') -Destination (Join-Path $package 'DOTNET-LICENSE.txt')
    Copy-Item -LiteralPath (Join-Path $dotnetRoot 'ThirdPartyNotices.txt') -Destination $package
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = Join-Path $workspace $zipName
    [System.IO.Compression.ZipFile]::CreateFromDirectory(
        $package, $archive, [System.IO.Compression.CompressionLevel]::Optimal, $true)
    [System.IO.File]::Move($archive, $destination)
    Write-Output $destination
}
finally {
    Remove-Item -LiteralPath $workspace -Recurse -Force
}
