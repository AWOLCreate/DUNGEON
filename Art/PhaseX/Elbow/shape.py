import json,os
BONES=json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'bind_bones.json')))   # the original bind, elbow at 42% of the arm
