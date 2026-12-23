$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$artifacts = Join-Path $root 'artifacts'
$cache = Join-Path $artifacts 'nuget-cache'
$tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$stage = Join-Path $tempRoot ('AwakePortable-' + [guid]::NewGuid().ToString('N'))
$publish = Join-Path $stage 'publish'
$package = Join-Path $stage 'Awake-Portable'
$zip = Join-Path $artifacts 'Awake-Portable-win-x64.zip'

try {
    New-Item -ItemType Directory -Path $package -Force | Out-Null
    & dotnet publish (Join-Path $root 'Awake.WinUI\Awake.WinUI.csproj') -c Release -p:Platform=x64 -r win-x64 --self-contained true -p:PublishSingleFile=true --packages $cache -o $publish --nologo
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }

    foreach ($name in 'Awake.Modern.exe', 'Awake.Modern.pri') {
        $source = Join-Path $publish $name
        if (!(Test-Path -LiteralPath $source -PathType Leaf)) { throw "Missing publish file: $name" }
        Copy-Item -LiteralPath $source -Destination $package
    }
    Copy-Item -LiteralPath (Join-Path $root 'Portable-README.txt') -Destination (Join-Path $package 'README.txt')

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
    $runtime = $assets.project.frameworks.PSObject.Properties.Value.downloadDependencies |
        Where-Object name -EQ 'Microsoft.NETCore.App.Runtime.win-x64'
    $version = [regex]::Match($runtime.version, '[0-9]+\.[0-9]+\.[0-9]+').Value
    $runtimeFolder = Join-Path $cache ('microsoft.netcore.app.runtime.win-x64\' + $version)
    Copy-Item -LiteralPath (Join-Path $runtimeFolder 'LICENSE.TXT') -Destination (Join-Path $licenses 'DotNet-LICENSE.txt')
    Copy-Item -LiteralPath (Join-Path $runtimeFolder 'THIRD-PARTY-NOTICES.TXT') -Destination (Join-Path $licenses 'DotNet-THIRD-PARTY-NOTICES.txt')

    Compress-Archive -LiteralPath $package -DestinationPath (Join-Path $stage 'portable.zip') -CompressionLevel Optimal
    New-Item -ItemType Directory -Path $artifacts -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $stage 'portable.zip') -Destination $zip -Force
    Write-Output $zip
}
finally {
    if (Test-Path -LiteralPath $stage) {
        $resolved = [IO.Path]::GetFullPath((Resolve-Path -LiteralPath $stage).Path)
        if ([IO.Path]::GetDirectoryName($resolved) -eq $tempRoot.TrimEnd('\') -and
            [IO.Path]::GetFileName($resolved) -match '^AwakePortable-[0-9a-f]{32}$') {
            Remove-Item -LiteralPath $resolved -Recurse -Force
        }
    }
}
