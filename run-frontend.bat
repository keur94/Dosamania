@echo off
echo Starting Dosamania Angular Frontend...
cd /d "%~dp0dosamania-angular"
npm start -- --host 0.0.0.0 --port 4200
pause
