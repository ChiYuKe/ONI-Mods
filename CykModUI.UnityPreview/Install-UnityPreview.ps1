param([string]$UnityProject = 'E:\Unity\NOI1018\ExportedProject')
$ErrorActionPreference = 'Stop'
$repository = Split-Path -Parent $PSScriptRoot
$destination = Join-Path $UnityProject 'Assets\CykModUI'
if (-not (Test-Path -LiteralPath (Join-Path $UnityProject 'ProjectSettings\ProjectVersion.txt'))) { throw 'Unity project not found.' }
$shared = Join-Path $PSScriptRoot 'Editor\Shared'
[IO.Directory]::CreateDirectory($shared) | Out-Null
foreach ($item in @('Framework\UIState.cs','Framework\UILifetime.cs','Framework\UIIconPosition.cs','Palette.cs')) {
    Copy-Item -LiteralPath (Join-Path $repository "CykModUI\$item") -Destination (Join-Path $shared ([IO.Path]::GetFileName($item))) -Force
}
$theme = [IO.File]::ReadAllText((Join-Path $repository 'CykModUI\Framework\UITheme.cs'))
$theme = $theme.Substring(0, $theme.IndexOf('        internal ColorStyleSetting')) + "    }`n}`n"
[IO.File]::WriteAllText((Join-Path $shared 'UITheme.cs'), $theme, [Text.UTF8Encoding]::new($false))
[IO.Directory]::CreateDirectory($destination) | Out-Null
foreach ($source in Get-ChildItem -LiteralPath $PSScriptRoot -File -Recurse | Where-Object { $_.Name -ne 'Install-UnityPreview.ps1' -and $_.Extension -ne '.meta' }) {
    $relative = $source.FullName.Substring($PSScriptRoot.Length + 1)
    $target = Join-Path $destination $relative
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target)) | Out-Null
    Copy-Item -LiteralPath $source.FullName -Destination $target -Force
}
$assets = @((Get-Item -LiteralPath $destination)) + @(Get-ChildItem -LiteralPath $destination -Recurse | Where-Object Extension -ne '.meta')
foreach ($asset in $assets) {
    $metadata = $asset.FullName + '.meta'
    if (Test-Path -LiteralPath $metadata) { continue }
    $relative = $asset.FullName.Substring($destination.Length).Replace('\','/')
    $md5 = [Security.Cryptography.MD5]::Create()
    try { $guid = ([BitConverter]::ToString($md5.ComputeHash([Text.Encoding]::UTF8.GetBytes('CykModUI.UnityPreview' + $relative)))).Replace('-','').ToLowerInvariant() }
    finally { $md5.Dispose() }
    if ($asset.PSIsContainer) { $importer = "folderAsset: yes`nDefaultImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n" }
    elseif ($asset.Extension -eq '.cs') { $importer = "MonoImporter:`n  externalObjects: {}`n  serializedVersion: 2`n  defaultReferences: []`n  executionOrder: 0`n  icon: {instanceID: 0}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n" }
    elseif ($asset.Extension -eq '.asmdef') { $importer = "AssemblyDefinitionImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n" }
    else { $importer = "DefaultImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n" }
    [IO.File]::WriteAllText($metadata,"fileFormatVersion: 2`nguid: $guid`n$importer",[Text.UTF8Encoding]::new($false))
}
Write-Output "Installed Unity preview: $destination"
