@echo off
echo Starting Dosamania .NET Core Web API...
cd /d "%~dp0DosamaniaApi"
dotnet run --urls "http://0.0.0.0:5000"
pause
