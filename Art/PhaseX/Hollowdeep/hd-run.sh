#!/bin/sh
# Run one Unity editor method on this worker's test copy with the Hollowdeep sources beside it.
#   sh Art/PhaseX/Hollowdeep/hd-run.sh <Class.Method> <Log> [mirror]
# The test copy has no Art folder; without this the importers would read the main checkout's Art/ (master's files).
M=${3:-../.SPM-h}
mkdir -p "$M/Art/PhaseX/Hollowdeep"
cp Art/PhaseX/Hollowdeep/palette.json Art/PhaseX/Hollowdeep/*.fbx "$M/Art/PhaseX/Hollowdeep/"
mkdir -p "$M/Art/PhaseX/Hollowdeep/Pixal3D"; cp Art/PhaseX/Hollowdeep/Pixal3D/*.fbx "$M/Art/PhaseX/Hollowdeep/Pixal3D/" 2>/dev/null
powershell -ExecutionPolicy Bypass -File ../Art/Super/sp.ps1 -Tree . -Mirror "$M" -Method "$1" -Log "$2" -Timeout 2400 2>&1 | tail -25
