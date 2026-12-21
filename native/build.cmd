@echo off
setlocal
cd /d "%~dp0"
set "FX=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "COMMON=/nologo /codepage:65001 /optimize+ /platform:x64 /lib:%FX%\WPF /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Web.Extensions.dll,System.Windows.Forms.dll,System.Drawing.dll /win32icon:..\synapse.ico"
if not exist out mkdir out
if not exist tools mkdir tools
"%FX%\csc.exe" %COMMON% /target:winexe /define:PLAYER /out:out\SynapsePlayer.exe Core.cs Types.cs Tools.cs Views.cs || exit /b 1
"%FX%\csc.exe" %COMMON% /target:winexe /out:out\SynapseStudio.exe Core.cs Types.cs Tools.cs Views.cs Runner.cs Studio.cs Chrome.cs Home.cs Surface.cs Layers.cs Designer.cs Flow.cs Services.cs AudioDesk.cs DataDesk.cs Export.cs || exit /b 1
"%FX%\csc.exe" %COMMON% /target:exe /main:Synapse.Checks /out:tools\Checks.exe Core.cs Types.cs Tools.cs Views.cs Runner.cs Studio.cs Chrome.cs Home.cs Surface.cs Layers.cs Designer.cs Flow.cs Services.cs AudioDesk.cs DataDesk.cs Export.cs Checks.cs || exit /b 1
copy /Y Site.template out\Site.template >nul || exit /b 1
copy /Y Preview.cjs out\Preview.cjs >nul || exit /b 1
copy /Y ..\modules\host.cjs out\host.cjs >nul || exit /b 1
copy /Y ..\synapse.ico out\synapse.ico >nul || exit /b 1
if not exist out\fonts mkdir out\fonts
if not exist tools\fonts mkdir tools\fonts
copy /Y fonts\*.* out\fonts >nul || exit /b 1
copy /Y fonts\*.* tools\fonts >nul || exit /b 1
if not exist out\Android mkdir out\Android
xcopy /E /I /Y Android out\Android >nul || exit /b 1
copy /Y out\synapse.ico tools\synapse.ico >nul || exit /b 1
copy /Y out\host.cjs tools\host.cjs >nul || exit /b 1
copy /Y out\Preview.cjs tools\Preview.cjs >nul || exit /b 1
copy /Y out\Site.template tools\Site.template >nul || exit /b 1
tools\Checks.exe || exit /b 1
