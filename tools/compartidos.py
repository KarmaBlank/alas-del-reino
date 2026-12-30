"""Lista los datos fijos (`static`) que el código modifica y que todavía comparten
los hilos: candidatos a `por_hilo.txt`. `python tools/compartidos.py [Domain|Data…]`"""
import re, glob, sys
only = sys.argv[1:]
MUT = r'(?:Set\w*|Scale\w*|Add\w*|Sub\w*|Negate|Normalize|CopyFrom\w*|Fill\w*|Clear|Remove\w*|PutIfAbsent|Insert\w*|Sort|Apply\w*|Multiply|Cross\w*|Rotate\w*|Translate\w*|Invert\w*|Transform\w*|Floor|Reset|Write\w*)'
files = {f.replace('\\', '/'): open(f, encoding='utf-8').read() for r in ('src/Gen', 'src/Features', 'src/Core') for f in glob.glob(r + '/**/*.cs', recursive=True)}
lines = {}  # nombre -> renglones donde aparece, por archivo
wanted = set()
FIELD = re.compile(r'^\s*(\[System\.ThreadStatic\] )?(?:public|internal|private)? ?static (readonly )?(?!partial|class|void|implicit|explicit)((?:\([^()]*\)|[\w.<>\[\],? ]|\([^()]*\([^()]*\)[^()]*\))+?) (\w+)( = .*)?;\s*(?://.*)?$', re.M)
found = [(f, m) for f, t in files.items() for m in FIELD.finditer(t)]
wanted = {m[4] for _, m in found}
for f, t in files.items():
    for row in t.split('\n'):
        for w in set(re.findall(r'\w+', row)) & wanted: lines.setdefault(w, {}).setdefault(f, []).append(row)
out = {}
for f, m in found:
    if only and not any(f'/{o}/' in f for o in only): continue
    if True:
        if m[1] or m[4].endswith(('Own', 'Has')): continue
        n, ty = m[4], m[3]
        if 'Unmodifiable' in (m[5] or ''): continue
        value = re.match(r'(double|long|int|bool|string|float|\()', ty) is not None
        if value and m[2]: continue
        if m[2] and re.fullmatch(re.escape(ty) + r'', f.split('/')[-1][:-3]): continue
        if m[2] and re.match(r' = new\("', m[5] or ''): continue  # valores de un enum
        priv = n.startswith('_')
        why = set()
        for g, u in lines.get(n, {}).items():
            if priv and g != f: continue
            u = '\n'.join(r for r in u if not FIELD.match(r))
            q = r'(?<![\w.])' if g == f else r'\.'
            q = r'(?<!\w)'
            if re.search(q + n + r'(?:!|\.Storage|\.\w+)?\.' + MUT + r'\(', u): why.add('muta')
            if re.search(q + n + r'(?:\.Storage)?\[[^\]\n]+\] *(?:[-+*/|&^]?=(?!=)|\+\+|--)', u): why.add('casilla')
            if re.search(q + n + r' *(?:\?\?=|[-+*/|&^]?=(?!=|>)|\+\+|--)', u) and not m[2]: why.add('asigna')
            if re.search(r'(?:var|\w+(?:\[\])?) \w+ = (?:\w+\.)*' + n + ';', u) and not value: why.add('alias')
            if re.search(r'(?:@out|into|target|scratch): ' + r'(?:\w+\.)*' + n + r'\b', u): why.add('salida')
        if why == {'alias'} and not re.match(r'(Vector|Matrix|Quat|Dart|Aabb|\w+\[)', ty): continue
        if why: out.setdefault(re.sub(r'^src/', '', f)[:-3], []).append(f'{n}<{ty[:28]}>:{"/".join(sorted(why))}')
for f in sorted(out): print(f, '\n     ' + '\n     '.join(out[f]))
