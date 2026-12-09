"""Run with blender --background --python tools/blender/batch_build_assets.py [-- asset_id]."""
import sys, json
from pathlib import Path
root=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(Path(__file__).resolve().parent))
from render_spritesheet import render
assets=json.loads((root/'Assets/StreamingAssets/Data/AssetManifest.json').read_text(encoding='utf8'))['assets']
selected=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
for asset in assets:
    if asset['frameSize'] and (not selected or asset['id'] in selected):
        print('Rendering '+asset['id'],flush=True)
        render(asset,root)
