@echo off
chcp 65001 >nul
title Wyrwa na iPhonie
cd /d "%~dp0"
py -3 Tools\safari_server.py 2>nul || python Tools\safari_server.py
pause
