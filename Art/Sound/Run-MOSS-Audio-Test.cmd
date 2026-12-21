@echo off
setlocal
cd /d "%~dp0\..\.."
echo Testing DUNGEON audio in Unity, without regenerating sound effects...
"C:\Program Files\Unity\Hub\Editor\6000.4.1f1\Editor\Unity.exe" -batchmode -projectPath "%CD%" -executeMethod PhaseIIITest.Sound -logFile "%CD%\Library\MOSSProduction\unity-sound-timing-test.log"
set "RESULT=%ERRORLEVEL%"
findstr /C:"III results" "%CD%\Library\MOSSProduction\unity-sound-timing-test.log"
echo Unity exit code: %RESULT%
pause
exit /b %RESULT%
