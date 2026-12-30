"""Da a cada hilo su copia de los datos de trabajo de `por_hilo.txt`, en lo ya traducido."""
import re

SAMPLER = {  # trabajos que en Dart recibían una copia del muestreador
    'Features/Resources/Data/SceneryTreeSource': '_buildPatch',
    'Features/Resources/Data/SmallNodeField': '_buildChunkJob',
    'Features/Vegetation/Data/LilyPadField': '_buildLilies',
}
missing = []
for row in open('tools/por_hilo.txt', encoding='utf-8'):
    row = row.split('#')[0].strip()
    if not row: continue
    path, names = row.split(':')
    p = f'src/Gen/{path}.cs'
    t = open(p, encoding='utf-8').read()
    names = names.split()
    if names == ['*']:
        names = re.findall(r'^    public static readonly [\w<>]+ (_\w+) = new', t, re.M)
    for n in names:
        m = re.search(rf'^    public static (?:readonly )?([^=;\n]+?) {n}( = [^\n]*)?;[ \t]*$', t, re.M)
        if not m:
            missing.append(f'{path} {n}: ' + ' '.join(re.findall(rf'^    public static.*\b{n}\b.*$', t, re.M)[:1])[:120])
            continue
        ty, init = m[1], m[2]
        if not init:
            new = f'    [System.ThreadStatic] public static {ty} {n};'
        else:
            new = (f'    [System.ThreadStatic] static {ty} {n}Own; [System.ThreadStatic] static bool {n}Has;\n'
                   f'    public static {ty} {n}\n    {{\n'
                   f'        get {{ if (!{n}Has) {{ {n}Own{init}; {n}Has = true; }} return {n}Own; }}\n'
                   f'        set {{ {n}Own = value; {n}Has = true; }}\n    }}')
        t = t[:m.start()] + new + t[m.end():]
    open(p, 'w', encoding='utf-8', newline='\n').write(t)
for path, fn in SAMPLER.items():
    p = f'src/Gen/{path}.cs'
    t = open(p, encoding='utf-8').read()
    t, k = re.subn(rf'(public static [^\n]* {fn}\([^\n]*\) job\)\n    \{{\n)', r'\1        job.Sampler = new TerrainSampler(job.Sampler.Config);\n', t)
    if not k: missing.append(f'{path} {fn}')
    open(p, 'w', encoding='utf-8', newline='\n').write(t)
print('por hilo:', 'todo' if not missing else 'faltan\n  ' + '\n  '.join(missing))
