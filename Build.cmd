@echo off
setlocal
pushd "%~dp0"
set "JOSHIE_CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%JOSHIE_CSC%" set "JOSHIE_CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
set "JOSHIE_RESULT=1"
if not exist "%JOSHIE_CSC%" (
    echo Windows .NET Framework C# compiler was not found.
    goto :finish
)
set "JOSHIE_FLAGS=/nologo /platform:anycpu /unsafe /optimize+ /codepage:65001 /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll"
set "JOSHIE_SOURCES=src\Desktop.cs src\Editor.cs src\Imaging.cs src\ThemeTokens.cs src\GlassBackdrop.cs src\BrandMark.cs src\GlassControls.cs src\Locale.cs src\SettingsDialog.cs src\TrayMenu.cs src\PinWindow.cs src\Hotkeys.cs src\HotkeyRecorder.cs src\Motion.cs src\Toast.cs src\CaptureSelection.cs src\ScrollCapture.cs src\EditorEffects.cs src\EditorChrome.cs src\SecondarySymbols.cs src\StitchImaging.cs src\StitchStudio.cs src\StitchPreview.cs src\PrivacyDetector.cs src\PrivacyVision.cs src\PrivacyReview.cs src\CaptureClipboard.cs src\PrivacyNotice.cs src\UpdateChecker.cs"
set "JOSHIE_ICON_BUILDER=.icon-builder-%RANDOM%-%RANDOM%.exe"
set "JOSHIE_ICON_TEMP=%JOSHIE_ICON_BUILDER%.ico"
"%JOSHIE_CSC%" %JOSHIE_FLAGS% /target:exe /main:JoshieStill.IconBuilder "/out:%JOSHIE_ICON_BUILDER%" %JOSHIE_SOURCES%
if errorlevel 1 goto :finish
"%JOSHIE_ICON_BUILDER%" "%JOSHIE_ICON_TEMP%"
if errorlevel 1 goto :finish
move /y "%JOSHIE_ICON_TEMP%" "src\JoshieStill.ico" > nul
if errorlevel 1 goto :finish
"%JOSHIE_CSC%" %JOSHIE_FLAGS% /target:winexe /main:JoshieStill.Program /win32manifest:src\app.manifest /win32icon:src\JoshieStill.ico /out:JoshieStill.exe %JOSHIE_SOURCES%
if errorlevel 1 goto :finish
copy /y "src\app.config" "JoshieStill.exe.config" > nul
if errorlevel 1 goto :finish
set "JOSHIE_RESULT=0"
echo Built JoshieStill.exe

:finish
if defined JOSHIE_ICON_BUILDER if exist "%JOSHIE_ICON_BUILDER%" del "%JOSHIE_ICON_BUILDER%"
if defined JOSHIE_ICON_TEMP if exist "%JOSHIE_ICON_TEMP%" del "%JOSHIE_ICON_TEMP%"
popd
if /i not "%~1"=="/quiet" pause
exit /b %JOSHIE_RESULT%
