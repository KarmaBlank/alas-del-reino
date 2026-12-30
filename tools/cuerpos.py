"""Dibuja los cuerpos que deja `WL_CUERPOS` (`criaturas.md` §4.6.1), sin abrir el juego.
Uso: python tools/cuerpos.py carpeta salida.png [vista en grados]. Una fila por animal: quieto, al paso y corriendo."""
import sys, glob, os, numpy as np
from PIL import Image
d, out = sys.argv[1], sys.argv[2]
yaw = np.radians(float(sys.argv[3]) if len(sys.argv) > 3 else 62)
W, H = [int(v) for v in os.environ.get("WL_CELDA", "420x330").split("x")]
sun = np.array([0.45, 0.75, 0.48]); sun /= np.linalg.norm(sun)
rows = []
ZOOM = float(os.environ.get("WL_CABEZA", "0"))   # solo esa parte del largo, desde el hocico
for f in sorted(glob.glob(d + '/*.txt'), key=os.path.getmtime):
    a = np.loadtxt(f, skiprows=1)
    cells = []
    size = None
    for pose in range(3):
        t = a[a[:, 0] == pose][:, 1:]
        p, n, c = t[:, :3].copy(), t[:, 3:6], t[:, 6:9]
        if ZOOM:
            top = p[:, 2] > p[:, 2].max() - ZOOM * np.ptp(p[:, 2]); keep = np.repeat(top.reshape(-1, 3).all(1), 3); p, n, c = p[keep], n[keep], c[keep]
        mid = (p.min(0) + p.max(0)) / 2
        p -= mid
        R = np.array([[np.cos(yaw), 0, -np.sin(yaw)], [0, 1, 0], [np.sin(yaw), 0, np.cos(yaw)]])
        tilt = 0.18; T = np.array([[1, 0, 0], [0, np.cos(tilt), -np.sin(tilt)], [0, np.sin(tilt), np.cos(tilt)]])
        q = p @ (T @ R).T
        if size is None: size = max(np.ptp(q[:, 0]) / W, np.ptp(q[:, 1]) / H) * 1.25
        n = n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
        lit = np.clip(n @ sun, 0, 1)[:, None]
        sky = (n[:, 1:2] * 0.5 + 0.5)
        col = c * (lit * np.array([1.5, 1.4, 1.2]) + sky * np.array([0.35, 0.45, 0.6]) + 0.18)
        img = np.tile(np.array([0.42, 0.58, 0.3]), (H, W, 1)); z = np.full((H, W), -1e9)
        x = q[:, 0] / size + W / 2; y = H / 2 - q[:, 1] / size
        for i in range(0, len(q), 3):
            X, Y, Z, C = x[i:i+3], y[i:i+3], q[i:i+3, 2], col[i:i+3]
            det = (X[1]-X[0])*(Y[2]-Y[0]) - (X[2]-X[0])*(Y[1]-Y[0])
            if det >= 0: continue   # de espaldas
            x0, x1 = max(int(X.min()), 0), min(int(X.max()) + 2, W); y0, y1 = max(int(Y.min()), 0), min(int(Y.max()) + 2, H)
            if x0 >= x1 or y0 >= y1: continue
            gx, gy = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5)
            b = ((gx-X[0])*(Y[2]-Y[0]) - (X[2]-X[0])*(gy-Y[0])) / det; g = ((X[1]-X[0])*(gy-Y[0]) - (gx-X[0])*(Y[1]-Y[0])) / det
            a_ = 1 - b - g; ok = (a_ >= 0) & (b >= 0) & (g >= 0)
            zz = a_*Z[0] + b*Z[1] + g*Z[2]; ok &= zz > z[y0:y1, x0:x1]
            z[y0:y1, x0:x1][ok] = zz[ok]
            img[y0:y1, x0:x1][ok] = (a_[..., None]*C[0] + b[..., None]*C[1] + g[..., None]*C[2])[ok]
        cells.append(img)
    rows.append(np.hstack(cells))
if len(rows) > 5:   # en dos columnas
    if len(rows) % 2: rows.append(np.zeros_like(rows[0]))
    h = len(rows) // 2; rows = [np.hstack([rows[i], rows[i + h]]) for i in range(h)]
im = np.vstack(rows); im = im / (1 + im * 0.25)
Image.fromarray((np.clip(im, 0, 1) ** (1 / 1.5) * 255).astype(np.uint8)).save(out)
