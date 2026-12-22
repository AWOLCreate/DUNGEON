f='piece.py'; s=open(f).read()
a="        for q in slots: me.materials.append(bpy.data.materials.new(q))\n"; assert a in s
s=s.replace(a,"""        for q in slots:          # the name must be exactly the slot's: Unity finds the material by it
            old = bpy.data.materials.get(q)
            if old: old.name = 'old'
            m = bpy.data.materials.new(q); assert m.name == q; me.materials.append(m)
"""); open(f,'w').write(s)
f='pieces.py'; s=open(f).read(); a="            p.pack().paint(); tint = TINT.get(n)"; assert a in s
s=s.replace(a,"            print(n, count(p)); p.pack().paint(); tint = TINT.get(n)"); open(f,'w').write(s)
