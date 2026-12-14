# Live link into an open Blender window: runs each *.py dropped into the bridge folder inside this session,
# with the 3D viewport as context, and writes what it printed (or the error) beside it as *.out.
import bpy, os, io, traceback, contextlib
BOX = os.path.join(os.path.dirname(os.path.abspath(__file__)), "bridge")
def view():
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D':
                for r in a.regions:
                    if r.type == 'WINDOW':
                        return dict(window=w, screen=w.screen, area=a, region=r)
    return {}
def tick():
    try:
        for name in sorted(os.listdir(BOX)):
            if not name.endswith(".py"): continue
            path = os.path.join(BOX, name)
            code = open(path, encoding="utf-8").read()
            os.remove(path)
            out = io.StringIO()
            try:
                with contextlib.redirect_stdout(out), bpy.context.temp_override(**view()):
                    exec(compile(code, name, "exec"), {"bpy": bpy, "V": view()})
            except Exception:
                out.write("\nERROR\n" + traceback.format_exc())
            open(path[:-3] + ".out", "w", encoding="utf-8").write(out.getvalue() or "ok")
    except Exception:
        traceback.print_exc()
    return 0.2
bpy.app.timers.register(tick, persistent=True)
