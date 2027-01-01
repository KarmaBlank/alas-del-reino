// El terreno facetado (`docs/specs/terrain_voxels.md` §6).
//
// Cada triángulo se ilumina con su propia normal (la de su cara), así se
// ven los triángulos como en Astroneer, sin tener que duplicar vértices:
// la malla sigue siendo la rejilla compartida de cada parche.
//
// La normal sale de cómo cambia la posición entre píxeles vecinos. A radio
// 2500 la posición del mundo en float pierde precisión (≈0,0002 u), y cerca
// de la cámara eso daría caras con granitos. Por eso se usa la posición
// RELATIVA a la cámara, restada en el vertex shader (vértice por vértice el
// error es el mismo para todo el triángulo, que sigue siendo plano) y
// pequeña al interpolarse.
//
// Sale de `terrain.fmat` con `tools/fmat2gd.py`.
shader_type spatial;
render_mode cull_back, world_vertex_coords, fog_disabled, ambient_light_disabled, specular_disabled;

#include "motor.gdshaderinc"
#include "viento.gdshaderinc"
#include "motor_luz.gdshaderinc"

uniform vec4 u_wave_origin = vec4(0.0);
uniform vec4 u_wave_axis = vec4(1.0, 0.0, 0.0, 0.0);
uniform vec4 u_wave_side = vec4(0.0, 0.0, 1.0, 0.0);
uniform vec4 u_wave_phase = vec4(0.0);
uniform float u_cel = 1.0;
uniform float u_cel_soft = 0.04;
uniform float u_cel_mid = 0.7;
uniform float u_cel_gain = 0.8;
uniform vec3 u_cel_shadow = vec3(0.72, 0.8, 1.05);
uniform float u_cel_rim = 0.5;
uniform float u_cel_flat = 0.6;
uniform vec4 u_cel_wc = vec4(0.6, 0.6, 0.5, 0.5);
uniform float u_fade_cover = 1.0;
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
uniform vec4 u_weather_wet = vec4(0.0);
uniform vec4 u_weather_snow = vec4(0.0, 100000.0, 12500.0, 0.0);
uniform sampler2D u_shelter_map : hint_default_black, filter_linear, repeat_disable;
uniform vec4 u_shelter_axis1 = vec4(1.0, 0.0, 0.0, 12.0);
uniform vec4 u_shelter_axis2 = vec4(0.0, 0.0, 1.0, 4.0);
uniform vec3 u_shelter_origin = vec3(0.0);
uniform vec3 u_shelter_up = vec3(0.0, 1.0, 0.0);
uniform float u_shelter_cover = 0.0;
uniform vec4 u_under_water = vec4(0.0, 0.0, 1.0, 0.0);
uniform vec4 u_trail_box = vec4(0.0);
uniform vec4 u_trail_a0 = vec4(0.0);
uniform vec4 u_trail_a1 = vec4(0.0);
uniform vec4 u_trail_a2 = vec4(0.0);
uniform vec4 u_trail_a3 = vec4(0.0);
uniform vec4 u_trail_a4 = vec4(0.0);
uniform vec4 u_trail_a5 = vec4(0.0);
uniform vec4 u_trail_a6 = vec4(0.0);
uniform vec4 u_trail_a7 = vec4(0.0);
uniform vec4 u_trail_a8 = vec4(0.0);
uniform vec4 u_trail_a9 = vec4(0.0);
uniform vec4 u_trail_a10 = vec4(0.0);
uniform vec4 u_trail_a11 = vec4(0.0);
uniform vec4 u_trail_a12 = vec4(0.0);
uniform vec4 u_trail_a13 = vec4(0.0);
uniform vec4 u_trail_a14 = vec4(0.0);
uniform vec4 u_trail_a15 = vec4(0.0);
uniform vec4 u_trail_b0 = vec4(0.0);
uniform vec4 u_trail_b1 = vec4(0.0);
uniform vec4 u_trail_b2 = vec4(0.0);
uniform vec4 u_trail_b3 = vec4(0.0);
uniform vec4 u_trail_b4 = vec4(0.0);
uniform vec4 u_trail_b5 = vec4(0.0);
uniform vec4 u_trail_b6 = vec4(0.0);
uniform vec4 u_trail_b7 = vec4(0.0);
uniform vec4 u_trail_b8 = vec4(0.0);
uniform vec4 u_trail_b9 = vec4(0.0);
uniform vec4 u_trail_b10 = vec4(0.0);
uniform vec4 u_trail_b11 = vec4(0.0);
uniform vec4 u_trail_b12 = vec4(0.0);
uniform vec4 u_trail_b13 = vec4(0.0);
uniform vec4 u_trail_b14 = vec4(0.0);
uniform vec4 u_trail_b15 = vec4(0.0);

// Lo que `vertex()` le pasa a `fragment()`.
varying vec4 wl_v0;
varying vec4 wl_v1;
varying vec4 wl_v2;
varying vec4 wl_v3;
varying vec4 wl_v4;
varying vec4 wl_v5;
#define v_position wl_v1.xyz
#define v_normal wl_v2.xyz
#define v_color wl_v0.xyzw
#define v_relative_position wl_v3.xyz
#define v_pattern_position wl_v4.xyz
#define v_canopy wl_v5.xy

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
#define s_puddle_amount wl_f2.w
#define s_cave_amount wl_f3.w
#define s_cave_light wl_f6.xyz
#define s_ore_glow wl_f4.w
#define s_g_ndl wl_f5.w
#define s_wc_breath wl_f6.w
#define s_sun_face wl_f7.x

// ── Vértice ──

struct Vtx {
  vec3 relative_position;
  vec3 pattern_position;
  vec2 canopy;
};

// El vértice compacto de los parches (`rendimiento.md` §7.4,
// `TerrainVertexPack`): en `normal` vienen tres enteros de 24 bits,
// exactos en float, que se desarman con cuentas de float. Una normal de
// verdad mide 1; lo empacado, más de un millón (la marca): las rocas y
// lo picado, con este mismo material, siguen como siempre.
float OctSign(float x) { return x >= 0.0 ? 1.0 : -1.0; }

void Vertex(inout Vtx vx, inout VertexInputs vertex) {
  if (vertex.normal.z > 1000000.0) {
    vec3 pk = vertex.normal;
    float nu = floor(pk.x / 4096.0);
    float nv = pk.x - nu * 4096.0;
    vec2 e = vec2(nu, nv) / 4095.0 * 2.0 - 1.0;
    vec3 n = vec3(e, 1.0 - abs(e.x) - abs(e.y));
    if (n.z < 0.0) {
      n.xy = vec2((1.0 - abs(e.y)) * OctSign(e.x),
                  (1.0 - abs(e.x)) * OctSign(e.y));
    }
    n = normalize(n);
    float r = floor(pk.y / 4096.0);
    float g = pk.y - r * 4096.0;
    float c = pk.z - 1048576.0;
    float a = floor(c / 4096.0);
    float b = c - a * 4096.0;
    vertex.normal = n;
    vertex.world_normal = normalize(mat3(vertex.model_transform) * n);
    vertex.color = vec4(vec3(r, g, b) / 4095.0, a / 1000.0);
  }
  vx.relative_position = vertex.world_position - u_camera;
  vx.pattern_position = vertex.world_position - u_pattern_origin;
  vx.canopy = vertex.uv;
}

void vertex() {
  Vtx vx;
  VertexInputs vertex = WlVertexInputs(VERTEX, NORMAL, UV, UV2, CUSTOM0, CUSTOM1 * COLOR,
      MODEL_MATRIX, CAMERA_POSITION_WORLD);
  Vertex(vx, vertex);
  VERTEX = vertex.world_position;
  WL_POSITION
  NORMAL = vertex.world_normal;
  v_position = vertex.world_position;
  v_normal = vertex.world_normal;
  v_color = vertex.color;
  v_relative_position = vx.relative_position;
  v_pattern_position = vx.pattern_position;
  v_canopy = vx.canopy;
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
  vec2 canopy;
  float puddle_amount;
  float cave_amount;
  vec3 cave_light;
  float ore_glow;
  float g_ndl;
  float wc_breath;
  float sun_face;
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

// Cáusticas (`water.md` §6.2): la luz que las olas juntan en el fondo.
// Ondas cruzadas cuyo vector es entero por 2π/64: se repiten justo cada
// 64 u, así no saltan cuando `pattern_origin` avanza de 64 en 64. Las
// líneas claras salen donde la suma pasa por 0.
float Caustics(vec3 q, float t) {
  const float k = 6.2831853 / 64.0;
  float a = sin(dot(q, vec3(41.0, 17.0, 29.0) * k) + t * 1.1) +
      sin(dot(q, vec3(-23.0, 37.0, 19.0) * k) - t * 0.9) +
      sin(dot(q, vec3(13.0, -31.0, 43.0) * k) + t * 0.7);
  float b = sin(dot(q, vec3(-53.0, 11.0, 37.0) * k) - t * 1.3) +
      sin(dot(q, vec3(29.0, 47.0, -17.0) * k) + t * 1.0);
  float c1 = 1.0 - smoothstep(0.0, 0.55, abs(a));
  float c2 = 1.0 - smoothstep(0.0, 0.4, abs(b));
  return c1 * c1 * 0.7 + c2 * c2 * 0.5;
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

// El suelo donde hay pasto se pinta como pasto corto y tupido: más
// oscuro (lo hondo del manto, donde no entra tanta luz) y moteado de
// luz y sombra. Entre las matas ya no se ve un suelo liso.
vec3 Carpet(inout Pix pix, vec3 albedo, float dist) {
  // Pasto = el verde manda sobre el rojo y el azul.
  float grassy = smoothstep(0.03, 0.12, albedo.g - max(albedo.r, albedo.b));
  if (grassy <= 0.0) return albedo;
  vec3 q = pix.pattern_position;
  // Dos escalas: matitas (~0,14 u) y briznas (~0,05 u). Lejos se apagan
  // (más finas que un píxel titilan).
  float fine = 1.0 - smoothstep(6.0, 18.0, dist);
  float coarse = 1.0 - smoothstep(20.0, 60.0, dist);
  float n = 0.5;
  n += (CarpetNoise(q * 7.0, 448.0) - 0.5) * 0.9 * coarse;
  n += (CarpetNoise(q * 19.0, 1216.0) - 0.5) * 0.7 * fine;
  vec3 carpet = albedo * mix(0.62, 1.08, clamp(n, 0.0, 1.0));
  // Colores planos (cel shading): el moteado se apaga hacia el tono medio.
  carpet = mix(carpet, albedo * 0.86, u_cel_flat);
  // Lo lejano: el tono medio del manto (sin el moteado).
  carpet = mix(carpet, albedo * 0.86, 1.0 - coarse);
  // La mancha de viento sigue por el suelo más allá de las briznas
  // (`clima.md` §11.8); muy lejos se funde con el tono medio.
  float gone = 1.0 - smoothstep(180.0, 420.0, dist);
  if (gone > 0.0 && u_wave_axis.w > 0.0) {
    vec3 rel = pix.world_position - u_wave_origin.xyz;
    float wind = WindPatch(dot(rel, u_wave_axis.xyz), dot(rel, u_wave_side.xyz), u_wave_phase.xy);
    carpet *= 1.0 + (0.5 * wind * u_wave_axis.w - 0.06) * gone;
  }
  return mix(albedo, carpet, grassy);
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

// [layers]: cuánto se ven las vetas a lo largo del «arriba» (0 en la
// cueva: en una sala redonda salían como anillos concéntricos).
vec3 Stone(vec3 albedo, vec3 q, vec3 up, vec3 n, float dist, float layers) {
  float near = 1.0 - smoothstep(30.0, 90.0, dist);
  float big = CarpetNoise(q * 0.9, 4096.0);
  float band = sin(dot(q, up) * 9.0 + big * 5.0);
  float crack = 1.0 - abs(CarpetNoise(q * 1.5 + vec3(11.0), 4096.0) * 2.0 - 1.0);
  float lichen = smoothstep(0.62, 0.8, CarpetNoise(q * 1.7 + vec3(3.3), 4096.0));
  // Gris azulado con manchas cálidas y vetas claras; grietas oscuras.
  vec3 c = albedo * (0.82 + 0.36 * big);
  // Vetas cálidas y claras (como la piedra pintada de la referencia).
  c = mix(c, c * vec3(1.3, 1.18, 0.95), smoothstep(0.2, 0.9, band) * layers);
  c = mix(c, vec3(0.5, 0.48, 0.36), lichen * 0.3);
  c *= 1.0 - smoothstep(0.93, 0.995, crack) * 0.3 * near;
  // Arriba, donde da el cielo, más clara y cálida (piedra al sol).
  c *= 0.9 + 0.25 * smoothstep(0.2, 0.9, dot(n, up));
  return c;
}

vec3 Bark(vec3 albedo, vec3 q, vec3 up) {
  vec3 flat_q = q - up * dot(q, up);
  float streak = CarpetNoise(flat_q * 14.0 + up * dot(q, up) * 1.2, 4096.0);
  return albedo * (0.7 + 0.55 * streak);
}

// Ondas de gotas en un charco: anillos que nacen y se abren, uno por
// celda de 0,35 u (posición del centro y fase al azar). Devuelve la
// inclinación de la normal en el plano del suelo.
vec3 RainRipples(vec3 q, vec3 up, float rain) {
  vec3 ax = normalize(cross(up, abs(up.y) < 0.9 ? vec3(0.0, 1.0, 0.0)
                                                : vec3(1.0, 0.0, 0.0)));
  vec3 ay = cross(up, ax);
  vec2 uv = vec2(dot(q, ax), dot(q, ay)) / 0.35;
  vec3 tilt = vec3(0.0);
  for (int k = 0; k < 2; k++) {
    vec2 g = uv + vec2(float(k) * 0.5);
    vec2 cell = floor(g);
    vec2 f = g - cell;
    float h = CloudHash(vec3(cell, float(k) * 7.0));
    float h2 = CloudHash(vec3(cell + vec2(13.0), 3.0));
    // Solo algunas celdas tienen gota (más con más lluvia).
    if (h2 > rain) continue;
    vec2 c = vec2(0.25 + 0.5 * h, 0.25 + 0.5 * h2);
    vec2 d = f - c;
    float r = length(d);
    float age = fract(u_time * 0.9 + h * 7.0);
    float ring = age * 0.42;
    float w = exp(-(r - ring) * (r - ring) * 900.0) * (1.0 - age);
    vec2 dir = r > 1e-4 ? d / r : vec2(0.0);
    tilt += (ax * dir.x + ay * dir.y) * w * 0.6;
  }
  return tilt;
}

// Techos de la lluvia (`clima.md` §10.11): el alto del techo (u,
// relativo a shelter_origin) en uv del mapa.
float ShelterRoof(vec2 uv) {
  float r = u_shelter_axis2.w;
  return texture(u_shelter_map, uv).r * 2.0 * r - r;
}

// Cuánto le llueve al suelo en p (0 bajo techo, 1 al aire): dentro del
// mapa, si el techo de su columna está claramente encima; afuera, lo
// que tenga encima la cámara.
float ShelterOpenGround(vec3 p) {
  vec3 d = p - u_shelter_origin;
  float span = u_shelter_axis1.w;
  vec2 uv = vec2(dot(d, u_shelter_axis1.xyz),
                 dot(d, u_shelter_axis2.xyz)) / span + 0.5;
  float h = dot(d, u_shelter_up);
  float inside = 1.0 - smoothstep(0.12, 0.4, ShelterRoof(uv) - h);
  float edge = smoothstep(0.4, 0.48, max(abs(uv.x - 0.5), abs(uv.y - 0.5)));
  return mix(inside, 1.0 - u_shelter_cover, edge);
}

// Salpicaduras de la lluvia en el suelo (`clima.md` §10.10): en celdas
// de 0,22 u, una corona chica que se abre y se apaga en 0,14 s. Más
// celdas con más lluvia.
float RainSplash(vec3 q, vec3 up, float rain) {
  vec3 ax = normalize(cross(up, abs(up.y) < 0.9 ? vec3(0.0, 1.0, 0.0)
                                                : vec3(1.0, 0.0, 0.0)));
  vec3 ay = cross(up, ax);
  vec2 uv = vec2(dot(q, ax), dot(q, ay)) / 0.22;
  vec2 cell = floor(uv);
  vec2 f = uv - cell;
  float h = CloudHash(vec3(cell, 21.0));
  float h2 = CloudHash(vec3(cell + vec2(5.0), 9.0));
  if (h2 > rain * 0.8) return 0.0;
  float age = fract(u_time * 1.7 + h * 11.0);
  if (age > 0.14) return 0.0;
  float a = age / 0.14;
  vec2 c = vec2(0.2 + 0.6 * h, 0.2 + 0.6 * fract(h * 7.3));
  float ring = abs(length(f - c) - a * 0.22);
  return (1.0 - smoothstep(0.0, 0.05, ring)) * (1.0 - a);
}

// Una huella en la nieve (`clima.md` §10.8): cuánto bajó la nieve en q
// (0..1) por el tramo a→b. Angosto (medio ancho < 0,12 u, el viajero):
// pisadas alternadas; ancho (criaturas): surco.
float SnowTrail(vec4 a, vec4 b, vec3 q, vec3 up) {
  if (b.w <= 0.0) return 0.0;
  vec3 ab = b.xyz - a.xyz;
  float l2 = dot(ab, ab);
  float u = l2 > 1e-8 ? clamp(dot(q - a.xyz, ab) / l2, 0.0, 1.0) : 0.0;
  vec3 off = q - (a.xyz + ab * u);
  off -= up * dot(off, up);
  float w = a.w;
  float d = length(off);
  if (d > w) return 0.0;
  if (w > 0.12) return (1.0 - smoothstep(w * 0.55, w, d)) * b.w;
  float l = sqrt(l2);
  vec3 dir = l > 1e-4 ? ab / l : vec3(0.0);
  vec3 side = cross(up, dir);
  float s = u * l;
  const float stride = 0.075;
  float idx = floor(s / stride);
  float sgn = mod(idx, 2.0) * 2.0 - 1.0;
  float along = s - (idx + 0.5) * stride;
  float across = dot(off, side) - sgn * w * 0.45;
  float e = (along * along) / (0.032 * 0.032) +
            (across * across) / (0.017 * 0.017);
  return (1.0 - smoothstep(0.55, 1.0, e)) * b.w;
}

// Lo que bajaron todas las huellas en q.
float SnowPress(vec3 q, vec3 up) {
  vec4 box = u_trail_box;
  if (box.w <= 0.0 || length(q - box.xyz) > box.w) return 0.0;
  float press = 0.0;
  press = max(press, SnowTrail(u_trail_a0, u_trail_b0, q, up));
  press = max(press, SnowTrail(u_trail_a1, u_trail_b1, q, up));
  press = max(press, SnowTrail(u_trail_a2, u_trail_b2, q, up));
  press = max(press, SnowTrail(u_trail_a3, u_trail_b3, q, up));
  press = max(press, SnowTrail(u_trail_a4, u_trail_b4, q, up));
  press = max(press, SnowTrail(u_trail_a5, u_trail_b5, q, up));
  press = max(press, SnowTrail(u_trail_a6, u_trail_b6, q, up));
  press = max(press, SnowTrail(u_trail_a7, u_trail_b7, q, up));
  press = max(press, SnowTrail(u_trail_a8, u_trail_b8, q, up));
  press = max(press, SnowTrail(u_trail_a9, u_trail_b9, q, up));
  press = max(press, SnowTrail(u_trail_a10, u_trail_b10, q, up));
  press = max(press, SnowTrail(u_trail_a11, u_trail_b11, q, up));
  press = max(press, SnowTrail(u_trail_a12, u_trail_b12, q, up));
  press = max(press, SnowTrail(u_trail_a13, u_trail_b13, q, up));
  press = max(press, SnowTrail(u_trail_a14, u_trail_b14, q, up));
  press = max(press, SnowTrail(u_trail_a15, u_trail_b15, q, up));
  return press;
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

// --- Paredes de roca (`worldgen.md` §23) ------------------------------
// Un bloque de roca: la celda de Voronoi más cercana le da a todo su
// pedazo una inclinación y un tono. xyz inclinación (±0,5), w tono (±0,5).
vec4 RockBlock(vec3 p, float size) {
  vec3 q = p / size;
  vec3 b = floor(q - 0.5), id = b;
  float best = 10.0;
  for (int i = 0; i < 8; i++) {
    vec3 c = b + vec3(float(i & 1), float((i >> 1) & 1), float(i >> 2));
    vec3 d = c + 0.15 + 0.7 * vec3(CarpetHash(c, 4096.0), CarpetHash(c + vec3(17.0), 4096.0),
                                   CarpetHash(c + vec3(41.0), 4096.0)) - q;
    float dd = dot(d, d);
    if (dd < best) { best = dd; id = c; }
  }
  return vec4(CarpetHash(id + vec3(5.0), 4096.0), CarpetHash(id + vec3(23.0), 4096.0),
              CarpetHash(id + vec3(59.0), 4096.0), CarpetHash(id + vec3(83.0), 4096.0)) - 0.5;
}

// En una pared la malla tiene uno o dos vértices de alto: lo que se pinta en
// ellos se estira como una cortina. Aquí la roca se calcula en cada píxel:
// bloques de tres tamaños (cada uno se apaga antes de medir pocos píxeles) y
// capas anchas torcidas.
vec3 Cliff(inout Pix pix, vec3 albedo, vec3 up, float dist, inout vec3 n) {
  vec3 soft = pix.world_normal;
  float steep = 1.0 - smoothstep(0.66, 0.86, dot(soft, up));
  steep *= 1.0 - smoothstep(0.0, 0.07, albedo.g - max(albedo.r, albedo.b));
  if (steep < 0.01) return albedo;
  float h = length(pix.world_position) - u_weather_snow.z;
  // Más altos que anchos.
  vec3 p = pix.world_position - up * (h * 0.45);
  float small = 1.0 - smoothstep(70.0, 200.0, dist);
  float mid = 1.0 - smoothstep(700.0, 1600.0, dist);
  float big = smoothstep(150.0, 600.0, dist);
  vec4 b = vec4(0.0);
  if (small > 0.0) b += RockBlock(p, 2.6) * 0.55 * small;
  if (mid > 0.0) b += RockBlock(p, 13.0) * mid;
  if (big > 0.0) b += RockBlock(p, 55.0) * big;
  vec3 facet = normalize(soft + 0.75 * b.xyz);
  float warp = CloudNoise(p * (1.0 / 70.0));
  float layer = CloudNoise(vec3((h + warp * 40.0) * (1.0 / 13.0), 3.5, 7.5)) - 0.5;
  layer *= 1.0 - smoothstep(1500.0, 4000.0, dist);
  // El sol del cel casi no mira la normal del suelo: la cara de cada bloque va en el tono.
  float face = 0.30 * dot(facet - soft, normalize(u_sun_dir)) + 0.22 * dot(facet - soft, up);
  float tone = 1.0 + 0.16 * b.w + 0.85 * face + 0.34 * layer;
  vec3 rock = albedo * tone * (1.0 + vec3(0.07, 0.01, -0.07) * (layer * 2.0 + b.w));
  // En la nieve, apenas.
  float snowy = smoothstep(0.5, 0.8, min(albedo.r, min(albedo.g, albedo.b)));
  steep *= 1.0 - 0.75 * snowy;
  n = normalize(mix(n, facet, steep));
  return mix(albedo, rock, steep);
}

void Surface(inout Pix pix, inout MaterialInputs material) {
  vec3 v = pix.relative_position;
  vec3 n = cross(dFdx(v), dFdy(v));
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
  if (abs(u_fade_cover - 1.0) > 0.001) {
    float dither = fract(52.9829189 *
        fract(dot(pix.frag_coord.xy, vec2(0.06711056, 0.00583715))));
    float cover = u_fade_cover;
    if (cover > 1.0 ? dither < cover - 1.0 : dither >= cover) {
      material.base_color = vec4(0.0);
      { pix.dead = true; return; }
    }
  }
  vec4 vc = pix.vertex_color;
  // Lo hundido bajo un trozo picado (alfa 0, `cuevas_v2.md` §5): no se
  // dibuja. Así el parche hundido nunca corta un túnel hondo.
  if (vc.a < 0.2) {
    material.base_color = vec4(0.0);
    { pix.dead = true; return; }
  }
  vec3 up_here = normalize(pix.world_position);
  vec3 albedo;
  float wet = 0.0;
  // Pared de cueva (alfa 0,55, `picar.md` §15.3): piedra con caras
  // bien marcadas aunque no le dé el sol.
  float cave_wall = 0.0;
  if (vc.a > 0.8) {
    albedo = Cliff(pix, vc.rgb, up_here, length(v), n);
    albedo = Carpet(pix, albedo, length(v));
    // Suelo mojado: más oscuro y algo más brillante (`clima.md` §10.6).
    wet = u_weather_wet.x;
    if (wet > 0.001) {
      albedo *= 1.0 - 0.3 * wet;
      // Charco donde la máscara supera lo que falta de mojado; borde
      // con algo de ruido para que no siga las aristas de la malla.
      float mask = clamp((1.0 - vc.a) / 0.15, 0.0, 1.0);
      float edge = CarpetNoise(pix.pattern_position * 2.3, 4096.0) * 0.12;
      float th = 1.02 - 0.95 * wet;
      pix.puddle_amount = smoothstep(th, th + 0.06, mask + edge - 0.06) *
          (1.0 - smoothstep(60.0, 120.0, length(v)));
    }
  } else if (vc.a > 0.45 && pix.canopy.y > 1.5 && pix.canopy.y < 3.5) {
    // Roca horneada (`cuevas_v2.md` §13.4, como Minecraft), antes de la
    // piedra de siempre (sin pagar sus vetas y relieve): adentro, nada
    // de sol, cielo, cel ni relieve: el color de la faceta por la luz
    // que trae el vértice. Se funde con lo de afuera por la luz de cielo.
    float sky_l = clamp(pix.canopy.x, 0.0, 1.0);
    float block_l = clamp(pix.canopy.y - 2.0, 0.0, 1.0);
    pix.cave_amount = 1.0 - smoothstep(0.55, 0.95, sky_l);
    // El color, igual adentro y afuera (sin vetas ni grietas que se
    // leían como remolinos): ±8 % por celda y la cara según mira,
    // como las caras de Minecraft (arriba clara, abajo oscura, y los
    // costados según el lado).
    // Facetas grandes (roca low-poly): la celda de Voronoi de ~1,3 u
    // (8 vecinos) le da a todo su pedazo un tono y una normal inclinada
    // fijos; sus bordes son polígonos irregulares, no anillos.
    vec3 fq = pix.world_position * (1.0 / 1.3);
    vec3 fb = floor(fq - 0.5);
    vec3 fid = fb;
    float fbest = 10.0;
    for (float fx = 0.0; fx < 2.0; fx += 1.0) {
      for (float fy = 0.0; fy < 2.0; fy += 1.0) {
        for (float fz = 0.0; fz < 2.0; fz += 1.0) {
          vec3 fc = fb + vec3(fx, fy, fz);
          vec3 fj = vec3(CarpetHash(fc, 4096.0),
                         CarpetHash(fc + vec3(17.0), 4096.0),
                         CarpetHash(fc + vec3(41.0), 4096.0));
          vec3 fd = fc + 0.15 + 0.7 * fj - fq;
          float dd = dot(fd, fd);
          if (dd < fbest) {
            fbest = dd;
            fid = fc;
          }
        }
      }
    }
    vec3 tilt = vec3(CarpetHash(fid + vec3(5.0), 4096.0),
                     CarpetHash(fid + vec3(23.0), 4096.0),
                     CarpetHash(fid + vec3(59.0), 4096.0)) - 0.5;
    vec3 facet_n = normalize(flat_n + 0.55 * tilt);
    float tone = 0.9 + 0.2 * CarpetHash(fid + vec3(83.0), 4096.0);
    vec3 side = normalize(cross(up_here, vec3(0.0, 0.0, 1.0)) + vec3(1e-4));
    float face = 0.78 + 0.24 * dot(facet_n, up_here) +
        0.1 * dot(facet_n, side);
    albedo = vc.rgb * tone * face;
    // La mena (alfa 0,52, `oreAlpha`): borde neto, su color vivo, un
    // brillo de faceta hacia el ojo y algo de luz propia (las vetas que
    // brillan, `progresion_y_automatizacion.md` fase C).
    float ore = 1.0 - smoothstep(0.528, 0.538, vc.a);
    if (ore > 0.0) {
      vec3 vivid = vc.rgb / max(max(vc.r, max(vc.g, vc.b)), 0.05);
      vec3 to_eye_o = normalize(-v);
      float glint = pow(max(dot(reflect(-to_eye_o, facet_n), to_eye_o), 0.0), 12.0);
      albedo = mix(albedo, vivid * 0.45 * tone, ore);
      pix.ore_glow = ore * (0.05 + 0.7 * glint);
    }
    n = flat_n;
    cave_wall = 0.0;
    // La curva de Minecraft (más oscuro en lo bajo): x / (2 − x).
    float sky_c = sky_l / (2.0 - sky_l);
    float block_c = block_l / (2.0 - block_l);
    const vec3 kLumaC = vec3(0.299, 0.587, 0.114);
    float day = clamp(dot(u_fill_color, kLumaC) / 0.45, 0.12, 1.2);
    pix.cave_light = vec3(0.50, 0.55, 0.64) +
        vec3(0.95, 0.9, 0.8) * (sky_c * day) +
        vec3(1.0, 0.8, 0.56) * (block_c * 0.95);
  } else if (vc.a > 0.45) {
    vec3 q = pix.pattern_position;
    float near = 1.0 - smoothstep(25.0, 70.0, length(v));
    // Piedra tallada: caras planas (como las losas de la referencia), no
    // un huevo liso; encima, el relieve de vetas y grietas.
    // Roca a cielo abierto de una boca o un barranco (alfa 0,57,
    // `cuevas_v2.md` §15): la normal suave de la malla con relieve. Las
    // caras chicas de las capas de 0,15 u se leían como anillos y un
    // remolino; así se lee la roca grande. Las dos se funden de una a
    // la otra (0,55 → 0,57): con 0,66 el alfa de un triángulo entre
    // las dos pasaba por la piedra de la escenografía (0,6) y salían
    // líneas azules onduladas (§13.5).
    float dig_rock = 1.0 - step(0.585, vc.a);
    float open_rock = smoothstep(0.55, 0.57, vc.a) * dig_rock;
    cave_wall = (1.0 - smoothstep(0.55, 0.57, vc.a)) * dig_rock;
    vec3 soft_n = pix.world_normal;
    if (dot(soft_n, v) > 0.0) soft_n = -soft_n;
    n = normalize(mix(n, flat_n, 0.75 + 0.25 * cave_wall));
    n = normalize(mix(n, soft_n, open_rock));
    // En la cueva, sin relieve ni grietas pintadas: con la luz de frente
    // se veían como gusanos oscuros; las caras planas ya la tallan.
    n = Bump(n, v, StoneHeight(q, up_here),
             (0.25 + 0.35 * open_rock) * near * (1.0 - cave_wall));
    if (dot(n, v) > 0.0) n = -n;
    albedo = Stone(vc.rgb, q, up_here, n, length(v) + 90.0 * cave_wall,
                   1.0 - cave_wall);
    albedo = mix(albedo, vc.rgb * 0.85, u_cel_flat * 0.7);
  } else {
    albedo = Bark(vc.rgb, pix.pattern_position, up_here);
    albedo = mix(albedo, vc.rgb * 0.85, u_cel_flat * 0.7);
  }
  // Alfombra de copas (`scenery_v2.md` §19): donde los impostores se
  // achican y se van (820–900 u), el bosque sigue pintado en el suelo:
  // verde vivo de copas (más hondo en los pinares), en manchas de
  // ~45 u (grupos de copas y claros). Entra antes (650–850 u), debajo
  // de los impostores, así nunca queda el suelo pelado.
  if (pix.canopy.y > 9.5 && pix.canopy.x > 0.01) {
    float far = smoothstep(650.0, 850.0, length(v));
    if (far > 0.0) {
      float clump = CloudNoise(pix.world_position * (1.0 / 45.0));
      float pine = clamp(pix.canopy.y - 10.0, 0.0, 1.0);
      vec3 crowns = mix(vec3(0.05, 0.36, 0.085), vec3(0.025, 0.24, 0.09), pine);
      crowns *= 0.72 + 0.56 * clump;
      float cover = clamp(pix.canopy.x * (0.75 + 0.5 * clump), 0.0, 1.0);
      albedo = mix(albedo, crowns, cover * far);
    }
  }
  // Charco: agua quieta y plana sobre el suelo (refleja el cielo), con
  // ondas mientras llueve.
  if (pix.puddle_amount > 0.0) {
    vec3 flat_up = up_here;
    float rain = u_weather_wet.y;
    if (rain > 0.01 && length(v) < 25.0) {
      flat_up = normalize(flat_up + RainRipples(pix.pattern_position, up_here, rain));
    }
    n = normalize(mix(n, flat_up, pix.puddle_amount));
    albedo = mix(albedo, albedo * 0.35 + vec3(0.01, 0.015, 0.02), pix.puddle_amount);
  }
  // Lluvia que salpica en el suelo (no en el charco, que hace anillos).
  float rain_now = u_weather_wet.y;
  if (rain_now > 0.02 && vc.a > 0.45 && length(v) < 18.0) {
    float sp = RainSplash(pix.pattern_position, up_here, rain_now) *
               (1.0 - pix.puddle_amount) * (1.0 - smoothstep(10.0, 18.0, length(v))) *
               ShelterOpenGround(pix.world_position) * (1.0 - pix.cave_amount);
    albedo = mix(albedo, vec3(0.78, 0.84, 0.9), sp * 0.55);
  }
  // Nieve (`clima.md` §10.8): la fresca cubre lo poco empinado sobre la
  // cota; la de siempre (la de las cimas, en el color) también guarda
  // huellas. Facetada como el terreno.
  vec4 sn = u_weather_snow;
  float snow = 0.0;
  if (sn.x > 0.001) {
    float alt = length(pix.world_position) - sn.z;
    float cold = smoothstep(sn.y - 8.0, sn.y + 8.0, alt);
    // Con la normal suave: con la de cada cara, en una ladera unas juntaban
    // nieve y la de al lado no, como un mosaico.
    float flatness = smoothstep(0.5, 0.82, dot(vc.a > 0.8 ? normalize(pix.world_normal) : flat_n, up_here));
    // La roca picada de una boca o un barranco (alfa 0,55–0,585) no
    // junta nieve fresca: la boca se leía como un cuenco blanco
    // (`cuevas_v2.md` §13.10).
    float carved_rock = step(0.5, vc.a) * (1.0 - step(0.585, vc.a));
    float lay = sn.x * cold * flatness * (1.0 - carved_rock);
    if (lay > 0.001) {
      float grain = CloudNoise(pix.pattern_position * 0.7) - 0.5;
      snow = smoothstep(0.18, 0.5, lay + grain * 0.35 * (1.0 - lay));
    }
  }
  float old_snow = vc.a > 0.45
      ? smoothstep(0.76, 0.86, min(vc.r, min(vc.g, vc.b))) : 0.0;
  if (snow > 0.0) {
    pix.puddle_amount *= 1.0 - snow;
    wet *= 1.0 - snow;
    vec3 white = vec3(0.9, 0.93, 0.97) *
        (0.96 + 0.08 * CarpetNoise(pix.pattern_position * 3.1, 4096.0));
    albedo = mix(albedo, white, snow);
    n = normalize(mix(n, flat_n, snow));
  }
  float deep = max(snow, old_snow);
  if (deep > 0.01 && length(v) < 45.0) {
    float press = SnowPress(pix.pattern_position, up_here) * deep;
    // La huella: sombra azulada adentro (la nieve apretada).
    albedo = mix(albedo, albedo * vec3(0.6, 0.68, 0.82), press * 0.75);
  }
  // Bajo una nube no llega el sol directo: más oscuro y más azul.
  float shade = CloudShadow(pix.world_position);
  material.base_color = vec4(albedo * (1.0 - 0.5 * shade), 1.0);
  material.normal = n;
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
  // Más luz en la sombra (0,46 → 0,62) y el velo del color del cielo, no
  // gris (`iluminacion.md` §2).
  vec3 fill = albedo * (ambient * (0.62 - 0.4 * lit) +
      LcVeil(u_fill_color, 0.08) * (1.0 - lit));
  // En la cueva no hay sol que marque las caras: cada faceta se aclara
  // u oscurece según mira hacia el ojo (como una linterna), y la roca
  // se lee tallada.
  fill *= mix(1.0, 0.45 + 0.85 * max(dot(n, normalize(-v)), 0.0), cave_wall);
  // Borde de luz en los contornos (colinas y crestas recortadas contra
  // el cielo), más fuerte del lado del sol.
  vec3 to_eye = normalize(-v);
  float rim = pow(1.0 - clamp(dot(n, to_eye), 0.0, 1.0), 4.0);
  float sun_side = 0.4 + 0.6 * max(dot(-to_eye, sun) * 0.5 + 0.5, 0.0);
  material.emissive = fill + u_rim_color * rim * sun_side * 0.18;
  // Adentro, la luz horneada en lugar del relleno del cielo.
  material.emissive = mix(material.emissive, albedo * pix.cave_light, pix.cave_amount) +
      albedo * pix.ore_glow;
  // Bajo el titán del cielo también se tapa buena parte del cielo:
  // menos relleno (`colosales.md` §12.3).
  material.emissive *= 1.0 - TitanGroundShadow(pix.world_position) *
      (abs(u_titan_ground_axis.w) > 1.5 ? 0.0 : 0.45);
  // Prueba (`--sombra-titan-roja`, `colosales.md` §12.7): con la fuerza
  // en negativo, la mancha del titán en rojo puro.
  if (u_titan_ground_axis.w < 0.0) {
    material.emissive += vec3(4.0, 0.0, 0.0) *
        step(0.02, TitanGroundShadow(pix.world_position));
  }
  material.roughness = 0.95;
  // Pasto y roca casi no brillan. Con el brillo normal, mirando el suelo
  // de canto reflejaba el cielo y se veía un velo blanquecino.
  material.specular = 0.15;
  // Mojado: un poco más de brillo (sin llegar al velo); el charco es un
  // espejo (refleja el cielo del entorno).
  material.roughness = mix(0.95 - 0.3 * wet, 0.05, pix.puddle_amount);
  material.specular = mix(0.15 + 0.12 * wet, 1.0, pix.puddle_amount);
  material.metallic = 0.0;
}
float WcBreath(inout Pix pix) {
  if (pix.wc_breath > 1e8) {
    pix.wc_breath = (CloudNoise(pix.world_position * 0.035) - 0.5) * 0.35 *
        u_cel_wc.x;
  }
  return pix.wc_breath;
}

vec3 Watercolor(inout Pix pix, vec3 color, vec3 albedo, float lit) {
  vec4 wc = u_cel_wc;
  // Sin `fwidth` (da 0 tras un `discard`, `iluminacion.md` §1).
  float edge = LcTerminator(pix.g_ndl) * u_cel;
  color *= mix(vec3(1.0), vec3(0.6, 0.58, 0.72), edge * wc.y);
  vec2 fc = pix.frag_coord.xy;
  float paper = WcNoise2(fc / 2.5 + vec2(6.85)) * 0.6 +
      WcNoise2(fc / 37.0 + vec2(102.75)) * 0.4;
  // Grano suave y leve en la sombra: duro se veía como puntitos.
  float grain = smoothstep(0.3, 0.95, WcNoise2(fc / 1.6 + vec2(47.95)));
  color *= 1.0 - wc.z * (0.1 * (paper - 0.5) + 0.035 * grain * (1.0 - lit));
  // Mismo brillo, más color: la sombra de acuarela es un lavado claro.
  // (La primera versión también oscurecía y las sombras de las nubes
  // salían verde oscuro.)
  const vec3 kLuma = vec3(0.299, 0.587, 0.114);
  float lum = dot(color, kLuma);
  float wet = wc.w * (1.0 - lit) * u_cel;
  // De noche no satura (el pasto brillaba lima): solo con luz de día.
  wet *= smoothstep(0.04, 0.18, lum);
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
        clamp((local_ndl + 0.3) / 1.3, 0.0, 1.0);
    // La fogata y la antorcha se ven en el charco (`clima.md` §10.6):
    // un camino de luz que las ondas parten.
    vec3 toward_eye = normalize(u_camera - pix.world_position);
    float mirror = max(dot(reflect(-toward_eye, material.normal), light.light_vector), 0.0);
    vec3 glow = light.color * light.distance_attenuation;
    glow /= max(1.0, max(glow.r, max(glow.g, glow.b)));
    local.specular = glow * (pix.puddle_amount * (0.9 * pow(mirror, 90.0) + 0.12 * pow(mirror, 12.0)));
    return local;
  }
  // Terreno: con la normal de cada faceta, las bandas salían como
  // parches de triángulos; se mezcla con el "arriba" del suelo.
  vec3 cel_n = normalize(mix(light.normal, normalize(pix.world_position), 0.85));
  float ndl = dot(cel_n, light.light_vector);
  float grazing = WlGrazing(pix.world_position);
  ndl += WcBreath(pix) * (1.0 - 0.7 * grazing);
  // Sin cel (slider «Intensidad» en 0): luz realista con la normal de
  // cada faceta, se ve el relieve; con cel, el manto parejo de dos tonos.
  float lambert = max(dot(light.normal, light.light_vector), 0.0) *
      light.shadow * light.cone_attenuation;
  float soft = max(max(u_cel_soft * 1.0, 0.002), 0.12 * grazing);
  pix.sun_face = smoothstep(0.05 - soft, 0.05 + soft, ndl);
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
  float radius = length(pix.world_position);
  float dry = smoothstep(sea - 1.5, sea - 0.1, radius);
  float under = (0.55 + 0.45 * ndl) * light.cone_attenuation *
      u_cel_gain;
  // Con la cámara bajo el agua (`water.md` §6.2), el fondo de un lago
  // (sobre el nivel del mar) también va con la luz de abajo, y todo lo
  // sumergido cerca lleva cáusticas: más fuertes en lo bajo y donde da
  // el sol de frente.
  vec4 uw = u_under_water;
  if (uw.y > 0.0) {
    float near = 1.0 - smoothstep(25.0, 45.0, length(pix.relative_position));
    float lake = uw.y * near * smoothstep(uw.x - 0.15, uw.x - 0.8, radius);
    dry = min(dry, 1.0 - lake);
    float depth = max(uw.x - radius, 0.0);
    float caustic = Caustics(pix.pattern_position, u_time) *
        uw.y * uw.z * near * (1.0 - dry) * exp(-depth * 0.18) *
        smoothstep(0.0, 0.35, ndl);
    under *= 1.0 + 1.6 * caustic;
  }
  k = mix(under, k, dry);
  // En la cueva horneada no entra el sol (las cuevas no proyectan
  // sombra, §13.6).
  k *= 1.0 - pix.cave_amount;
  LightTerms terms;
  terms.diffuse = material.base_color.rgb * (1.0 / 3.14159265) *
      light.color * k;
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
                  u_cel * (1.0 - lit) * (1.0 - pix.cave_amount));
  vec3 color = r.direct_diffuse + r.direct_specular +
      (r.indirect_diffuse + r.emissive) * tint + r.indirect_specular;
  // Contraste cálido / frío (`iluminacion.md` §5).
  color = LcTemperature(color, r.direct_diffuse, material.base_color.rgb,
                        u_fill_color, lit, 1.0 - pix.cave_amount);
  // Lo gris (roca, tierra) a la sombra conserva su color: el relleno del
  // cielo y el tinte frío se sumaban y una ladera mojada salía azul marino.
  vec3 own = material.base_color.rgb;
  float hi = max(own.r, max(own.g, own.b));
  float grey = 1.0 - smoothstep(0.2, 0.64,
      (hi - min(own.r, min(own.g, own.b))) / max(hi, 1e-3));
  float by_day = smoothstep(0.08, 0.3, dot(u_fill_color, vec3(0.299, 0.587, 0.114)));
  float calm = grey * (1.0 - lit) * by_day * (1.0 - pix.cave_amount) * u_cel;
  color = mix(color, dot(color, vec3(0.299, 0.587, 0.114)) *
      vec3(0.98, 1.0, 1.1) * 1.7, 0.75 * calm);
  // Brillo de contorno en las siluetas que reciben sol; más fuerte
  // mirando hacia el sol (contraluz dorado de BotW). Borde neto.
  vec3 to_eye = normalize(u_camera - pix.world_position);
  vec3 rim_n = normalize(mix(material.normal, normalize(pix.world_position), 0.5));
  float edge = 1.0 - clamp(dot(rim_n, to_eye), 0.0, 1.0);
  float rim = smoothstep(0.72, 0.8, edge);
  float toward_sun = clamp(dot(-to_eye, normalize(u_sun_dir)) * 0.5 + 0.5, 0.0, 1.0);
  color += material.base_color.rgb * wl_sun_light.rgb *
      (rim * mix(0.25, 1.0, toward_sun) * lit * u_cel_rim * 0.7);
  if (pix.cave_amount < 0.999) {
    color = mix(Watercolor(pix, color, material.base_color.rgb, lit), color,
                pix.cave_amount);
  }
  // Destello del sol en los charcos.
  if (pix.puddle_amount > 0.0) {
    vec3 rd = reflect(-to_eye, material.normal);
    // El cielo entero en el agua quieta: de frente algo, de canto casi
    // todo. El reflejo del motor va atenuado como relleno y el charco se
    // leía como una mancha oscura.
    float facing = clamp(dot(to_eye, material.normal), 0.0, 1.0);
    vec3 above = normalize(wl_env_transform * rd);
    above.y = abs(above.y);
    // Sin el sol del cielo en degradé: mientras llueve está tapado.
    vec3 sky = mix(wl_sky_horizon.rgb, wl_sky_zenith.rgb, sqrt(above.y));
    color = mix(color, sky * 0.9,
                pix.puddle_amount * mix(0.22, 0.9, pow(1.0 - facing, 2.5)));
    float glint = pow(max(dot(rd, normalize(u_sun_dir)), 0.0), 600.0);
    color += wl_sun_light.rgb * glint * 4.0 * pix.puddle_amount *
        (1.0 - smoothstep(0.0, 0.25, u_weather_wet.y));
  }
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
  pix.canopy = v_canopy;
  pix.puddle_amount = 0.0;
  pix.cave_amount = 0.0;
  pix.cave_light = vec3(0.0);
  pix.ore_glow = 0.0;
  pix.g_ndl = 1.0;
  pix.wc_breath = 1e9;
  pix.sun_face = 1.0;
  MaterialInputs material = InitMaterialInputs(pix.world_normal);
  Surface(pix, material);
  if (pix.dead) discard;
  IndirectTerms ind = IndirectLight(material, pix.world_normal, pix.view_direction, WL_AO);
  m_base_color = material.base_color;
  m_normal = material.normal;
  m_side = (FRONT_FACING == (determinant(mat3(MODEL_MATRIX)) < 0.0)) ? 1.0 : -1.0;
  m_emissive = material.emissive;
  m_surface = vec3(material.roughness, material.metallic, material.specular);
  m_indirect_diffuse = ind.diffuse;
  m_indirect_specular = ind.specular;
  s_puddle_amount = pix.puddle_amount;
  s_cave_amount = pix.cave_amount;
  s_cave_light = pix.cave_light;
  s_ore_glow = pix.ore_glow;
  s_g_ndl = pix.g_ndl;
  s_wc_breath = pix.wc_breath;
  s_sun_face = pix.sun_face;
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
  pix.canopy = v_canopy;
  pix.puddle_amount = s_puddle_amount;
  pix.cave_amount = s_cave_amount;
  pix.cave_light = s_cave_light;
  pix.ore_glow = s_ore_glow;
  pix.g_ndl = s_g_ndl;
  pix.wc_breath = s_wc_breath;
  pix.sun_face = s_sun_face;
  MaterialInputs material = InitMaterialInputs(m_normal);
  material.base_color = m_base_color;
  material.emissive = m_emissive;
  material.roughness = m_surface.x;
  material.metallic = m_surface.y;
  material.specular = m_surface.z;
  LightContext light = WlLightContext(LIGHT_IS_DIRECTIONAL, LIGHT_COLOR, ATTENUATION,
      (INV_VIEW_MATRIX * vec4(LIGHT, 0.0)).xyz, m_normal, pix.view_direction, WlGroundNormal(pix.world_normal, v_position));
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
