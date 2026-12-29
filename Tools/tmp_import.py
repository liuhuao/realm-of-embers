"""Extract only the Unity-bundled TMP resources and SDF shaders used by the HUD."""
from pathlib import Path
import sys
import tarfile

root = Path(__file__).resolve().parents[1]
with tarfile.open(sys.argv[1]) as package:
    names={f.name for f in package}
    for entry in sorted(names):
        if not entry.endswith('/pathname'):
            continue
        path = Path(package.extractfile(entry).read().decode())
        if not path.is_relative_to('Assets/TextMesh Pro') or '..' in path.parts:
            raise ValueError(path)
        if 'Shaders' in path.parts and path.name not in ('Shaders','TMP_SDF.shader','TMP_SDF-Mobile.shader','TMPro.cginc','TMPro_Properties.cginc','TMPro_Mobile.cginc','SDFFunctions.hlsl'):
            continue
        if path.suffix == '.mat':
            continue
        src=entry.rsplit('/',1)[0]+'/asset'
        target=root/path
        target.parent.mkdir(parents=True,exist_ok=True)
        if src in names:
            target.write_bytes(package.extractfile(src).read())
        else:
            target.mkdir(exist_ok=True)
        Path(str(target)+'.meta').write_bytes(package.extractfile(src+'.meta').read())
