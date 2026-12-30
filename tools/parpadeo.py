"""Busca parpadeos en una ráfaga (`WL_RAFAGA`): zonas que en un cuadro se
apagan y al siguiente vuelven. Uso: python tools/parpadeo.py <carpeta>"""
import glob, sys
import numpy as np
from PIL import Image

names = sorted(glob.glob(sys.argv[1] + '/*.jpg'))
lum = [np.asarray(Image.open(n).convert('L'), dtype=np.float32) for n in names]
h, w = lum[0].shape
B = 8  # de a bloques, para que el pasto que se mece no cuente
blocks = [l[:h // B * B, :w // B * B].reshape(h // B, B, w // B, B).mean((1, 3)) for l in lum]
found = []
for i in range(1, len(blocks) - 1):
    a, b, c = blocks[i - 1], blocks[i], blocks[i + 1]
    for k, m in (('apaga', np.minimum(a, c) - b), ('prende', b - np.maximum(a, c))):
        hit = m > 14
        if hit.sum() >= 3:
            y, x = np.argwhere(hit).mean(0) * B
            found.append((int(hit.sum()), k, names[i][-7:-4], int(x), int(y), float(m.max())))
steps = [(float(np.abs(b - a).mean()), names[i + 1][-7:-4]) for i, (a, b) in enumerate(zip(blocks, blocks[1:]))]
print(len(names), 'cuadros;', len(found), 'con parpadeo; mayor cambio entre cuadros', max(steps))
for f in sorted(found, reverse=True)[:12]:
    print('  %d bloques se %s en %s cerca de (%d, %d), hasta %.0f' % f)
