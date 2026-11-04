@echo off
rem Doble clic para levantar la demo de Parque Sur (sin depender de la politica de ejecucion de PowerShell).
rem Acepta los mismos parametros que demo.ps1, por ejemplo: demo.cmd -SinBuild
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0demo.ps1" %*
echo.
pause
