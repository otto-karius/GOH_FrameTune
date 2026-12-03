@echo off
setlocal EnableExtensions
pushd "%~dp0"

rem The workspace must never keep inherited obj\ artifacts or temporary logs.
if exist "obj" rmdir /s /q "obj"

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo [ERROR] C# 5 compiler not found: %CSC%
  popd
  exit /b 1
)
if not exist "assets\app.ico" (
  echo [ERROR] Multi-size icon is missing: assets\app.ico
  popd
  exit /b 1
)
if not exist "assets\sponsor_qr.jpg" (
  echo [ERROR] Embedded sponsor QR image is missing: assets\sponsor_qr.jpg
  popd
  exit /b 1
)
if not exist "dist" mkdir "dist"
if exist "dist\GOHFrameTune.exe" del /q "dist\GOHFrameTune.exe"
if exist "dist\GOHFrameTune.exe.sha256" del /q "dist\GOHFrameTune.exe.sha256"

echo [BUILD] Compiling GOH FrameTune 2.2.3 single-file portable EXE with zero warnings...
"%CSC%" /nologo /target:winexe /platform:anycpu /langversion:5 /warn:4 /warnaserror+ /optimize+ /codepage:65001 ^
  /main:GohFrameTune.Program ^
  /win32icon:"assets\app.ico" ^
  /resource:"assets\sponsor_qr.jpg",GohFrameTune.Assets.sponsor_qr.jpg ^
  /out:"dist\GOHFrameTune.exe" ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll ^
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
  "src\Core\Patchers\FxManagerPatcher.cs" ^
  "src\App\AssemblyInfo.cs" ^
  "src\App\UiTheme.cs" ^
  "src\App\CustomControls.cs" ^
  "src\App\Dialogs.cs" ^
  "src\App\SettingsDialog.cs" ^
  "src\App\MainForm.cs" ^
  "src\App\Program.cs"
if errorlevel 1 (
  echo.
  echo [ERROR] Build failed. No EXE was published.
  if exist "dist\GOHFrameTune.exe" del /q "dist\GOHFrameTune.exe"
  if exist "obj" rmdir /s /q "obj"
  popd
  exit /b 1
)

if not exist "dist\GOHFrameTune.exe" (
  echo [ERROR] Compiler succeeded but dist\GOHFrameTune.exe was not produced.
  if exist "obj" rmdir /s /q "obj"
  popd
  exit /b 1
)

echo [BUILD] Writing lowercase SHA-256 sidecar...
powershell -NoProfile -ExecutionPolicy Bypass -Command "$p=Join-Path (Get-Location) 'dist\GOHFrameTune.exe'; $h=(Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLowerInvariant(); $line=$h+'  GOHFrameTune.exe'; [IO.File]::WriteAllText((Join-Path (Get-Location) 'dist\GOHFrameTune.exe.sha256'), $line+[Environment]::NewLine, (New-Object Text.UTF8Encoding($false)))"
if errorlevel 1 (
  echo [ERROR] Failed to write dist\GOHFrameTune.exe.sha256
  if exist "obj" rmdir /s /q "obj"
  popd
  exit /b 1
)

if not exist "dist\GOHFrameTune.exe.sha256" (
  echo [ERROR] SHA-256 sidecar was not produced.
  if exist "obj" rmdir /s /q "obj"
  popd
  exit /b 1
)

if exist "obj" rmdir /s /q "obj"
for /f "usebackq delims=" %%H in ("dist\GOHFrameTune.exe.sha256") do echo [OK] dist\GOHFrameTune.exe  %%H
popd
exit /b 0
