@echo off
chcp 65001 >nul
REM CRIMESIGHT Revival - builds dist\CrimeSightRevival.exe (development version, doesn't update itself)
cd /d "%~dp0"
python -m pip install -r requirements.txt "pyinstaller<7" || goto :error
python tools\build_exe.py || goto :error
pause
exit /b 0
:error
echo.
echo Something went wrong. Check the message above.
pause
exit /b 1
