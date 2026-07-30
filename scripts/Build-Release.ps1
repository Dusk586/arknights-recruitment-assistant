param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"

$projectRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $projectRoot "RecruitmentAssistant.App\RecruitmentAssistant.App.csproj"
$installerBuildScript = Join-Path $PSScriptRoot "Build-Installer.ps1"
$publishDirectory = Join-Path $projectRoot "artifacts\publish\$Runtime"
$releaseDirectory = Join-Path $projectRoot "artifacts\release"
$stagingDirectory = Join-Path $projectRoot "artifacts\release-staging"

[xml]$projectFile = Get-Content -LiteralPath $projectPath -Raw
$versionNode = $projectFile.SelectSingleNode("/Project/PropertyGroup/Version")
if ($null -eq $versionNode -or
    $versionNode.InnerText -notmatch '^\d+\.\d+\.\d+$') {
    throw "プロジェクトからx.y.z形式の版番号を取得できません。"
}
$appVersion = $versionNode.InnerText

& $installerBuildScript `
    -Configuration $Configuration `
    -Runtime $Runtime

$publishedExecutable = Join-Path $publishDirectory "RecruitmentAssistant.App.exe"
if (-not (Test-Path -LiteralPath $publishedExecutable)) {
    throw "発行済みの実行ファイルを確認できません: $publishedExecutable"
}

# 発行された実行ファイルとプロジェクトの版番号が一致することを確認します。
$fileVersion = [Version](Get-Item -LiteralPath $publishedExecutable).VersionInfo.FileVersion
$publishedVersion = "{0}.{1}.{2}" -f `
    $fileVersion.Major, `
    $fileVersion.Minor, `
    $fileVersion.Build
if ($publishedVersion -ne $appVersion) {
    throw "版番号が一致しません。プロジェクト: $appVersion / 実行ファイル: $publishedVersion"
}

New-Item -ItemType Directory -Path $releaseDirectory -Force | Out-Null
New-Item -ItemType Directory -Path $stagingDirectory -Force | Out-Null

$portableName = "RecruitmentAssistant-$appVersion-$Runtime"
$portableDirectory = Join-Path $stagingDirectory $portableName
$zipPath = Join-Path $releaseDirectory "$portableName.zip"
$installerName = "RecruitmentAssistant-Setup-$appVersion-$Runtime.exe"
$builtInstallerPath = Join-Path $projectRoot "artifacts\installer\$installerName"
$releaseInstallerPath = Join-Path $releaseDirectory $installerName
$checksumPath = Join-Path $releaseDirectory "SHA256SUMS-$appVersion.txt"

# 削除対象は、この版の配布作業で作る一時フォルダと出力ファイルだけに限定します。
if (Test-Path -LiteralPath $portableDirectory) {
    Remove-Item -LiteralPath $portableDirectory -Recurse -Force
}
foreach ($outputPath in @($zipPath, $releaseInstallerPath, $checksumPath)) {
    if (Test-Path -LiteralPath $outputPath) {
        Remove-Item -LiteralPath $outputPath -Force
    }
}

New-Item -ItemType Directory -Path $portableDirectory | Out-Null
Copy-Item `
    -Path (Join-Path $publishDirectory "*") `
    -Destination $portableDirectory `
    -Recurse

Write-Host "ZIP版を作成しています..."
Compress-Archive `
    -LiteralPath $portableDirectory `
    -DestinationPath $zipPath `
    -CompressionLevel Optimal

if (-not (Test-Path -LiteralPath $builtInstallerPath)) {
    throw "インストーラーを確認できません: $builtInstallerPath"
}
Copy-Item `
    -LiteralPath $builtInstallerPath `
    -Destination $releaseInstallerPath

$checksumLines = @($zipPath, $releaseInstallerPath) | ForEach-Object {
    $hash = Get-FileHash -LiteralPath $_ -Algorithm SHA256
    "{0}  {1}" -f $hash.Hash, (Split-Path -Leaf $_)
}
[System.IO.File]::WriteAllLines(
    $checksumPath,
    $checksumLines,
    [System.Text.UTF8Encoding]::new($false))

# 配布物だけを残し、再生成できる中間ファイルを片付けます。
$intermediateDirectories = @(
    (Join-Path $projectRoot "artifacts\installer"),
    (Join-Path $projectRoot "artifacts\publish"),
    $stagingDirectory
)
foreach ($intermediateDirectory in $intermediateDirectories) {
    if (Test-Path -LiteralPath $intermediateDirectory) {
        Remove-Item -LiteralPath $intermediateDirectory -Recurse -Force
    }
}

Write-Host ""
Write-Host "配布ファイルを作成しました:"
Write-Host "  $zipPath"
Write-Host "  $releaseInstallerPath"
Write-Host "  $checksumPath"
