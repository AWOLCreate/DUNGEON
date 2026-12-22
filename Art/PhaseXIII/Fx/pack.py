# After ./bake (gcc -O3 -ffast-math bake.c -o bake -lm): turns its three raw sheets into the PNGs in Assets/Resources/Fx.
import os,numpy as np
from PIL import Image
OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../../Assets/Resources/Fx/')
for n in ('flame','blast','smoke'):
    Image.fromarray(np.fromfile(n+'.raw',np.uint8).reshape(1024,1024,4),'RGBA').save(OUT+'Fx'+n.capitalize()+'.png')
