@echo off
rem Opent de widgets een voor een op het linker scherm en meet wat ze kosten. Dubbelklik, ook tijdens het racen.
cd /d "%~dp0"
set "TEST=tools\vibeRacingHub.WidgetTest\bin\Release\net8.0-windows\vibeRacingWidgetTest.exe"
if not exist "%TEST%" (
  echo De eerste keer wordt het programma gebouwd...
  dotnet build -c Release -v q -nologo tools\vibeRacingHub.WidgetTest || (pause & exit /b 1)
)
"%TEST%" %*
pause
