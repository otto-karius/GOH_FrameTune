@echo off
setlocal EnableExtensions
chcp 65001 >nul
pushd "%~dp0"

rem ---------------------------------------------------------------------------
rem GOH FrameTune v2.2.2 双格式打包流水线
rem 1) 调用 build.cmd 生成单文件 EXE 与 SHA-256
rem 2) 生成 Portable ZIP（顶层目录解压即用）
rem 3) 编译同源单文件图形化 Setup 安装器，并生成独立 SHA-256
rem 全程只使用 Windows 自带 .NET Framework 4.8 / PowerShell，无第三方依赖。
rem ---------------------------------------------------------------------------

set "VERSION=2.2.2"
set "PACKAGE_NAME=GOHFrameTune_v%VERSION%_Portable"
set "ZIP=dist\GOHFrameTune_v%VERSION%_Portable.zip"
set "SETUP=dist\GOHFrameTune_v%VERSION%_Setup.exe"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "TEMPWORK=%TEMP%\GOHFrameTune_package_%RANDOM%_%RANDOM%"
set "USAGE_PATH=%TEMPWORK%\Usage.txt"
set "STAGE=%TEMPWORK%\%PACKAGE_NAME%"
set "FINAL_RESULT=1"

if exist "obj" rmdir /s /q "obj"
if not exist "dist" mkdir "dist"

echo [PACKAGE] Step 1/3 - building the latest portable EXE...
call "%~dp0build.cmd"
if errorlevel 1 goto :fail

if not exist "%CSC%" (
  echo [ERROR] C# 5 compiler not found: %CSC%
  goto :fail
)
if not exist "dist\GOHFrameTune.exe" (
  echo [ERROR] dist\GOHFrameTune.exe is missing.
  goto :fail
)
if not exist "dist\GOHFrameTune.exe.sha256" (
  echo [ERROR] dist\GOHFrameTune.exe.sha256 is missing.
  goto :fail
)
if not exist "README.md" (
  echo [ERROR] README.md is missing.
  goto :fail
)
if not exist "assets\app.ico" (
  echo [ERROR] assets\app.ico is missing.
  goto :fail
)

if not exist "%TEMPWORK%" mkdir "%TEMPWORK%"
if errorlevel 1 goto :fail
if not exist "%STAGE%" mkdir "%STAGE%"
if errorlevel 1 goto :fail

rem ---------------------------------------------------------------------------
rem 中文使用说明：逐行写入环境变量，再由 PowerShell 以无 BOM UTF-8 落盘。
rem 百分号在批处理中写成 %%，最终文本会还原为 %LOCALAPPDATA%。
rem ---------------------------------------------------------------------------
set "U01=GOH FrameTune v2.2.2 使用说明"
set "U02========================================="
set "U03="
set "U04=官方全称：《战争号令:地狱之门》 / Call to Arms - Gates of Hell: Ostfront"
set "U05=适用游戏版本：v1.069.0"
set "U06=作者：otto karius"
set "U07="
set "U08=一、快速上手"
set "U09=1. 双击 GOHFrameTune.exe 启动工具；不会出现控制台黑框。"
set "U10=2. 等待自动检测游戏目录；如未识别，点击“浏览…”选择游戏根目录。"
set "U11=3. 在顶栏选择“轻度 / 中度 / 极致”预设，并按需微调 M1–M6。"
set "U12=4. 点击“确认并安装 Mod”，生成完成后启动游戏，在 Mod 菜单启用 GOH FrameTune。"
set "U13=5. 如需自定义导出，切换安装模式并选择空目录。"
set "U14="
set "U15=二、四条安全说明"
set "U16=1. 不修改原版游戏目录、gamelogic.pak、options.set 或备份目录；只读取原版 PAK。"
set "U17=2. 只写入本工具托管的独立 Mod 目录；冲突预检会提示本地与 Steam Workshop 400750 冲突。"
set "U18=3. 智能清理仅删除带 .goh_frametune_manifest.json 归属清单的托管目录，其他 Mod 一律不动。"
set "U19=4. 卸载安装器时只移除 5 个程序文件与快捷方式，绝不删除游戏 Mod、options.set；config.ini 默认保留。"
set "U20="
set "U21=三、Portable 便携版"
set "U22=- 解压即用，不写注册表、不创建快捷方式；可放在任意可写目录。"
set "U23=- GOHFrameTune.exe.sha256 用于校验完整性；PowerShell 命令："
set "U24=  Get-FileHash .\GOHFrameTune.exe -Algorithm SHA256"
set "U25="
set "U26=四、本机图标刷新提示"
set "U27=- 若资源管理器仍显示旧图标，按 Win+R 输入 ie4uinit.exe -show 并回车，或重启资源管理器。"
set "U28=- 本工具不会修改系统图标缓存。"
set "U29="
set "U30=五、安装版"
set "U31=- 运行 GOHFrameTune_v2.2.2_Setup.exe，按向导选择安装位置与快捷方式。"
set "U32=- 默认安装到 %%LOCALAPPDATA%%\Programs\GOH FrameTune，无需管理员权限。"
set "U33=- 卸载入口：Windows 设置 → 应用 → 已安装的应用 → GOH FrameTune，或开始菜单中的“卸载 GOH FrameTune”。"
set "U34="
set "U35=提示：本工具核心功能完全离线运行，绝不上传任何本机文件或个人隐私；仅在用户主动点击「设置 → 关于 → 检测更新」时，通过 HTTPS 只读查询 GitHub Releases 公开版本信息。"

powershell -NoProfile -ExecutionPolicy Bypass -Command "$lines=@($env:U01,$env:U02,$env:U03,$env:U04,$env:U05,$env:U06,$env:U07,$env:U08,$env:U09,$env:U10,$env:U11,$env:U12,$env:U13,$env:U14,$env:U15,$env:U16,$env:U17,$env:U18,$env:U19,$env:U20,$env:U21,$env:U22,$env:U23,$env:U24,$env:U25,$env:U26,$env:U27,$env:U28,$env:U29,$env:U30,$env:U31,$env:U32,$env:U33,$env:U34,$env:U35); [IO.File]::WriteAllText($env:USAGE_PATH, ($lines -join [Environment]::NewLine) + [Environment]::NewLine, (New-Object Text.UTF8Encoding($false)))"
if errorlevel 1 (
  echo [ERROR] Failed to generate the UTF-8 usage text.
  goto :fail
)
if not exist "%USAGE_PATH%" (
  echo [ERROR] Generated usage text was not produced.
  goto :fail
)

rem ---------------------------------------------------------------------------
rem Portable ZIP：顶层目录 GOHFrameTune_v2.2.2_Portable\，内含 4 个文件。
rem ---------------------------------------------------------------------------
echo [PACKAGE] Step 2/3 - assembling Portable ZIP...
copy /y "dist\GOHFrameTune.exe" "%STAGE%\GOHFrameTune.exe" >nul
if errorlevel 1 goto :fail
copy /y "dist\GOHFrameTune.exe.sha256" "%STAGE%\GOHFrameTune.exe.sha256" >nul
if errorlevel 1 goto :fail
copy /y "README.md" "%STAGE%\README.md" >nul
if errorlevel 1 goto :fail
copy /y "%USAGE_PATH%" "%STAGE%\使用说明.txt" >nul
if errorlevel 1 goto :fail

if exist "%ZIP%" del /q "%ZIP%"
if exist "%ZIP%.sha256" del /q "%ZIP%.sha256"
set "ZIP=%CD%\%ZIP%"
set "SETUP=%CD%\%SETUP%"
powershell -NoProfile -ExecutionPolicy Bypass -Command "Add-Type -AssemblyName System.IO.Compression.FileSystem; if (Test-Path -LiteralPath $env:ZIP) { Remove-Item -LiteralPath $env:ZIP -Force }; [IO.Compression.ZipFile]::CreateFromDirectory($env:STAGE, $env:ZIP, [IO.Compression.CompressionLevel]::Optimal, $true)"
if errorlevel 1 (
  echo [ERROR] Failed to create the Portable ZIP.
  goto :fail
)
if not exist "%ZIP%" (
  echo [ERROR] Portable ZIP was not produced.
  goto :fail
)

rem ---------------------------------------------------------------------------
rem Setup 安装器：与主程序同源图标、4 个内嵌资源、纯 C# 5。
rem ---------------------------------------------------------------------------
echo [PACKAGE] Step 3/3 - compiling the single-file graphical Setup...
if exist "%SETUP%" del /q "%SETUP%"
if exist "%SETUP%.sha256" del /q "%SETUP%.sha256"
"%CSC%" /nologo /target:winexe /platform:anycpu /langversion:5 /warn:4 /warnaserror+ /optimize+ /codepage:65001 ^
  /win32icon:"assets\app.ico" ^
  "/resource:dist\GOHFrameTune.exe,GohFrameTune.Setup.GOHFrameTune.exe" ^
  "/resource:dist\GOHFrameTune.exe.sha256,GohFrameTune.Setup.GOHFrameTune.exe.sha256" ^
  "/resource:README.md,GohFrameTune.Setup.README.md" ^
  "/resource:%USAGE_PATH%,GohFrameTune.Setup.Usage.txt" ^
  /out:"%SETUP%" ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  "src\Installer\SetupAssemblyInfo.cs" ^
  "src\Installer\SetupProgram.cs"
if errorlevel 1 (
  echo [ERROR] Setup compilation failed. No Setup EXE was published.
  if exist "%SETUP%" del /q "%SETUP%"
  goto :fail
)
if not exist "%SETUP%" (
  echo [ERROR] Compiler succeeded but Setup EXE was not produced.
  goto :fail
)

rem ---------------------------------------------------------------------------
rem 小写 64 位 SHA-256 + 两个空格 + 文件名；随后统一打印全部产物。
rem ---------------------------------------------------------------------------
powershell -NoProfile -ExecutionPolicy Bypass -Command "$items=@($env:ZIP,$env:SETUP); foreach($file in $items){$h=(Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant(); $name=[IO.Path]::GetFileName($file); [IO.File]::WriteAllText($file+'.sha256', $h+'  '+$name+[Environment]::NewLine, (New-Object Text.UTF8Encoding($false)))}"
if errorlevel 1 (
  echo [ERROR] Failed to write SHA-256 sidecars for package outputs.
  goto :fail
)

if exist "%TEMPWORK%" rmdir /s /q "%TEMPWORK%"
if exist "obj" rmdir /s /q "obj"

echo.
echo [PACKAGE] All three artifacts are ready:
powershell -NoProfile -ExecutionPolicy Bypass -Command "$items=@((Join-Path (Get-Location) 'dist\GOHFrameTune.exe'),(Join-Path (Get-Location) 'dist\GOHFrameTune_v2.2.2_Portable.zip'),(Join-Path (Get-Location) 'dist\GOHFrameTune_v2.2.2_Setup.exe')); foreach($file in $items){$h=(Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant(); $info=Get-Item -LiteralPath $file; Write-Host ('[OK] '+$file+'  '+$info.Length+' bytes  SHA-256 '+$h)}"
if errorlevel 1 goto :fail
set "FINAL_RESULT=0"
goto :done

:fail
echo.
echo [ERROR] Package pipeline failed.
set "FINAL_RESULT=1"

:done
if exist "%TEMPWORK%" rmdir /s /q "%TEMPWORK%"
if exist "obj" rmdir /s /q "obj"
popd
exit /b %FINAL_RESULT%
