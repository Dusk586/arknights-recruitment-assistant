param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"

$projectRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $projectRoot "RecruitmentAssistant.App\RecruitmentAssistant.App.csproj"
$nugetConfigPath = Join-Path $projectRoot "NuGet.Config"
$publishDirectory = Join-Path $projectRoot "artifacts\publish\$Runtime"
$installerScript = Join-Path $projectRoot "installer\RecruitmentAssistant.iss"

if ($Runtime -ne "win-x64") {
    throw "現在のインストーラー定義はwin-x64だけに対応しています。"
}

# アプリ本体を版番号の唯一の参照元として扱います。
[xml]$projectFile = Get-Content -LiteralPath $projectPath -Raw
$versionNode = $projectFile.SelectSingleNode("/Project/PropertyGroup/Version")
if ($null -eq $versionNode -or
    $versionNode.InnerText -notmatch '^\d+\.\d+\.\d+$') {
    throw "プロジェクトからx.y.z形式の版番号を取得できません。"
}
$appVersion = $versionNode.InnerText

Write-Host "リリース用アプリを発行しています..."
dotnet publish $projectPath `
    --configuration $Configuration `
    --runtime $Runtime `
    --self-contained true `
    --configfile $nugetConfigPath `
    --output $publishDirectory `
    -p:DebugType=None `
    -p:DebugSymbols=false

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publishに失敗しました。"
}

$compilerCandidates = @(
    (Get-Command "ISCC.exe" -ErrorAction SilentlyContinue |
        Select-Object -ExpandProperty Source -First 1),
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
) | Where-Object {
    -not [string]::IsNullOrWhiteSpace($_) -and
    (Test-Path -LiteralPath $_)
}

$compilerPath = $compilerCandidates | Select-Object -First 1
if ([string]::IsNullOrWhiteSpace($compilerPath)) {
    throw @"
Inno Setup 6が見つかりません。
インストール後にもう一度実行してください。
wingetコマンド: winget install --id JRSoftware.InnoSetup -e
"@
}

Write-Host "インストーラーを作成しています..."
& $compilerPath "/DAppVersion=$appVersion" $installerScript

if ($LASTEXITCODE -ne 0) {
    throw "インストーラーの作成に失敗しました。"
}

$installerName = "RecruitmentAssistant-Setup-$appVersion-$Runtime.exe"
$installerPath = Join-Path $projectRoot "artifacts\installer\$installerName"
if (-not (Test-Path -LiteralPath $installerPath)) {
    throw "生成されたインストーラーを確認できません: $installerPath"
}

Write-Host "作成完了: $installerPath"
