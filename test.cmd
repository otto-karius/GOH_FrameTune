@echo off
setlocal EnableExtensions
pushd "%~dp0"

rem Remove legacy obj artifacts so the workspace never carries inherited SACLs.
if exist "obj" rmdir /s /q "obj"

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo [ERROR] C# 5 compiler not found: %CSC%
  popd
  exit /b 1
)
if not defined TEMP (
  echo [ERROR] TEMP environment variable is not defined.
  popd
  exit /b 1
)

rem Compile and run only inside an isolated high-integrity TEMP directory.
set "TEST_DIR=%TEMP%\GOH_FrameTune_Test_%RANDOM%_%RANDOM%"
if exist "%TEST_DIR%" rmdir /s /q "%TEST_DIR%"
mkdir "%TEST_DIR%"
if errorlevel 1 (
  echo [ERROR] Cannot create temporary test directory: %TEST_DIR%
  popd
  exit /b 1
)

set "EXIT_CODE=0"
set "ZIP=dist\GOHFrameTune_v2.2.3_Portable.zip"
set "SETUP=dist\GOHFrameTune_v2.2.3_Setup.exe"

echo [1/7] Compiling GOH FrameTune E1 + E2 core library with /warn:4 /warnaserror+ ...
"%CSC%" /nologo /target:library /platform:anycpu /langversion:5 /warn:4 /warnaserror+ /optimize+ /codepage:65001 ^
  /out:"%TEST_DIR%\GOH_FrameTune.Core.dll" ^
  /r:System.dll /r:System.Core.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll ^
  "src\Core\Product.cs" ^
  "src\Core\Models.cs" ^
  "src\Core\Presets.cs" ^
  "src\Core\GemParser.cs" ^
  "src\Core\PakReader.cs" ^
  "src\Core\GenerationPipeline.cs" ^
  "src\Core\ManifestService.cs" ^
  "src\Core\IndependentAuditor.cs" ^
  "src\Core\ConflictScanner.cs" ^
  "src\Core\AtomicPublisher.cs" ^
  "src\Core\AppConfigStore.cs" ^
  "src\Core\OptionsDiagnostic.cs" ^
  "src\Core\Localization.cs" ^
  "src\Core\UpdateService.cs" ^
  "src\Core\CliRunner.cs" ^
  "src\Core\Patchers\PatchUtils.cs" ^
  "src\Core\Patchers\EnvPatcher.cs" ^
  "src\Core\Patchers\EntityManagerPatcher.cs" ^
  "src\Core\Patchers\VegetationPatcher.cs" ^
  "src\Core\Patchers\GrassLodPatcher.cs" ^
  "src\Core\Patchers\FxManagerPatcher.cs"
if errorlevel 1 (
  echo.
  echo [ERROR] Core compilation failed.
  set "EXIT_CODE=1"
  goto :cleanup
)

echo [2/7] Compiling zero-dependency runner with E1 + E2 + UI smoke tests ...
"%CSC%" /nologo /target:exe /platform:anycpu /langversion:5 /warn:4 /warnaserror+ /optimize+ /codepage:65001 ^
  /resource:"assets\sponsor_qr.jpg",GohFrameTune.Assets.sponsor_qr.jpg ^
  /out:"%TEST_DIR%\GOH_FrameTune_Tests.exe" ^
  /r:"%TEST_DIR%\GOH_FrameTune.Core.dll" ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll ^
  "tests\TestRunner.cs" ^
  "tests\GemParserTests.cs" ^
  "tests\PresetsAndShareCodeTests.cs" ^
  "tests\PatchersTests.cs" ^
  "tests\PublisherAndConflictTests.cs" ^
  "tests\RealPakAndOracleTests.cs" ^
  "tests\UiSmokeTests.cs" ^
  "src\App\AssemblyInfo.cs" ^
  "src\App\UiTheme.cs" ^
  "src\App\CustomControls.cs" ^
  "src\App\Dialogs.cs" ^
  "src\App\SettingsDialog.cs" ^
  "src\App\MainForm.cs"
if errorlevel 1 (
  echo.
  echo [ERROR] Test compilation failed.
  set "EXIT_CODE=1"
  goto :cleanup
)

echo [3/7] Running E1 + E2 + E3 UI smoke tests ...
echo.
"%TEST_DIR%\GOH_FrameTune_Tests.exe"
set "EXIT_CODE=%ERRORLEVEL%"
echo.
if not "%EXIT_CODE%"=="0" (
  echo [ERROR] Tests failed with exit code %EXIT_CODE%.
  goto :cleanup
)
echo [OK] All E1 + E2 + E3 tests passed with zero warnings.

echo [4/7] Building and verifying dist\GOHFrameTune.exe with build.cmd ...
call "%~dp0build.cmd"
if errorlevel 1 (
  echo [ERROR] build.cmd failed.
  set "EXIT_CODE=1"
  goto :cleanup
)
if not exist "dist\GOHFrameTune.exe" (
  echo [ERROR] dist\GOHFrameTune.exe is missing.
  set "EXIT_CODE=1"
  goto :cleanup
)
if not exist "dist\GOHFrameTune.exe.sha256" (
  echo [ERROR] dist\GOHFrameTune.exe.sha256 is missing.
  set "EXIT_CODE=1"
  goto :cleanup
)
rem 校验：EXE sidecar 格式与哈希；ICO >= 7 帧且覆盖 16/24/32/48/64/128/256；赞赏码非空。
powershell -NoProfile -ExecutionPolicy Bypass -Command "$root=Get-Location; $exe=Join-Path $root 'dist\GOHFrameTune.exe'; $side=Join-Path $root 'dist\GOHFrameTune.exe.sha256'; if(-not (Test-Path -LiteralPath $exe -PathType Leaf)){exit 1}; if(-not (Test-Path -LiteralPath $side -PathType Leaf)){exit 2}; $line=(Get-Content -LiteralPath $side -Raw).TrimEnd(); if($line -notmatch '^[0-9a-f]{64}  GOHFrameTune\.exe$'){exit 3}; if((Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLowerInvariant() -ne $line.Substring(0,64)){exit 4}; $b=[IO.File]::ReadAllBytes((Join-Path $root 'assets\app.ico')); if($b.Length -lt 6){exit 5}; if([BitConverter]::ToUInt16($b,2) -ne 1){exit 6}; $count=[int][BitConverter]::ToUInt16($b,4); if($count -lt 7){exit 7}; $sizes=@{}; for($i=0;$i -lt $count;$i++){ $o=6+$i*16; if($o+16 -gt $b.Length){exit 8}; $w=[int]$b[$o]; if($w -eq 0){$w=256}; $sizes[$w]=$true }; foreach($need in @(16,24,32,48,64,128,256)){ if(-not $sizes.ContainsKey($need)){exit 9} }; $qr=Join-Path $root 'assets\sponsor_qr.jpg'; if(-not (Test-Path -LiteralPath $qr -PathType Leaf)){exit 10}; if((Get-Item -LiteralPath $qr).Length -le 0){exit 11}"
if errorlevel 1 (
  echo [ERROR] SHA-256 sidecar, 7-frame ICO coverage or sponsor QR check failed.
  set "EXIT_CODE=1"
  goto :cleanup
)
echo [OK] EXE SHA-256, 7-frame ICO (16/24/32/48/64/128/256) and sponsor QR verified.

echo [5/7] Copying portable EXE to TEMP and verifying CLI exit codes ...
if not exist "%TEST_DIR%\portable" mkdir "%TEST_DIR%\portable"
copy /y "dist\GOHFrameTune.exe" "%TEST_DIR%\portable\GOHFrameTune.exe" >nul
if errorlevel 1 (
  echo [ERROR] Could not copy portable EXE to TEMP.
  set "EXIT_CODE=1"
  goto :cleanup
)
"%TEST_DIR%\portable\GOHFrameTune.exe" --version >"%TEST_DIR%\version.txt" 2>&1
set "CLI_VERSION_EXIT=%ERRORLEVEL%"
"%TEST_DIR%\portable\GOHFrameTune.exe" --preset extreme --export-share-code >"%TEST_DIR%\share.txt" 2>&1
set "CLI_SHARE_EXIT=%ERRORLEVEL%"
findstr /c:"GOH FrameTune 2.2.3" "%TEST_DIR%\version.txt" >nul
set "CLI_VERSION_TEXT=%ERRORLEVEL%"
findstr /b /c:"GOHFT2:" "%TEST_DIR%\share.txt" >nul
set "CLI_SHARE_TEXT=%ERRORLEVEL%"
rem UTF-8 管道解码检查：严格 UTF-8 读取，断言 em dash 精确存在且无 U+FFFD 替代符。
powershell -NoProfile -ExecutionPolicy Bypass -Command "try { $p=Join-Path '%TEST_DIR%' 'version.txt'; $t=[IO.File]::ReadAllText($p, (New-Object System.Text.UTF8Encoding($false, $true))) } catch { exit 3 }; $expected='GOH FrameTune 2.2.3 ' + [string][char]0x2014 + ' by otto karius'; if ($t.IndexOf($expected, [StringComparison]::Ordinal) -lt 0) { exit 1 }; if ($t.IndexOf([string][char]0xFFFD, [StringComparison]::Ordinal) -ge 0) { exit 2 }"
set "CLI_VERSION_UTF8=%ERRORLEVEL%"
if not "%CLI_VERSION_EXIT%"=="0" (
  echo [ERROR] --version exit code is %CLI_VERSION_EXIT%.
  set "EXIT_CODE=1"
  goto :cleanup
)
if not "%CLI_SHARE_EXIT%"=="0" (
  echo [ERROR] --preset extreme --export-share-code exit code is %CLI_SHARE_EXIT%.
  set "EXIT_CODE=1"
  goto :cleanup
)
if not "%CLI_VERSION_TEXT%"=="0" (
  echo [ERROR] --version output does not contain the product version.
  set "EXIT_CODE=1"
  goto :cleanup
)
if not "%CLI_SHARE_TEXT%"=="0" (
  echo [ERROR] --export-share-code output does not start with GOHFT2:.
  set "EXIT_CODE=1"
  goto :cleanup
)
if not "%CLI_VERSION_UTF8%"=="0" (
  echo [ERROR] --version output is not strict UTF-8 or lacks the exact author line ^(code %CLI_VERSION_UTF8%^).
  set "EXIT_CODE=1"
  goto :cleanup
)
echo [OK] --version exit 0; UTF-8 author line exact; --preset extreme --export-share-code exit 0.

echo [6/7] Packaging Portable ZIP + Setup EXE and verifying sandbox install/uninstall ...
call "%~dp0package.cmd"
if errorlevel 1 (
  echo [ERROR] package.cmd failed.
  set "EXIT_CODE=1"
  goto :cleanup
)
if not exist "%ZIP%" (
  echo [ERROR] Portable ZIP is missing: %ZIP%
  set "EXIT_CODE=1"
  goto :cleanup
)
if not exist "%ZIP%.sha256" (
  echo [ERROR] Portable ZIP SHA-256 sidecar is missing.
  set "EXIT_CODE=1"
  goto :cleanup
)
if not exist "%SETUP%" (
  echo [ERROR] Setup EXE is missing: %SETUP%
  set "EXIT_CODE=1"
  goto :cleanup
)
if not exist "%SETUP%.sha256" (
  echo [ERROR] Setup EXE SHA-256 sidecar is missing.
  set "EXIT_CODE=1"
  goto :cleanup
)
rem 两个打包产物的 sidecar 必须是 64 位小写哈希 + 两个空格 + 精确文件名，且哈希与文件一致。
powershell -NoProfile -ExecutionPolicy Bypass -Command "$root=Get-Location; $items=@(@{P=Join-Path $root 'dist\GOHFrameTune_v2.2.3_Portable.zip'; N='GOHFrameTune_v2.2.3_Portable.zip'},@{P=Join-Path $root 'dist\GOHFrameTune_v2.2.3_Setup.exe'; N='GOHFrameTune_v2.2.3_Setup.exe'}); foreach($item in $items){ if(-not (Test-Path -LiteralPath $item.P -PathType Leaf)){exit 1}; $side=$item.P+'.sha256'; if(-not (Test-Path -LiteralPath $side -PathType Leaf)){exit 2}; $line=(Get-Content -LiteralPath $side -Raw).TrimEnd(); $pattern='^[0-9a-f]{64}  '+[regex]::Escape($item.N)+'$'; if($line -notmatch $pattern){exit 3}; if((Get-FileHash -LiteralPath $item.P -Algorithm SHA256).Hash.ToLowerInvariant() -ne $line.Substring(0,64)){exit 4} }"
if errorlevel 1 (
  echo [ERROR] Package artifact or SHA-256 sidecar validation failed.
  set "EXIT_CODE=1"
  goto :cleanup
)

rem 在 TEST_DIR 沙盒内解压 Portable ZIP，顶层目录必须恰好包含 4 个交付文件。
powershell -NoProfile -ExecutionPolicy Bypass -Command "Add-Type -AssemblyName System.IO.Compression.FileSystem; $zip=Join-Path (Get-Location) 'dist\GOHFrameTune_v2.2.3_Portable.zip'; $dest=Join-Path $env:TEST_DIR 'portable_sandbox'; if(Test-Path -LiteralPath $dest){Remove-Item -LiteralPath $dest -Recurse -Force}; [IO.Compression.ZipFile]::ExtractToDirectory($zip,$dest)"
if errorlevel 1 (
  echo [ERROR] Could not extract the Portable ZIP into the TEMP sandbox.
  set "EXIT_CODE=1"
  goto :cleanup
)
powershell -NoProfile -ExecutionPolicy Bypass -Command "$base=Join-Path $env:TEST_DIR 'portable_sandbox\GOHFrameTune_v2.2.3_Portable'; if(-not (Test-Path -LiteralPath $base -PathType Container)){exit 1}; $files=Get-ChildItem -LiteralPath $base -File; if($files.Count -ne 4){exit 2}; $names=@{}; foreach($file in $files){$names[$file.Name]=$true}; $usage=[string][char]0x4F7F + [string][char]0x7528 + [string][char]0x8BF4 + [string][char]0x660E + '.txt'; foreach($need in @('GOHFrameTune.exe','GOHFrameTune.exe.sha256','README.md',$usage)){ if(-not $names.ContainsKey($need)){exit 3} }"
if errorlevel 1 (
  echo [ERROR] Portable ZIP sandbox does not contain the required 4 files.
  set "EXIT_CODE=1"
  goto :cleanup
)
echo [OK] Portable ZIP extracted with exactly 4 files.

rem 复制 Setup.exe 到 TEST_DIR，静默安装到隔离目录并严格校验主程序哈希。
copy /y "%SETUP%" "%TEST_DIR%\GOHFrameTune_v2.2.3_Setup.exe" >nul
if errorlevel 1 (
  echo [ERROR] Could not copy Setup EXE to TEMP.
  set "EXIT_CODE=1"
  goto :cleanup
)
"%TEST_DIR%\GOHFrameTune_v2.2.3_Setup.exe" /silent /dir="%TEST_DIR%\setup_sandbox" /no-shortcuts /no-registry /no-launch
set "SETUP_INSTALL_EXIT=%ERRORLEVEL%"
if not "%SETUP_INSTALL_EXIT%"=="0" (
  echo [ERROR] Setup silent install exit code is %SETUP_INSTALL_EXIT%.
  set "EXIT_CODE=1"
  goto :cleanup
)
powershell -NoProfile -ExecutionPolicy Bypass -Command "$expected=(Get-FileHash -LiteralPath (Join-Path (Get-Location) 'dist\GOHFrameTune.exe') -Algorithm SHA256).Hash.ToLowerInvariant(); $root=Join-Path $env:TEST_DIR 'setup_sandbox'; if(-not (Test-Path -LiteralPath $root -PathType Container)){exit 1}; $exe=Join-Path $root 'GOHFrameTune.exe'; if(-not (Test-Path -LiteralPath $exe -PathType Leaf)){exit 2}; $actual=(Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLowerInvariant(); if($expected -ne $actual){exit 3}; $usage=[string][char]0x4F7F + [string][char]0x7528 + [string][char]0x8BF4 + [string][char]0x660E + '.txt'; foreach($need in @('GOHFrameTune.exe','GOHFrameTune.exe.sha256','README.md',$usage,'Uninstall.exe')){ if(-not (Test-Path -LiteralPath (Join-Path $root $need) -PathType Leaf)){exit 4} }"
if errorlevel 1 (
  echo [ERROR] Installed EXE SHA-256 mismatch or installed file set is incomplete.
  set "EXIT_CODE=1"
  goto :cleanup
)
echo [OK] Silent install exit 0; installed EXE SHA-256 matches dist EXE.

"%TEST_DIR%\GOHFrameTune_v2.2.3_Setup.exe" /uninstall /silent /dir="%TEST_DIR%\setup_sandbox" /no-shortcuts /no-registry
set "SETUP_UNINSTALL_EXIT=%ERRORLEVEL%"
if not "%SETUP_UNINSTALL_EXIT%"=="0" (
  echo [ERROR] Setup silent uninstall exit code is %SETUP_UNINSTALL_EXIT%.
  set "EXIT_CODE=1"
  goto :cleanup
)
if exist "%TEST_DIR%\setup_sandbox" (
  echo [ERROR] Uninstall left the sandbox install directory behind.
  set "EXIT_CODE=1"
  goto :cleanup
)
echo [OK] Silent uninstall exit 0; sandbox install directory fully removed.

echo [7/7] Cleaning temporary test directory and any obj artifacts ...
if exist "obj" rmdir /s /q "obj"
for /d /r "%~dp0." %%O in (obj) do if exist "%%O" rmdir /s /q "%%O"
if exist "%TEST_DIR%" rmdir /s /q "%TEST_DIR%" >nul 2>nul
if exist "%TEST_DIR%" (
  echo [WARN] Temporary test directory could not be fully removed: %TEST_DIR%
)
if exist "obj" (
  echo [ERROR] Workspace obj directory still exists after cleanup.
  set "EXIT_CODE=1"
  goto :cleanup
)
echo.
echo ============================================================
echo [OK] GOH FrameTune v2.2.3 verification is fully green.
echo      Tests: E1 + E2 + UI smoke / zero warnings
echo      Build: dist\GOHFrameTune.exe + lowercase SHA-256
echo      CLI: --version and --preset extreme --export-share-code
echo      Package: Portable ZIP + Setup EXE + SHA-256
echo      Sandbox: Portable 4-file extract, Setup install/uninstall
echo ============================================================
popd
exit /b 0

:cleanup
if not defined EXIT_CODE set "EXIT_CODE=1"
if exist "obj" rmdir /s /q "obj"
for /d /r "%~dp0." %%O in (obj) do if exist "%%O" rmdir /s /q "%%O"
if exist "%TEST_DIR%" rmdir /s /q "%TEST_DIR%" >nul 2>nul

:cleanup_error
echo.
echo [ERROR] Verification stopped with exit code %EXIT_CODE%.
popd
exit /b %EXIT_CODE%
