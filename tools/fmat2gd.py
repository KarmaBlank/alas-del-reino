"""Pasa los materiales `.fmat` del juego a shaders de Godot (`.gdshader`).

    python tools/fmat2gd.py <carpeta .fmat> <salida>

La matemática queda igual, línea por línea. Lo que cambia es el envoltorio:

- Godot no deja variables globales que cambien, ni usar lo interpolado o
  `FRAGCOORD` dentro de una función propia. Todo eso viaja en una estructura
  (`Pix` en el píxel, `Vtx` en el vértice) que reciben las funciones que la
  necesitan.
- `Surface` corre en `fragment()`. `Light` y `Composite` corren en `light()`:
  ahí Godot entrega la sombra. La luz del sol arma el color final y las luces
  locales suman encima.
- Los parámetros del material llevan el prefijo `u_`.
"""
import os
import re
import sys

BLOCK = re.compile(r'\n(\w+) \{\n(.*?)\n\}', re.S)
TYPES = r'(?:float|int|bool|u?int|[iu]?vec[234]|mat[234])'


# Cuál de los vec4 propios de cada copia va entero (el resto, a media
# precisión): el que lleva el reloj de aparecer.
FULL_ROW = {'grass_tiles': 2}
# Los que además multiplican por el color de cada copia (`InstancePack.WriteTinted`).
CON_COLOR = {'grass_tiles'}


def strip_precision(s):
    return re.sub(r'\b(?:highp|mediump|lowp) ', '', s)


def match(s, i, a, b):
    """El índice justo después del cierre del `a` que está en s[i]."""
    n = 0
    while i < len(s):
        if s.startswith('//', i):
            i = s.find('\n', i)
            if i < 0:
                return len(s)
        elif s[i] == a:
            n += 1
        elif s[i] == b:
            n -= 1
            if n == 0:
                return i + 1
        i += 1
    raise ValueError('sin cierre')


def split_args(s):
    out, n, cur = [], 0, ''
    for ch in s:
        if ch in '([':
            n += 1
        elif ch in ')]':
            n -= 1
        if ch == ',' and n == 0:
            out.append(cur)
            cur = ''
        else:
            cur += ch
    return out + [cur]


def no_comments(s):
    return re.sub(r'//[^\n]*', '', s)


def outside_comments(s, f):
    """Aplica [f] al código y deja los comentarios como están."""
    parts = re.split(r'(//[^\n]*)', s)
    return ''.join(p if p.startswith('//') else f(p) for p in parts)


def float_literals(s):
    """`vec3(1, 0, 0)` → `vec3(1.0, 0.0, 0.0)`: Godot no mezcla enteros."""
    def fix(code):
        i = 0
        while True:
            m = re.compile(r'\bvec[234]\(').search(code, i)
            if not m:
                return code
            end = match(code, m.end() - 1, '(', ')')
            args = split_args(code[m.end():end - 1])
            args = [re.sub(r'^(\s*-?)(\d+)(\s*)$', r'\1\2.0\3', a) for a in args]
            code = code[:m.end()] + ','.join(args) + code[end - 1:]
            i = m.end()
    return outside_comments(s, fix)


def fields(text):
    out = []
    for m in re.finditer(r'\{([^{}]*)\}', no_comments(text)):
        d = {}
        for k in re.finditer(r'(\w+): (\[[^\]]*\]|"[^"]*"|[^,]+)', m.group(1)):
            d[k.group(1)] = k.group(2).strip()
        out.append(d)
    return out


def array(src, name):
    m = re.search(r'\n\s*' + name + r': \[(.*?)\n  \]', src, re.S)
    return fields(m.group(1)) if m else []


class Piece:
    """Un trozo del nivel de arriba: función, constante o variable."""

    def __init__(self, text, kind, name=None, ret=None, args=None, body=None):
        self.text, self.kind, self.name = text, kind, name
        self.ret, self.args, self.body = ret, args, body
        self.lead = ''


def pieces(code):
    out, i, lead = [], 0, ''
    while i < len(code):
        if code[i].isspace():
            lead += code[i]
            i += 1
        elif code.startswith('//', i):
            j = code.find('\n', i)
            j = len(code) if j < 0 else j
            lead += code[i:j]
            i = j
        else:
            m = re.compile(r'(\w+) (\w+)\s*\(').match(code, i)
            if m:
                a = match(code, m.end() - 1, '(', ')')
                b = code.index('{', a)
                e = match(code, b, '{', '}')
                p = Piece(code[i:e], 'fn', m.group(2), m.group(1),
                          code[m.end():a - 1], code[b + 1:e - 1])
            else:
                e = code.index(';', i) + 1
                t = code[i:e]
                m = re.match(r'(' + TYPES + r') (\w+)\s*(?:=\s*(.*))?;', t, re.S)
                if t.startswith('const'):
                    p = Piece(t, 'const')
                elif m:
                    p = Piece(t, 'var', m.group(2), m.group(1), body=m.group(3))
                else:
                    raise ValueError('no entiendo: ' + t[:80])
            p.lead, lead = lead, ''
            out.append(p)
            i = e
    return out


GETTERS = {
    'GetWorldPosition()': 'world_position',
    'GetWorldNormal()': 'world_normal',
    'GetVertexColor()': 'vertex_color',
    'GetScreenUv()': 'screen_uv',
    'GetFragmentViewDepth()': 'view_depth',
    'GetUV0()': 'uv',
    'GetUV1()': 'uv1',
    'GetViewDirection()': 'view_direction',
    'v_viewvector': 'view_vector',
    'gl_FragCoord': 'frag_coord',
    'gl_FrontFacing': 'front_facing',
    'frag_info.camera_position': 'camera_position',
}
# Las del motor que necesitan el contexto.
ENGINE_CTX = ('GetSceneDepth', 'GetSceneColor', 'ProjectWorldOffsetToScreenUv')
PIX_FIELDS = [
    ('vec3', 'world_position'), ('vec3', 'world_normal'),
    ('vec3', 'view_direction'), ('vec3', 'view_vector'), ('vec4', 'vertex_color'),
    ('vec4', 'frag_coord'), ('vec4', 'camera_position'),
    ('vec2', 'screen_uv'), ('vec2', 'uv'), ('vec2', 'uv1'),
    ('float', 'view_depth'), ('bool', 'front_facing'), ('bool', 'dead'),
]


def convert(path):
    src = strip_precision(open(path, encoding='utf-8').read().replace('\r\n', '\n'))
    name = os.path.basename(path)[:-5]
    head = src[:src.index('material {')].rstrip()
    info = src[src.index('material {'):src.index('\n}') + 2]

    def opt(k, d):
        m = re.search(r'\n\s*' + k + r': (\w+)', info)
        return m.group(1) if m else d

    params = array(info, 'parameters')
    varyings = [(v['type'], v['name']) for v in array(info, 'varyings')]
    attributes = [(v['type'], v['name']) for v in array(info, 'attributes')]
    inst = [(v['type'], v['name']) for v in array(info, 'instance_attributes')]
    engine = re.search(r'engine_inputs: \[([^\]]*)\]', info)
    engine = engine.group(1) if engine else ''
    lit = opt('shading_model', 'lit') == 'lit'
    blend = opt('blending', 'opaque')
    blocks = {m.group(1): m.group(2) for m in BLOCK.finditer(src)}
    vertex = pieces(blocks.get('vertex', ''))
    fragment = pieces(blocks['fragment'])

    # Las funciones con el mismo nombre en el vértice y en el píxel: una
    # sola si son iguales; si no, la del vértice cambia de nombre.
    def norm(p):
        return re.sub(r'\s+', '', no_comments(p.args + p.body))
    frag_fns = {p.name: p for p in fragment if p.kind == 'fn'}
    frag_text = {re.sub(r'\s+', '', no_comments(p.text)) for p in fragment}
    rename, shared = {}, set()
    for p in vertex:
        if p.kind == 'fn' and p.name in frag_fns:
            rename[p.name] = p.name + 'V'

    pix_vars = varyings + [(p.ret, p.name) for p in fragment if p.kind == 'var']
    vtx_vars = varyings + attributes + [(t, 'instance_' + n) for t, n in inst] \
        + [(p.ret, p.name) for p in vertex if p.kind == 'var']

    def common(code):
        def f(c):
            c = re.sub(r'\bmaterial_params\.(\w+)', r'u_\1', c)
            for s in samplers:
                c = re.sub(r'\b' + s + r'\b', 'u_' + s, c)
            c = c.replace('planar_reflection_info.view_projection', 'reflection_matrix')
            c = c.replace('planar_reflection_info.params', 'reflection_params')
            c = c.replace('fog.params0.y', 'wl_fog_params.w').replace('fog.params1.x', 'wl_fog_params.x')
            c = c.replace('fog.color', 'wl_fog_color')
            c = c.replace('frag_info.directional_light_color', 'wl_sun_light')
            c = re.sub(r'frag_info\.scene_inputs\.[xy]', '1.0', c)
            return c
        return float_literals(outside_comments(code, f))

    samplers = [p['name'] for p in params if p['type'].startswith('sampler')]

    def rewrite(ps, ctx, struct, names, getters, engine_fns, ren):
        """Pone el contexto [ctx] en las funciones que lo usan."""
        fns = [p for p in ps if p.kind == 'fn']
        word = {n: re.compile(r'(?<![\w.])' + n + r'\b') for n in names}

        def shadowed(p, n):
            """Si [p] declara su propio [n] (parámetro o local)."""
            return re.search(r'\b' + TYPES + r'\s+(?:[^;(){}]*,\s*)?' + n + r'\b\s*[=,;)\[]',
                             no_comments(p.args + ';' + p.body)) is not None

        def direct(p):
            t = no_comments(p.body)
            return any(g in t for g in getters) or \
                any(re.search(r'\b' + e + r'\(', t) for e in engine_fns) or \
                'discard' in t or \
                any(w.search(t) and not shadowed(p, n) for n, w in word.items())
        need = {p.name for p in fns if direct(p)}
        while True:
            more = {p.name for p in fns if p.name not in need and any(
                re.search(r'\b' + n + r'\(', no_comments(p.body)) for n in need)}
            if not more:
                break
            need |= more
        need |= {p.name for p in fns
                 if p.name in ('Vertex', 'Surface', 'Light', 'Composite')}
        out = []
        for p in ps:
            if p.kind == 'var':
                continue
            if p.kind == 'const':
                out.append(p.lead + common(p.text))
                continue

            def body(c):
                for g, to in getters.items():
                    c = c.replace(g, ctx + '.' + to)
                for n, w in word.items():
                    if not shadowed(p, n):
                        c = w.sub(ctx + '.' + n, c)
                for n in list(need) + list(engine_fns):
                    c = re.sub(r'\b' + n + r'\(\s*\)', n + '(' + ctx + ')', c)
                    c = re.sub(r'\b' + n + r'\((?!' + ctx + r'\))', n + '(' + ctx + ', ', c)
                c = re.sub(r'\bdiscard;', '{ ' + ctx + '.dead = true; return; }', c)
                for a, b in ren.items():
                    c = re.sub(r'\b' + a + r'\(', b + '(', c)
                return c
            args = p.args
            if p.name in need:
                args = f'inout {struct} {ctx}' + (', ' + args if args.strip() else '')
            fn = ren.get(p.name, p.name)
            out.append(p.lead + p.ret + ' ' + fn + '(' + args + ') {' +
                       common(outside_comments(p.body, body)) + '}')
        return dedent(''.join(out)), need

    vtx_code, _ = rewrite(vertex, 'vx', 'Vtx', [n for _, n in vtx_vars], {}, (), rename)
    pix_code, _ = rewrite(fragment, 'pix', 'Pix', [n for _, n in pix_vars],
                          GETTERS, ENGINE_CTX, {})

    # ── El archivo ──
    o = []
    o.append(head if head else '// ' + name)
    o.append('//\n// Sale de `%s.fmat` con `tools/fmat2gd.py`.' % name)
    o.append('shader_type spatial;')
    cull = {'none': 'cull_disabled', 'back': 'cull_back', 'front': 'cull_front'}[opt('culling', 'back')]
    modes = [cull, 'world_vertex_coords', 'fog_disabled', 'ambient_light_disabled',
             'specular_disabled' if lit else 'unshaded']
    transparent = blend != 'opaque'
    if transparent:
        modes.append('blend_add' if blend == 'additive' else 'blend_premul_alpha')
        modes.append('depth_draw_always' if opt('depth_write', 'false') == 'true' else 'depth_draw_never')
    if transparent or not lit:
        modes.append('shadows_disabled')
    o.append('render_mode ' + ', '.join(modes) + ';\n')
    o.append('#include "motor.gdshaderinc"')
    if lit:
        o.append('#include "motor_luz.gdshaderinc"')
    if 'scene_' in engine:
        o.append('#include "motor_escena.gdshaderinc"')
    o.append('')
    for p in params:
        t = p['type']
        if t.startswith('sampler'):
            hint = {'default_black': 'hint_default_black', 'default_white': 'hint_default_white'}.get(p.get('hint'), 'hint_default_black')
            o.append(f"uniform sampler2D u_{p['name']} : {hint}, filter_linear, repeat_disable;")
            continue
        d = p.get('default')
        val = ''
        if d is not None:
            if d.startswith('['):
                nums = [x.strip() for x in d[1:-1].split(',')]
                nums = [x if '.' in x or 'e' in x else x + '.0' for x in nums]
                if len(set(nums)) == 1:
                    nums = nums[:1]
                val = f" = {t}({', '.join(nums)})"
            else:
                if t == 'float' and re.fullmatch(r'-?\d+', d):
                    d += '.0'
                val = ' = ' + d
        o.append(f"uniform {t} u_{p['name']}{val};")
    if 'planar_reflection' in engine:
        o.append('\n// El reflejo plano: la escena espejada, y la matriz que la dibujó.')
        o.append('uniform sampler2D planar_reflection : hint_default_black, filter_linear, repeat_disable;')
        o.append('uniform mat4 reflection_matrix;')
        o.append('uniform vec4 reflection_params = vec4(0.0);')
        # El nombre del muestreador no cambia.
    if inst:
        o.append('\n// Los datos propios de cada copia: %d por copia (`InstancedMesh`).' % len(inst))
        o.append('// Uno va entero en COLOR; los otros dos, a media precisión, en')
        o.append('// INSTANCE_CUSTOM (`Copias.cs`).')
        o.append('// Entre qué distancias a la cámara se dibuja cada copia.')
        o.append('instance uniform vec2 instance_range = vec2(0.0, 1e9);')
        o.append('instance uniform vec3 instance_eye = vec3(0.0);')
    o.append('')
    base = [('vec3', 'v_position'), ('vec3', 'v_normal'), ('vec4', 'v_color'), ('vec2', 'v_uv'), ('vec2', 'v_uv1')]
    # Solo lo que el píxel usa.
    used = lambda n: re.search(r'\bpix\.' + n + r'\b', no_comments(pix_code)) is not None
    base = [b for b in base if b[1] not in ('v_color', 'v_uv', 'v_uv1') or used({'v_color': 'vertex_color'}.get(b[1], b[1][2:]))]
    has = {n for _, n in base}
    passed = [(t, n) for t, n in varyings if used(n)]
    o.append('// Lo que `vertex()` le pasa a `fragment()`.')
    o += pack(base + [(t, 'v_' + n) for t, n in passed], 'wl_v')
    frag_state = [(p.ret, p.name, p.body) for p in fragment if p.kind == 'var']
    # Si no entra todo (Godot deja 17 vec4), esto va a media precisión.
    floats = lambda vs: sum({'float': 1, 'vec2': 2, 'vec3': 3, 'vec4': 4}[v[0]] for v in vs)
    tight = lit and -(-floats(base + passed) // 4) + -(-(20 + floats(frag_state)) // 4) > 16
    if lit:
        o.append('\n// Lo que `fragment()` le pasa a `light()`.')
        middle = [('vec4', 'm_pack_a'), ('vec2', 'm_pack_b')] if tight else \
            [('vec3', 'm_emissive'), ('vec3', 'm_surface'), ('vec3', 'm_indirect_diffuse'), ('vec3', 'm_indirect_specular')]
        o += pack([('vec4', 'm_base_color'), ('vec3', 'm_normal'), ('float', 'm_side')] + middle +
                  [(t, 's_' + n) for t, n, _ in frag_state], 'wl_f')
    o.append('\n// ── Vértice ──\n')
    o.append('struct Vtx {')
    for t, n in vtx_vars or [('float', 'nothing')]:
        o.append(f'  {t} {n};')
    o.append('};\n')
    o.append(vtx_code.strip('\n'))
    o.append('\nvoid vertex() {')
    o.append('  Vtx vx;')
    for p in vertex:
        if p.kind == 'var':
            o.append(f'  vx.{p.name} = {common(p.body) if p.body else p.ret + "(0.0)"};')
    comp = 'xyzw'
    k = 0
    for t, n in attributes:
        w = 1 if t == 'float' else int(t[-1])
        o.append(f'  vx.{n} = CUSTOM0.{comp[k:k + w]};')
        k += w
    if inst:
        full = FULL_ROW.get(name, 0)
        half = [q for q in range(len(inst)) if q != full]
        for q, (t, n) in enumerate(inst):
            if q == full:
                o.append(f'  vx.instance_{n} = COLOR;')
                if name in CON_COLOR:
                    o.append(f'  vx.instance_{n}.xz = unpackHalf2x16(floatBitsToUint(COLOR.x));')
            else:
                a, b = ('x', 'y') if half.index(q) == 0 else ('z', 'w')
                o.append(f'  vx.instance_{n} = vec4(unpackHalf2x16(floatBitsToUint(INSTANCE_CUSTOM.{a})),')
                o.append(f'      unpackHalf2x16(floatBitsToUint(INSTANCE_CUSTOM.{b})));')
    o.append('  VertexInputs vertex = WlVertexInputs(VERTEX, NORMAL, UV, UV2, CUSTOM0, ' + ('CUSTOM1' if inst else 'CUSTOM1 * COLOR') + ',')
    o.append('      MODEL_MATRIX, CAMERA_POSITION_WORLD);')
    if name in CON_COLOR:
        o.append('  uint tinte = floatBitsToUint(COLOR.z);')
        o.append('  vec3 raiz = vec3(uvec3(tinte >> 20u, tinte >> 10u, tinte) & uvec3(1023u)) / 1023.0;')
        o.append('  vertex.color.rgb *= raiz * raiz;')
    if 'vertex.tangent' in src:
        # Números sueltos por vértice (`Geometry.Tangents`).
        o.append('  vertex.normal = CUSTOM2.xyz;')
        o.append('  vertex.tangent = CUSTOM3;')
    if any(p.name == 'Vertex' for p in vertex if p.kind == 'fn'):
        o.append('  Vertex(vx, vertex);')
    o.append('  VERTEX = vertex.world_position;')
    if inst:
        o.append('  float away = distance(MODEL_MATRIX[3].xyz, instance_eye);')
        o.append('  if (away < instance_range.x || away > instance_range.y) VERTEX = vec3(0.0 / 0.0);')
    o.append('  WL_POSITION')
    o.append('  NORMAL = vertex.world_normal;')
    o.append('  v_position = vertex.world_position;')
    o.append('  v_normal = vertex.world_normal;')
    for n, v in [('v_color', 'color'), ('v_uv', 'uv'), ('v_uv1', 'uv1')]:
        if n in has:
            o.append(f'  {n} = vertex.{v};')
    for t, n in passed:
        o.append(f'  v_{n} = vx.{n};')
    o.append('}\n\n// ── Píxel ──\n')
    o.append('struct Pix {')
    for t, n in PIX_FIELDS + ([('vec2', 'depth_zw')] if 'scene_' in engine else []):
        o.append(f'  {t} {n};')
    if 'scene_' in engine:
        o.append('  mat4 view_projection;')
    for t, n in pix_vars:
        o.append(f'  {t} {n};')
    o.append('};\n')
    if 'scene_' in engine:
        o.append('WL_SCENE_FUNCTIONS\n')
    o.append(pix_code.strip('\n'))

    def begin(stage):
        r = ['  Pix pix;',
             '  pix.world_position = v_position;',
             '  pix.front_facing = (FRONT_FACING == (determinant(mat3(MODEL_MATRIX)) < 0.0));' if stage == 'fragment' else '  pix.front_facing = true;',
             '  pix.dead = false;']
        if stage == 'fragment':
            r.append('  pix.world_normal = normalize(v_normal) * ((FRONT_FACING == (determinant(mat3(MODEL_MATRIX)) < 0.0)) ? 1.0 : -1.0);')
        else:
            r.append('  pix.world_normal = normalize(v_normal) * m_side;')
        r += [f'  pix.{v} = {n};' for n, v in [('v_color', 'vertex_color'), ('v_uv', 'uv'), ('v_uv1', 'uv1')] if n in has]
        r += ['  pix.frag_coord = FRAGCOORD;',
              '  pix.camera_position = vec4(CAMERA_POSITION_WORLD, 1.0);'
              if stage == 'fragment' else
              '  pix.camera_position = vec4((INV_VIEW_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz, 1.0);',
              '  pix.view_vector = pix.camera_position.xyz - v_position;',
              '  pix.view_direction = normalize(pix.view_vector);',
              '  pix.screen_uv = SCREEN_UV;',
              '  pix.view_depth = -(VIEW_MATRIX * vec4(v_position, 1.0)).z;']
        if 'scene_' in engine:
            r += ['  pix.depth_zw = vec2(INV_PROJECTION_MATRIX[2].w, INV_PROJECTION_MATRIX[3].w);',
                  '  pix.view_projection = PROJECTION_MATRIX * VIEW_MATRIX;']
        for t, n in passed:
            r.append(f'  pix.{n} = v_{n};')
        return r

    o.append('\nvoid fragment() {')
    o += begin('fragment')
    for t, n, b in frag_state:
        o.append(f'  pix.{n} = {common(b) if b else t + "(0.0)"};')
    o.append('  MaterialInputs material = InitMaterialInputs(pix.world_normal);')
    o.append('  Surface(pix, material);')
    if opt('alpha_to_coverage', 'false') == 'true':
        o.append('  if (material.base_color.a < 0.5) pix.dead = true;')
        o.append('  material.base_color.a = 1.0;')
    o.append('  if (pix.dead) discard;')
    if lit:
        o.append('  IndirectTerms ind = IndirectLight(material, pix.world_normal, pix.view_direction, WL_AO);')
        for a, b in [('m_base_color', 'material.base_color'), ('m_normal', 'material.normal'),
                     ('m_side', '(FRONT_FACING == (determinant(mat3(MODEL_MATRIX)) < 0.0)) ? 1.0 : -1.0'),
                     ('m_emissive', 'material.emissive'),
                     ('m_surface', 'vec3(material.roughness, material.metallic, material.specular)'),
                     ('m_indirect_diffuse', 'ind.diffuse'), ('m_indirect_specular', 'ind.specular')]:
            o.append(f'  {"vec3 " if tight and a in SMALL else ""}{a} = {b};')
        if tight:
            o.append('  m_pack_a = uintBitsToFloat(uvec4(packHalf2x16(m_emissive.xy), packHalf2x16(vec2(m_emissive.z, m_surface.x)),')
            o.append('      packHalf2x16(m_surface.yz), packHalf2x16(m_indirect_diffuse.xy)));')
            o.append('  m_pack_b = uintBitsToFloat(uvec2(packHalf2x16(vec2(m_indirect_diffuse.z, m_indirect_specular.x)),')
            o.append('      packHalf2x16(m_indirect_specular.yz)));')
        for t, n, _ in frag_state:
            o.append(f'  s_{n} = pix.{n};')
        o.append('  ALBEDO = vec3(1.0);')
        o.append('  NORMAL = normalize((VIEW_MATRIX * vec4(material.normal, 0.0)).xyz);')
        o.append('  WL_SHADOW_FROM(pix.world_normal)')
        o.append('  ROUGHNESS = 1.0;')
        o.append('  SPECULAR = 0.0;')
        if transparent:
            o.append('  ALPHA = material.base_color.a;')
    else:
        o.append('  float a = material.base_color.a;')
        o.append('  vec4 color = ApplyFog(vec4(material.base_color.rgb * a, a), v_position, pix.camera_position.xyz);')
        o.append('  ALBEDO = color.rgb;')
        if transparent:
            o.append('  ALPHA = %s;' % ('1.0' if blend == 'additive' else 'color.a'))
    o.append('}')

    if lit:
        has_light = 'Light' in frag_fns
        has_comp = 'Composite' in frag_fns
        o.append('\nvoid light() {')
        o += begin('light')
        for t, n, _ in frag_state:
            o.append(f'  pix.{n} = s_{n};')
        if tight:
            o.append('  vec4 pa = vec4(unpackHalf2x16(floatBitsToUint(m_pack_a.x)), unpackHalf2x16(floatBitsToUint(m_pack_a.y)));')
            o.append('  vec4 pb = vec4(unpackHalf2x16(floatBitsToUint(m_pack_a.z)), unpackHalf2x16(floatBitsToUint(m_pack_a.w)));')
            o.append('  vec4 pc = vec4(unpackHalf2x16(floatBitsToUint(m_pack_b.x)), unpackHalf2x16(floatBitsToUint(m_pack_b.y)));')
            o.append('  vec3 m_emissive = pa.xyz, m_surface = vec3(pa.w, pb.xy);')
            o.append('  vec3 m_indirect_diffuse = vec3(pb.zw, pc.x), m_indirect_specular = pc.yzw;')
        o.append('  MaterialInputs material = InitMaterialInputs(m_normal);')
        o.append('  material.base_color = m_base_color;')
        o.append('  material.emissive = m_emissive;')
        o.append('  material.roughness = m_surface.x;')
        o.append('  material.metallic = m_surface.y;')
        o.append('  material.specular = m_surface.z;')
        o.append('  LightContext light = WlLightContext(LIGHT_IS_DIRECTIONAL, LIGHT_COLOR, ATTENUATION,')
        o.append('      (INV_VIEW_MATRIX * vec4(LIGHT, 0.0)).xyz, m_normal, pix.view_direction, pix.world_normal);')
        call = 'Light(pix, material, light)' if has_light else 'AnalyticLight(material, light)'
        o.append(f'  LightTerms terms = {call};')
        o.append('  for (int i = 0; i < int(wl_lights_info.x); i++) {')
        o.append('    if (!WlLocalLight(i, v_position, m_normal, pix.view_direction, light)) continue;')
        o.append('    LightTerms local = %s;' % call)
        o.append('    terms.diffuse += local.diffuse;')
        o.append('    terms.specular += local.specular;')
        o.append('  }')
        o.append('  {')
        o.append('    LightingResult r;')
        o.append('    r.direct_diffuse = terms.diffuse;')
        o.append('    r.direct_specular = terms.specular;')
        o.append('    r.indirect_diffuse = m_indirect_diffuse;')
        o.append('    r.indirect_specular = m_indirect_specular;')
        o.append('    r.emissive = m_emissive;')
        o.append('    r.alpha = m_base_color.a;')
        o.append('    vec4 color = %s;' % ('Composite(pix, material, r)' if has_comp else 'DefaultComposite(r)'))
        o.append('    SPECULAR_LIGHT += ApplyFog(color, v_position, pix.camera_position.xyz).rgb;')
        o.append('  }')
        o.append('}')
    # Lo que necesita saber el juego (`FmatTable.cs`).
    defaults = []
    for p in params:
        d = p.get('default', '')
        nums = [] if p['type'].startswith('sampler') else re.findall(r'-?\d+\.?\d*(?:e-?\d+)?', d)
        defaults.append('["%s"] = [%s]' % (p['name'], ', '.join(x + 'f' for x in nums)))
    row = '        ["%s"] = new()\n        {\n            InstanceFloats = %d, FullRow = %d, Transparent = %s, Reflects = %s,\n            Defaults = new()\n            {\n%s\n            },\n        },' % (
        name, 4 * len(inst), FULL_ROW.get(name, 0), str(transparent).lower(),
        str('planar_reflection' in engine).lower(), '\n'.join('                ' + d + ',' for d in defaults))
    return '\n'.join(o) + '\n', row


SMALL = ('m_emissive', 'm_surface', 'm_indirect_diffuse', 'm_indirect_specular')


def pack(vars, slot):
    """Junta varias `varying` en vec4: Godot deja pocas por shader.

    Cada nombre queda como un `#define` a su pedazo."""
    size = {'float': 1, 'vec2': 2, 'vec3': 3, 'vec4': 4}
    free, at = [], {}
    for t, n in sorted(vars, key=lambda v: -size[v[0]]):
        w = size[t]
        k = next((i for i, f in enumerate(free) if f + w <= 4), None)
        if k is None:
            free.append(0)
            k = len(free) - 1
        at[n] = '%s%d.%s' % (slot, k, 'xyzw'[free[k]:free[k] + w])
        free[k] += w
    return ['varying vec4 %s%d;' % (slot, i) for i in range(len(free))] + \
        ['#define %s %s' % (n, at[n]) for _, n in vars]


def dedent(s):
    return '\n'.join(l[2:] if l.startswith('  ') else l for l in s.split('\n'))


if __name__ == '__main__':
    src, dst, table = sys.argv[1:4]
    os.makedirs(dst, exist_ok=True)
    rows = []
    for f in sorted(os.listdir(src)):
        if f.endswith('.fmat'):
            t, row = convert(os.path.join(src, f))
            rows.append(row)
            open(os.path.join(dst, f[:-5] + '.gdshader'), 'w', encoding='utf-8', newline='\n').write(t)
    open(table, 'w', encoding='utf-8', newline='\n').write(
        '// Sale de los materiales con `tools/fmat2gd.py`: no se edita a mano.\n'
        'namespace Worldloom.Motor;\n\npublic static class FmatTable\n{\n'
        '    public static readonly Dictionary<string, FmatInfo> All = new()\n    {\n'
        + '\n'.join(rows) + '\n    };\n}\n')
    print(len(rows), 'materiales')
