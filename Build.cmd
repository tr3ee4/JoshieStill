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
set "JOSHIE_SOURCES=src\UI\Views\Desktop.cs src\UI\Views\Editor.cs src\Core\Capture\Imaging.cs src\UI\ThemeMotion\ThemeTokens.cs src\UI\ThemeMotion\GlassBackdrop.cs src\Assets\BrandMark.cs src\UI\ThemeMotion\GlassControls.cs src\UI\ThemeMotion\Locale.cs src\UI\Views\SettingsDialog.cs src\UI\Views\TrayMenu.cs src\UI\Views\PinWindow.cs src\Services\Hotkeys.cs src\UI\Views\HotkeyRecorder.cs src\UI\ThemeMotion\Motion.cs src\UI\Views\Toast.cs src\Core\Capture\CaptureSelection.cs src\Core\Capture\ScrollCapture.cs src\Core\StitchRedact\EditorEffects.cs src\UI\Views\EditorChrome.cs src\UI\ThemeMotion\SecondarySymbols.cs src\Core\StitchRedact\StitchImaging.cs src\UI\Views\StitchStudio.cs src\UI\Views\StitchPreview.cs src\Core\StitchRedact\PrivacyDetector.cs src\Core\StitchRedact\PrivacyVision.cs src\UI\Views\PrivacyReview.cs src\Core\Capture\CaptureClipboard.cs src\UI\Views\PrivacyNotice.cs src\Services\UpdateChecker.cs"
set "JOSHIE_ICON_BUILDER=.icon-builder-%RANDOM%-%RANDOM%.exe"
set "JOSHIE_ICON_TEMP=%JOSHIE_ICON_BUILDER%.ico"
"%JOSHIE_CSC%" %JOSHIE_FLAGS% /target:exe /main:JoshieStill.IconBuilder "/out:%JOSHIE_ICON_BUILDER%" %JOSHIE_SOURCES%
if errorlevel 1 goto :finish
"%JOSHIE_ICON_BUILDER%" "%JOSHIE_ICON_TEMP%"
if errorlevel 1 goto :finish
move /y "%JOSHIE_ICON_TEMP%" "src\Assets\JoshieStill.ico" > nul
if errorlevel 1 goto :finish
"%JOSHIE_CSC%" %JOSHIE_FLAGS% /target:winexe /main:JoshieStill.Program /win32manifest:src\app.manifest /win32icon:src\Assets\JoshieStill.ico /out:JoshieStill.exe %JOSHIE_SOURCES%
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
