@echo off
setlocal
cd /d "%~dp0\..\.."
set "MOSS_PY=C:\Users\Titan\MOSS-DUNGEON-Test\venv\Scripts\python.exe"
set "UNITY=C:\Program Files\Unity\Hub\Editor\6000.4.1f1\Editor\Unity.exe"
set "OUT=%CD%\Library\MOSSProduction"
if not exist "%OUT%" mkdir "%OUT%"
echo DUNGEON audio production - keep this window open until completion.
echo The job resumes existing takes, preserves originals and installs only after all 734 are ready.
"%MOSS_PY%" -u Art\Sound\moss_production.py
if errorlevel 1 goto failed
echo Running Unity sound playback and routing test...
"%UNITY%" -batchmode -projectPath "%CD%" -executeMethod PhaseIIITest.Sound -logFile "%OUT%\unity-sound-test.log"
if errorlevel 1 goto failed
echo Production and Unity test finished. Check Library\MOSSProduction\validation.json and unity-sound-test.log.
pause
exit /b 0
:failed
echo Production or Unity validation failed. See error above or the Unity log. Re-run to resume generation.
pause
exit /b 1
