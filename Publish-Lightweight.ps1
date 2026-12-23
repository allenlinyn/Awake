$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$artifacts = Join-Path $root 'artifacts'
$cache = Join-Path $artifacts 'nuget-cache'
$tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$stage = Join-Path $tempRoot ('AwakeLightweight-' + [guid]::NewGuid().ToString('N'))
$package = Join-Path $stage 'Awake-FrameworkDependent'
$zip = Join-Path $artifacts 'Awake-FrameworkDependent-win-x64.zip'

try {
    New-Item -ItemType Directory -Path $package -Force | Out-Null
    & dotnet publish (Join-Path $root 'Awake.WinUI\Awake.WinUI.csproj') -c Release -p:Platform=x64 -r win-x64 --self-contained false -p:WindowsAppSDKSelfContained=false -p:PublishSingleFile=false -p:PublishTrimmed=false --packages $cache -o $package --nologo
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }
    Get-ChildItem -LiteralPath $package -File -Recurse -Filter '*.pdb' | Remove-Item
    Copy-Item -LiteralPath (Join-Path $root 'FrameworkDependent-README.txt') -Destination (Join-Path $package 'README.txt')
    $licenses = Join-Path $package 'Licenses'
    New-Item -ItemType Directory -Path $licenses | Out-Null
    Copy-Item -LiteralPath (Join-Path $root 'licenses\PowerToys-MIT.txt') -Destination $licenses
    $assets = Get-Content (Join-Path $root 'Awake.WinUI\obj\project.assets.json') -Raw | ConvertFrom-Json
    foreach ($library in $assets.libraries.PSObject.Properties.Name | Where-Object { $_ -like 'Microsoft.WindowsAppSDK.*/*' }) {
        $parts = $library.Split('/')
        $folder = Join-Path $cache ($parts[0].ToLowerInvariant() + '\' + $parts[1])
        $notice = Join-Path $folder 'NOTICE.txt'
        if (Test-Path -LiteralPath $notice) {
            Copy-Item -LiteralPath $notice -Destination (Join-Path $licenses ($parts[0] + '-NOTICE.txt'))
        }
        $license = Join-Path $folder 'license.txt'
        if ((Test-Path -LiteralPath $license) -and !(Test-Path -LiteralPath (Join-Path $licenses 'WindowsAppSDK-LICENSE.txt'))) {
            Copy-Item -LiteralPath $license -Destination (Join-Path $licenses 'WindowsAppSDK-LICENSE.txt')
        }
    }
    New-Item -ItemType Directory -Path $artifacts -Force | Out-Null
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $level = [IO.Compression.CompressionLevel]::Optimal
    if ([Enum]::IsDefined([IO.Compression.CompressionLevel], 'SmallestSize')) {
        $level = [Enum]::Parse([IO.Compression.CompressionLevel], 'SmallestSize')
    }
    [IO.Compression.ZipFile]::CreateFromDirectory($package, (Join-Path $stage 'lightweight.zip'), $level, $true)
    Copy-Item -LiteralPath (Join-Path $stage 'lightweight.zip') -Destination $zip -Force
    Write-Output $zip
}
finally {
    if (Test-Path -LiteralPath $stage) {
        $resolved = [IO.Path]::GetFullPath((Resolve-Path -LiteralPath $stage).Path)
        if ([IO.Path]::GetDirectoryName($resolved) -eq $tempRoot.TrimEnd('\') -and
            [IO.Path]::GetFileName($resolved) -match '^AwakeLightweight-[0-9a-f]{32}$') {
            Remove-Item -LiteralPath $resolved -Recurse -Force
        }
    }
}
