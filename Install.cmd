@echo off
rem Double-click to set up 364 LibreOffice for this Windows user.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\install.ps1" %*
