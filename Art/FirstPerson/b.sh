#!/bin/sh
"/c/Program Files (x86)/Steam/steamapps/common/Blender/blender.exe" -b --factory-startup -P "C:/Users/Titan/Documents/Dungeon/Art/FirstPerson/$1" -- $2 $3 2>&1 | grep -vE "Deprec|use_nodes|^Fra|Saved|Time:|^$|Blender 5|quit|cycles  " | tail -30
