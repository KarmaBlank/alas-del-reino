"""El ícono de Worldloom, por fórmula: los hilos del telar de la pantalla de
carga (`LoomAnimation.cs`) entran por los lados y tejen un planeta.

    python tools/icono.py    ->  assets/icono.png e instalador/icono.ico
"""
import os
import numpy as np
from PIL import Image

AQUI = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")


def mezcla(a, b, t):
    return a + (np.asarray(b, float) - a) * t[..., None]


def suave(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def borroso(a, s):
    """Promedio gaussiano de `s` píxeles, por ejes."""
    k = np.exp(-0.5 * (np.arange(-3 * s, 3 * s + 1) / s) ** 2)
    for eje in (0, 1):
        a = np.apply_along_axis(lambda v: np.convolve(np.pad(v, 3 * s, "edge"), k / k.sum(), "valid"), eje, a)
    return a


def planeta():
    """Un mundo del juego visto de frente (`Pruebas.exe --icono`): cuánta
    tierra hay en cada parte y de qué color es, sin mezclarla con el mar."""
    filas = open(os.path.join(AQUI, "tools", "icono_planeta.txt")).read().split()
    a = np.array([list(bytes.fromhex(f)) for f in filas], float).reshape(256, 256, 4) / 255
    y, x = np.mgrid[0:256, 0:256]
    dentro = np.hypot(x - 127.5, y - 127.5) < 127
    tierra = a[..., 3] * dentro
    cuanta = borroso(tierra, 5) / np.maximum(borroso(dentro.astype(float), 5), 1e-6)
    peso = np.maximum(borroso(tierra, 5), 1e-6)
    color = np.stack([borroso(a[..., i] * tierra, 5) / peso for i in range(3)], -1)
    return cuanta, color


CUANTA, COLOR = planeta()


def onda(i, u):
    """`LoomAnimation.Y` de la pantalla de carga, en t = 0."""
    borde = 0.35 + 0.65 * np.sin(np.pi * np.clip(u, 0, 1)) ** 0.7
    return borde * np.sin(u * 2.1 * 2 * np.pi + i * 0.9)


def icono(lado, hilos, hebras):
    """`hilos`: cuántos cruzan el planeta. `hebras`: cuántas entran por los lados."""
    n = max(512, lado * 4) if lado < 512 else lado * 2
    y, x = np.mgrid[0:n, 0:n]
    x, y = (x + 0.5) / n * 2 - 1, 1 - (y + 0.5) / n * 2
    # Cielo de noche con el resplandor detrás del planeta.
    r = np.hypot(x, y)
    im = mezcla(np.full(x.shape + (3,), (0.05, 0.09, 0.17)), (0.09, 0.27, 0.34), suave(-1, 1, -y))
    im = mezcla(im, (0.45, 0.78, 0.74), 0.55 * np.exp(-((r - 0.55) / 0.26) ** 2))
    R, px = 0.70, 2 / lado
    # Las hebras de oro, con la onda de la pantalla de carga.
    ancho = max(0.030, 0.75 * px)
    for i in range(hebras):
        k = i - (hebras - 1) / 2
        abre = 0.35 + 0.65 * np.abs(x)
        c = k * 0.17 * abre + 0.10 * onda(i, (x + 1) / 2)
        d = np.abs(y - c)
        t = 1 - suave(ancho * 0.6, ancho * 1.3, d)
        im = mezcla(im, np.array((1.0, 0.80, 0.42)) * (0.78 + 0.22 * np.cos(i * 1.9)), t)
    # El planeta tejido: dos familias de hilos que pasan una sobre otra.
    z = np.sqrt(np.clip(1 - (r / R) ** 2, 0, 1))
    p = np.stack([x / R, y / R, z], -1)
    g = np.radians(24)
    a = p[..., 0] * np.cos(g) + p[..., 1] * np.sin(g)
    b = -p[..., 0] * np.sin(g) + p[..., 1] * np.cos(g)
    u, v = (np.arcsin(np.clip(w, -1, 1)) / np.pi * hilos + 64 for w in (a, b))
    fu, fv = u % 1 * 2 - 1, v % 1 * 2 - 1
    # Alto de cada hilo: redondo a lo ancho, y sube o baja por turnos. Se ve
    # el que queda arriba; donde no llega ninguno, el hueco del tejido.
    def hilo(ancho, u, v):
        redondo = np.sqrt(np.clip(1 - (ancho / 0.90) ** 2, 0, 1))
        return redondo, redondo * 0.55 + 0.62 * np.cos(np.pi * (v + np.floor(u))) * (redondo > 0)
    (ru, au), (rv, av) = hilo(fu, u, v + 0.5), hilo(fv, v, u + 1.5)
    arriba = au > av
    redondo, alto = np.where(arriba, ru, rv), np.where(arriba, au, av)
    # Las fibras, torcidas a lo largo del hilo.
    fibra = np.cos(np.pi * np.where(arriba, 5 * v + 1.6 * fu, 5 * u + 1.6 * fv))
    bulto = redondo * (0.72 + 0.28 * suave(-0.3, 0.9, alto)) * (1 + (0.09 if lado > 100 else 0) * fibra)
    # Cada hilo lleva su color a lo largo: se lee el tejido y no una cuadrícula.
    cu = np.where(arriba, np.floor(u) + 0.5, u)
    cv = np.where(arriba, v, np.floor(v) + 0.5)
    cu, cv = (cu - 64) / hilos * np.pi, (cv - 64) / hilos * np.pi
    q = np.stack([np.sin(cu), np.sin(cv), np.sqrt(np.clip(1 - np.sin(cu) ** 2 - np.sin(cv) ** 2, 0, 1))], -1)
    # El punto de la puntada vuelve a los ejes de la pantalla y toma el color
    # del mundo generado.
    qx, qy = q[..., 0] * np.cos(g) - q[..., 1] * np.sin(g), q[..., 0] * np.sin(g) + q[..., 1] * np.cos(g)
    j, i = (np.clip(((1 - w) / 2 * 256).astype(int), 0, 255) for w in (qy, -qx))
    hay = CUANTA[j, i]
    mar = mezcla(np.full(x.shape + (3,), (0.16, 0.56, 0.66)), (0.05, 0.30, 0.50), 1 - suave(0.05, 0.40, hay))
    tierra = COLOR[j, i]
    gris = tierra.mean(-1, keepdims=True)
    tierra = np.clip((gris + (tierra - gris) * 1.15) * 1.15, 0, 1)
    col = np.where((hay > 0.46)[..., None], tierra, mar)
    luz = np.clip(p @ (np.array((-0.45, 0.55, 0.70)) / np.linalg.norm((-0.45, 0.55, 0.70))), 0, 1)
    col = col * (0.30 + 0.95 * luz)[..., None] * (0.22 + 0.86 * bulto)[..., None]
    col = mezcla(col, (0.62, 0.95, 0.90), 0.6 * (1 - z) ** 3)
    im = np.where((r < R)[..., None], col, im)
    # La hebra del medio pasa por delante: la que está tejiendo.
    c = 0.10 * onda((hebras - 1) // 2, (x + 1) / 2)
    d = np.abs(y - c)
    im = im * (1 - 0.45 * (1 - suave(ancho, ancho * 3.2, d)) * (r < R))[..., None]
    im = mezcla(im, (1.0, 0.86, 0.50), 1 - suave(ancho * 0.8, ancho * 1.4, d))
    # Esquinas redondas.
    e = 0.42
    lejos = np.hypot(np.clip(np.abs(x) - (1 - e), 0, None), np.clip(np.abs(y) - (1 - e), 0, None))
    alfa = (lejos < e).astype(float)
    todo = np.concatenate([np.clip(im, 0, 1) * alfa[..., None], alfa[..., None]], -1)
    k = n // lado
    todo = todo[: k * lado, : k * lado].reshape(lado, k, lado, k, 4).mean((1, 3))
    todo[..., :3] /= np.maximum(todo[..., 3:], 1e-6)
    return Image.fromarray((np.clip(todo, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA")


if __name__ == "__main__":
    # Cuanto más chico, menos hilos y más gruesos: a 16 px también se lee.
    de = {16: (5, 1), 24: (6, 1), 32: (7, 3), 48: (9, 3), 64: (11, 3), 128: (17, 5), 256: (23, 5)}
    todos = {t: icono(t, *h) for t, h in de.items()}
    todos[256].save(os.path.join(AQUI, "assets", "icono.png"))
    todos[256].save(os.path.join(AQUI, "instalador", "icono.ico"), sizes=[(t, t) for t in de], append_images=[todos[t] for t in de if t < 256])
    if os.environ.get("MUESTRA"):
        hoja = Image.new("RGB", (900, 540), (40, 40, 44))
        hoja.paste(icono(512, 23, 5), (14, 14), icono(512, 23, 5))
        yy = 14
        for t in (256, 128, 64, 48, 32, 24, 16):
            hoja.paste(todos[t], (560, yy) if t > 64 else (720 + (0 if t > 40 else 70), yy), todos[t])
            yy += t + 8 if t > 64 else t + 4
            if t == 128: yy = 290
        hoja.save(os.environ["MUESTRA"])
