# Build queue item 7: weapon redesign with Pixal3D. Drives a local ComfyUI over its HTTP API.
#   python -I comfy_run.py ref  <Name> "<description>" [seed]   -> <gen>/ref/<Name>.png  (Z-Image Turbo, shared style sheet)
#   python -I comfy_run.py mesh <Name> [seed]                   -> <gen>/glb/<Name>.glb  (Pixal3D, from ref/<Name>.png)
# <gen> is C:\Users\Titan\Documents\Dungeon-weapons-gen (outside the repo: generated files are large). The server is
# started headless on 127.0.0.1:8199 with --input-directory <gen>\in and --output-directory <gen>\out.
# The Pixal3D graph is the stock template "3d_pixal3d_trellis2_image_to_model" (Pixal3D branch), converted to API form.
import json, os, sys, time, shutil, urllib.request, glob

GEN = r'C:\Users\Titan\Documents\Dungeon-weapons-gen'
URL = 'http://127.0.0.1:8199'
TEMPLATES = r'C:\Users\Titan\AppData\Local\Comfy-Desktop\ComfyUI-Installs\ComfyUI\ComfyUI\.venv\Lib\site-packages\comfyui_workflow_templates_json\templates'

# One style sheet for every weapon so the set matches itself and Kista: worn, practical, dark-fantasy iron and wood.
STYLE = ('exactly one single {d}, only one object, standing upright with its tip or head at the top, shown alone and complete from pommel to tip, lying flat in exact side view, orthographic product '
         'photograph, centred, the whole object fully inside the frame with margin on every side, plain flat light grey '
         'background, soft even studio light, no shadow, worn practical medieval dark-fantasy craftsmanship, '
         'hand-forged iron with dulled grey patina and small nicks, dark oiled wood and worn brown leather, '
         'no gold, no gems, no glow, no text, no hands, no stand, realistic materials, sharp focus, high detail')


# A shape the long style fights (curved blades): the item's own words first, then only the picture's set-up.
PLAIN = (', a single object alone, product photograph from the side, whole object in frame with margin, plain flat light grey '
         'background, soft even studio light, worn dark iron and leather, realistic, sharp focus, no text, no hands')


def call(path, body=None):
    req = urllib.request.Request(URL + path, data=json.dumps(body).encode() if body is not None else None,
                                 headers={'Content-Type': 'application/json'})
    with urllib.request.urlopen(req, timeout=60) as r:
        return json.loads(r.read() or b'{}')


def run(prompt, label):
    pid = call('/prompt', {'prompt': prompt, 'client_id': 'dungeon-weapons'})['prompt_id']
    t0 = time.time()
    while True:
        time.sleep(3)
        h = call('/history/' + pid)
        if pid in h:
            st = h[pid].get('status', {})
            if st.get('status_str') == 'error' or not st.get('completed', True):
                msgs = [m for m in st.get('messages', []) if m[0] == 'execution_error']
                raise SystemExit(f'{label}: ComfyUI error {json.dumps(msgs)[:1500]}')
            print(f'{label}: done in {time.time()-t0:.0f}s')
            return h[pid]['outputs']
        if time.time() - t0 > 3600:
            raise SystemExit(f'{label}: timed out')


def elongation(path):
    # The subject's shape in the picture: pixels unlike the corner background, then the ratio of its principal axes.
    # One weapon lying straight is long and thin; two crossed weapons or a fan of them come out near 1.
    import numpy as np
    from PIL import Image
    a = np.asarray(Image.open(path).convert('RGB')).astype(float)
    bg = np.median(np.concatenate([a[:8, :8].reshape(-1, 3), a[-8:, -8:].reshape(-1, 3),
                                   a[:8, -8:].reshape(-1, 3), a[-8:, :8].reshape(-1, 3)]), 0)
    m = np.linalg.norm(a - bg, axis=2) > 50
    ys, xs = np.nonzero(m)
    if len(xs) < 500:
        return 0.0
    ev = np.sort(np.linalg.eigvalsh(np.cov(np.stack([xs, ys], 1).astype(float).T)))
    return float(np.sqrt(ev[1] / max(ev[0], 1e-6)))


def ref(name, desc, seed=7, min_long=0.0):
    for s in range(int(seed), int(seed) + 6):
        dst = ref_once(name, desc, s)
        e = elongation(dst)
        print(f'REF {name} seed {s} elongation {e:.1f} (need {min_long})')
        if e >= float(min_long):
            return
    raise SystemExit(f'ref {name}: no seed gave a single long subject')


def ref_once(name, desc, seed):
    p = {
        '28': {'class_type': 'UNETLoader', 'inputs': {'unet_name': 'z_image_turbo_bf16.safetensors', 'weight_dtype': 'default'}},
        '30': {'class_type': 'CLIPLoader', 'inputs': {'clip_name': 'qwen_3_4b.safetensors', 'type': 'lumina2', 'device': 'default'}},
        '29': {'class_type': 'VAELoader', 'inputs': {'vae_name': 'ae.safetensors'}},
        '11': {'class_type': 'ModelSamplingAuraFlow', 'inputs': {'model': ['28', 0], 'shift': 3}},
        '27': {'class_type': 'CLIPTextEncode', 'inputs': {'clip': ['30', 0], 'text': (desc[1:] + PLAIN) if desc.startswith('!') else STYLE.format(d=desc)}},
        '33': {'class_type': 'ConditioningZeroOut', 'inputs': {'conditioning': ['27', 0]}},
        '13': {'class_type': 'EmptySD3LatentImage', 'inputs': {'width': 1024, 'height': 1024, 'batch_size': 1}},
        '3': {'class_type': 'KSampler', 'inputs': {'model': ['11', 0], 'seed': int(seed), 'steps': 8, 'cfg': 1,
                                                    'sampler_name': 'res_multistep', 'scheduler': 'simple',
                                                    'positive': ['27', 0], 'negative': ['33', 0],
                                                    'latent_image': ['13', 0], 'denoise': 1}},
        '8': {'class_type': 'VAEDecode', 'inputs': {'samples': ['3', 0], 'vae': ['29', 0]}},
        '9': {'class_type': 'SaveImage', 'inputs': {'images': ['8', 0], 'filename_prefix': f'ref/{name}'}},
    }
    out = run(p, f'ref {name}')
    img = out['9']['images'][0]
    src = os.path.join(GEN, 'out', img.get('subfolder', ''), img['filename'])
    os.makedirs(os.path.join(GEN, 'ref'), exist_ok=True)
    dst = os.path.join(GEN, 'ref', name + '.png')
    shutil.copy(src, dst)
    print('REF', dst)
    return dst
    return dst


WIDGET_TYPES = {'INT', 'FLOAT', 'STRING', 'BOOLEAN', 'COLOR', 'COMBO', 'COMFY_DYNAMICCOMBO_V3'}


def is_widget(spec):
    t = spec[0]
    return isinstance(t, list) or t in WIDGET_TYPES or (len(spec) > 1 and isinstance(spec[1], dict) and spec[1].get('socketless'))


def to_api(ui, info):
    links = {l[0]: l for l in ui['links']}
    api = {}
    for n in ui['nodes']:
        if n['type'] in ('Note', 'MarkdownNote') or n.get('mode', 0) in (2, 4):
            continue
        d = info[n['type']]
        order = d.get('input_order', {})
        names = order.get('required', []) + order.get('optional', [])
        specs = {**d['input'].get('required', {}), **d['input'].get('optional', {})}
        vals = list(n.get('widgets_values') or [])
        if isinstance(n.get('widgets_values'), dict):
            vals = []
        inputs = {}
        for nm in names:
            sp = specs[nm]
            if is_widget(sp) and vals:
                inputs[nm] = vals.pop(0)
                if len(sp) > 1 and isinstance(sp[1], dict) and sp[1].get('control_after_generate') and vals and vals[0] in ('fixed', 'randomize', 'increment', 'decrement'):
                    vals.pop(0)
        for i in n.get('inputs') or []:
            if i.get('link') is not None:
                l = links[i['link']]
                inputs[i['name']] = [str(l[1]), l[2]]
        api[str(n['id'])] = {'class_type': n['type'], 'inputs': inputs}
    return api


PRESETS = {  # the person's own saved workflows, in their order of preference
    'hq': 'Pixal3D - High Quality.json',     # upsample 1536, texture 4096, decimate 700k: the default
    'fast': 'Pixal3D - Fast Generation.json', # upsample 1024, texture 2048, decimate 180k: retries, small items
    'mv': 'Pixal3D - Multi-View.json',        # four views from mvsheet.py: when one picture can't carry the shape
}
USER_WF = r'C:\Users\Titan\AppData\Local\Comfy-Desktop\ComfyUI-Installs\ComfyUI\ComfyUI\user\default\workflows\Pixal3D'


def mesh(name, seed=56, preset='hq', **over):
    # over: per-item node settings, 'node.input=value' (e.g. 94.resolution=1536, 288.value=4096, 241.resolution=1024)
    info = call('/object_info')
    ui = json.load(open(os.path.join(USER_WF, PRESETS[preset]), encoding='utf-8'))
    api = to_api(ui, info)
    # Pixal3D branch (the template's switch False); feed our reference image; save the final textured mesh as GLB.
    if preset != 'mv':
        api['316']['inputs']['value'] = False
    os.makedirs(os.path.join(GEN, 'in'), exist_ok=True)
    if preset != 'mv':
        shutil.copy(os.path.join(GEN, 'ref', name + '.png'), os.path.join(GEN, 'in', name + '.png'))
        api['122']['inputs']['image'] = name + '.png'
    api['3']['inputs']['seed'] = int(seed)
    # RemeshMesh's sign_mode is a dynamic combo: its sub-inputs travel as "sign_mode.<name>" (template values).
    # Template values (QEF on fails on this ROCm build with an invalid kernel configuration).
    api['241']['inputs'] = {'mesh': api['241']['inputs']['mesh'], 'resolution': 768, 'sign_mode': 'solid',
                            'sign_mode.fill': 20.0, 'sign_mode.qef': False, 'band': 1.0, 'project_back': 0.0,
                            'fix_poles': False, 'smooth_iters': 20, 'drop_small_components': 0.01,
                            'precluster_max_verts': 20000000}
    for k in [k for k, v in api.items() if v['class_type'] in ('Save3DAdvanced', 'Preview3DAdvanced')]:
        del api[k]
    for k, v in over.items():
        node, inp = k.split('.', 1)
        try:
            api[node]['inputs'][inp] = json.loads(v)
        except ValueError:
            api[node]['inputs'][inp] = v
    if preset == 'mv':
        # Multi-View: a 2x2 turnaround sheet from mvsheet.py (front | left / back | right), square cells
        from PIL import Image
        sheet = os.path.join(GEN, 'mv', name + '.png')
        w, h = Image.open(sheet).size
        shutil.copy(sheet, os.path.join(GEN, 'in', 'mv_' + name + '.png'))
        api['364']['inputs']['image'] = 'mv_' + name + '.png'
        for node, (cx, cy) in {'338': (0, 0), '341': (1, 0), '342': (0, 1), '345': (1, 1)}.items():
            api[node]['inputs']['crop_region'] = {'x': cx * w // 2, 'y': cy * h // 2, 'width': w // 2, 'height': h // 2}
        for k in [k for k, v in api.items() if v['class_type'] == 'SaveImageAdvanced']:
            # the views pass through these saves; their format's sub-inputs travel as "format.<name>"
            api[k]['inputs'].update({'format': 'png', 'format.bit_depth': '8-bit', 'format.input_color_space': 'sRGB',
                                     'format.channels': 'auto', 'filename_prefix': f'mv/{name}_' + api[k]['inputs']['filename_prefix']})
    print(f'mesh {name}: preset {preset} seed {seed} overrides {over}')
    api['900'] = {'class_type': 'SaveGLB', 'inputs': {'mesh': ['260', 0], 'filename_prefix': f'glb/{name}'}}
    json.dump(api, open(os.path.join(GEN, 'last_api.json'), 'w'), indent=1)
    run(api, f'mesh {name}')
    files = sorted(glob.glob(os.path.join(GEN, 'out', 'glb', name + '*.glb')), key=os.path.getmtime)
    os.makedirs(os.path.join(GEN, 'glb'), exist_ok=True)
    dst = os.path.join(GEN, 'glb', name + '.glb')
    shutil.copy(files[-1], dst)
    print('GLB', dst)


if __name__ == '__main__':
    cmd = sys.argv[1]
    if cmd == 'ref':
        ref(sys.argv[2], sys.argv[3], *(sys.argv[4:6]))
    elif cmd == 'mesh':
        kw = dict(a.split('=', 1) for a in sys.argv[3:] if '=' in a and not a.startswith('preset='))
        pre = next((a.split('=', 1)[1] for a in sys.argv[3:] if a.startswith('preset=')), 'hq')
        pos = [a for a in sys.argv[3:] if '=' not in a]
        mesh(sys.argv[2], *(pos[:1]), preset=pre, **kw)





