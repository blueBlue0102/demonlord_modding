<#
.SYNOPSIS
    建置並部署 Mod 到遊戲的 LocalMods 資料夾。

.DESCRIPTION
    1. 建置：依 CodeMods/*/codemod.json 指定的 DLL，找出 AssemblyName 相符的 .csproj 並以 Release 建置
    2. 同步：把建好的 DLL 與專案的 .cs 複製到 CodeMods/<名稱>/（Mod 資料夾內的副本）
    3. 檢查：遊戲執行中時停止（DLL 會被鎖住），不會強制關閉遊戲
    4. 部署：清空 LocalMods 中同名資料夾，只複製遊戲需要的檔案（不含 *Project/ 與 .cs）
    5. 驗證：比對部署後的 DLL 與來源一致

.EXAMPLE
    .\scripts\deploy-mod.ps1 SlimeKingGuardMod

.EXAMPLE
    .\scripts\deploy-mod.ps1 SlimeKingGuardMod -NoBuild
#>
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [string]$ModName,

    # 跳過建置，直接部署現有的 DLL
    [switch]$NoBuild,

    # 遊戲的 LocalMods 資料夾
    [string]$LocalModsDir = (Join-Path $env:USERPROFILE 'AppData\LocalLow\YuWave\DemonLordJustABlock\LocalMods')
)

$ErrorActionPreference = 'Stop'

$RepoRoot = Split-Path -Parent $PSScriptRoot
$ModDir   = Join-Path $RepoRoot $ModName

if (-not (Test-Path (Join-Path $ModDir 'mod.json'))) {
    throw "找不到 Mod：$ModDir（缺少 mod.json）"
}

Write-Host "== 部署 $ModName ==" -ForegroundColor Cyan

# ---- 1. 建置與 2. 同步副本 ----
$codeModDirs = @()
$codeModsRoot = Join-Path $ModDir 'CodeMods'
if (Test-Path $codeModsRoot) {
    $codeModDirs = Get-ChildItem $codeModsRoot -Directory |
        Where-Object { Test-Path (Join-Path $_.FullName 'codemod.json') }
}

foreach ($cm in $codeModDirs) {
    $codemod  = Get-Content (Join-Path $cm.FullName 'codemod.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    $dllName  = $codemod.dll
    $asmName  = [System.IO.Path]::GetFileNameWithoutExtension($dllName)

    if ($NoBuild) {
        Write-Host "[略過建置] $dllName"
        continue
    }

    # 在 CodeMods 底下找 AssemblyName 相符的 .csproj
    $csproj = Get-ChildItem $codeModsRoot -Recurse -Filter *.csproj |
        Where-Object { (Get-Content $_.FullName -Raw) -match "<AssemblyName>$([regex]::Escape($asmName))</AssemblyName>" } |
        Select-Object -First 1

    if (-not $csproj) {
        Write-Host "[略過建置] 找不到 AssemblyName=$asmName 的 .csproj，使用現有的 $dllName" -ForegroundColor Yellow
        continue
    }

    Write-Host "[建置] $($csproj.Name)"
    & dotnet build $csproj.FullName -c Release --nologo -v quiet
    if ($LASTEXITCODE -ne 0) { throw "建置失敗：$($csproj.FullName)" }

    $projDir  = $csproj.DirectoryName
    $builtDll = Get-ChildItem (Join-Path $projDir 'bin\Release') -Recurse -Filter $dllName | Select-Object -First 1
    if (-not $builtDll) { throw "建置後找不到 $dllName" }

    Copy-Item $builtDll.FullName $cm.FullName -Force
    Get-ChildItem $projDir -Recurse -Filter *.cs |
        Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' } |
        ForEach-Object { Copy-Item $_.FullName $cm.FullName -Force }
    Write-Host "[同步] $dllName 與 .cs 副本 -> CodeMods\$($cm.Name)"
}

# ---- 3. 檢查遊戲是否執行中 ----
if (Get-Process -Name 'DemonLordJustABlock' -ErrorAction SilentlyContinue) {
    Write-Host '遊戲正在執行，DLL 會被鎖住。請先關閉遊戲再重新執行此腳本（建置與副本同步已完成）。' -ForegroundColor Red
    exit 1
}

# ---- 4. 部署 ----
$target = Join-Path $LocalModsDir $ModName
if (Test-Path $target) { Remove-Item $target -Recurse -Force }
New-Item -ItemType Directory -Force $target | Out-Null

# 根目錄檔案
foreach ($f in 'mod.json', 'icon.png', 'preview.png') {
    $src = Join-Path $ModDir $f
    if (Test-Path $src) { Copy-Item $src $target }
}

# 資料夾（整個複製）
foreach ($d in 'UnitSprites', 'AbilityConfigs', 'RoomLayouts') {
    $src = Join-Path $ModDir $d
    if (Test-Path $src) { Copy-Item $src $target -Recurse }
}

# 代碼 Mod：只複製 codemod.json 與 DLL
foreach ($cm in $codeModDirs) {
    $dst = Join-Path $target "CodeMods\$($cm.Name)"
    New-Item -ItemType Directory -Force $dst | Out-Null
    Get-ChildItem $cm.FullName -File |
        Where-Object { $_.Extension -in '.json', '.dll' } |
        ForEach-Object { Copy-Item $_.FullName $dst }
}

# ---- 5. 驗證 ----
foreach ($cm in $codeModDirs) {
    $codemod = Get-Content (Join-Path $cm.FullName 'codemod.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    $srcDll  = Join-Path $cm.FullName $codemod.dll
    $dstDll  = Join-Path $target "CodeMods\$($cm.Name)\$($codemod.dll)"
    if ((Get-FileHash $srcDll).Hash -ne (Get-FileHash $dstDll).Hash) {
        throw "驗證失敗：$($codemod.dll) 與來源不一致"
    }
}

Write-Host "[部署] -> $target" -ForegroundColor Green
Get-ChildItem $target -Recurse -File | ForEach-Object {
    Write-Host ('  ' + $_.FullName.Substring($target.Length + 1))
}
