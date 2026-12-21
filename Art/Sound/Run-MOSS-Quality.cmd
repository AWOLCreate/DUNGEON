@echo off
setlocal
cd /d "%~dp0\..\.."
set "MOSS_PY=C:\Users\Titan\MOSS-DUNGEON-Test\venv\Scripts\python.exe"
set "UNITY=C:\Program Files\Unity\Hub\Editor\6000.4.1f1\Editor\Unity.exe"
set "OUT=%CD%\Library\MOSSQuality"
echo DUNGEON high-quality MOSS regeneration (50 steps, default model context)
echo All 734 sounds are regenerated in a separate folder. Existing game audio stays intact pending listening review.
"%MOSS_PY%" -u Art\Sound\moss_quality.py
if errorlevel 1 goto failed
echo.
echo Listen to representative FITTED sounds here: "%OUT%\staged\Assets\Resources\Resonance"
echo Try Brute\Backhand_1.wav, Arms\GreatswordSwing_0.wav, Contact\Door_0.wav and Beds\Camp_0.wav.
echo Raw MOSS outputs are also in "%OUT%\raw\Assets\Resources\Resonance".
choice /C YN /M "Do the fitted sounds sound natural and ready to install into master"
if errorlevel 2 goto staged
"%MOSS_PY%" -u Art\Sound\moss_quality.py --install
if errorlevel 1 goto failed
"%UNITY%" -batchmode -projectPath "%CD%" -executeMethod PhaseIIITest.Sound -logFile "%OUT%\unity-sound-test.log"
if errorlevel 1 goto failed
findstr /C:"III results" "%OUT%\unity-sound-test.log"
echo Done. Launch the main game project or rebuild its executable.
pause
exit /b 0
:staged
echo Candidate files remain staged. Re-running this launcher resumes without regenerating completed takes.
pause
exit /b 0
:failed
echo Generation, installation or Unity validation failed. Re-run to resume, and check the output above.
pause
exit /b 1
