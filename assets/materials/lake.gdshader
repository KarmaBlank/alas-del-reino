// Lagos de montaña (`docs/specs/worldgen.md` §13.3): un disco plano a su
// propio nivel. Refleja la escena con su espejo plano (`water.md` §14: el
// lago más cercano tiene un `PlanarReflectorComponent` en su plano), las
// nubes como el mar, el cielo de respaldo y el brillo del sol; los rizos
// crecen con el viento y rompen el reflejo. Deja ver el fondo turquesa
// cuando se mira desde arriba.
//
// `lit` solo porque el espejo plano lo pide (`planar_reflection` va por
// el juego de entradas de la luz); la luz del motor no se usa: el color
// sale entero de Composite().
//
// Sale de `lake.fmat` con `tools/fmat2gd.py`.
shader_type spatial;
render_mode cull_disabled, world_vertex_coords, fog_disabled, ambient_light_disabled, specular_disabled, blend_premul_alpha, depth_draw_never, shadows_disabled;

#define WL_AGUA
#include "motor.gdshaderinc"
#include "motor_luz.gdshaderinc"

uniform float u_time = 0.0;
uniform vec3 u_camera_pos = vec3(0.0);
uniform vec3 u_sun_dir = vec3(0.0, 1.0, 0.0);
uniform float u_daylight = 1.0;
uniform vec3 u_sky_zenith = vec3(0.05, 0.19, 0.62);
uniform vec3 u_sky_horizon = vec3(0.48, 0.66, 0.92);
uniform vec3 u_shallow_color = vec3(0.1, 0.46, 0.46);
uniform vec3 u_mirror_center = vec3(0.0);
uniform vec3 u_mirror_up = vec3(0.0, 1.0, 0.0);
uniform float u_mirror_on = 0.0;
uniform float u_lake_wind = 0.0;
uniform vec4 u_cloud_shell = vec4(12550.0, 12670.0, 12500.0, 0.45);
uniform float u_cloud_scale = 220.0;
uniform vec3 u_cloud_wind = vec3(1.0, 0.0, 0.35);
uniform vec3 u_cloud_seed = vec3(0.0);
uniform vec3 u_cloud_lit = vec3(1.0);
uniform vec3 u_cloud_shade = vec3(0.45, 0.5, 0.6);
uniform vec4 u_titan_ground = vec4(0.0, 1.0, 0.0, 0.0);
uniform vec4 u_titan_ground_axis = vec4(0.0, 0.0, 1.0, 0.0);
uniform float u_water_shadow = 2.0;
uniform vec4 u_ripple0 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple1 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple2 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple3 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple4 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple5 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple6 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple7 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple8 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple9 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple10 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple11 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple12 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple13 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple14 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple15 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple16 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple17 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple18 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple19 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple20 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple21 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple22 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple23 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple_str0 = vec4(0.0);
uniform vec4 u_ripple_str1 = vec4(0.0);
uniform vec4 u_ripple_str2 = vec4(0.0);
uniform vec4 u_ripple_str3 = vec4(0.0);
uniform vec4 u_ripple_str4 = vec4(0.0);
uniform vec4 u_ripple_str5 = vec4(0.0);

// El reflejo plano: la escena espejada, y la matriz que la dibujó.
uniform sampler2D planar_reflection : hint_default_black, filter_linear, repeat_disable;
uniform mat4 reflection_matrix;
uniform vec4 reflection_params = vec4(0.0);
// Qué parte de la pantalla es la captura: esquina y tamaño.
uniform vec4 reflection_crop = vec4(0.0, 0.0, 1.0, 1.0);

// Lo que `vertex()` le pasa a `fragment()`.
varying vec4 wl_v0;
varying vec4 wl_v1;
varying vec4 wl_v2;
varying vec4 wl_v3;
varying vec4 wl_v4;
#define v_position wl_v0.xyz
#define v_normal wl_v1.xyz
#define v_lake_rel wl_v2.xyz
#define v_lake_up wl_v3.xyz
#define v_lake_uv wl_v4.xy

// Lo que `fragment()` le pasa a `light()`.
varying vec4 wl_f0;
varying vec4 wl_f1;
varying vec4 wl_f2;
varying vec4 wl_f3;
varying vec4 wl_f4;
varying vec4 wl_f5;
#define m_base_color wl_f0.xyzw
#define m_normal wl_f1.xyz
#define m_side wl_f1.w
#define m_emissive wl_f2.xyz
#define m_surface wl_f3.xyz
#define m_indirect_diffuse wl_f4.xyz
#define m_indirect_specular wl_f5.xyz

// ── Vértice ──

struct Vtx {
  vec3 lake_rel;
  vec3 lake_up;
  vec2 lake_uv;
};

void Vertex(inout Vtx vx, inout VertexInputs vertex) {
  vx.lake_rel = vertex.world_position - u_camera_pos;
  vx.lake_up = normalize(vertex.world_position);
  vx.lake_uv = vertex.uv;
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
  v_lake_rel = vx.lake_rel;
  v_lake_up = vx.lake_up;
  v_lake_uv = vx.lake_uv;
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
  vec3 lake_rel;
  vec3 lake_up;
  vec2 lake_uv;
};

// Un anillo de lo que toca el agua (igual que `water.fmat`): tuerce la
// normal con la pendiente de la onda y blanquea las crestas fuertes.
void AddTouch(vec4 rp, float raw, vec3 p, vec3 up,
              inout vec3 grad, inout float foam) {
  if (rp.w < 0.0 || rp.w > 2.6) return;
  bool splash = raw >= 2.0;
  float st = splash ? raw - 2.0 : raw;
  vec3 dv = p - rp.xyz;
  dv -= up * dot(dv, up);
  float d = length(dv);
  float k = rp.w / 2.6;
  float e = st * (1.0 - k) * (1.0 - k);
  if (splash) {
    foam = max(foam, st * (1.0 - smoothstep(0.0, 0.7, rp.w)) *
                     (1.0 - smoothstep(0.1, 0.25 + 0.4 * st, d)));
  }
  float x = d - 1.1 * rp.w;
  if (abs(x) > 0.6) return;
  float env = exp(-x * x / (0.35 * 0.35));
  const float kW = 20.943951; // 2π / 0,3
  vec3 dir = d > 1e-4 ? dv / d : vec3(0.0);
  grad += dir * (-0.05 * kW * sin(x * kW) * env * e);
  foam = max(foam, e * smoothstep(0.7, 1.0, cos(x * kW)) * env * 0.5);
}

// --- Ruido idéntico a CloudField / clouds.fmat (como `water.fmat`) ---
float CloudHash(vec3 p) {
  p = fract(p * 0.1031);
  p += dot(p, p.zyx + 31.32);
  return fract((p.x + p.y) * p.z);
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

// Sombra en el agua (`water.md` §18): la de la capa de nubes (como el
// terreno, borde fijo) y la del titán del cielo; 0 al sol, 1 a la sombra.
float WaterCloudShadow(vec3 p) {
  vec3 sun = normalize(u_sun_dir);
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
  float sun_up = dot(sun, p / rp);
  return smoothstep(0.3, 0.4, spot) * smoothstep(0.05, 0.3, sun_up) * inside;
}

float WaterTitanShadow(vec3 p) {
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
  float w = abs(u_titan_ground_axis.w);
  if (w > 1.5) return (w - 2.0) * q * sqrt(sqrt(q));
  return w * smoothstep(0.0, 0.36, q);
}

float WaterShadow(vec3 p) {
  if (u_water_shadow < 0.5) return 0.0;
  return max(WaterCloudShadow(p), WaterTitanShadow(p));
}

// Las nubes en el agua (la misma cuenta que `water.fmat`): el espejo no
// las captura (van pegadas a la cámara). Devuelve (color, cuánta nube).
vec4 CloudReflection(vec3 p, vec3 rd, vec3 up) {
  float rise = dot(rd, up);
  if (rise <= 0.02) return vec4(0.0);
  float rp = length(p);
  float b = dot(p, rd);
  float cov = u_cloud_shell.w;
  float amount = 0.0, spot = 0.0;
  float first = 0.0;
  for (int k = 0; k < 2; k++) {
    float layer = k == 0 ? 0.22 : 0.48;
    float r = mix(u_cloud_shell.x,
                        u_cloud_shell.y, layer);
    float c2 = (rp - r) * (rp + r);
    float t = -b + sqrt(max(b * b - c2, 0.0));
    if (k == 0) first = t;
    vec3 q = p + rd * t + u_cloud_wind * u_time +
        u_cloud_seed;
    vec3 s = q / u_cloud_scale;
    float n = CloudNoise(s) * 0.65 + CloudNoise(s * 2.03 + vec3(17.1)) * 0.35;
    float c = smoothstep(1.0 - cov, 1.0 - cov + 0.2, n);
    float dome = clamp(min(c * 0.82 - layer, layer - 0.06 - (1.0 - c) * 0.4) * 3.0,
                       0.0, 1.0) * clamp(c * 3.0, 0.0, 1.0);
    amount = max(amount, dome);
    spot = max(spot, c);
  }
  amount = smoothstep(0.0, 0.8, amount) * smoothstep(0.0, 0.2, rise) *
      (1.0 - smoothstep(400.0, 1200.0, first));
  vec3 color = mix(u_cloud_shade, u_cloud_lit,
                   0.65 + 0.35 * spot);
  return vec4(color, amount);
}

// Dónde cae un punto del mundo en la captura del espejo.
vec3 PlanarUv(vec3 world) {
  vec4 clip = reflection_matrix * vec4(world, 1.0);
  if (clip.w <= 0.0) return vec3(0.0);
  return vec3(0.5 + 0.5 * clip.x / clip.w, 0.5 - 0.5 * clip.y / clip.w, 1.0);
}

// El espejo del lago: el disco es plano y el espejo está en su plano,
// así que el punto mismo cae en el píxel correcto de la captura. Los
// rizos lo corren en pantalla ([wobble] u en el mundo por unidad de
// inclinación). En .a cuánto confiar (0 = cielo y nubes de respaldo):
// solo en el lago del espejo y apagándose en los bordes de la captura
// (los mismos de la pantalla).
vec4 LakeMirror(vec3 p, vec3 tilt, float wobble) {
  if (reflection_params.x < 0.5 ||
      u_mirror_on < 0.5) {
    return vec4(0.0);
  }
  if (abs(dot(p - u_mirror_center,
              u_mirror_up)) > 0.6) {
    return vec4(0.0);
  }
  vec3 uv3 = PlanarUv(p + tilt * wobble);
  if (uv3.z < 0.5) return vec4(0.0);
  vec2 uv = uv3.xy;
  vec2 edge = min(uv, 1.0 - uv);
  float inside = smoothstep(0.0, 0.1, min(edge.x, edge.y));
  uv = clamp((uv - reflection_crop.xy) / reflection_crop.zw, vec2(0.001), vec2(0.999));
  return vec4(texture(planar_reflection, uv).rgb, inside);
}

// Rizos finos vistos desde abajo (`water.md` §6.2.1, tercera versión;
// la misma cuenta que `water.fmat`).
// El picado de arriba es largo (2,6–5,3 u) y a 1–5 u de hondo la
// ventana de Snell salía lisa, con borde de lente: una burbuja gigante.
// Cinco ondas cortas (0,09–0,6 u) en coordenadas de la cámara (números
// chicos), cada una se apaga antes de ser más chica que un píxel.
// Devuelve la inclinación (en el plano de la superficie).
void UnderRipple(vec2 uv, vec2 d, float lambda, float slope,
                 float speed, float dist, inout vec2 g) {
  float fade = 1.0 - smoothstep(lambda * 25.0, lambda * 70.0, dist);
  if (fade <= 0.0) return;
  float k = 6.2831853 / lambda;
  // Crestas torcidas y fuerza que cambia por zonas: con ondas rectas el
  // borde de la ventana salía como una grilla de manchas iguales.
  vec2 across = vec2(-d.y, d.x);
  float a = k * dot(uv, d) - speed * u_time +
      1.8 * sin(k * 0.29 * dot(uv, across) + u_time * 0.6);
  float zone = 0.45 + 0.55 * sin(k * 0.11 * dot(uv, d + across) + lambda * 37.0);
  g += d * (cos(a) * slope * fade * zone);
}

vec3 UnderRipples(vec3 p, vec3 up, float dist) {
  vec3 ax = normalize(cross(up, abs(up.y) < 0.9 ? vec3(0.0, 1.0, 0.0)
                                                : vec3(1.0, 0.0, 0.0)));
  vec3 ay = cross(up, ax);
  vec3 q = p - floor(u_camera_pos / 64.0) * 64.0;
  vec2 uv = vec2(dot(q, ax), dot(q, ay));
  vec2 g = vec2(0.0);
  UnderRipple(uv, vec2(0.8, 0.6), 0.61, 0.13, 2.1, dist, g);
  UnderRipple(uv, vec2(-0.45, 0.89), 0.37, 0.13, 2.9, dist, g);
  UnderRipple(uv, vec2(0.96, -0.28), 0.23, 0.12, 3.8, dist, g);
  UnderRipple(uv, vec2(-0.71, -0.71), 0.14, 0.10, 4.9, dist, g);
  UnderRipple(uv, vec2(0.2, -0.98), 0.09, 0.08, 6.3, dist, g);
  // Lejos, más suave (a 5 u de hondo el borde está a ~7 u).
  g *= 1.0 - 0.45 * smoothstep(3.0, 12.0, dist);
  return ax * g.x + ay * g.y;
}

void Surface(inout Pix pix, inout MaterialInputs material) {
  material.base_color = vec4(0.0, 0.0, 0.0, 1.0);
  material.normal = normalize(pix.lake_up);
  material.roughness = 1.0;
  material.metallic = 0.0;
}

vec4 Composite(inout Pix pix, MaterialInputs material, LightingResult r) {
  vec3 up = normalize(pix.lake_up);
  vec3 q = pix.lake_rel;
  vec2 w = pix.lake_uv * 180.0;
  float t = u_time;
  // Rizos: casi nada con calma (espejo nítido), cruzados y rápidos con
  // viento (el reflejo se rompe).
  float wind = clamp(u_lake_wind, 0.0, 1.0);
  float amp = mix(0.006, 0.05, wind);
  vec3 n = normalize(up + amp * vec3(sin(w.x * 0.9 + t * 1.3),
                                     sin(w.y * 0.8 - t * 1.1),
                                     sin((w.x + w.y) * 0.6 + t * 0.9)) +
                     0.03 * wind * vec3(sin(w.x * 2.7 - w.y * 1.9 + t * 3.1),
                                        sin(w.y * 3.1 + w.x * 1.3 - t * 2.7),
                                        sin((w.x - w.y) * 2.3 + t * 3.4)));
  // Ondas de lo que toca el agua (`water.md` §11), cerca de la cámara.
  float touch_foam = 0.0;
  if (length(q) < 60.0) {
    vec3 p = pix.world_position;
    vec3 grad = vec3(0.0);
    float foam = 0.0;
    AddTouch(u_ripple0, u_ripple_str0.x, p, up, grad, foam);
    AddTouch(u_ripple1, u_ripple_str0.y, p, up, grad, foam);
    AddTouch(u_ripple2, u_ripple_str0.z, p, up, grad, foam);
    AddTouch(u_ripple3, u_ripple_str0.w, p, up, grad, foam);
    AddTouch(u_ripple4, u_ripple_str1.x, p, up, grad, foam);
    AddTouch(u_ripple5, u_ripple_str1.y, p, up, grad, foam);
    AddTouch(u_ripple6, u_ripple_str1.z, p, up, grad, foam);
    AddTouch(u_ripple7, u_ripple_str1.w, p, up, grad, foam);
    AddTouch(u_ripple8, u_ripple_str2.x, p, up, grad, foam);
    AddTouch(u_ripple9, u_ripple_str2.y, p, up, grad, foam);
    AddTouch(u_ripple10, u_ripple_str2.z, p, up, grad, foam);
    AddTouch(u_ripple11, u_ripple_str2.w, p, up, grad, foam);
    AddTouch(u_ripple12, u_ripple_str3.x, p, up, grad, foam);
    AddTouch(u_ripple13, u_ripple_str3.y, p, up, grad, foam);
    AddTouch(u_ripple14, u_ripple_str3.z, p, up, grad, foam);
    AddTouch(u_ripple15, u_ripple_str3.w, p, up, grad, foam);
    AddTouch(u_ripple16, u_ripple_str4.x, p, up, grad, foam);
    AddTouch(u_ripple17, u_ripple_str4.y, p, up, grad, foam);
    AddTouch(u_ripple18, u_ripple_str4.z, p, up, grad, foam);
    AddTouch(u_ripple19, u_ripple_str4.w, p, up, grad, foam);
    AddTouch(u_ripple20, u_ripple_str5.x, p, up, grad, foam);
    AddTouch(u_ripple21, u_ripple_str5.y, p, up, grad, foam);
    AddTouch(u_ripple22, u_ripple_str5.z, p, up, grad, foam);
    AddTouch(u_ripple23, u_ripple_str5.w, p, up, grad, foam);
    float near = 1.0 - smoothstep(40.0, 60.0, length(q));
    // Varios anillos juntos se suman: el tope suave deja ondas, no un disco.
    n = normalize(n - grad * near * 0.45 / (1.0 + length(grad) * 4.5));
    touch_foam = foam * near;
  }
  vec3 view = normalize(-q);
  float day = mix(0.18, 1.0, u_daylight);
  if (dot(view, up) < 0.0) {
    // Desde abajo (`water.md` §6.2.1, la misma cuenta que `water.fmat`):
    // el cielo, las nubes y el sol refractados por los rizos del lago
    // más los rizos finos de abajo dentro de la ventana de Snell (~49°),
    // con el borde roto; afuera, reflexión total, el agua honda del
    // lago. Casi opaca, como el mar.
    vec3 pw = pix.world_position;
    float dist = length(q);
    vec3 inward = -up;
    vec3 swell_tilt = (n - inward * dot(n, inward)) * 2.5;
    vec3 fine = UnderRipples(pw, up, dist);
    vec3 nw = normalize(inward + swell_tilt - fine);
    vec3 d_up = -view;
    vec3 out_dir = refract(d_up, nw, 1.33);
    float k_out = dot(out_dir, out_dir);
    vec3 rd_air = k_out > 0.0 ? normalize(out_dir) : up;
    float rise_air = clamp(dot(rd_air, up), 0.0, 1.0);
    float window = k_out > 0.0 ? smoothstep(0.0, 0.12, rise_air) : 0.0;
    vec3 sky_air = mix(u_sky_horizon,
                       u_sky_zenith,
                       smoothstep(0.05, 0.9, rise_air));
    sky_air = mix(sky_air, vec3(0.92, 0.97, 1.0), 0.35 + 0.3 * (1.0 - rise_air));
    vec4 cl = CloudReflection(pw, rd_air, up);
    sky_air = mix(sky_air, cl.rgb * (0.35 + 0.65 * day), cl.a);
    vec3 sun = u_sun_dir;
    float sun_up = smoothstep(-0.05, 0.25, dot(sun, up));
    float sd = max(dot(rd_air, sun), 0.0);
    sky_air += vec3(1.0, 0.96, 0.85) *
        (pow(sd, 700.0) * 2.5 + pow(sd, 60.0) * 0.35) * sun_up *
        u_daylight;
    vec3 through = sky_air * vec3(0.78, 0.95, 0.97) * (0.2 + 0.8 * day);
    // Lo que la niebla del motor le quitará (ver `water.fmat`).
    float fog_k = wl_fog_params.w > 0.5 ? wl_fog_params.x : 0.0;
    through *= min(exp(fog_k * dist * 0.75), 8.0);
    vec3 mirror = u_shallow_color * day * 0.3;
    mirror += u_shallow_color * day * 0.1 *
        clamp(dot(swell_tilt * 0.4 + fine, d_up) * 4.0 + 0.5, 0.0, 1.0);
    vec3 under_col = mix(mirror, through, window);
    return vec4(under_col, 0.97);
  }
  float ndv = clamp(dot(n, view), 0.0, 1.0);
  float fres = 0.04 + 0.96 * pow(1.0 - ndv, 5.0);
  vec3 refl = reflect(-view, n);
  float sky_t = clamp(dot(refl, up), 0.0, 1.0);
  vec3 sky = mix(u_sky_horizon, u_sky_zenith,
                 sqrt(sky_t));
  // Respaldo: el cielo y sus nubes. Las nubes solo por encima de lo que
  // tapa el espejo (montes y árboles quedan bajo ~20°).
  vec3 p = pix.world_position;
  vec4 clouds = CloudReflection(p, refl, up);
  vec3 env = mix(sky, clouds.rgb * (0.35 + 0.65 * day), clouds.a * 0.85);
  vec3 tilt = n - up * dot(n, up);
  vec4 planar = LakeMirror(p, tilt, mix(0.6, 9.0, wind));
  float over = clouds.a * 0.85 * smoothstep(0.3, 0.55, sky_t);
  vec3 seen = mix(env, mix(planar.rgb, clouds.rgb * (0.35 + 0.65 * day), over),
                  planar.a);
  // Agua quieta de acuarela: con espejo refleja al menos un tercio
  // también mirando hacia abajo (el Fresnel de verdad lo apagaba cerca).
  float k = mix(fres, max(fres, 0.35), planar.a);
  // A la sombra de una nube o del titán (`water.md` §18): el color
  // propio más oscuro (etapa 1) y sin el brillo del sol (etapa 2).
  float sh = WaterShadow(p);
  float sh_glint = u_water_shadow > 1.5 ? sh : 0.0;
  // A la sombra, el rayo reflejado hacia el sol choca con lo que hace
  // sombra: sin el sol del espejo.
  seen *= 1.0 - sh_glint * 0.85 *
      pow(max(dot(refl, normalize(u_sun_dir)), 0.0), 6.0);
  vec3 col = mix(u_shallow_color * day * (1.0 - 0.4 * sh),
                 seen, k);
  float spec = pow(max(dot(refl, u_sun_dir), 0.0), 240.0) *
      (1.0 - sh_glint);
  col += vec3(1.0, 0.95, 0.85) * spec * 2.5 * u_daylight;
  // La luna en el agua (`lighting.md`, «Noche como BotW»): siempre del
  // lado contrario al sol; un brillo fuerte y un camino ancho que los
  // rizos rompen.
  vec3 moon = -normalize(u_sun_dir);
  float moon_up = smoothstep(0.02, 0.2, dot(moon, up));
  float md = max(dot(refl, moon), 0.0);
  col += vec3(0.75, 0.92, 1.0) *
      (pow(md, 900.0) * 6.0 + pow(md, 70.0) * 0.45 + pow(md, 12.0) * 0.06) *
      moon_up * (1.0 - u_daylight);
  col = mix(col, vec3(0.92, 0.95, 0.97) * day, touch_foam);
  return vec4(col, max(mix(0.62, 0.97, k), touch_foam));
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
  pix.lake_rel = v_lake_rel;
  pix.lake_up = v_lake_up;
  pix.lake_uv = v_lake_uv;
  MaterialInputs material = InitMaterialInputs(pix.world_normal);
  Surface(pix, material);
  IndirectTerms ind = IndirectLight(material, pix.world_normal, pix.view_direction, WL_AO);
  m_base_color = material.base_color;
  m_normal = material.normal;
  m_side = (FRONT_FACING == (determinant(mat3(MODEL_MATRIX)) < 0.0)) ? 1.0 : -1.0;
  m_emissive = material.emissive;
  m_surface = vec3(material.roughness, material.metallic, material.specular);
  m_indirect_diffuse = ind.diffuse;
  m_indirect_specular = ind.specular;
  ALBEDO = vec3(1.0);
  NORMAL = normalize((VIEW_MATRIX * vec4(material.normal, 0.0)).xyz);
  WL_SHADOW_FROM(pix.world_normal)
  ROUGHNESS = 1.0;
  SPECULAR = 0.0;
  ALPHA = material.base_color.a;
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
  pix.lake_rel = v_lake_rel;
  pix.lake_up = v_lake_up;
  pix.lake_uv = v_lake_uv;
  MaterialInputs material = InitMaterialInputs(m_normal);
  material.base_color = m_base_color;
  material.emissive = m_emissive;
  material.roughness = m_surface.x;
  material.metallic = m_surface.y;
  material.specular = m_surface.z;
  LightContext light = WlLightContext(LIGHT_IS_DIRECTIONAL, LIGHT_COLOR, ATTENUATION,
      (INV_VIEW_MATRIX * vec4(LIGHT, 0.0)).xyz, m_normal, pix.view_direction, pix.world_normal);
  LightTerms terms = AnalyticLight(material, light);
  for (int i = 0; i < int(wl_lights_info.x); i++) {
    if (!WlLocalLight(i, v_position, m_normal, pix.view_direction, light)) continue;
    LightTerms local = AnalyticLight(material, light);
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
