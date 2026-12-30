"""Pasa los nombres de archivos Dart de los .md a los de C#. Se corre una vez por spec copiado."""
import re, sys, pathlib
flutter = pathlib.Path('../wl-obra')
def pas(s): return ''.join(p[:1].upper() + p[1:] for p in s.split('_'))
names = {f.name for d in ('lib', 'test') for f in (flutter / d).rglob('*.dart')}
n = 0
def path(m):
    root = {'lib': 'src', 'test': 'pruebas'}[m[1]]
    return root + '/' + '/'.join(pas(p) for p in m[2].split('/')) if m[2] else root + '/'
for f in [f for a in sys.argv[1:] for f in (pathlib.Path(a).rglob('*.md') if pathlib.Path(a).is_dir() else [pathlib.Path(a)])]:
    t = f.read_text(encoding='utf-8'); o = t
    t = re.sub(r'\b([a-z0-9_]+)\.dart\b', lambda m: pas(m[1]) + '.cs' if m[0] in names else m[0], t)
    t = re.sub(r'(?<![\w/])(lib|test)/((?:[a-z_0-9]+/)*(?:\w+\.cs)?)', path, t)
    t = re.sub(r'(?<![\w/])features/((?:[a-z_0-9]+/)*(?:\w+\.cs)?)', lambda m: 'src/Features/' + '/'.join(pas(p) for p in m[1].split('/')), t)
    t = re.sub(r'\b([a-z0-9_]+)\.fmat\b', r'\1.gdshader', t)
    if t != o: f.write_bytes(t.encode('utf-8')); n += 1
print(n, 'documentos con nombres nuevos')
