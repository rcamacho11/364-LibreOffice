@echo off
rem Double-click to remove 364 LibreOffice. Your documents are kept.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\uninstall.ps1" %*
