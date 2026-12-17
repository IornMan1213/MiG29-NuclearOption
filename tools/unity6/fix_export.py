"""fix_export.py <ExportedProject/Assets> : repairs an AssetRipper 2.0.0 export of game 0.35 before Blueprinter imports it.

- the .wav files come with their two length fields at 0, which Unity reads as an empty sound: filled in
- three terrain scenes lie outside the Scenes folder, and Unity does not pack scenes and assets in one bundle: removed
"""
import os, struct, sys

root, wavs, scenes = sys.argv[1], 0, 0
for d, _, files in os.walk(root):
    for f in files:
        p = os.path.join(d, f)
        if f.endswith(('.unity', '.unity.meta')) and os.path.relpath(p, root).split(os.sep)[0] != 'Scenes':
            os.remove(p); scenes += 1
        elif f.endswith('.wav'):
            b = bytearray(open(p, 'rb').read())
            if b[:4] != b'RIFF' or struct.unpack_from('<I', b, 4)[0]: continue
            k = 12
            while b[k:k + 4] != b'data': k += 8 + struct.unpack_from('<I', b, k + 4)[0]
            struct.pack_into('<I', b, 4, len(b) - 8); struct.pack_into('<I', b, k + 4, len(b) - k - 8)
            open(p, 'wb').write(b); wavs += 1
print(f'{wavs} wav headers repaired, {scenes} scene files removed')
