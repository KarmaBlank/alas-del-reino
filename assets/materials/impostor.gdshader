// Impostores de los árboles de la escenografía v2 (`scenery_v2.md` §5):
// un cuadro que mira a la cámara con las vistas del árbol más parecidas
// (de las 25 que pinta `impostor_baker.dart`; las 4 vecinas se reparten
// los píxeles con dithering) y su normal, con la misma
// luz que `scenery.fmat` (cel shading, acuarela, sombras de nubes).
//
// Las vistas son las de `impostorViewDir` y los ejes de la imagen los de
// `impostorAxes`; si cambia uno, cambia el otro.
//
// Fundido (§4): entra donde sale el nivel simple del árbol (cobertura
// −Ramp(d, near_band): el dithering complementario del de `scenery.fmat`)
// y se va a lo lejos (far_band).
//
// Atributos de instancia (`impostor_layer.dart`):
// - fade: x nacimiento (reloj `clock`), y radio de la esfera del árbol
//   (en la planta), zw esquina de su cuadro en el atlas (uv);
// - look: rgb tono de la planta;
// - center: xyz centro de la esfera (en la planta).
//
// Sale de `impostor.fmat` con `tools/fmat2gd.py`.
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
uniform vec2 u_near_band = vec2(110.0, 125.0);
uniform vec2 u_far_band = vec2(820.0, 900.0);
uniform float u_leaf_glow = 1.0;
uniform vec2 u_frame_uv = vec2(0.05);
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
uniform sampler2D u_impostor_color : hint_default_black, filter_linear, repeat_disable;
uniform sampler2D u_impostor_normal : hint_default_black, filter_linear, repeat_disable;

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
varying vec4 wl_v9;
varying vec4 wl_v10;
varying vec4 wl_v11;
#define v_position wl_v3.xyz
#define v_normal wl_v4.xyz
#define v_relative_position wl_v5.xyz
#define v_pattern_position wl_v6.xyz
#define v_coverage wl_v3.w
#define v_frames wl_v0.xyzw
#define v_corner_a wl_v1.xyzw
#define v_corner_b wl_v2.xyzw
#define v_frame_mix wl_v11.xy
#define v_tile_origin wl_v11.zw
#define v_plant_tint wl_v7.xyz
#define v_axis_x wl_v8.xyz
#define v_axis_y wl_v9.xyz
#define v_axis_z wl_v10.xyz

// Lo que `fragment()` le pasa a `light()`.
varying vec4 wl_f0;
varying vec4 wl_f1;
varying vec4 wl_f2;
varying vec4 wl_f3;
varying vec4 wl_f4;
#define m_base_color wl_f0.xyzw
#define m_normal wl_f2.xyz
#define m_side wl_f2.w
#define m_pack_a wl_f1.xyzw
#define m_pack_b wl_f3.xy
#define s_g_leaf wl_f3.z
#define s_g_through wl_f3.w
#define s_wc_breath wl_f4.x

// ── Vértice ──

struct Vtx {
  vec3 relative_position;
  vec3 pattern_position;
  float coverage;
  vec4 frames;
  vec4 corner_a;
  vec4 corner_b;
  vec2 frame_mix;
  vec2 tile_origin;
  vec3 plant_tint;
  vec3 axis_x;
  vec3 axis_y;
  vec3 axis_z;
  vec4 instance_fade;
  vec4 instance_look;
  vec4 instance_center;
};

float Ramp(float x, float a, float b) {
  return clamp((x - a) / (b - a), 0.0, 1.0);
}

// Índice de la vista de altura [e] (3 = arriba) y giro [a].
float FrameOf(float e, float a) {
  return e > 2.5 ? 24.0 : e * 8.0 + a;
}

// La esquina [rq] (en la planta, radio 1) vista desde la vista [frame]:
// los mismos ejes que `impostorAxes`.
vec2 CornerIn(float frame, vec3 rq) {
  vec3 d;
  if (frame > 23.5) {
    d = vec3(0.0, 1.0, 0.0);
  } else {
    float e = floor(frame / 8.0) * radians(30.0);
    float a = mod(frame, 8.0) * radians(45.0);
    d = vec3(cos(e) * cos(a), sin(e), cos(e) * sin(a));
  }
  vec3 r = cross(vec3(0.0, 1.0, 0.0), d);
  r = dot(r, r) > 1e-6 ? normalize(r) : vec3(1.0, 0.0, 0.0);
  vec3 u = cross(d, r);
  return vec2(dot(rq, r), dot(rq, u));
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
  mat3 m = mat3(vertex.model_transform);
  // Escala de lado y de alto (cada planta viene algo estirada).
  float s = length(m[0]), sy = length(m[1]);
  vec3 ax = m[0] / s, ay = m[1] / sy, az = m[2] / s;
  vec3 center = vertex.model_transform[3].xyz + m * vx.instance_center.xyz;
  vec3 to_cam = u_camera - center;
  float d = length(to_cam);
  to_cam /= max(d, 1e-4);
  // La cámara vista desde la planta (sin su estirado).
  vec3 dl = normalize(vec3(dot(to_cam, ax) / s, dot(to_cam, ay) / sy,
                           dot(to_cam, az) / s));
  // El cuadro mira a la cámara.
  vec3 right = cross(vec3(0.0, 1.0, 0.0), dl);
  right = dot(right, right) > 1e-6 ? normalize(right) : vec3(1.0, 0.0, 0.0);
  vec3 up = cross(dl, right);
  // La esquina del cuadro viene en uv (la posición solo da el volumen
  // que el motor usa para recortar el bloque).
  vec2 q = vertex.uv;
  vec3 rq = right * q.x + up * q.y;

  // Las vistas vecinas (las de `impostorViewDir`): alturas de 0°, 30°,
  // 60° y la de arriba; giros de 45°. Cada una con la esquina vista
  // desde ella (se reproyecta: al pasar de una a otra no salta).
  float ef = clamp(asin(clamp(dl.y, -1.0, 1.0)) / radians(30.0), 0.0, 3.0);
  float e0 = min(floor(ef), 2.0);
  float a = atan(dl.z, dl.x);
  if (a < 0.0) a += 6.2831853;
  float af = a / radians(45.0);
  float a0 = mod(floor(af), 8.0), a1 = mod(a0 + 1.0, 8.0);
  vx.frame_mix = vec2(fract(af), ef - e0);
  vx.frames = vec4(FrameOf(e0, a0), FrameOf(e0, a1),
                FrameOf(e0 + 1.0, a0), FrameOf(e0 + 1.0, a1));
  vx.corner_a = vec4(CornerIn(vx.frames.x, rq), CornerIn(vx.frames.y, rq));
  vx.corner_b = vec4(CornerIn(vx.frames.z, rq), CornerIn(vx.frames.w, rq));
  vx.tile_origin = f.zw;
  float c;
  if (d < u_near_band.y) {
    c = -Ramp(d, u_near_band.x, u_near_band.y);
  } else {
    c = 1.0 - Ramp(d, u_far_band.x, u_far_band.y);
  }
  c *= Ramp(u_clock - f.x, 0.0, 0.5);
  vx.coverage = c;
  // El cuadro, en la planta, pasa por la matriz entera: se estira igual
  // que la malla del árbol.
  // Al irse a lo lejos (sin sucesor) además se encoge (§16.4); en la
  // banda cercana no: ahí se reparte los píxeles con el árbol simple.
  float shrink = d < u_near_band.y
      ? 1.0
      : mix(0.35, 1.0, smoothstep(0.0, 1.0, abs(c)));
  vertex.world_position = center + m * (rq * (f.y * shrink));
  // Viento (§24.1): la misma cuenta que `scenery.fmat`, en la esquina
  // según su altura en la planta (center.w: el alto H; look.w: cuánto
  // se mece). El pie del cuadro no se mueve; la copa, como la malla.
  float hh = vx.instance_center.w;
  if (hh > 0.0 && vx.instance_look.w > 0.0) {
    vec3 origin = vertex.model_transform[3].xyz;
    float y = max(vx.instance_center.y + rq.y * (f.y * shrink), 0.0);
    // §24.1.1: como la copa de la malla (la mitad de arriba, 0,35 en los
    // árboles); el impostor es copa, sin la corteza rígida aparte.
    float f0 = hh > 2.0 ? 0.5 : 0.0;
    float k = clamp((y / hh - f0) / (1.0 - f0), 0.0, 1.0);
    float bend = vx.instance_look.w * k * k * (hh > 2.0 ? 0.35 : 1.0) *
        (hh * sqrt(hh) * 0.0035 + 0.12 * hh * hh / (1.0 + hh * hh));
    float phase = fract(sin(dot(origin, vec3(0.013, 0.017, 0.011))) * 43758.5);
    float t = u_time * 1.1 + phase * 6.2831;
    vec3 side = vec3(sin(t) + 0.35 * sin(t * 2.3 + 1.0), 0.0,
                     0.6 * cos(t * 0.8 + phase * 3.0));
    float g = GustAt(origin);
    float base_w = u_gust_side.w;
    float sway_amp = 1.0 + 0.8 * base_w + 1.2 * g;
    vertex.world_position += m * (side * bend * sway_amp);
    vec3 up_o = normalize(origin);
    vec3 ww = u_gust_axis.xyz -
        up_o * dot(u_gust_axis.xyz, up_o);
    ww = normalize(ww + vec3(1e-5));
    float wv = BreezeWave(origin) * u_wave_axis.w;
    float push = 0.5 * base_w + 1.3 * wv +
        2.2 * g * (0.85 + 0.15 * sin(t * 0.7));
    vertex.world_position += ww * (bend * s * push);
  }
  if (abs(c) < 0.002) vertex.world_position = center;
  vx.plant_tint = vx.instance_look.rgb;
  vx.axis_x = ax;
  vx.axis_y = ay;
  vx.axis_z = az;
  vx.relative_position = vertex.world_position - u_camera;
  vx.pattern_position = vertex.world_position - u_pattern_origin;
}

void vertex() {
  Vtx vx;
  vx.instance_fade = COLOR;
  vx.instance_look = vec4(unpackHalf2x16(floatBitsToUint(INSTANCE_CUSTOM.x)),
      unpackHalf2x16(floatBitsToUint(INSTANCE_CUSTOM.y)));
  vx.instance_center = vec4(unpackHalf2x16(floatBitsToUint(INSTANCE_CUSTOM.z)),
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
  v_relative_position = vx.relative_position;
  v_pattern_position = vx.pattern_position;
  v_coverage = vx.coverage;
  v_frames = vx.frames;
  v_corner_a = vx.corner_a;
  v_corner_b = vx.corner_b;
  v_frame_mix = vx.frame_mix;
  v_tile_origin = vx.tile_origin;
  v_plant_tint = vx.plant_tint;
  v_axis_x = vx.axis_x;
  v_axis_y = vx.axis_y;
  v_axis_z = vx.axis_z;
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
  vec4 frames;
  vec4 corner_a;
  vec4 corner_b;
  vec2 frame_mix;
  vec2 tile_origin;
  vec3 plant_tint;
  vec3 axis_x;
  vec3 axis_y;
  vec3 axis_z;
  float g_leaf;
  float g_through;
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

// --- Hojas (`scenery_v2.md` §12) -------------------------------------
// Recorte de una tarjeta de hojas: la misma cuenta que `leafKeeps` de
// `mesh_arrays.dart`. La parte entera del uv trae la forma (v) y la
// variante (u); la fracción, la esquina (−1..1).
bool LeafKeeps(vec2 uv) {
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
    float edge = 0.6 + 0.32 * tip +
        0.04 * sin(17.0 * a + 29.3 * s);
    return r < edge;
  }
  float t = x * 0.5 + 0.5;
  float w;
  if (shape > 4.5) {
    // §25 Roseta: 6–10 hojas en punta que salen del centro, con huecos
    // entre ellas (se ve cada hoja).
    float r = length(vec2(x, y));
    if (r < 0.14) return true;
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
    return abs(r * sin(d)) < hw * 1.0;
  }
  if (shape > 3.5) {
    // §25 Rama de pino: nervio central y muchas agujas sueltas que
    // apuntan hacia afuera y a la punta, con huecos entre ellas.
    float ay = abs(y);
    float env = 0.95 * pow(sin(3.141593 * clamp(t * 0.92 + 0.04, 0.0, 1.0)), 0.55) *
        (1.0 - 0.35 * t * t);
    if (ay > env) return false;
    if (ay < 0.07) return true;
    float u2 = t * 3.6 - ay * 3.0 + s * 3.0;
    float id = floor(u2);
    float len = 0.7 + 0.3 * fract(sin(id * 12.9898 + s * 78.233) * 43758.5453);
    if (ay > env * len) return false;
    return fract(u2) < 0.78 + 0.12 * (1.0 - ay);
  }
  if (shape < 1.5) {
    w = 0.75 * (1.0 - pow(t, 2.2)) * (0.7 + 0.3 * abs(sin(x * 14.0 + s * 6.283)));
  } else if (shape < 2.5) {
    w = 0.58 * (1.0 - t * t) * (0.55 + 0.45 * abs(sin(x * 9.0 + s * 6.283)));
  } else {
    // Abanico de pino: dientes de sierra que apuntan a la punta.
    float saw = fract(t * 6.0 + s * 3.0);
    w = 0.95 * pow(max(t, 0.0), 0.45) * (1.0 - pow(t, 5.0)) *
        (0.62 + 0.38 * saw);
  }
  return abs(y) < w;
}

// Degradado de la copa (la referencia del dueño): lo que mira al sol,
// amarillo verdoso; lo que no, verde azulado. Con la normal de la copa
// entera, así cada árbol se lee como una masa pintada.
vec3 LeafTone(vec3 base, vec3 n) {
  vec3 sun = normalize(u_sun_dir);
  float t = smoothstep(-0.4, 0.8, dot(n, sun));
  // §17: verde vivo; la sombra propia, un verde algo más oscuro.
  vec3 cool = base * vec3(0.7, 0.84, 0.95);
  vec3 warm = base * vec3(1.1, 1.1, 0.82);
  return mix(cool, warm, t);
}

// --- Piedra y corteza pintadas (escenografía; `scenery.md` §3) -------
// La escenografía marca sus vértices con alfa: 0,6 piedra, 0,3 corteza
// (el terreno trae 1). Todo procedural, sin texturas.
float StoneHeight(vec3 q, vec3 up) {
  float big = CarpetNoise(q * 0.9, 4096.0);
  float mid = CarpetNoise(q * 2.7 + vec3(5.1), 4096.0);
  // Vetas: capas a lo largo del "arriba", onduladas.
  float band = sin(dot(q, up) * 9.0 + big * 5.0);
  // Grietas: crestas del ruido (líneas finas y hundidas).
  float crack = 1.0 - abs(CarpetNoise(q * 1.5 + vec3(11.0), 4096.0) * 2.0 - 1.0);
  // Grieta como surco suave: con borde duro el relieve la dibujaba como
  // línea punteada (parecían piezas de rompecabezas).
  return big * 0.5 + mid * 0.3 + band * 0.15 - smoothstep(0.86, 0.99, crack) * 0.12;
}

// Relieve sin texturas: la normal se inclina según cómo cambia la altura
// entre píxeles vecinos (bump mapping de Mikkelsen).
vec3 Bump(vec3 n, vec3 v, float h, float strength) {
  vec3 dpdx = dFdx(v), dpdy = dFdy(v);
  vec3 r1 = cross(dpdy, n), r2 = cross(n, dpdx);
  float det = dot(dpdx, r1);
  vec3 grad = sign(det) * (dFdx(h) * r1 + dFdy(h) * r2);
  vec3 bent = abs(det) * n - grad * strength;
  // En el borde con lo que no es roca, el píxel vecino no pasó por aquí y
  // las diferencias son basura: salían puntos negros. Se mira por los bits
  // (cero, infinito o número inválido): la placa se salta `isnan`.
  float len2 = dot(bent, bent);
  uint bits = floatBitsToUint(len2);
  return bits > 0x04000000u && bits < 0x7f000000u ? bent * inversesqrt(len2) : n;
}

vec3 Stone(vec3 albedo, vec3 q, vec3 up, vec3 n, float dist) {
  float near = 1.0 - smoothstep(30.0, 90.0, dist);
  float big = CarpetNoise(q * 0.9, 4096.0);
  float band = sin(dot(q, up) * 9.0 + big * 5.0);
  float crack = 1.0 - abs(CarpetNoise(q * 1.5 + vec3(11.0), 4096.0) * 2.0 - 1.0);
  float lichen = smoothstep(0.62, 0.8, CarpetNoise(q * 1.7 + vec3(3.3), 4096.0));
  // Gris azulado con manchas cálidas y vetas claras; grietas oscuras.
  vec3 c = albedo * (0.82 + 0.36 * big);
  // Vetas cálidas y claras (como la piedra pintada de la referencia).
  c = mix(c, c * vec3(1.3, 1.18, 0.95), smoothstep(0.2, 0.9, band));
  c = mix(c, vec3(0.5, 0.48, 0.36), lichen * 0.3);
  c *= 1.0 - smoothstep(0.93, 0.995, crack) * 0.3 * near;
  // Arriba, donde da el cielo, más clara y cálida (piedra al sol).
  c *= 0.9 + 0.25 * smoothstep(0.2, 0.9, dot(n, up));
  return c;
}

// Corteza lisa y cálida (la referencia): vetas suaves, sin rayado.
vec3 Bark(vec3 albedo, vec3 q, vec3 up) {
  vec3 flat_q = q - up * dot(q, up);
  float streak = CarpetNoise(flat_q * 9.0 + up * dot(q, up) * 0.8, 4096.0);
  return albedo * (0.88 + 0.22 * streak);
}

// Entra y sale a manchas del porte de un ramito, no con trama de píxeles
// (`vegetacion_matematica.md` §3.19): cada mancha (celda de Voronoi en el
// cuadro) tiene su turno. Entra en la primera mitad de la banda; la malla se
// va en la segunda, así nunca queda un hueco.
bool FadeKeeps(inout Pix pix, float c) {
  if (c >= 1.0 || c <= -0.5) return true;
  if (c < 0.0) c *= -2.0;
  vec2 q = pix.corner_a.xy * 6.0;
  vec2 cell = floor(q);
  float near = 9.0, turn = 0.0;
  for (int j = -1; j <= 1; j++) {
    for (int i = -1; i <= 1; i++) {
      vec2 k = cell + vec2(float(i), float(j));
      vec3 h = fract(sin(vec3(dot(k, vec2(127.1, 311.7)), dot(k, vec2(269.5, 183.3)),
                              dot(k, vec2(113.5, 271.9)))) * 43758.5453);
      vec2 r = k + h.xy - q;
      float d = dot(r, r);
      if (d < near) { near = d; turn = h.z; }
    }
  }
  return turn < c;
}

// Dónde cae la esquina [corner] de la vista [frame] en el atlas.
vec2 ViewUv(inout Pix pix, float frame, vec2 corner) {
  frame = floor(frame + 0.5);
  corner = clamp(corner, vec2(-1.0), vec2(1.0));
  return pix.tile_origin +
      (vec2(mod(frame, 5.0), floor(frame / 5.0)) +
       vec2(corner.x * 0.5 + 0.5, 0.5 - corner.y * 0.5)) *
      u_frame_uv;
}

// Suma la vista [frame] con peso [w]: color y normal pesados por su
// cobertura (a de [sum_c] junta la cobertura; a de [sum_n] la marca).
void TakeView(inout Pix pix, float frame, vec2 corner, float w, inout vec4 sum_c,
              inout vec4 sum_n) {
  vec2 uv = ViewUv(pix, frame, corner);
  vec4 tc = texture(u_impostor_color, uv);
  vec4 tn = texture(u_impostor_normal, uv);
  float k = tc.a * w;
  sum_c += vec4(tc.rgb * k, k);
  sum_n += vec4((tn.rgb * 2.0 - 1.0) * k, tn.a * k);
}

// Las mismas cuentas que `LcThrough` y `LcLime` (`tool/luz_comun.glsl`).
float ThroughSun(vec3 to_frag, vec3 sun) {
  float k = max(dot(to_frag, sun), 0.0);
  return k * k * k;
}
vec3 LimeSun(vec3 sun_color) {
  return sun_color * vec3(0.85, 1.0, 0.42);
}

void Surface(inout Pix pix, inout MaterialInputs material) {
  // Derivadas antes del `discard` (después este driver da 0): nivel del
  // mip con la vista principal.
  vec2 uv0 = ViewUv(pix, pix.frames.x, pix.corner_a.xy);
  vec2 du = dFdx(uv0), dv = dFdy(uv0);
  if (!FadeKeeps(pix, pix.coverage)) {
    material.base_color = vec4(0.0);
    { pix.dead = true; return; }
  }
  // Las 4 vistas vecinas se mezclan de verdad (pesos bilineales de giro y
  // altura). Antes cada píxel sorteaba una sola con dithering: de lejos
  // la copa se veía a puntitos. Color y normal se pesan por la cobertura,
  // así lo vacío de una vista no aclara el borde de otra.
  vec4 w4 = vec4((1.0 - pix.frame_mix.x) * (1.0 - pix.frame_mix.y),
                 pix.frame_mix.x * (1.0 - pix.frame_mix.y),
                 (1.0 - pix.frame_mix.x) * pix.frame_mix.y,
                 pix.frame_mix.x * pix.frame_mix.y);
  vec4 sum_c = vec4(0.0), sum_n = vec4(0.0);
  // Siempre las 4 (sin saltos): el muestreo con mips pide derivadas en
  // un flujo parejo entre píxeles vecinos.
  TakeView(pix, pix.frames.x, pix.corner_a.xy, w4.x, sum_c, sum_n);
  TakeView(pix, pix.frames.y, pix.corner_a.zw, w4.y, sum_c, sum_n);
  TakeView(pix, pix.frames.z, pix.corner_b.xy, w4.z, sum_c, sum_n);
  TakeView(pix, pix.frames.w, pix.corner_b.zw, w4.w, sum_c, sum_n);
  float alpha = sum_c.a;
  // Nivel del mip (una vista mide 64 px), con la vista principal.
  float lod = 0.5 * log2(max(max(dot(du, du), dot(dv, dv)) * 4096.0 /
      (u_frame_uv.x * u_frame_uv.x), 1.0));
  // Corte de la silueta: 0,5 de cerca; más bajo en los mips chicos, donde
  // el promedio afina la copa y la llenaba de huecos a cuadros.
  float cut = mix(0.5, 0.25, clamp(lod / 2.5, 0.0, 1.0));
  if (alpha < cut) {
    material.base_color = vec4(0.0);
    { pix.dead = true; return; }
  }
  vec4 tc = vec4(sum_c.rgb / max(sum_c.a, 1e-4), alpha);
  vec4 tn = vec4(sum_n.rgb * 0.5 / max(sum_c.a, 1e-4) + 0.5,
                 sum_n.a / max(sum_c.a, 1e-4));
  vec3 v = pix.relative_position;
  vec3 nl = tn.rgb * 2.0 - 1.0;
  // Normal segura (§19.5): si las vistas mezcladas se anulan (o el atlas
  // de normales viene vacío), la del arriba del suelo, no un NaN.
  vec3 n = pix.axis_x * nl.x + pix.axis_y * nl.y + pix.axis_z * nl.z;
  float n2 = dot(n, n);
  n = n2 > 1e-6 ? n * inversesqrt(n2) : normalize(pix.world_position);
  bool leaf = tn.a > 0.8;
  if (!leaf && dot(n, v) > 0.0) {
    n = normalize(n - normalize(v) * 2.0 * dot(n, normalize(v)));
  }
  // Respaldo (§19.5): con cobertura pero sin color (atlas sin subir o
  // vacío), el color medio de una copa, nunca negro.
  vec3 raw = dot(tc.rgb, vec3(1.0)) > 0.03 ? tc.rgb : vec3(0.25, 0.57, 0.3);
  vec3 base = raw * raw * max(pix.plant_tint, vec3(0.5));
  vec3 up_here = normalize(pix.world_position);
  vec3 albedo;
  if (leaf) {
    pix.g_leaf = 1.0;
    albedo = LeafTone(base, n);
  } else {
    albedo = Bark(base, pix.pattern_position, up_here);
    albedo = mix(albedo, base * 0.85, u_cel_flat * 0.7);
  }
  // Bajo una nube no llega el sol directo: más oscuro y más azul.
  float shade = CloudShadow(pix.world_position);
  material.base_color = vec4(albedo * (1.0 - 0.5 * shade), 1.0);
  material.normal = n;
  // §3.17: solo las copas facetadas (marca 0,92; las frondas del pino,
  // 0,842). La imagen guarda la normal de la copa, no la de cada placa:
  // [kThrough] es el promedio de lo que da la malla, medido en el relevo.
  if (leaf) {
    const float kThrough = 0.6;
    vec3 sun_t = normalize(u_sun_dir);
    pix.g_through = smoothstep(0.87, 0.91, tn.a) *
        smoothstep(-0.05, 0.75, -dot(n, sun_t)) * kThrough *
        (0.4 + 0.6 * ThroughSun(normalize(v), sun_t)) *
        u_leaf_glow;
  }
  // Sombras de color: donde no da el sol, un relleno azul del cielo.
  vec3 sun = normalize(u_sun_dir);
  float lit = max(dot(n, sun), 0.0) * (1.0 - shade);
  // Luz global de dos hemisferios: cielo azul en lo que mira hacia
  // arriba, rebote cálido del suelo en lo que mira de lado o hacia
  // abajo. Más fuerte donde no da el sol, sin apagarse del todo al sol.
  vec3 up = normalize(pix.world_position);
  float sky_view = dot(n, up) * 0.5 + 0.5;
  vec3 ambient = mix(u_bounce_color, u_fill_color,
                     smoothstep(0.2, 1.0, sky_view));
  // Sombras claras, como lavadas en acuarela: además del cielo, un
  // velo neutro para que la sombra conserve el color propio (una roca
  // en sombra es gris azulada, no negra).
  vec3 fill = albedo * (ambient * (0.46 - 0.32 * lit) + vec3(0.08) * (1.0 - lit));
  // Borde de luz en los contornos (colinas y crestas recortadas contra
  // el cielo), más fuerte del lado del sol.
  vec3 to_eye = normalize(-v);
  float rim = pow(1.0 - clamp(dot(n, to_eye), 0.0, 1.0), 4.0);
  float sun_side = 0.4 + 0.6 * max(dot(-to_eye, sun) * 0.5 + 0.5, 0.0);
  material.emissive = fill + u_rim_color * rim * sun_side * 0.18;
  material.roughness = 0.95;
  // Pasto y roca casi no brillan. Con el brillo normal, mirando el suelo
  // de canto reflejaba el cielo y se veía un velo blanquecino.
  material.specular = 0.15;
  material.metallic = 0.0;
}
float WcBreath(inout Pix pix) {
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
  float edge = smoothstep(0.08, 0.5, fwidth(lit)) * u_cel;
  color *= mix(vec3(1.0), vec3(0.6, 0.58, 0.72), edge * wc.y);
  vec2 fc = pix.frag_coord.xy;
  float paper = WcNoise2(fc / 2.5 + vec2(6.85)) * 0.6 +
      WcNoise2(fc / 37.0 + vec2(102.75)) * 0.4;
  float grain = smoothstep(0.55, 0.85, WcNoise2(fc / 1.6 + vec2(47.95)));
  color *= 1.0 - wc.z * (0.1 * (paper - 0.5) + 0.12 * grain * (1.0 - lit));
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
        clamp((local_ndl + 0.6) / 1.6, 0.0, 1.0);
    local.specular = vec3(0.0);
    return local;
  }
  // Terreno: con la normal de cada faceta, las bandas salían como
  // parches de triángulos; se mezcla con el "arriba" del suelo.
  vec3 cel_n = normalize(mix(light.normal, normalize(pix.world_position),
                             0.85 * (1.0 - pix.g_leaf)));
  float ndl = dot(cel_n, light.light_vector);
  ndl += WcBreath(pix);
  // Sin cel (slider «Intensidad» en 0): luz realista con la normal de
  // cada faceta, se ve el relieve; con cel, el manto parejo de dos tonos.
  float lambert = max(dot(light.normal, light.light_vector), 0.0) *
      light.shadow * light.cone_attenuation;
  float soft = mix(max(u_cel_soft * 1.0, 0.002), 0.3, pix.g_leaf);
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
  k *= 1.0 - CloudShadow(pix.world_position) *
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
  if (pix.g_through > 0.0) {
    terms.diffuse += material.base_color.rgb * (1.0 / 3.14159265) *
        LimeSun(light.color) * (1.5 * pix.g_through * mix(0.6, 1.0, light.shadow) *
        (1.0 - CloudShadow(pix.world_position)) * u_cel_gain);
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
  vec3 tint = mix(vec3(1.0), u_cel_shadow,
                  u_cel * (1.0 - lit));
  vec3 color = r.direct_diffuse + r.direct_specular +
      (r.indirect_diffuse + r.emissive) * tint + r.indirect_specular;
  // Brillo de contorno en las siluetas que reciben sol; más fuerte
  // mirando hacia el sol (contraluz dorado de BotW). Borde neto.
  vec3 to_eye = normalize(u_camera - pix.world_position);
  vec3 rim_n = normalize(mix(material.normal, normalize(pix.world_position), 0.5));
  float edge = 1.0 - clamp(dot(rim_n, to_eye), 0.0, 1.0);
  float rim = smoothstep(0.72, 0.8, edge);
  float toward_sun = clamp(dot(-to_eye, normalize(u_sun_dir)) * 0.5 + 0.5, 0.0, 1.0);
  color += material.base_color.rgb * wl_sun_light.rgb *
      (rim * mix(0.25, 1.0, toward_sun) * lit * u_cel_rim * 0.7);
  color = Watercolor(pix, color, material.base_color.rgb, lit);
  // Nunca negro (`scenery_v2.md` §19.5): un NaN (normal nula, división
  // por cero) atraviesa la neblina y sale como mancha negra. Si pasa,
  // el color propio con algo de luz.
  if (any(isnan(color)) || any(isinf(color))) {
    color = material.base_color.rgb * 0.6;
    if (any(isnan(color))) color = vec3(0.04, 0.2, 0.06);
  }
  return vec4(color * r.alpha, r.alpha);
}

void fragment() {
  Pix pix;
  pix.world_position = v_position;
  pix.front_facing = (FRONT_FACING == (determinant(mat3(MODEL_MATRIX)) < 0.0));
  pix.dead = false;
  pix.world_normal = normalize(v_normal) * ((FRONT_FACING == (determinant(mat3(MODEL_MATRIX)) < 0.0)) ? 1.0 : -1.0);
  pix.frag_coord = FRAGCOORD;
  pix.camera_position = vec4(CAMERA_POSITION_WORLD, 1.0);
  pix.view_vector = pix.camera_position.xyz - v_position;
  pix.view_direction = normalize(pix.view_vector);
  pix.screen_uv = SCREEN_UV;
  pix.view_depth = -(VIEW_MATRIX * vec4(v_position, 1.0)).z;
  pix.relative_position = v_relative_position;
  pix.pattern_position = v_pattern_position;
  pix.coverage = v_coverage;
  pix.frames = v_frames;
  pix.corner_a = v_corner_a;
  pix.corner_b = v_corner_b;
  pix.frame_mix = v_frame_mix;
  pix.tile_origin = v_tile_origin;
  pix.plant_tint = v_plant_tint;
  pix.axis_x = v_axis_x;
  pix.axis_y = v_axis_y;
  pix.axis_z = v_axis_z;
  pix.g_leaf = 0.0;
  pix.g_through = 0.0;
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
  vec3 m_emissive = material.emissive;
  vec3 m_surface = vec3(material.roughness, material.metallic, material.specular);
  vec3 m_indirect_diffuse = ind.diffuse;
  vec3 m_indirect_specular = ind.specular;
  m_pack_a = uintBitsToFloat(uvec4(packHalf2x16(m_emissive.xy), packHalf2x16(vec2(m_emissive.z, m_surface.x)),
      packHalf2x16(m_surface.yz), packHalf2x16(m_indirect_diffuse.xy)));
  m_pack_b = uintBitsToFloat(uvec2(packHalf2x16(vec2(m_indirect_diffuse.z, m_indirect_specular.x)),
      packHalf2x16(m_indirect_specular.yz)));
  s_g_leaf = pix.g_leaf;
  s_g_through = pix.g_through;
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
  pix.frag_coord = FRAGCOORD;
  pix.camera_position = vec4((INV_VIEW_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz, 1.0);
  pix.view_vector = pix.camera_position.xyz - v_position;
  pix.view_direction = normalize(pix.view_vector);
  pix.screen_uv = SCREEN_UV;
  pix.view_depth = -(VIEW_MATRIX * vec4(v_position, 1.0)).z;
  pix.relative_position = v_relative_position;
  pix.pattern_position = v_pattern_position;
  pix.coverage = v_coverage;
  pix.frames = v_frames;
  pix.corner_a = v_corner_a;
  pix.corner_b = v_corner_b;
  pix.frame_mix = v_frame_mix;
  pix.tile_origin = v_tile_origin;
  pix.plant_tint = v_plant_tint;
  pix.axis_x = v_axis_x;
  pix.axis_y = v_axis_y;
  pix.axis_z = v_axis_z;
  pix.g_leaf = s_g_leaf;
  pix.g_through = s_g_through;
  pix.wc_breath = s_wc_breath;
  vec4 pa = vec4(unpackHalf2x16(floatBitsToUint(m_pack_a.x)), unpackHalf2x16(floatBitsToUint(m_pack_a.y)));
  vec4 pb = vec4(unpackHalf2x16(floatBitsToUint(m_pack_a.z)), unpackHalf2x16(floatBitsToUint(m_pack_a.w)));
  vec4 pc = vec4(unpackHalf2x16(floatBitsToUint(m_pack_b.x)), unpackHalf2x16(floatBitsToUint(m_pack_b.y)));
  vec3 m_emissive = pa.xyz, m_surface = vec3(pa.w, pb.xy);
  vec3 m_indirect_diffuse = vec3(pb.zw, pc.x), m_indirect_specular = pc.yzw;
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
