# Build queue item 5: Hollowdeep hard-surface props remade with Pixal3D. Drives a local ComfyUI over its HTTP API.
# Adapted from Art/Weapons/comfy_run.py (queue item 7's runner, same graph conversion and ROCm work-arounds).
#   python -I comfy_run.py ref  <Name> "<description>" [seed]   -> <gen>/ref/<Name>.png  (Z-Image Turbo, the Hollowdeep style sheet)
#   python -I comfy_run.py mesh <Name> [seed] [preset=hq|fast] [node.input=value ...] -> <gen>/glb/<Name>.glb (Pixal3D)
# <gen> is C:\Users\Titan\Documents\Dungeon-hollowdeep-gen (outside the repo: generated files are large). The server is
# started headless on 127.0.0.1:8198 with --input-directory <gen>\in and --output-directory <gen>\out.
# The person's own saved workflows are used, High Quality by default, Fast Generation for retries (their order of
# preference: High Quality, Fast, Multi-View); node settings are tuned per item with node.input=value.
import json, os, sys, time, shutil, urllib.request, glob

GEN = r'C:\Users\Titan\Documents\Dungeon-hollowdeep-gen'
URL = os.environ.get('HD_COMFY', 'http://127.0.0.1:8198')
TEMPLATES = r'C:\Users\Titan\AppData\Local\Comfy-Desktop\ComfyUI-Installs\ComfyUI\ComfyUI\.venv\Lib\site-packages\comfyui_workflow_templates_json\templates'

# One style sheet for every Hollowdeep prop so they match each other and the kit: an old, worked-out mine, iron and
# timber, soot and rust, the same three-quarter view and light every time.
STYLE = ('a single {d}, shown alone and complete, three-quarter view from the front left and slightly above, the whole '
         'object fully inside the frame with margin on every side, centred, plain flat light grey background, soft even '
         'studio light, no shadow, game asset concept render, worn practical medieval mining equipment, rough-sawn '
         'dark timber, hand-forged black iron with rust and soot, dull copper fittings, sturdy simple shapes, '
         'no people, no text, no ground, no other objects, realistic materials, sharp focus, high detail')


def call(path, body=None):
    req = urllib.request.Request(URL + path, data=json.dumps(body).encode() if body is not None else None,
                                 headers={'Content-Type': 'application/json'})
    with urllib.request.urlopen(req, timeout=60) as r:
        return json.loads(r.read() or b'{}')


def run(prompt, label):
    pid = call('/prompt', {'prompt': prompt, 'client_id': 'dungeon-hollowdeep'})['prompt_id']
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


def ref(name, desc, seed=7):
    p = {
        '28': {'class_type': 'UNETLoader', 'inputs': {'unet_name': 'z_image_turbo_bf16.safetensors', 'weight_dtype': 'default'}},
        '30': {'class_type': 'CLIPLoader', 'inputs': {'clip_name': 'qwen_3_4b.safetensors', 'type': 'lumina2', 'device': 'default'}},
        '29': {'class_type': 'VAELoader', 'inputs': {'vae_name': 'ae.safetensors'}},
        '11': {'class_type': 'ModelSamplingAuraFlow', 'inputs': {'model': ['28', 0], 'shift': 3}},
        '27': {'class_type': 'CLIPTextEncode', 'inputs': {'clip': ['30', 0], 'text': STYLE.format(d=desc)}},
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
}
USER_WF = r'C:\Users\Titan\AppData\Local\Comfy-Desktop\ComfyUI-Installs\ComfyUI\ComfyUI\user\default\workflows\Pixal3D'


def mesh(name, seed=56, preset='hq', **over):
    # over: per-item node settings, 'node.input=value' (e.g. 94.resolution=1536, 288.value=4096, 241.resolution=1024)
    info = call('/object_info')
    ui = json.load(open(os.path.join(USER_WF, PRESETS[preset]), encoding='utf-8'))
    api = to_api(ui, info)
    # Pixal3D branch (the template's switch False); feed our reference image; save the final textured mesh as GLB.
    api['316']['inputs']['value'] = False
    os.makedirs(os.path.join(GEN, 'in'), exist_ok=True)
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
        ref(sys.argv[2], sys.argv[3], *(sys.argv[4:5]))
    elif cmd == 'mesh':
        kw = dict(a.split('=', 1) for a in sys.argv[3:] if '=' in a and not a.startswith('preset='))
        pre = next((a.split('=', 1)[1] for a in sys.argv[3:] if a.startswith('preset=')), 'hq')
        pos = [a for a in sys.argv[3:] if '=' not in a]
        mesh(sys.argv[2], *(pos[:1]), preset=pre, **kw)




