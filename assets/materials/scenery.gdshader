// Piedras, árboles y arbustos instanciados de la escenografía v2
// (`docs/specs/scenery_v2.md`).
//
// Es la luz de `terrain.fmat` (cel shading, acuarela, sombras de nubes,
// piedra pintada) para mallas instanciadas, más:
// - el **fundido** de cada instancia (§4): nivel de detalle por distancia
//   y entrada de los parches nuevos, con el dithering de `lod_fade.glsl`
//   del motor. La cuenta es la de `scenery_fade.dart` (la prueban sus
//   tests); si cambia una, cambia la otra;
// - el tono de cada piedra y su **musgo** arriba, según la normal;
// - las **hojas** (marca 0,9) con manchas de follaje, y el **viento**:
//   la planta se mece más cuanto más alto está el vértice.
//
// Atributos de instancia (`scenery_records.dart`):
// - fade: x nacimiento (reloj `clock`), y–z inicio y fin del fundido de
//   salida, w nivel (0 cerca, 1 simple, 2 sombra: el sustituto que solo
//   se dibuja en el mapa de sombras, §14);
// - look: rgb tono, a cuánto musgo;
// - moss: rgb color del musgo, w cuánto lo mece el viento (0 piedras).
//
// Sale de `scenery.fmat` con `tools/fmat2gd.py`.
shader_type spatial;
render_mode cull_back, world_vertex_coords, fog_disabled, ambient_light_disabled, specular_disabled;

#include "motor.gdshaderinc"
#include "viento.gdshaderinc"
#include "motor_luz.gdshaderinc"

uniform float u_cel = 1.0;
uniform float u_cel_soft = 0.04;
uniform float u_cel_mid = 0.7;
uniform float u_cel_gain = 0.8;
uniform vec3 u_cel_shadow = vec3(0.72, 0.8, 1.05);
uniform float u_cel_rim = 0.5;
uniform float u_cel_flat = 0.6;
uniform vec4 u_cel_wc = vec4(0.6, 0.6, 0.5, 0.5);
uniform vec3 u_camera = vec3(0.0);
uniform float u_facet = 1.0;
uniform vec3 u_pattern_origin = vec3(0.0);
uniform vec3 u_sun_dir = vec3(0.0, 1.0, 0.0);
uniform vec3 u_fill_color = vec3(0.35, 0.45, 0.75);
uniform vec3 u_rim_color = vec3(0.8, 0.85, 0.95);
uniform vec3 u_bounce_color = vec3(0.3, 0.32, 0.16);
uniform float u_time = 0.0;
uniform vec4 u_cloud_shell = vec4(12550.0, 12670.0, 12500.0, 0.45);
uniform float u_cloud_scale = 220.0;
uniform vec3 u_cloud_wind = vec3(3.2, 0.0, 1.1);
uniform vec3 u_cloud_seed = vec3(0.0);
uniform vec4 u_titan_ground = vec4(0.0, 1.0, 0.0, 0.0);
uniform vec4 u_titan_ground_axis = vec4(0.0, 0.0, 1.0, 0.0);
uniform float u_clock = 0.0;
uniform vec2 u_lod_band = vec2(24.0, 30.0);
uniform float u_out_scale = 1.0;
uniform vec2 u_leaf_band = vec2(10.0, 18.0);
uniform vec4 u_gust_axis = vec4(1.0, 0.0, 0.0, 0.125);
uniform vec4 u_gust_side = vec4(0.0, 0.0, 1.0, 0.3);
uniform vec4 u_gust_origin = vec4(0.0, 0.0, 0.0, 260.0);
uniform vec4 u_gust_phase = vec4(-1.0);
uniform vec4 u_gust_inv_length = vec4(0.0);
uniform vec4 u_gust_peak = vec4(0.0);
uniform vec4 u_gust_offset = vec4(0.0);
uniform vec4 u_gust_half_width = vec4(1.0);
uniform vec4 u_wave_axis = vec4(1.0, 0.0, 0.0, 0.45);
uniform vec4 u_wave_side = vec4(0.0, 0.0, 1.0, 0.0);
uniform vec4 u_wave_phase = vec4(0.0);
uniform sampler2D u_clump_atlas : hint_default_white, filter_linear, repeat_disable;
uniform float u_debug_normals = 0.0;
uniform float u_toon_bands = 0.0;
uniform float u_leaf_glow = 1.0;
uniform vec4 u_jolt_at = vec4(0.0);
uniform vec4 u_jolt_dir = vec4(0.0);

// Los datos propios de cada copia: 3 por copia (`InstancedMesh`).
// Uno va entero en COLOR; los otros dos, a media precisión, en
// INSTANCE_CUSTOM (`Copias.cs`).
// Entre qué distancias a la cámara se dibuja cada copia.
instance uniform vec2 instance_range = vec2(0.0, 1e9);
instance uniform vec3 instance_eye = vec3(0.0);

// Lo que `vertex()` le pasa a `fragment()`.
varying vec4 wl_v0;
varying vec4 wl_v1;
varying vec4 wl_v2;
varying vec4 wl_v3;
varying vec4 wl_v4;
varying vec4 wl_v5;
varying vec4 wl_v6;
varying vec4 wl_v7;
varying vec4 wl_v8;
#define v_position wl_v3.xyz
#define v_normal wl_v4.xyz
#define v_color wl_v0.xyzw
#define v_relative_position wl_v5.xyz
#define v_pattern_position wl_v6.xyz
#define v_coverage wl_v3.w
#define v_rock_look wl_v1.xyzw
#define v_rock_moss wl_v2.xyzw
#define v_leaf_uv wl_v8.xy
#define v_card_n wl_v7.xyz
#define v_base_h wl_v4.w

// Lo que `fragment()` le pasa a `light()`.
varying vec4 wl_f0;
varying vec4 wl_f1;
varying vec4 wl_f2;
varying vec4 wl_f3;
varying vec4 wl_f4;
varying vec4 wl_f5;
varying vec4 wl_f6;
varying vec4 wl_f7;
#define m_base_color wl_f0.xyzw
#define m_normal wl_f1.xyz
#define m_side wl_f1.w
#define m_emissive wl_f2.xyz
#define m_surface wl_f3.xyz
#define m_indirect_diffuse wl_f4.xyz
#define m_indirect_specular wl_f5.xyz
#define s_g_leaf wl_f2.w
#define s_g_card wl_f3.w
#define s_g_through wl_f4.w
#define s_g_frond wl_f5.w
#define s_g_bark wl_f6.x
#define s_g_facing wl_f6.y
#define s_g_back wl_f6.z
#define s_g_rock wl_f6.w
#define s_g_wood wl_f7.x
#define s_g_shade wl_f7.y
#define s_g_ndl wl_f7.z
#define s_wc_breath wl_f7.w

// ── Vértice ──

struct Vtx {
  vec3 relative_position;
  vec3 pattern_position;
  float coverage;
  vec4 rock_look;
  vec4 rock_moss;
  vec2 leaf_uv;
  vec3 card_n;
  float base_h;
  vec4 instance_fade;
  vec4 instance_look;
  vec4 instance_moss;
};

float Ramp(float x, float a, float b) {
  return clamp((x - a) / (b - a), 0.0, 1.0);
}

// Ráfaga en wp (`clima.md` §11.3; la misma cuenta que
// `WindField.gustAt`, con los frentes de `WindUniforms`).
float GustLane(float side, float offset, float hw) {
  float period = u_gust_origin.w;
  float x = side / period + offset;
  float d = abs(x - floor(x + 0.5)) * period;
  return 1.0 - smoothstep(hw * 0.55, hw, d);
}

float GustOne(float along, float side, float a, float il, float pk,
              float offset, float hw) {
  if (pk <= 0.0) return 0.0;
  float ph = a - along * u_gust_axis.w * il;
  if (ph <= 0.0 || ph >= 1.0) return 0.0;
  float s = sin(3.14159265 * ph);
  return pk * s * s * GustLane(side, offset, hw);
}

float GustAt(vec3 wp) {
  vec3 rel = wp - u_gust_origin.xyz;
  float along = dot(rel, u_gust_axis.xyz);
  float side = dot(rel, u_gust_side.xyz);
  vec4 a = u_gust_phase;
  vec4 il = u_gust_inv_length;
  vec4 pk = u_gust_peak;
  vec4 of = u_gust_offset;
  vec4 hw = u_gust_half_width;
  float g = GustOne(along, side, a.x, il.x, pk.x, of.x, hw.x);
  g = max(g, GustOne(along, side, a.y, il.y, pk.y, of.y, hw.y));
  g = max(g, GustOne(along, side, a.z, il.z, pk.z, of.z, hw.z));
  g = max(g, GustOne(along, side, a.w, il.w, pk.w, of.w, hw.w));
  return g;
}


// La mancha de viento que pasa por [wp] (`clima.md` §11.8). 0..1.
float BreezeWave(vec3 wp) {
  vec3 rel = wp - u_gust_origin.xyz;
  return WindPatch(dot(rel, u_wave_axis.xyz), dot(rel, u_wave_side.xyz), u_wave_phase.xy);
}

void Vertex(inout Vtx vx, inout VertexInputs vertex) {
  vec4 f = vx.instance_fade;
  float k = f.z <= 100.0 ? 1.0
      : f.z <= 300.0 ? u_out_scale
                     : min(u_out_scale, 1.0);
  f.yz *= k;
  vec3 origin = vertex.model_transform[3].xyz;
  float d = distance(origin, u_camera);
  float w = 1.0 - Ramp(d, u_lod_band.x, u_lod_band.y);
  float c;
  if (f.w < 0.5) {
    c = w;
  } else if (f.w > 1.5) {
    // Sustituto de sombra: entero de cerca, se va con el nivel simple.
    c = 1.0 - Ramp(d, f.y, f.z);
  } else if (w > 0.0) {
    c = -(1.0 - w);
  } else {
    c = 1.0 - Ramp(d, f.y, f.z);
  }
  c *= Ramp(u_clock - f.x, 0.0, 0.5);
  // Roble (§3.9): de cerca las hojas sueltas (marca 0,83), más lejos las
  // matas (0,85), con trama complementaria. Lo que llega a 0 se colapsa
  // abajo (no pinta). Las hojas solo con el LOD0 entero.
  float mark = vertex.color.a;
  if (mark > 0.8 && mark < 0.875) {
    float wl = 1.0 - Ramp(d, u_leaf_band.x, u_leaf_band.y);
    // De cerca las matas se quedan y las hojas sueltas se suman encima
    // con un fundido largo (§3.13): cambiarlas por las hojas se notaba
    // de golpe y dejaba la copa más rala (el dueño, 2026-12-17).
    if (mark < 0.84) {
      c = c >= 0.999 ? wl : 0.0;
    }
  }
  // Las plantas cambian de detalle pieza por pieza, sin trama de píxeles
  // (`vegetacion_matematica.md` §3.19): cada ramito tiene su turno (su fase,
  // la misma en los dos niveles); la madera, a la mitad. Antes de irse, el
  // nivel simple espera entero a que el impostor esté puesto.
  float shown = c;
  bool piece = abs(mark - 0.92) < 0.004;
  if (f.w < 1.05 && vx.instance_moss.w > 0.0 && abs(c) < 1.0 && (piece || u_lod_band.y > 0.0)) {
    float turn = piece ? 0.02 + 0.96 * fract(vertex.uv.x * 7.31) : 0.5;
    float part = f.w > 0.5 && c > 0.0 && u_lod_band.y > 0.0 ? min(c * 2.0, 1.0) : c;
    shown = (part >= 0.0 ? turn < part : turn >= 1.0 + part) ? 1.0 : 0.0;
  }
  vx.coverage = shown;
  vx.rock_look = vx.instance_look;
  vx.rock_moss = vx.instance_moss;
  vx.leaf_uv = vertex.uv;
  vx.card_n = vec3(0.0);
  vx.base_h = max(vertex.position.y, 0.0) * length(vertex.model_transform[1].xyz);
  // Una aldea lejana en una sola malla (nivel 1,25; `rendimiento.md`
  // §10.8): la altura sobre el pie de cada casa viene horneada en la UV.
  if (f.w > 1.1 && f.w < 1.4) vx.base_h = vertex.uv.x;
  if (vertex.color.a > 0.845 && vertex.color.a < 0.875) {
    // Mata del roble que mira a la cámara (`vegetacion_matematica.md`
    // §3.10): la posición es su centro; la UV entera, el ancho (×16) y
    // el giro propio (64 pasos en ±0,45); la fraccionaria, el atlas
    // (4 × 4 casillas). En el sustituto de sombra (f.w > 1,5) mira al
    // sol: la sombra no cambia al girar la cámara. Lo mismo en Dart:
    // `expandBillboards` (impostor y render aislado).
    vec2 q = floor(vertex.uv);
    vx.leaf_uv = vertex.uv - q;
    float bw = q.x / 16.0;
    float roll = (q.y / 63.0 * 2.0 - 1.0) * 0.45;
    vec2 tuv = fract(vx.leaf_uv * 4.0);
    vec3 center = vertex.world_position;
    vec3 up_t = normalize(vertex.model_transform[1].xyz);
    vec3 to_v = f.w > 1.5 ? normalize(u_sun_dir)
                          : normalize(u_camera - center);
    vec3 right = cross(up_t, to_v);
    if (dot(right, right) < 1e-8) right = cross(vec3(1.0, 0.0, 0.0), to_v);
    right = normalize(right);
    vec3 top = normalize(cross(to_v, right));
    float bx = (tuv.x - 0.5) * bw, by = (0.5 - tuv.y) * bw;
    float cr = cos(roll), sr = sin(roll);
    vec2 r2 = vec2(bx * cr - by * sr, bx * sr + by * cr);
    vec3 off = right * r2.x + top * r2.y;
    vertex.world_position = center + off * length(vertex.model_transform[0].xyz);
    // Abombado de pelota: la normal de la envolvente se inclina hacia la
    // esquina y un poco hacia quien mira (igual en `expandBillboards`).
    vertex.world_normal = normalize(normalize(vertex.world_normal) +
        0.7 * off / max(0.5 * bw, 1e-3) + 0.4 * to_v);
    vx.card_n = to_v;
  } else if (vertex.color.a > 0.8 && vertex.color.a < 0.845) {
    // Hoja suelta (§3.9): la parte entera de la UV es la normal del
    // plano (octaédrica, 64 pasos); la fraccionaria, el atlas.
    vec2 q = floor(vertex.uv);
    vx.leaf_uv = vertex.uv - q;
    vec2 o = q / 63.0 * 2.0 - 1.0;
    float oy = 1.0 - abs(o.x) - abs(o.y);
    if (oy < 0.0) {
      vec2 s = vec2(o.x >= 0.0 ? 1.0 : -1.0, o.y >= 0.0 ? 1.0 : -1.0);
      o = (1.0 - abs(o.yx)) * s;
    }
    vx.card_n = normalize((vertex.model_transform * vec4(o.x, oy, o.y, 0.0)).xyz);
  }
  // Nada que dibujar: todos los vértices al mismo punto (el rasterizador
  // no pinta triángulos sin área, ni en las sombras).
  // Lo que se va sin sucesor (matas, helechos y troncos caídos: capa de
  // un solo nivel, banda de detalle negativa) además se encoge al irse y
  // crece al nacer (`scenery_v2.md` §16.4). Los árboles no: sus niveles
  // se reparten los píxeles y encoger uno abriría un hueco.
  if (u_lod_band.y < 0.0 && vx.instance_moss.w > 0.0 &&
      abs(c) < 0.999) {
    float k = mix(0.35, 1.0, smoothstep(0.0, 1.0, abs(c)));
    vertex.world_position = origin + (vertex.world_position - origin) * k;
  }
  if (abs(shown) < 0.002) {
    vertex.world_position = origin;
  } else if (vx.instance_moss.w > 0.0) {
    // Viento: vaivén lento con una fase por planta; lo de arriba se
    // mueve, el pie no (cuadrático en la altura dentro de la planta).
    // Proporcional a la planta (`clima.md` §11.7): y^1,5. Antes era
    // h²·0,06 con h = y/10: 5–12 cm en la punta de un árbol de 12 u, no
    // se veía. Se apaga antes de las copas planas de lejos (110 u), que
    // no se mecen: el relevo no salta.
    float y = max(vertex.position.y, 0.0);
    float phase = fract(sin(dot(origin, vec3(0.013, 0.017, 0.011))) * 43758.5);
    float t = u_time * 1.1 + phase * 6.2831;
    // (Más el término de las matas y helechos: < 1 u, sin él no se
    // movían ni un milímetro.)
    // §24.1: con el alto H de la planta (moss.x), el vaivén de la cima
    // por un peso que es 0 abajo: el pie y el tronco bajo quietos, el
    // tronco se dobla en vez de correrse entero. Ya no se apaga de
    // lejos: el impostor se mece con la misma cuenta.
    // §24.1.1 (pedido del dueño, 2026-12-16: «el tronco se mueve
    // demasiado, parecen de papel»): en los árboles solo se mece la
    // mitad de arriba, a 0,35 de antes, y la corteza (tronco y ramas,
    // marca < 0,5) a 0,4 de eso: el tronco queda rígido. Las matas
    // siguen igual; lo que se mueve de verdad son hojas y matas.
    float hh = vx.instance_moss.x;
    float bend;
    if (hh > 0.0) {
      bool tree = hh > 2.0;
      float f0 = tree ? 0.5 : 0.0;
      float k = clamp((y / hh - f0) / (1.0 - f0), 0.0, 1.0);
      float stiff = (tree ? 0.35 : 1.0) * (vertex.color.a < 0.5 ? 0.4 : 1.0);
      bend = vx.instance_moss.w * k * k * stiff *
          (hh * sqrt(hh) * 0.0035 + 0.12 * hh * hh / (1.0 + hh * hh));
    } else {
      bend = vx.instance_moss.w * (1.0 - smoothstep(60.0, 100.0, d)) *
          (y * sqrt(y) * 0.0035 + 0.12 * y * y / (1.0 + y * y));
    }
    // El pie y el tronco no se mecen: sin viento que calcular.
    if (bend > 0.0 || (vertex.color.a > 0.8 && vertex.color.a < 0.97)) {
    vec3 side = vec3(sin(t) + 0.35 * sin(t * 2.3 + 1.0), 0.0,
                     0.6 * cos(t * 0.8 + phase * 3.0));
    // Viento del clima (`clima.md` §11.3.1): con más viento el vaivén
    // es **más amplio, nunca más rápido** (la frecuencia queda fija; si
    // dependiera del viento, la fase saltaría a cada cambio y las
    // hojas temblarían). La ráfaga dobla la copa a su paso, como una
    // onda (sube y baja en segundos, medida en el pie de la planta).
    float g = GustAt(origin);
    float base_w = u_gust_side.w;
    float sway_amp = 1.0 + 0.8 * base_w + 1.2 * g;
    vertex.world_position += (vertex.model_transform *
        vec4(side * bend * sway_amp, 0.0)).xyz;
    vec3 up_o = normalize(origin);
    vec3 ww = u_gust_axis.xyz -
        up_o * dot(u_gust_axis.xyz, up_o);
    ww = normalize(ww + vec3(1e-5));
    float scale_m = length(vertex.model_transform[0].xyz);
    // La ola de la brisa que mece el pasto también inclina la copa
    // cuando pasa por su pie (§11.7).
    float wv = BreezeWave(origin) * u_wave_axis.w;
    float push = 0.5 * base_w + 1.3 * wv +
        2.2 * g * (0.85 + 0.15 * sin(t * 0.7));
    vertex.world_position += ww * (bend * scale_m * push);
    // Hojas, matas y frondas (marca 0,8–0,97) aletean por su cuenta
    // (§24.1.1): dos frecuencias fijas (2,7 y 4,3 rad/s) con fase por
    // posición, a lo largo de su normal y un poco a favor del viento;
    // con viento y ráfaga más amplias, nunca más rápidas.
    // Piezas facetadas (marca 0,92, §3.16 de vegetacion_matematica.md):
    // cada pieza se mece entera, con su fase (uv.x) y su peso (uv.y),
    // sin deformarse ni abrir grietas.
    if (abs(vertex.color.a - 0.92) < 0.004) {
      float tm = u_time;
      float ph = vertex.uv.x * 6.2831;
      float s1 = sin(tm * 1.7 + ph) + 0.4 * sin(tm * 2.9 + ph * 1.7);
      float s2 = cos(tm * 1.3 + ph * 2.3);
      vec3 across = normalize(cross(up_o, ww) + vec3(1e-5));
      float amp = 0.07 * scale_m * vertex.uv.y * vx.instance_moss.w *
          (1.0 + 0.3 * base_w + 0.6 * g);
      vertex.world_position +=
          (ww * s1 + across * (0.6 * s2) + up_o * (0.3 * s2)) * amp;
    } else if (vertex.color.a > 0.8 && vertex.color.a < 0.97) {
      float tm = u_time;
      float flutter = sin(tm * 2.7 + dot(vertex.position, vec3(1.7, 0.9, 1.3))) +
          0.5 * sin(tm * 4.3 + dot(vertex.position, vec3(0.6, 1.9, 1.1)));
      float amp = 0.05 * vx.instance_moss.w * (1.0 + 0.3 * base_w + 0.6 * g);
      vertex.world_position += (vertex.world_normal * 0.7 + ww * 0.5) *
          (flutter * amp);
    }
    }
  }
  // El arbusto golpeado o sacudido (`recursos.md` §5.7.2): se inclina
  // entero desde el pie, más cuanto más alto.
  if (u_jolt_at.w > 0.0 && distance(origin, u_jolt_at.xyz) < u_jolt_at.w) {
    vertex.world_position += u_jolt_dir.xyz * (max(vertex.position.y, 0.0) *
        length(vertex.model_transform[1].xyz));
  }
  vx.relative_position = vertex.world_position - u_camera;
  vx.pattern_position = vertex.world_position - u_pattern_origin;
}

void vertex() {
  Vtx vx;
  vx.instance_fade = COLOR;
  vx.instance_look = vec4(unpackHalf2x16(floatBitsToUint(INSTANCE_CUSTOM.x)),
      unpackHalf2x16(floatBitsToUint(INSTANCE_CUSTOM.y)));
  vx.instance_moss = vec4(unpackHalf2x16(floatBitsToUint(INSTANCE_CUSTOM.z)),
      unpackHalf2x16(floatBitsToUint(INSTANCE_CUSTOM.w)));
  VertexInputs vertex = WlVertexInputs(VERTEX, NORMAL, UV, UV2, CUSTOM0, CUSTOM1,
      MODEL_MATRIX, CAMERA_POSITION_WORLD);
  Vertex(vx, vertex);
  VERTEX = vertex.world_position;
  float away = distance(MODEL_MATRIX[3].xyz, instance_eye);
  if (away < instance_range.x || away > instance_range.y) VERTEX = vec3(0.0 / 0.0);
  WL_POSITION
  NORMAL = vertex.world_normal;
  v_position = vertex.world_position;
  v_normal = vertex.world_normal;
  v_color = vertex.color;
  v_relative_position = vx.relative_position;
  v_pattern_position = vx.pattern_position;
  v_coverage = vx.coverage;
  v_rock_look = vx.rock_look;
  v_rock_moss = vx.rock_moss;
  v_leaf_uv = vx.leaf_uv;
  v_card_n = vx.card_n;
  v_base_h = vx.base_h;
}

// ── Píxel ──

struct Pix {
  vec3 world_position;
  vec3 world_normal;
  vec3 view_direction;
  vec3 view_vector;
  vec4 vertex_color;
  vec4 frag_coord;
  vec4 camera_position;
  vec2 screen_uv;
  vec2 uv;
  vec2 uv1;
  float view_depth;
  bool front_facing;
  bool dead;
  vec3 relative_position;
  vec3 pattern_position;
  float coverage;
  vec4 rock_look;
  vec4 rock_moss;
  vec2 leaf_uv;
  vec3 card_n;
  float base_h;
  float g_leaf;
  float g_card;
  float g_through;
  float g_frond;
  float g_bark;
  float g_facing;
  float g_back;
  float g_rock;
  float g_wood;
  float g_shade;
  float g_ndl;
  float wc_breath;
};

// --- Sombra de las nubes (ruido idéntico a CloudField / clouds.fmat) ---
float CloudHash(vec3 p) {
  p = fract(p * 0.1031);
  p += dot(p, p.zyx + 31.32);
  return fract((p.x + p.y) * p.z);
}
// Ruido 2D barato para el papel y el grano de la acuarela (fijos a la
// pantalla): 4 hashes en vez de los 8 del 3D (el pasto lo paga en cada
// capa de briznas).
float WcNoise2(vec2 p) {
  vec2 i = floor(p);
  vec2 f = p - i;
  f = f * f * (3.0 - 2.0 * f);
  float a = CloudHash(vec3(i, 0.0));
  float b = CloudHash(vec3(i + vec2(1.0, 0.0), 0.0));
  float c = CloudHash(vec3(i + vec2(0.0, 1.0), 0.0));
  float d = CloudHash(vec3(i + vec2(1.0, 1.0), 0.0));
  return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}


float CloudNoise(vec3 p) {
  vec3 i = floor(p);
  vec3 f = p - i;
  f = f * f * (3.0 - 2.0 * f);
  float x00 = mix(CloudHash(i), CloudHash(i + vec3(1.0, 0.0, 0.0)), f.x);
  float x10 = mix(CloudHash(i + vec3(0.0, 1.0, 0.0)), CloudHash(i + vec3(1.0, 1.0, 0.0)), f.x);
  float x01 = mix(CloudHash(i + vec3(0.0, 0.0, 1.0)), CloudHash(i + vec3(1.0, 0.0, 1.0)), f.x);
  float x11 = mix(CloudHash(i + vec3(0.0, 1.0, 1.0)), CloudHash(i + vec3(1.0, 1.0, 1.0)), f.x);
  return mix(mix(x00, x10, f.y), mix(x01, x11, f.y), f.z);
}

// 0 al sol, 1 bajo una nube: se sigue el rayo hacia el sol hasta el medio
// de la capa y se mira si ahí hay mancha de nube. Corre con el viento:
// se ven pasar las sombras por el suelo.
float CloudLayerShadow(vec3 p) {
  vec3 sun = normalize(u_sun_dir);
  // Se mira la capa al 40 % de su alto (donde está el cuerpo de las nubes
  // que se ven: la sombra cae bajo ellas); las cimas que suben dentro de la
  // capa pierden la sombra de a poco (antes se cortaba de golpe a cierta
  // altura y se veía una línea en las montañas).
  float mid = mix(u_cloud_shell.x,
                        u_cloud_shell.y, 0.4);
  float rp = length(p);
  float inside = 1.0 - smoothstep(u_cloud_shell.x - 20.0,
                                  mid, rp);
  if (inside <= 0.0) return 0.0;
  float b = dot(p, sun);
  float c = (rp - mid) * (rp + mid);
  float t = -b + sqrt(max(b * b - c, 0.0));
  vec3 q = p + sun * t + u_cloud_wind * u_time +
      u_cloud_seed;
  vec3 s = q / u_cloud_scale;
  float n = CloudNoise(s) * 0.65 + CloudNoise(s * 2.03 + vec3(17.1)) * 0.35;
  float cov = u_cloud_shell.w;
  float spot = smoothstep(1.0 - cov, 1.0 - cov + 0.2, n);
  // Con el sol bajo, la sombra se estira y se desdibuja: más suave.
  float sun_up = dot(sun, p / rp);
  // Orilla según el slider «Borde» (0,02 = como antes).
  float edge = min(0.03 + u_cel_soft * 8.5, 0.6);
  return smoothstep(0.35 - edge, 0.35 + edge, spot) *
      smoothstep(0.05, 0.3, sun_up) *
      inside;
}

// Sombra del titán del cielo (`colosales.md` §12.3): una mancha suave
// justo bajo su cuerpo, como la de una nube, que se suma a la de las
// nubes. Elipse de radio w (1,25 veces más larga por el rumbo) con
// `fuerza · smoothstep(0; 0,36; 1 − ρ²)`: llena hasta el 80 % del radio,
// borde suave en el último 20 %.
float TitanGroundShadow(vec3 p) {
  vec4 g = u_titan_ground;
  if (g.w <= 0.0) return 0.0;
  vec3 n = normalize(p);
  float c = dot(n, g.xyz);
  if (c <= 0.0) return 0.0;
  vec3 t = (n - g.xyz * c) * length(p);
  vec3 f = u_titan_ground_axis.xyz;
  vec3 r = cross(g.xyz, f);
  float x = dot(t, r) / g.w;
  float z = dot(t, f) / (g.w * 1.25);
  float q = max(1.0 - float(x * x + z * z), 0.0);
  // Fuerza > 1,5: el perfil viejo, para comparar (`--sombra-titan-suave`).
  float w = abs(u_titan_ground_axis.w);
  if (w > 1.5) return (w - 2.0) * q * sqrt(sqrt(q));
  return w * smoothstep(0.0, 0.36, q);
}

float CloudShadow(vec3 p) {
  return max(CloudLayerShadow(p), TitanGroundShadow(p));
}

// --- Manto de pasto: ruido que se repite cada 64 u -------------------
float CarpetHash(vec3 i, float period) {
  i = mod(i, period);
  vec3 p = fract(i * 0.1031);
  p += dot(p, p.zyx + 31.32);
  return fract((p.x + p.y) * p.z);
}

float CarpetNoise(vec3 p, float period) {
  vec3 i = floor(p);
  vec3 f = p - i;
  f = f * f * (3.0 - 2.0 * f);
  float x00 = mix(CarpetHash(i, period), CarpetHash(i + vec3(1.0, 0.0, 0.0), period), f.x);
  float x10 = mix(CarpetHash(i + vec3(0.0, 1.0, 0.0), period), CarpetHash(i + vec3(1.0, 1.0, 0.0), period), f.x);
  float x01 = mix(CarpetHash(i + vec3(0.0, 0.0, 1.0), period), CarpetHash(i + vec3(1.0, 0.0, 1.0), period), f.x);
  float x11 = mix(CarpetHash(i + vec3(0.0, 1.0, 1.0), period), CarpetHash(i + vec3(1.0, 1.0, 1.0), period), f.x);
  return mix(mix(x00, x10, f.y), mix(x01, x11, f.y), f.z);
}

// Follaje: manchas de hojas en grupos (dos escalas) y algo de luz
// entre ellas; lejos, el tono medio.

// --- Hojas (`scenery_v2.md` §12) -------------------------------------
// Recorte de una tarjeta de hojas: la misma cuenta que `leafKeeps` de
// `mesh_arrays.dart`. La parte entera del uv trae la forma (v) y la
// variante (u); la fracción, la esquina (−1..1). [grow] engorda la hoja
// (en unidades de la esquina) cuando ya mide pocos píxeles: de lejos las
// hojas se juntan en una masa en vez de chispear a puntitos.
bool LeafKeeps(vec2 uv, float grow, float detail) {
  float si = floor((uv.x + 2.0) / 4.0);
  float shape = floor((uv.y + 2.0) / 4.0);
  float x = uv.x - 4.0 * si, y = uv.y - 4.0 * shape;
  float s = si / 16.0;
  if (shape < 0.5) {
    // Racimo (§17): 7–10 hojas en punta alrededor, con dientes chicos.
    float r = length(vec2(x, y));
    float a = atan(y, x);
    float lobes = 7.0 + floor(s * 4.0);
    float tip = pow(abs(cos(0.5 * lobes * a + 6.283 * s)), 2.5);
    float edge = 0.6 + mix(0.14, 0.32 * tip, detail) +
        0.04 * detail * detail * sin(17.0 * a + 29.3 * s);
    return r < edge + grow;
  }
  float t = x * 0.5 + 0.5;
  float w;
  if (shape > 4.5) {
    // §25 Roseta: 6–10 hojas en punta que salen del centro, con huecos
    // entre ellas (se ve cada hoja).
    float r = length(vec2(x, y));
    if (r < 0.14 + grow) return true;
    float k = 6.0 + floor(s * 5.0);
    float seg = 6.283185 / k;
    float a = mod(atan(y, x) + s * 6.283185, 6.283185);
    float id = floor(a / seg + 0.5);
    float d = a - id * seg;
    id = mod(id, k);
    float L = 0.78 + 0.22 * fract(sin(id * 12.9898 + s * 78.233) * 43758.5453);
    float q = r / L;
    if (q > 1.0 || cos(d) < 0.0) return false;
    float hw = 0.34 * L * pow(sin(3.141593 * q), 0.75);
    return abs(r * sin(d)) < hw * mix(1.6, 1.0, detail) + grow;
  }
  if (shape > 3.5) {
    // §25 Rama de pino: nervio central y muchas agujas sueltas que
    // apuntan hacia afuera y a la punta, con huecos entre ellas.
    float ay = abs(y);
    float env = 0.95 * pow(sin(3.141593 * clamp(t * 0.92 + 0.04, 0.0, 1.0)), 0.55) *
        (1.0 - 0.35 * t * t);
    if (ay > env + grow) return false;
    if (ay < 0.07 + grow) return true;
    float u2 = t * 3.6 - ay * 3.0 + s * 3.0;
    float id = floor(u2);
    float len = 0.7 + 0.3 * fract(sin(id * 12.9898 + s * 78.233) * 43758.5453);
    if (ay > env * len + grow) return false;
    return fract(u2) < mix(1.0, 0.78 + 0.12 * (1.0 - ay), detail) + grow;
  }
  if (shape < 1.5) {
    w = 0.75 * (1.0 - pow(t, 2.2)) * mix(0.89, (0.7 + 0.3 * abs(sin(x * 14.0 + s * 6.283))), detail);
  } else if (shape < 2.5) {
    w = 0.58 * (1.0 - t * t) * mix(0.84, (0.55 + 0.45 * abs(sin(x * 9.0 + s * 6.283))), detail);
  } else {
    // Abanico de pino: dientes de sierra que apuntan a la punta.
    float saw = fract(t * 6.0 + s * 3.0);
    w = 0.95 * pow(max(t, 0.0), 0.45) * (1.0 - pow(t, 5.0)) *
        mix(0.81, (0.62 + 0.38 * saw), detail);
  }
  return abs(y) < w + grow;
}

// Degradado de la copa (la referencia del dueño): lo que mira al sol,
// amarillo verdoso; lo que no, verde azulado. Con la normal de la copa
// entera, así cada árbol se lee como una masa pintada.
vec3 LeafTone(vec3 base, vec3 n) {
  vec3 sun = normalize(u_sun_dir);
  float t = smoothstep(-0.4, 0.8, dot(n, sun));
  // §17: verde vivo; la sombra propia, un verde algo más oscuro.
  // §25: verde hondo, sin subir el azul (antes 0,7/0,84/0,95: turquesa).
  vec3 cool = base * vec3(0.74, 0.86, 0.7);
  vec3 warm = base * vec3(1.1, 1.1, 0.82);
  return mix(cool, warm, t);
}
float Shade(inout Pix pix) {
  if (pix.g_shade < 0.0) pix.g_shade = CloudShadow(pix.world_position);
  return pix.g_shade;
}

// --- Piedra y corteza pintadas (escenografía; `scenery.md` §3) -------
// La escenografía marca sus vértices con alfa: 0,6 piedra, 0,3 corteza
// (el terreno trae 1). Todo procedural, sin texturas. La piedra va
// en Surface (§20: caras planas, sin relieve).
// Corteza lisa y cálida (la referencia): vetas suaves, sin rayado.
vec3 Bark(vec3 albedo, vec3 q, vec3 up) {
  vec3 flat_q = q - up * dot(q, up);
  float streak = CarpetNoise(flat_q * 9.0 + up * dot(q, up) * 0.8, 4096.0);
  return albedo * (0.88 + 0.22 * streak);
}

// Dithering del fundido: el mismo patrón que `lod_fade.glsl` del motor,
// así dos niveles con coberturas w y −(1 − w) se reparten los píxeles.
bool FadeKeeps(inout Pix pix, float c) {
  if (c >= 1.0) return true;
  float dither = fract(
      52.9829189 * fract(dot(pix.frag_coord.xy, vec2(0.06711056, 0.00583715))));
  if (c < 0.0) {
    dither = 1.0 - dither;
    c = -c;
  }
  return dither < c;
}

// luz_comun:inicio — copia de `tool/luz_comun.glsl` (la
// escribe `dart run tool/luz_comun.dart`; no se edita aquí). La luz
// común de terreno, pasto y follaje (`docs/specs/iluminacion.md`).

// §2 Ambiente de dos hemisferios: lo que mira hacia arriba recibe el
// cielo; lo que mira de lado o hacia abajo, el rebote cálido del suelo
// soleado. [n]: la normal; [up]: el «arriba» del planeta.
vec3 LcHemi(vec3 n, vec3 up, vec3 sky, vec3 bounce) {
  float k = clamp(dot(n, up) * 0.5 + 0.5, 0.0, 1.0);
  return mix(bounce, sky, smoothstep(0.15, 1.0, k));
}

// §2 El velo de la sombra no es gris: el color del cielo con el brillo
// [lum] (antes `vec3(lum)`). Una sombra al sol de día queda azulada.
vec3 LcVeil(vec3 sky, float lum) {
  return sky * (lum / max(dot(sky, vec3(0.299, 0.587, 0.114)), 1e-3));
}

// §4 Contraluz: cuánta luz atraviesa una hoja o brizna con el sol detrás
// (mirando desde [to_frag], de la cámara al píxel, hacia [sun]).
float LcThrough(vec3 to_frag, vec3 sun) {
  float k = max(dot(to_frag, sun), 0.0);
  return k * k * k;
}

// §4 La luz que atraviesa sale lima: el sol filtrado por la clorofila.
vec3 LcLime(vec3 sun_color) {
  return sun_color * vec3(0.85, 1.0, 0.42);
}

// §1 El borde de pigmento de la acuarela, sin derivadas: donde la cara
// pasa de mirar al sol a darle la espalda ([ndl] = n · sol).
float LcTerminator(float ndl) {
  return 1.0 - smoothstep(0.0, 0.18, abs(ndl));
}
// §5 Contraste de temperatura (BotW): lo que da el sol, más cálido y un
// poco más fuerte ([direct]: la luz directa del sol); la sombra,
// levantada con el color del cielo sobre el propio ([albedo]): azul
// verdosa y nunca apagada. [lit]: cuánto sol recibe (0 en la sombra
// proyectada y del lado oscuro); [open]: 0 en la cueva.
vec3 LcTemperature(vec3 color, vec3 direct, vec3 albedo, vec3 sky,
                   float lit, float open) {
  return color + direct * (vec3(0.16, 0.08, -0.02) * open) +
      albedo * sky * (0.28 * (1.0 - lit) * open);
}
// §7 Gradación final suave: los verdes medios un 15 % más saturados y
// los medios tonos levantados apenas hacia lo cálido. Sobre el color
// lineal antes de la niebla y del tono del motor.
vec3 LcGrade(vec3 c) {
  float l = dot(c, vec3(0.299, 0.587, 0.114));
  float mid = smoothstep(0.03, 0.2, l) * (1.0 - smoothstep(0.45, 0.9, l));
  float green = clamp((c.g - max(c.r, c.b)) / max(c.g, 1e-3) * 2.0, 0.0, 1.0);
  c = mix(vec3(l), c, 1.0 + 0.15 * mid * green);
  c += vec3(0.012, 0.007, 0.0) * mid;
  return max(c, vec3(0.0));
}

// §6 Contacto con el suelo: el pie de árboles, rocas y matas se
// oscurece en los primeros [reach] u de alto ([h]: alto sobre su base).
float LcContact(float h, float reach) {
  return mix(0.62, 1.0, smoothstep(0.0, reach, h));
}

void Surface(inout Pix pix, inout MaterialInputs material) {
  // Las derivadas ANTES de cualquier `discard`: después quedan
  // indefinidas y este driver devuelve 0 (Recursos, 2026-12-15; por eso
  // el mip de la hoja y la normal de faceta no andaban).
  vec2 leaf_px = fwidth(pix.leaf_uv);
  vec3 v = pix.relative_position;
  vec3 facet = cross(dFdx(v), dFdy(v));
  if (!FadeKeeps(pix, pix.coverage)) {
    material.base_color = vec4(0.0);
    { pix.dead = true; return; }
  }
  vec4 vc = pix.vertex_color;
  bool leaf = vc.a > 0.8 && vc.a < 0.97;
  // Piezas facetadas (§3.16): sin recorte; la cara se ve por su normal.
  bool facet_leaf = abs(vc.a - 0.92) < 0.004;
  // Racimo de hojas: fuera del recorte no hay nada (tampoco en las
  // sombras: la del suelo es la de la silueta recortada).
  // Cuánto mide un píxel en la tarjeta: de cerca casi nada (hoja tal
  // cual); de lejos la hoja crece hasta 0,6 y la tarjeta se llena.
  float px = max(leaf_px.x, leaf_px.y);
  // Las derivadas, afuera de todo `if`: dentro de una rama que no toman
  // todos los píxeles vecinos no están definidas y este driver devuelve
  // 0. Así el plano siempre «miraba de frente» y la erosión de canto no
  // actuaba en el juego (las tiras arriba de la copa, 2026-12-15).
  // De lejos (§17.3): los dientes más chicos que un píxel se apagan
  // (`detail`) y la hoja crece hasta llenar casi la tarjeta. Sin eso el
  // recorte cambiaba píxel a píxel al mecerse: la copa centelleaba.
  float grow = clamp(px * 0.9 - 0.03, 0.0, 0.6);
  float detail = 1.0 - smoothstep(0.04, 0.2, px);
  // Planos del roble (marca 0,85, §26.5): el recorte es el alfa del
  // atlas. Erosión por ángulo: de canto el umbral sube y cada hoja se
  // achica desde su borde hasta desaparecer (sin tramas). La cuenta es
  // la de `erosionThreshold` (leaf_atlas.dart).
  bool card = leaf && vc.a < 0.875;
  if (card) {
    // Cuánto mira de frente: con la normal del plano que trae el vértice.
    // No con derivadas: se calculaban después del `discard` y daban 0
    // (medido: 100 % de los píxeles), así el plano siempre «miraba de
    // frente» y la erosión de canto no actuaba en el juego (las tiras
    // arriba de la copa, 2026-12-15). La normal del vértice es exacta y
    // no depende del orden.
    float card_d = max(length(pix.relative_position), 1e-3);
    float signed_facing = dot(normalize(pix.card_n), pix.relative_position / card_d);
    float facing = abs(signed_facing);
    // Las matas siempre de frente (§3.10): sin erosión de canto (en el
    // sustituto de sombra miran al sol y la cuenta con la cámara no
    // vale).
    if (vc.a > 0.845) facing = 1.0;
    pix.g_facing = facing;
    bool single = vc.a < 0.84;
    pix.g_back = single && signed_facing > 0.0 ? 1.0 : 0.0;
    // De lejos el mipmap promedia hoja y hueco: el alfa baja y la copa
    // se vaciaba. Se usa como mucho el nivel 1,5 (la forma de cada
    // hoja sigue ahí) y el borde baja de 0,5 a 0,3 con los texeles por
    // píxel: de lejos las hojas engordan y llenan, como el recorte
    // viejo (`grow`).
    // Texeles del atlas por píxel, por la distancia (estable entre
    // planos vecinos; `leaf_px` ahora sí vale, falta medir si mejora): ~180 texeles por unidad de plano y ~0,0013 u de mundo por
    // píxel a 1 u (campo de visión y pantalla de juego típicos).
    // La hoja suelta: ~570 texeles por unidad (casilla de 256 en ~0,4 u).
    float fp = max(card_d * (single ? 0.7 : 0.23), 1.0);
    vec4 tex = textureLod(u_clump_atlas, pix.leaf_uv, min(log2(fp), 1.5));
    float edge = mix(0.5, 0.3, smoothstep(1.5, 10.0, fp));
    // Tope 1,02: de canto se va todo (el corazón de alpha 1 sobrevivía
    // como una tira estirada).
    float erode = edge + (1.02 - edge) * (1.0 - smoothstep(0.08, 0.45, facing));
    if (tex.a < erode) {
      material.base_color = vec4(0.0);
      { pix.dead = true; return; }
    }
    // El atlas está pintado en sRGB (se cargó como datos): a lineal,
    // como los colores de vértice. Sin esto la copa salía ~2× más clara
    // (de día pálida y de noche brillando).
    vc.rgb *= tex.rgb * tex.rgb;
    vc.rgb *= 1.0 + 0.15 * pix.g_back;
    pix.g_card = 1.0;
    pix.g_frond = vc.a > 0.84 && vc.a < 0.845 ? 1.0 : 0.0;
  } else if (leaf && !facet_leaf && !LeafKeeps(pix.leaf_uv, grow, detail)) {
    material.base_color = vec4(0.0);
    { pix.dead = true; return; }
  }
  vec3 n = facet;
  float len = length(n);
  // Sin derivadas útiles (bordes raros): la normal de la malla.
  n = len > 1e-12 ? n / len : pix.world_normal;
  // Siempre hacia la cámara (la falda es de doble cara).
  if (dot(n, v) > 0.0) n = -n;
  vec3 flat_n = n;
  if (u_facet < 0.999) {
    vec3 soft = pix.world_normal;
    if (dot(soft, v) > 0.0) soft = -soft;
    n = normalize(mix(soft, n, u_facet));
  }
  vc.rgb *= pix.rock_look.rgb;
  vec3 up_here = normalize(pix.world_position);
  vec3 albedo;
  if (vc.a > 0.97) {
    // Color liso (bayas).
    albedo = vc.rgb;
    pix.g_wood = step(abs(vc.a - 0.985), 0.004);
  } else if (leaf) {
    // La normal de la copa entera (sin voltear: las de atrás quedan
    // en sombra, como la masa del árbol).
    n = normalize(pix.world_normal);
    // Las piezas facetadas: mitad la cara (se ven las facetas), mitad
    // la luz que envuelve (vértices compartidos).
    // La cara va del lado de la copa, no de la cámara: vista desde
    // abajo, la cara volteada hacia quien mira y la normal de la copa
    // (hacia arriba) se anulaban; normalize(0) daba NaN y la placa
    // salía negra con puntos verdes (2026-12-23, en el juego).
    if (facet_leaf) {
      vec3 face = dot(flat_n, n) < 0.0 ? -flat_n : flat_n;
      n = normalize(n + face);
      // §3.17: [flat_n] mira a la cámara. Si le da la espalda al sol, la
      // luz entra por el otro lado y sale hacia quien mira. Más en las
      // placas de afuera y arriba (`leaf_uv.y`, el peso del vaivén): las
      // de adentro quedan oscuras delante de las encendidas.
      vec3 sun_t = normalize(u_sun_dir);
      float behind = smoothstep(-0.05, 0.75, -dot(flat_n, sun_t));
      pix.g_through = behind * mix(0.25, 1.0, smoothstep(0.3, 0.8, pix.leaf_uv.y)) *
          (0.4 + 0.6 * LcThrough(normalize(v), sun_t)) *
          u_leaf_glow;
    }
    pix.g_leaf = 1.0;
    albedo = LeafTone(vc.rgb, n);
  } else if (vc.a > 0.45) {
    // Piedra tallada low-poly (§20): cada cara, un solo tono (la normal
    // de la cara, sin relieve ni vetas); el color propio de la piedra
    // (gris tibio u ocre) apenas manchado, y musgo neto en las caras
    // que miran arriba, con orilla irregular.
    pix.g_rock = 1.0;
    vec3 q = pix.pattern_position;
    // §24.4: bordes suaves. La normal de la malla ya es 55 % cara y
    // 45 % la redondez de la piedra: se mezcla con la de la cara, así
    // cada faceta conserva su tono pero la arista no corta.
    vec3 round_n = pix.world_normal;
    if (dot(round_n, v) > 0.0) round_n = -round_n;
    n = normalize(mix(flat_n, round_n, 0.6));
    albedo = vc.rgb * (0.95 + 0.1 * CarpetNoise(q * 0.35, 4096.0));
    float up_f = dot(flat_n, up_here);
    float patchy = CarpetNoise(q * 0.9 + vec3(7.7), 4096.0) - 0.5;
    float rock_h = -pix.rock_moss.w;
    vec3 moss_c = pix.rock_moss.rgb * 0.8;
    if (rock_h > 0.01) {
      // Gorro de musgo WW (§3.15 de vegetacion_matematica.md): cubre la
      // coronilla y baja por los lados con la orilla ondulada y neta,
      // por la altura sobre la base y la normal redonda (no por cara:
      // eso daba un polígono suelto). Bajo la orilla, un labio oscuro
      // (la sombra del musgo); adentro, el musgo más claro que en la
      // orilla.
      float hr = clamp(pix.base_h / rock_h, 0.0, 1.0);
      float up_r = dot(normalize(round_n), up_here);
      float s = 0.65 * hr + 0.35 * up_r;
      float wave = (CarpetNoise(q * 0.35 + vec3(1.3), 4096.0) - 0.5) * 0.22 +
          patchy * 0.1;
      float a = pix.rock_look.a;
      // Pasto encima (`scenery_v2.md` §20.7, a = 1 + k): poquito, solo
      // la coronilla.
      float th = a > 1.0 ? 0.9 - 0.25 * (a - 1.0) : 0.98 - 0.5 * a;
      float sw = s + wave;
      float m = smoothstep(th - 0.012, th + 0.012, sw) * step(0.01, a);
      float lip = smoothstep(th - 0.08, th - 0.03, sw) * (1.0 - m) *
          step(0.01, a);
      albedo *= 1.0 - 0.3 * lip;
      vec3 inner = moss_c * vec3(1.3, 1.28, 1.0);
      moss_c = mix(moss_c, inner, smoothstep(th + 0.05, th + 0.16, sw));
      albedo = mix(albedo, moss_c, m);
    } else {
      // Sin alto (piedras rotas, `rock_break`): el musgo por cara.
      float th = 0.97 - 0.3 * pix.rock_look.a;
      float m = smoothstep(th - 0.02, th + 0.02, up_f + patchy * 0.25) *
          step(0.01, pix.rock_look.a);
      if (pix.rock_look.a > 1.0) {
        float k = pix.rock_look.a - 1.0;
        float blob = CarpetNoise(q * 1.3 + vec3(3.1, 0.7, 5.3), 4096.0) +
            patchy * 0.3;
        m = step(0.88, up_f) * step(0.68 - 0.3 * k, blob);
      }
      albedo = mix(albedo, moss_c, m);
    }
  } else {
    albedo = Bark(vc.rgb, pix.pattern_position, up_here);
    pix.g_bark = 1.0;
    albedo = mix(albedo, vc.rgb * 0.85, u_cel_flat * 0.7);
  }
  // Bajo una nube no llega el sol directo: más oscuro y más azul.
  float shade = Shade(pix);
  material.base_color = vec4(albedo * (1.0 - 0.5 * shade), 1.0);
  material.normal = n;
  if (u_debug_normals > 0.5 && pix.g_card > 0.5) {
    material.base_color = vec4(0.0, 0.0, 0.0, 1.0);
    // Facing en bandas: rojo < 0,15, amarillo < 0,45, verde el resto.
    vec3 band = pix.g_facing < 0.15 ? vec3(1.0, 0.0, 0.0)
              : (pix.g_facing < 0.45 ? vec3(1.0, 1.0, 0.0) : vec3(0.0, 1.0, 0.0));
    material.emissive = u_debug_normals > 1.5 ? band
                                                         : n * 0.5 + 0.5;
    return;
  }
  // Sombras de color: donde no da el sol, un relleno azul del cielo.
  vec3 sun = normalize(u_sun_dir);
  float lit = max(dot(n, sun), 0.0) * (1.0 - shade);
  // Luz global de dos hemisferios: cielo azul en lo que mira hacia
  // arriba, rebote cálido del suelo en lo que mira de lado o hacia
  // abajo. Más fuerte donde no da el sol, sin apagarse del todo al sol.
  vec3 up = normalize(pix.world_position);
  vec3 ambient = LcHemi(n, up, u_fill_color,
                        u_bounce_color);
  pix.g_ndl = dot(n, sun);
  // Sombras claras, como lavadas en acuarela: además del cielo, un
  // velo neutro para que la sombra conserve el color propio (una roca
  // en sombra es gris azulada, no negra).
  // Más luz en la sombra y el velo del color del cielo, no gris
  // (`iluminacion.md` §2).
  vec3 fill = albedo * (ambient * (0.62 - 0.4 * lit) +
      LcVeil(u_fill_color, 0.08) * (1.0 - lit));
  // Piedra: el lado en sombra conserva su color (gris tibio, algo frío),
  // no azul marino.
  fill += albedo * vec3(0.3, 0.28, 0.27) * (1.0 - lit) * pix.g_rock;
  // Hojas (§25): la sombra conserva su verde (no se lava de azul).
  fill += albedo * vec3(0.1, 0.16, 0.04) * (1.0 - lit) * pix.g_leaf;
  // Madera recién cortada (§5.11.6): en la sombra guarda su tibieza
  // (el relleno de cielo la dejaba gris verdosa). Lo que se suma es
  // tibio (R > G > B) y solo donde no da el sol.
  fill += albedo * vec3(0.3, 0.17, 0.04) * (1.0 - lit) * pix.g_wood;
  // Hojas de plano: menos relleno, que el lado oscuro de cada masa se
  // lea (con el relleno entero la copa quedaba de un solo tono).
  fill *= 1.0 - 0.3 * pix.g_card;
  // Borde de luz en los contornos (colinas y crestas recortadas contra
  // el cielo), más fuerte del lado del sol.
  vec3 to_eye = normalize(-v);
  float rim = pow(1.0 - clamp(dot(n, to_eye), 0.0, 1.0), 4.0);
  float sun_side = 0.4 + 0.6 * max(dot(-to_eye, sun) * 0.5 + 0.5, 0.0);
  material.emissive = fill + u_rim_color * rim * sun_side * 0.18 *
      (1.0 - pix.g_rock);
  material.roughness = 0.95;
  // Pasto y roca casi no brillan. Con el brillo normal, mirando el suelo
  // de canto reflejaba el cielo y se veía un velo blanquecino.
  material.specular = 0.15 * (1.0 - pix.g_rock);
  material.metallic = 0.0;
}
float WcBreath(inout Pix pix) {
  if (pix.g_leaf > 0.5) return 0.0;
  if (pix.wc_breath > 1e8) {
    pix.wc_breath = (CloudNoise(pix.world_position * 0.035) - 0.5) * 0.35 *
        u_cel_wc.x;
  }
  return pix.wc_breath;
}

// Pintado: pigmento que se junta donde cambia el tono, papel y granos
// fijos a la pantalla (con poca fuerza) y la sombra que toma el color
// propio, como un lavado húmedo.
vec3 Watercolor(inout Pix pix, vec3 color, vec3 albedo, float lit) {
  vec4 wc = u_cel_wc;
  // Sin `fwidth` (da 0 tras el `discard` del fundido, `iluminacion.md` §1).
  float edge = LcTerminator(pix.g_ndl) * u_cel;
  color *= mix(vec3(1.0), vec3(0.6, 0.58, 0.72), edge * wc.y);
  if (pix.g_leaf < 0.5) {
    vec2 fc = pix.frag_coord.xy;
    float paper = WcNoise2(fc / 2.5 + vec2(6.85)) * 0.6 +
        WcNoise2(fc / 37.0 + vec2(102.75)) * 0.4;
    float grain = smoothstep(0.55, 0.85, WcNoise2(fc / 1.6 + vec2(47.95)));
    color *= 1.0 - wc.z * (0.1 * (paper - 0.5) + 0.12 * grain * (1.0 - lit));
  }
  // Mismo brillo, más color: la sombra de acuarela es un lavado claro.
  // (La primera versión también oscurecía y las sombras de las nubes
  // salían verde oscuro.)
  const vec3 kLuma = vec3(0.299, 0.587, 0.114);
  float lum = dot(color, kLuma);
  float wet = wc.w * (1.0 - lit) * u_cel;
  vec3 washed = mix(vec3(lum), color, 1.4) * (0.6 + albedo);
  washed *= lum / max(dot(washed, kLuma), 1e-4);
  color = mix(color, washed, wet * 0.6);
  return max(color, vec3(0.0));
}

// Cel shading (lighting.md): reemplaza la luz del sol del motor (Lambert
// con degradé) por dos tonos: lleno al sol, `cel_mid` cerca del borde, y nada
// del otro lado; la sombra proyectada también con borde limpio.
// Facetas: cada triángulo cae claro u oscuro de una vez, como pintado.
LightTerms Light(inout Pix pix, MaterialInputs material, LightContext light) {
  // Luces locales (antorcha y fogata, `recursos.md` §9.2): solo difusa,
  // envuelta para que alumbre suave, sin cel ni sombra de nube. La caída
  // la da el motor: llega a 0 en el alcance, sin escalón.
  if (light.type > 0.5) {
    LightTerms local;
    float local_ndl = dot(light.normal, light.light_vector);
    local.diffuse = material.base_color.rgb * (1.0 / 3.14159265) *
        light.color * light.distance_attenuation *
        clamp((local_ndl + 0.4) / 1.4, 0.0, 1.0);
    local.specular = vec3(0.0);
    return local;
  }
  // Hojas de plano (§26.5): luz envuelta en degradé sobre la normal de
  // la envolvente (cambia dentro de cada plano), claro al sol y oscuro
  // marcado del otro lado, como el render aislado. Las dos bandas del
  // cel dejaban la copa entera en una y se veía plana.
  if (pix.g_card > 0.5) {
    LightTerms card;
    float cndl = dot(light.normal, light.light_vector);
    float wrap = clamp((cndl + 0.45) / 1.45, 0.0, 1.0);
    float cshadow = smoothstep(0.35, 0.65, light.shadow) * light.cone_attenuation;
    // Más contraste que el degradé del cel: oscuro marcado del otro
    // lado y claro fuerte al sol.
    float ck = (0.22 + 1.15 * wrap * wrap) * mix(0.55, 1.0, cshadow) *
        u_cel_gain;
    if (u_toon_bands > 0.5 || pix.g_frond > 0.5) {
      // Prototipo WW (§3.15 de vegetacion_matematica.md): tres bandas
      // con corte duro (sol, medio y sombra), borde de 0,03 contra el
      // dentado.
      float raw = wrap * mix(0.45, 1.0, cshadow);
      float band = mix(0.0, 0.55, smoothstep(0.3, 0.33, raw)) +
          0.45 * smoothstep(0.62, 0.65, raw);
      ck = mix(0.3, 1.32, band) * u_cel_gain;
    }
    float cloud = Shade(pix);
    ck *= 1.0 - cloud * (1.1 - 0.5 * u_cel_mid);
    // Lima en la cara al sol (no por altura): lo que da de lleno al sol
    // y no está en sombra se va a amarillo verdoso, como la referencia.
    float sunny = smoothstep(0.5, 1.0, wrap) * cshadow * (1.0 - cloud);
    vec3 lime = mix(vec3(1.0), vec3(1.25, 1.17, 0.6), sunny);
    // Translucidez a contraluz del reverso de la hoja suelta (§3.9).
    float behind = max(0.0, dot(normalize(pix.relative_position), light.light_vector));
    ck += 0.35 * behind * pix.g_back * cshadow * (1.0 - cloud) * u_cel_gain;
    card.diffuse = material.base_color.rgb * (1.0 / 3.14159265) * light.color *
        ck * lime;
    card.specular = vec3(0.0);
    return card;
  }
  // Terreno: con la normal de cada faceta, las bandas salían como
  // parches de triángulos; se mezcla con el "arriba" del suelo.
  vec3 cel_n = normalize(mix(light.normal, normalize(pix.world_position),
                             0.85 * (1.0 - pix.g_leaf) * (1.0 - 0.8 * pix.g_rock)));
  float ndl = dot(cel_n, light.light_vector);
  ndl += WcBreath(pix);
  // Sin cel (slider «Intensidad» en 0): luz realista con la normal de
  // cada faceta, se ve el relieve; con cel, el manto parejo de dos tonos.
  float lambert = max(dot(light.normal, light.light_vector), 0.0) *
      light.shadow * light.cone_attenuation;
  // Hojas (§18): borde luz/sombra más neto que antes (0,3), en dos
  // tonos como la lámina; con el ancho de antes la copa era un degradé.
  // §25: algo más ancho (0,26; antes 0,14): la luz envuelve la copa
  // con poco contraste entre facetas, como la referencia.
  float soft = mix(max(u_cel_soft * 1.0, 0.002), 0.26, pix.g_leaf);
  float lit = smoothstep(0.03 - soft, 0.03 + soft, ndl) *
      // Sombra proyectada con borde algo suave: con corte duro se veían
      // los píxeles del mapa de sombras (manchas en escalera).
      smoothstep(0.5 - clamp(0.1 + u_cel_soft * 15.0, 0.1, 0.49),
                 0.5 + clamp(0.1 + u_cel_soft * 15.0, 0.1, 0.49),
                 light.shadow) * light.cone_attenuation;
  float toon = lit *
      mix(u_cel_mid, 1.0, smoothstep(0.3 - soft, 0.3 + soft, ndl)) *
      u_cel_gain;
  float k = mix(lambert, toon, u_cel);
  // Bajo una nube no llega el sol: sombra de verdad (con el tono frío
  // del cel), igual que la de un árbol. Antes solo oscurecía el color y
  // casi no se notaba; lo fuerte lo ponía el pase de nubes, que según
  // la altura de la cámara se veía o no (`lighting.md`).
  // Cuánto sol queda bajo la nube: el slider «Tono medio» (0,6 → 20 %).
  k *= 1.0 - Shade(pix) *
      (1.1 - 0.5 * u_cel_mid);
  // Bajo el agua, luz difusa y sin sombra proyectada: en las paredes
  // empinadas de los desniveles sumergidos, la sombra del mapa salía en
  // zigzag (escalones de sus píxeles) y el agua la dejaba a la vista.
  float sea = u_cloud_shell.z;
  float dry = smoothstep(sea - 1.5, sea - 0.1, length(pix.world_position));
  float under = (0.55 + 0.45 * ndl) * light.cone_attenuation *
      u_cel_gain;
  k = mix(under, k, dry);
  LightTerms terms;
  terms.diffuse = material.base_color.rgb * (1.0 / 3.14159265) *
      light.color * k;
  // §3.17: la placa se da sombra a sí misma, así que su sombra no apaga
  // del todo la luz que la atraviesa; la de una nube o un titán, sí.
  // Sin `cone_attenuation`: en el sol, el motor pasa ahí cuánto lo mira
  // la cara, y vale 0 justo en las que dan la espalda.
  if (pix.g_through > 0.0) {
    terms.diffuse += material.base_color.rgb * (1.0 / 3.14159265) *
        LcLime(light.color) * (1.5 * pix.g_through * mix(0.6, 1.0, light.shadow) *
        (1.0 - Shade(pix)) * u_cel_gain);
  }
  terms.specular = vec3(0.0);
  return terms;
}

// Cel shading, paso final: lo que no recibe sol (lado oscuro y sombra
// proyectada) se tiñe de `cel_shadow`, frío, como en Wind Waker / BotW.
// Cuánto sol recibe se lee de la luz directa contra el máximo posible.
vec4 Composite(inout Pix pix, MaterialInputs material, LightingResult r) {
  vec3 full = material.base_color.rgb * (1.0 / 3.14159265) *
      wl_sun_light.rgb * u_cel_gain;
  float lit = clamp(dot(r.direct_diffuse, vec3(1.0)) /
                    max(dot(full, vec3(1.0)), 1e-4), 0.0, 1.0);
  // Piedra (§20.5): la mitad del tinte frío (en sombra de nube quedaba
  // lavanda).
  // Hojas de plano: la sombra verde, no azul (con el tinte frío la copa
  // entera se iba a turquesa).
  vec3 shadow_tint = mix(u_cel_shadow, vec3(0.86, 0.97, 0.8),
                         pix.g_card * (1.0 - 0.6 * max(u_toon_bands, pix.g_frond)));
  // Corteza: el tronco vive a la sombra de su copa; con el tinte frío
  // entero el castaño salía gris (§3.15). Un cuarto del tinte.
  vec3 tint = mix(vec3(1.0), shadow_tint,
                  u_cel * (1.0 - lit) * (1.0 - 0.5 * pix.g_rock) *
                      (1.0 - 0.75 * pix.g_bark));
  vec3 color = r.direct_diffuse + r.direct_specular +
      (r.indirect_diffuse + r.emissive) * tint + r.indirect_specular;
  // Contraste cálido / frío (`iluminacion.md` §5).
  color = LcTemperature(color, r.direct_diffuse, material.base_color.rgb,
                        u_fill_color, lit, 1.0);
  // Brillo de contorno en las siluetas que reciben sol; más fuerte
  // mirando hacia el sol (contraluz dorado de BotW). Borde neto.
  vec3 to_eye = normalize(u_camera - pix.world_position);
  vec3 rim_n = normalize(mix(material.normal, normalize(pix.world_position), 0.5));
  float edge = 1.0 - clamp(dot(rim_n, to_eye), 0.0, 1.0);
  float rim = smoothstep(0.72, 0.8, edge);
  float toward_sun = clamp(dot(-to_eye, normalize(u_sun_dir)) * 0.5 + 0.5, 0.0, 1.0);
  color += material.base_color.rgb * wl_sun_light.rgb *
      (rim * mix(0.25, 1.0, toward_sun) * lit * u_cel_rim * 0.7 *
       (1.0 - 0.7 * pix.g_rock));
  // Piedra bajo una nube (§20.5): la nube le quita el 80 % del sol y
  // todas las caras quedaban del mismo tono. Pasa algo de luz difusa
  // por la nube, en las mismas bandas que al sol: las caras se siguen
  // leyendo (sol, medio, sombra).
  if (pix.g_rock > 0.5) {
    float face = dot(material.normal, normalize(u_sun_dir));
    float band = smoothstep(0.0, 0.06, face) *
        mix(u_cel_mid, 1.0, smoothstep(0.27, 0.33, face));
    color += material.base_color.rgb * (1.0 / 3.14159265) *
        wl_sun_light.rgb * u_cel_gain *
        band * Shade(pix) * 0.35;
  }
  color = Watercolor(pix, color, material.base_color.rgb, lit);
  // Nunca negro (`scenery_v2.md` §19.5): un NaN (normal nula, división
  // por cero) atraviesa la neblina y sale como mancha negra. Si pasa,
  // el color propio con algo de luz.
  if (any(isnan(color)) || any(isinf(color))) {
    color = material.base_color.rgb * 0.6;
    if (any(isnan(color))) color = vec3(0.04, 0.2, 0.06);
  }
  // Asentado: el pie se oscurece en el primer 0,9 u (`iluminacion.md` §6).
  color *= LcContact(pix.base_h, 0.9);
  // Gradación final suave (`iluminacion.md` §7).
  color = LcGrade(color);
  return vec4(color * r.alpha, r.alpha);
}

void fragment() {
  Pix pix;
  pix.world_position = v_position;
  pix.front_facing = (FRONT_FACING == (determinant(mat3(MODEL_MATRIX)) < 0.0));
  pix.dead = false;
  pix.world_normal = normalize(v_normal) * ((FRONT_FACING == (determinant(mat3(MODEL_MATRIX)) < 0.0)) ? 1.0 : -1.0);
  pix.vertex_color = v_color;
  pix.frag_coord = FRAGCOORD;
  pix.camera_position = vec4(CAMERA_POSITION_WORLD, 1.0);
  pix.view_vector = pix.camera_position.xyz - v_position;
  pix.view_direction = normalize(pix.view_vector);
  pix.screen_uv = SCREEN_UV;
  pix.view_depth = -(VIEW_MATRIX * vec4(v_position, 1.0)).z;
  pix.relative_position = v_relative_position;
  pix.pattern_position = v_pattern_position;
  pix.coverage = v_coverage;
  pix.rock_look = v_rock_look;
  pix.rock_moss = v_rock_moss;
  pix.leaf_uv = v_leaf_uv;
  pix.card_n = v_card_n;
  pix.base_h = v_base_h;
  pix.g_leaf = 0.0;
  pix.g_card = 0.0;
  pix.g_through = 0.0;
  pix.g_frond = 0.0;
  pix.g_bark = 0.0;
  pix.g_facing = 1.0;
  pix.g_back = 0.0;
  pix.g_rock = 0.0;
  pix.g_wood = 0.0;
  pix.g_shade = -1.0;
  pix.g_ndl = 1.0;
  pix.wc_breath = 1e9;
  MaterialInputs material = InitMaterialInputs(pix.world_normal);
  Surface(pix, material);
  if (material.base_color.a < 0.5) pix.dead = true;
  material.base_color.a = 1.0;
  if (pix.dead) discard;
  IndirectTerms ind = IndirectLight(material, pix.world_normal, pix.view_direction, WL_AO);
  m_base_color = material.base_color;
  m_normal = material.normal;
  m_side = (FRONT_FACING == (determinant(mat3(MODEL_MATRIX)) < 0.0)) ? 1.0 : -1.0;
  m_emissive = material.emissive;
  m_surface = vec3(material.roughness, material.metallic, material.specular);
  m_indirect_diffuse = ind.diffuse;
  m_indirect_specular = ind.specular;
  s_g_leaf = pix.g_leaf;
  s_g_card = pix.g_card;
  s_g_through = pix.g_through;
  s_g_frond = pix.g_frond;
  s_g_bark = pix.g_bark;
  s_g_facing = pix.g_facing;
  s_g_back = pix.g_back;
  s_g_rock = pix.g_rock;
  s_g_wood = pix.g_wood;
  s_g_shade = pix.g_shade;
  s_g_ndl = pix.g_ndl;
  s_wc_breath = pix.wc_breath;
  ALBEDO = vec3(1.0);
  NORMAL = normalize((VIEW_MATRIX * vec4(material.normal, 0.0)).xyz);
  WL_SHADOW_FROM(pix.world_normal)
  ROUGHNESS = 1.0;
  SPECULAR = 0.0;
}

void light() {
  Pix pix;
  pix.world_position = v_position;
  pix.front_facing = true;
  pix.dead = false;
  pix.world_normal = normalize(v_normal) * m_side;
  pix.vertex_color = v_color;
  pix.frag_coord = FRAGCOORD;
  pix.camera_position = vec4((INV_VIEW_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz, 1.0);
  pix.view_vector = pix.camera_position.xyz - v_position;
  pix.view_direction = normalize(pix.view_vector);
  pix.screen_uv = SCREEN_UV;
  pix.view_depth = -(VIEW_MATRIX * vec4(v_position, 1.0)).z;
  pix.relative_position = v_relative_position;
  pix.pattern_position = v_pattern_position;
  pix.coverage = v_coverage;
  pix.rock_look = v_rock_look;
  pix.rock_moss = v_rock_moss;
  pix.leaf_uv = v_leaf_uv;
  pix.card_n = v_card_n;
  pix.base_h = v_base_h;
  pix.g_leaf = s_g_leaf;
  pix.g_card = s_g_card;
  pix.g_through = s_g_through;
  pix.g_frond = s_g_frond;
  pix.g_bark = s_g_bark;
  pix.g_facing = s_g_facing;
  pix.g_back = s_g_back;
  pix.g_rock = s_g_rock;
  pix.g_wood = s_g_wood;
  pix.g_shade = s_g_shade;
  pix.g_ndl = s_g_ndl;
  pix.wc_breath = s_wc_breath;
  MaterialInputs material = InitMaterialInputs(m_normal);
  material.base_color = m_base_color;
  material.emissive = m_emissive;
  material.roughness = m_surface.x;
  material.metallic = m_surface.y;
  material.specular = m_surface.z;
  LightContext light = WlLightContext(LIGHT_IS_DIRECTIONAL, LIGHT_COLOR, ATTENUATION,
      (INV_VIEW_MATRIX * vec4(LIGHT, 0.0)).xyz, m_normal, pix.view_direction, pix.world_normal);
  LightTerms terms = Light(pix, material, light);
  for (int i = 0; i < int(wl_lights_info.x); i++) {
    if (!WlLocalLight(i, v_position, m_normal, pix.view_direction, light)) continue;
    LightTerms local = Light(pix, material, light);
    terms.diffuse += local.diffuse;
    terms.specular += local.specular;
  }
  {
    LightingResult r;
    r.direct_diffuse = terms.diffuse;
    r.direct_specular = terms.specular;
    r.indirect_diffuse = m_indirect_diffuse;
    r.indirect_specular = m_indirect_specular;
    r.emissive = m_emissive;
    r.alpha = m_base_color.a;
    vec4 color = Composite(pix, material, r);
    SPECULAR_LIGHT += ApplyFog(color, v_position, pix.camera_position.xyz).rgb;
  }
}
