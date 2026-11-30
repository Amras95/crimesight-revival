@echo off
chcp 65001 >nul
REM CRIMESIGHT Revival - setup (first time only)
set GAME=D:\SteamLibrary\steamapps\common\CrimeSight
python -m pip install -r "%~dp0requirements.txt" || goto :error
python "%~dp0tools\extract_keys.py" "%GAME%" || goto :error
python "%~dp0tools\patch_client.py" "%GAME%" || goto :error
python "%~dp0tools\credits_patch.py" "%GAME%" || goto :error
echo.
echo Done. Now open 2_server.bat, then start the game from Steam.
pause
exit /b 0
:error
echo.
echo Something went wrong. Check the message above.
pause
exit /b 1
