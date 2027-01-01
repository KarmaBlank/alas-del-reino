// Hierba v2: teselas instanciadas (`docs/specs/grass_v2.md`).
//
// Una sola malla de tesela (2×2 cuadros del terreno) para todo el planeta,
// dibujada una vez por tesela del suelo. La malla no trae briznas hechas:
// trae números (ver `grass_tile_mesh.dart`) y aquí se arma cada brizna
// sobre el MISMO triángulo que dibuja el terreno, con los datos de la
// instancia:
// - matriz: x = un cuadro en i, y = "arriba", z = un cuadro en j, origen;
// - ha, hb, hc.x: las 9 alturas de la rejilla 3×3 (respecto del origen);
// - hc.y densidad (fracción) y máscara de lo abierto (entera), hc.z alto relativo, hc.w cuándo apareció (crece en
//   0,6 s: nunca aparece de golpe);
// - color de la instancia: el del prado.
//
// El viento, el empujón del viajero, el aire de las alas, el rastro, el
// cel shading y las sombras son los de `grass.fmat`.
//
// Sale de `grass_tiles.fmat` con `tools/fmat2gd.py`.
shader_type spatial;
render_mode cull_disabled, world_vertex_coords, fog_disabled, ambient_light_disabled, specular_disabled;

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
uniform float u_time = 0.0;
uniform float u_grow_clock = 0.0;
uniform float u_ground_radius = 12500.0;
uniform vec4 u_snow = vec4(0.0, 100000.0, 0.0, 0.0);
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
uniform vec3 u_wind = vec3(1.0, 0.0, 0.35);
uniform float u_pasto_ww = 0.0;
uniform vec3 u_camera = vec3(0.0);
uniform vec4 u_thin = vec4(0.0);
uniform vec4 u_shape = vec4(1.0, 1.0, 0.0, 0.0);
uniform vec3 u_player = vec3(0.0);
uniform vec4 u_interact = vec4(0.0);
// Hablando con alguien (0 a 1): el pasto entre la cámara y su cara se agacha.
uniform float u_talk = 0.0;
uniform float u_wing = 0.0;
uniform float u_far_end = 50.5;
uniform float u_reach = 1.0;
uniform vec3 u_fill_color = vec3(0.35, 0.45, 0.75);
uniform vec3 u_sun_dir = vec3(0.0, 1.0, 0.0);
uniform vec3 u_sun_color = vec3(1.0, 0.9, 0.72);
uniform vec3 u_bounce_color = vec3(0.3, 0.32, 0.16);
uniform float u_night = 0.0;
uniform vec4 u_cloud_shell = vec4(12550.0, 12670.0, 12500.0, 0.45);
uniform float u_cloud_scale = 220.0;
uniform vec3 u_cloud_wind = vec3(3.2, 0.0, 1.1);
uniform vec3 u_cloud_seed = vec3(0.0);
uniform vec4 u_titan_ground = vec4(0.0, 1.0, 0.0, 0.0);
uniform vec4 u_titan_ground_axis = vec4(0.0, 0.0, 1.0, 0.0);
uniform vec4 u_trail0 = vec4(0.0);
uniform vec4 u_trail1 = vec4(0.0);
uniform vec4 u_trail2 = vec4(0.0);
uniform vec4 u_trail3 = vec4(0.0);
uniform vec4 u_trail4 = vec4(0.0);
uniform vec4 u_trail5 = vec4(0.0);
uniform vec4 u_trail6 = vec4(0.0);
uniform vec4 u_trail7 = vec4(0.0);
// Los pisos (`grass_v2.md`, «Bajo los pisos»): centro y lado de celda.
uniform sampler2D u_floor_map : hint_default_black, filter_nearest, repeat_disable;
uniform vec4 u_floor_at = vec4(0.0);
uniform vec3 u_floor_east = vec3(1.0, 0.0, 0.0);
uniform vec3 u_floor_north = vec3(0.0, 0.0, 1.0);
uniform vec4 u_bare_bound = vec4(0.0);
uniform float u_bare_count = 0.0;
uniform vec4 u_bare0 = vec4(0.0);
uniform vec4 u_bare1 = vec4(0.0);
uniform vec4 u_bare2 = vec4(0.0);
uniform vec4 u_bare3 = vec4(0.0);
uniform vec4 u_bare4 = vec4(0.0);
uniform vec4 u_bare5 = vec4(0.0);
uniform vec4 u_bare6 = vec4(0.0);
uniform vec4 u_bare7 = vec4(0.0);
uniform vec4 u_bare8 = vec4(0.0);
uniform vec4 u_bare9 = vec4(0.0);
uniform vec4 u_bare10 = vec4(0.0);
uniform vec4 u_bare11 = vec4(0.0);
uniform vec4 u_bare12 = vec4(0.0);
uniform vec4 u_bare13 = vec4(0.0);
uniform vec4 u_bare14 = vec4(0.0);
uniform vec4 u_bare15 = vec4(0.0);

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
#define v_position wl_v0.xyz
#define v_normal wl_v1.xyz
#define v_tip_v wl_v0.w
#define v_sway wl_v1.w
#define v_grass_color wl_v2.xyz
#define v_blade_normal wl_v3.xyz
#define v_ao wl_v3.w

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
#define s_g_ndl wl_f2.w
#define s_wc_breath wl_f3.w
#define s_sun_face wl_f4.w

// ── Vértice ──

struct Vtx {
  float tip_v;
  float sway;
  vec3 grass_color;
  vec3 blade_normal;
  float ao;
  vec4 instance_ha;
  vec4 instance_hb;
  vec4 instance_hc;
};

// Dobla la hierba alejándola de un punto del rastro.
vec3 TrailBend(vec3 wp, vec3 up, vec4 trail) {
  if (trail.w <= 0.0) return vec3(0.0);
  vec3 away = wp - trail.xyz;
  vec3 flat_away = away - up * dot(away, up);
  float near = length(flat_away);
  float f = trail.w * (1.0 - smoothstep(0.12, 0.4, near)) *
            (1.0 - smoothstep(0.2, 0.6, abs(dot(away, up))));
  return flat_away / max(near, 1e-4) * f;
}

// 0 dentro del hoyo [b] (centro xyz, radio w), 1 afuera, con un fundido
// de 0,15 u: la hierba alta queda pegada al borde (`picar.md` §1).
float BareKeep(vec3 p, vec4 b) {
  return smoothstep(b.w, b.w + 0.15, distance(p, b.xyz));
}

float TileHash(vec3 p) {
  p = fract(p * 0.1031);
  p += dot(p, p.zyx + 31.32);
  return fract((p.x + p.y) * p.z);
}

// Hasta dónde se ve una mata según su rango (u desde el viajero). Cada
// tramo termina antes del borde del anillo donde la tesela pasa a una
// versión sin esas matas (ver GrassRings): el cambio no se nota.
float FadeLimit(float rank) {
  float l = rank <= 0.2
      // Con el pasto lejano estirado, casi todas esas matas siguen hasta el
      // fondo y solo las últimas se van antes (`grass_v2.md`).
      ? mix(u_far_end, 35.0, pow(rank / 0.2, 1.0 + max(u_far_end - 50.5, 0.0) / 18.0))
      : rank <= 0.45 ? mix(35.0, 15.0, (rank - 0.2) / 0.25)
                     : mix(15.0, 8.0, (rank - 0.45) / 0.55);
  return l * u_reach;
}

// −1..1, suave, manchas de 2–6 u (igual que `_clumps` del sistema viejo).
float Clumps(vec3 p) {
  float a = sin(p.x * 0.9 + p.z * 0.4) * sin(p.y * 0.7 - p.z * 1.1);
  float b = sin(p.x * 0.31 - p.y * 0.47 + 1.7) * sin(p.z * 0.37 + p.y * 0.23);
  return clamp(0.6 * a + 0.6 * b, -1.0, 1.0);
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
  vec3 ax = vertex.model_transform[0].xyz;
  vec3 up = normalize(vertex.model_transform[1].xyz);
  vec3 az = vertex.model_transform[2].xyz;
  vec3 origin = vertex.model_transform[3].xyz;
  vec4 ha = vx.instance_ha;
  vec4 hb = vx.instance_hb;
  vec4 hc = vx.instance_hc;

  // Cada tesela gira o se refleja distinto: no se nota que es la misma.
  float seed = TileHash(origin);
  float turns = floor(seed * 4.0);
  bool mirror = fract(seed * 8.0) > 0.5;
  vec2 c = vertex.position.xz - 1.0;
  float angle = vertex.normal.x;
  if (mirror) {
    c.x = -c.x;
    angle = 3.14159265 - angle;
  }
  for (int k = 0; k < 4; k++) {
    if (float(k) < turns) c = vec2(-c.y, c.x);
  }
  angle += turns * 1.5707963;
  vec2 ab = clamp(c + 1.0, 0.0, 2.0);

  // El suelo: el mismo triángulo que el terreno (diagonal de (i+1, j) a
  // (i, j+1)).
  float H[9] = float[9](ha.x, ha.y, ha.z, ha.w, hb.x, hb.y, hb.z, hb.w, hc.x);
  int i = int(min(floor(ab.x), 1.0));
  int j = int(min(floor(ab.y), 1.0));
  float fa = ab.x - float(i);
  float fb = ab.y - float(j);
  float h00 = H[j * 3 + i], h10 = H[j * 3 + i + 1];
  float h01 = H[(j + 1) * 3 + i], h11 = H[(j + 1) * 3 + i + 1];
  float hgt;
  vec3 e1, e2;
  if (fa + fb <= 1.0) {
    hgt = h00 + (h10 - h00) * fa + (h01 - h00) * fb;
    e1 = ax + up * (h10 - h00);
    e2 = az + up * (h01 - h00);
  } else {
    hgt = h11 + (h01 - h11) * (1.0 - fa) + (h10 - h11) * (1.0 - fb);
    e1 = ax + up * (h11 - h01);
    e2 = az + up * (h11 - h10);
  }
  vec3 ground = origin + ax * ab.x + az * ab.y + up * hgt;
  float slope = abs(dot(normalize(cross(e1, e2)), up));

  float kind = vertex.position.y;
  float side = vertex.normal.y;
  float keep_roll = vertex.normal.z;
  float tip = vertex.uv.x;
  float rank = vertex.uv.y;
  float tall = vertex.uv1.x;

  // Cuánto se ve: densidad del bioma, nada en lo empinado, se desvanece
  // con la distancia (encogiéndose hacia la raíz) y crece al aparecer.
  float dist = distance(ground, u_player);
  float limit = FadeLimit(rank);
  float scale = 1.0 - smoothstep(limit - 4.0, limit, dist);
  scale *= 1.0 - u_talk * 0.85 * (1.0 - smoothstep(0.55, 0.95, distance(ground, u_camera)));
  scale *= clamp((u_grow_clock - hc.w) / 0.6, 0.0, 1.0);
  // hc.y: la máscara de lo abierto por las cuevas (entera, 4 × 4
  // celdas de medio cuadro) y la densidad (fracción): sin briznas ni
  // flores sobre una boca o una grieta (`grass_v2.md`).
  float open_mask = floor(hc.y);
  if (keep_roll > hc.y - open_mask || slope < 0.82) scale = 0.0;
  if (open_mask > 0.5) {
    float ci = min(floor(ab.x * 2.0), 3.0);
    float cj = min(floor(ab.y * 2.0), 3.0);
    if (mod(floor(open_mask / exp2(cj * 4.0 + ci)), 2.0) > 0.5) scale = 0.0;
  }
  // Lo picado: sin briznas ahí (la tesela sigue; solo esas briznas).
  vec4 bb = u_bare_bound;
  if (bb.w > 0.0 && distance(ground, bb.xyz) < bb.w) {
    float keep = 1.0;
    if (u_bare_count > 0.5) keep = min(keep, BareKeep(ground, u_bare0));
    if (u_bare_count > 1.5) keep = min(keep, BareKeep(ground, u_bare1));
    if (u_bare_count > 2.5) keep = min(keep, BareKeep(ground, u_bare2));
    if (u_bare_count > 3.5) keep = min(keep, BareKeep(ground, u_bare3));
    if (u_bare_count > 4.5) keep = min(keep, BareKeep(ground, u_bare4));
    if (u_bare_count > 5.5) keep = min(keep, BareKeep(ground, u_bare5));
    if (u_bare_count > 6.5) keep = min(keep, BareKeep(ground, u_bare6));
    if (u_bare_count > 7.5) keep = min(keep, BareKeep(ground, u_bare7));
    if (u_bare_count > 8.5) keep = min(keep, BareKeep(ground, u_bare8));
    if (u_bare_count > 9.5) keep = min(keep, BareKeep(ground, u_bare9));
    if (u_bare_count > 10.5) keep = min(keep, BareKeep(ground, u_bare10));
    if (u_bare_count > 11.5) keep = min(keep, BareKeep(ground, u_bare11));
    if (u_bare_count > 12.5) keep = min(keep, BareKeep(ground, u_bare12));
    if (u_bare_count > 13.5) keep = min(keep, BareKeep(ground, u_bare13));
    if (u_bare_count > 14.5) keep = min(keep, BareKeep(ground, u_bare14));
    if (u_bare_count > 15.5) keep = min(keep, BareKeep(ground, u_bare15));
    scale *= keep;
  }
  // Bajo un piso: la mata que no cabe en el hueco no sale. 1,8: lo más alto
  // que llega una brizna sobre su alto de mata.
  if (u_floor_at.w > 0.0 && scale > 0.0) {
    vec3 off = ground - u_floor_at.xyz;
    ivec2 at = ivec2(floor(vec2(dot(off, u_floor_east), dot(off, u_floor_north)) / u_floor_at.w)) + 256;
    if (all(greaterThanEqual(at, ivec2(0))) && all(lessThan(at, ivec2(512)))) {
      float gap = texelFetch(u_floor_map, at, 0).r * 255.0;
      if (gap > 0.5 && (0.14 + 0.2 * tall * tall) * hc.z * 1.8 > (gap - 1.0) / 254.0 * 1.2) scale = 0.0;
    }
  }
  // Lo que no se ve (lejos, sin densidad, picado) queda en su raíz, sin área:
  // sin calcularle el viento ni el color.
  if (scale <= 0.0) {
    vx.sway = 0.0;
    vx.tip_v = 0.0;
    vx.blade_normal = up;
    vx.ao = 1.0;
    vx.grass_color = vec3(0.0);
    vertex.world_position = ground;
    vertex.world_normal = up;
    return;
  }

  // Dos tangentes del suelo y el viento "peinando" el prado.
  vec3 t1 = cross(up, vec3(0.0, 1.0, 0.0));
  if (dot(t1, t1) < 1e-6) t1 = cross(up, vec3(1.0, 0.0, 0.0));
  t1 = normalize(t1);
  vec3 t2 = cross(up, t1);
  vec3 w = u_wind - up * dot(u_wind, up);
  w = normalize(w + vec3(1e-5));

  float clump = Clumps(ground);
  vec3 tint = vertex.color.rgb *
      vec3(1.0 + 0.12 * clump, 1.0 + 0.06 * clump, 1.0 - 0.1 * clump);
  // Sobre tierra u hojarasca (suelo oscuro que tira a rojo) la hoja sigue
  // siendo verde: con el color del suelo salía casi negra en el bosque.
  float bare = (1.0 - smoothstep(-0.25, 0.05,
      (tint.g - max(tint.r, tint.b)) / max(tint.g, 1e-3))) *
      (1.0 - smoothstep(0.3, 0.5, max(tint.r, tint.b)));
  tint = mix(tint, vec3(0.095, 0.2, 0.055) * (1.0 + 0.15 * clump), 0.85 * bare);
  float blade_h = (0.14 + 0.2 * tall * tall) * hc.z * (1.0 + 0.3 * clump);

  vec3 pos;
  vec3 color;
  vec3 bend;
  float squash_h;
  float reach = tip;
  vec3 radial = t1 * cos(angle) + t2 * sin(angle);
  if (kind < 0.5) {
    // Brizna: un triángulo en punta, inclinado hacia el viento.
    float ww = u_pasto_ww;
    // WW: la mata se abre en abanico (macolla) y el viento la peina
    // menos; hojas más cortas y anchas, en punta.
    // Las matas de un mismo manchón (~0,6 u, de borde irregular) se
    // tumban hacia el mismo lado, cada manchón al suyo.
    vec3 cell = floor(ground * 1.6 + 0.45 * sin(ground.yzx * 2.7));
    float turn = 6.2832 * fract(sin(dot(cell,
        vec3(12.9898, 78.233, 37.719))) * 43758.5453);
    vec3 herd = (t1 * cos(turn) + t2 * sin(turn)) *
        (u_shape.y * (1.0 - ww));
    vec3 out_dir = normalize(radial * mix(0.45, 0.95, ww) + herd * 0.6 +
                             w * mix(0.75, 0.3, ww));
    vec3 across = normalize(cross(up, out_dir));
    float h = blade_h * (0.55 + 0.9 * vertex.tangent.z) * mix(1.0, 0.8, ww);
    // Lejos, más anchas: con menos matas el prado sigue tupido.
    float half_w = (0.0045 + 0.003 * vertex.uv1.y) *
        (rank < 0.2 ? 1.5 : 1.0) * (1.0 + 1.5 * smoothstep(15.0, 45.0, dist)) *
        mix(1.0, 2.4, ww);
    // ~30 % de las matas con la base 1,7–2× más ancha, mezcladas con las
    // finas (`grass_v2.md`, «Hojas anchas y flores»): la tirada es por mata (su raíz), no por
    // brizna.
    float fat = fract(sin(dot(floor(ground * 7.0), vec3(12.9898, 78.233, 37.719))) * 43758.5453);
    half_w *= fat < 0.3 ? 1.7 + fat : 1.0;
    vec4 thin = u_thin;
    // Medio ancho mínimo, según cuánto se ve de canto la hoja.
    vec3 to_cam = u_camera - ground;
    float cam_d = max(length(to_cam), 1e-3);
    float along = dot(across, to_cam / cam_d);
    float min_w = 0.5 * thin.x * thin.y * cam_d /
        sqrt(max(1.0 - along * along, 0.09));
    // Qué parte de su largo (desde la punta) es más angosta que eso.
    float lost = clamp(min_w / half_w, 0.0, 1.0);
    half_w = max(half_w, min_w);
    h *= 1.0 - thin.w * lost;
    float lean = h * (0.28 + 0.32 * vertex.tangent.x) * mix(1.0, 1.25, ww);
    vec3 base = ground + radial * (0.012 + 0.04 * vertex.tangent.y);
    // De cerca la hoja se arquea: sube y luego cae hacia la punta. Llega
    // a recta antes de que el segundo anillo (16 u) la cambie por la de
    // un solo tramo, así el cambio no se ve.
    float bow = u_shape.x * (1.0 -
        smoothstep(8.0, 14.0, dist / max(u_reach, 1e-3)));
    lean *= 1.0 + 0.15 * bow;
    vec3 spine = base +
        up * (h * 0.94 * mix(tip, tip * (2.0 - tip), 0.35 * bow)) +
        out_dir * (lean * mix(tip, tip * tip, 0.6 * bow));
    reach = mix(tip, tip * tip, 0.5 * bow);
    // Curva, conserva el ancho hasta más arriba; siempre un píxel.
    float w_t = mix(mix(half_w, min_w, tip),
                    max(half_w * (1.0 - tip * tip), min_w), 0.6 * bow);
    pos = spine + across * (side * w_t);
    color = mix(tint * vec3(0.62, 0.72, 0.8),
                tint + vec3(0.46, 0.34, 0.02) * (0.65 + 0.35 * clump), tip);
    // WW: punta lima clara y base verde honda (sin el pajizo).
    color = mix(color,
                mix(tint * vec3(0.42, 0.58, 0.5),
                    tint * vec3(1.25, 1.3, 0.7) + vec3(0.12, 0.12, 0.0), tip),
                ww);
    // La parte de la hoja con menos de un píxel de ancho, hacia el tono
    // del prado: la cobertura que MSAA promediaba.
    color = mix(color, tint * 0.8 + vec3(0.16, 0.12, 0.01),
                lost * thin.z * tip);
    // Redondeada: cada borde mira hacia su lado (`grass_v2.md`, «Hondura»).
    bend = normalize(up + out_dir * mix(0.4, 0.7, tip) + across * (side * 0.7 * bow));
    squash_h = h;
  } else {
    // Flor: centro y pétalos en copa, sobre las briznas.
    float ww = u_pasto_ww;
    float h = blade_h * mix(1.05, 1.2, ww);
    vec3 center = ground + up * h;
    // La malla trae el doble de flores (tirada en tangent.y): las de
    // siempre usan la mitad; WW, todas pero en manchones (donde la
    // mata es tupida), como los campos de flores de WW.
    float roll = vertex.tangent.y;
    if (ww < 0.5) {
      // Las de siempre (la mitad de la malla) en todo el prado, y la otra
      // mitad en manchones grandes y suaves (`grass_v2.md`, «Hojas anchas y flores»): campos de
      // flores aquí y allá, no parejo.
      if (roll >= 0.05) {
        float field = Clumps(ground * 0.12 + vec3(4.1, 0.0, 2.3)) +
            0.35 * clump;
        scale *= smoothstep(-0.05, 0.25, field);
      }
    } else {
      scale *= smoothstep(0.05, 0.35, clump + 0.6 * (0.05 - roll) / 0.05 - 0.3);
    }
    int kind_i = int(vertex.tangent.w + 0.5);
    vec3 petal = kind_i == 0 ? vec3(0.85, 0.85, 0.8)
        : kind_i == 1 ? vec3(0.9, 0.7, 0.1)
        : kind_i == 2 ? vec3(0.85, 0.3, 0.45) : vec3(0.5, 0.35, 0.85);
    if (kind < 1.5) {
      pos = center;
      color = kind_i == 0 ? vec3(0.95, 0.78, 0.2) : petal * 0.7;
    } else {
      // Pétalos algo más abiertos y vivos que antes (los rombos del pasto
      // WW, a medias: `grass_v2.md`).
      pos = center + radial * mix(0.016, 0.032, ww) + up * mix(0.008, 0.012, ww);
      color = mix(min(petal * 1.12, vec3(1.0)), min(petal * 1.25, vec3(1.0)), ww);
    }
    bend = up;
    squash_h = h;
  }
  // Hondura: entre las matas no entra el cielo. La raíz queda en sombra y la
  // luz se abre hacia la punta, más hondo donde la mata es tupida. Lejos se
  // funde con el tono medio.
  float deep = mix(0.42, 0.56, smoothstep(-0.5, 0.6, -clump));
  vx.ao = mix(mix(deep, 1.0, smoothstep(0.0, 0.8, tip)), 0.86, smoothstep(20.0, 48.0, dist));
  if (kind > 0.5) vx.ao = 1.0;
  // Encoge hacia la raíz (lejos, al aparecer, donde no crece).
  pos = ground + (pos - ground) * scale;
  vec3 wp = pos;

  // Viento (`clima.md` §11.7): las olas de la brisa corren por el prado
  // a favor del viento, siempre (en calma, más suaves). Antes la ola se
  // medía con `dot(wp, w)`, que en la esfera da ~0 en todas partes (w es
  // tangente ahí mismo): todo el prado se movía a la vez, 1–3 cm.
  float gust = BreezeWave(wp) * u_wave_axis.w;
  float height = length(wp) - u_ground_radius;
  float breeze = 0.85 + 0.4 * smoothstep(5.0, 120.0, height);
  float flutter = sin(u_time * 5.0 +
                      dot(wp, vec3(13.1, 11.7, 9.3)));
  vec3 side_w = normalize(cross(up, w));
  // Viento del clima (`clima.md` §11.3): el fondo mece más o menos todo
  // el prado; la ráfaga que pasa lo agacha de golpe, con una ola que
  // corre con el frente, y lo aclara (el brillo de `sway`).
  float g = GustAt(wp);
  breeze *= 0.8 + 0.5 * u_gust_side.w;
  float roll = 0.75 + 0.25 * sin(dot(wp - u_gust_origin.xyz,
                                     w) * 1.3 - u_time * 6.0);
  // Cuánto se dobla, en partes de su altura: la ola la tumba un tercio y
  // la ráfaga hasta la mitad más.
  float w_lean = (0.06 + 0.34 * gust + 0.5 * g * roll) * breeze;
  vec3 offset = w * (squash_h * w_lean) +
                side_w * (0.006 * flutter * (1.0 + 0.4 * g) * breeze);
  vx.sway = min(gust + 1.2 * g * roll, 1.6) * tip;
  vx.tip_v = tip;
  vx.blade_normal = bend;
  float cam_dist = distance(wp, u_camera);
  float far_mix = smoothstep(18.0, 60.0, cam_dist) * tip;
  vx.grass_color = mix(color, color * 0.68, far_mix);

  float squash = 0.0;
  vec4 zone = u_interact;
  if (distance(wp, zone.xyz) < zone.w) {
    // El viajero la aparta al pasar.
    vec3 away = wp - u_player;
    vec3 flat_away = away - up * dot(away, up);
    float near = length(flat_away);
    vec3 out_dir = flat_away / max(near, 1e-4);
    float push = (1.0 - smoothstep(0.08, 0.35, near)) *
                 (1.0 - smoothstep(0.1, 0.4, abs(dot(away, up))));
    offset += out_dir * push * 0.09;
    // El rastro: detrás queda doblada y se levanta de a poco.
    vec3 trail = TrailBend(wp, up, u_trail0) +
                 TrailBend(wp, up, u_trail1) +
                 TrailBend(wp, up, u_trail2) +
                 TrailBend(wp, up, u_trail3) +
                 TrailBend(wp, up, u_trail4) +
                 TrailBend(wp, up, u_trail5) +
                 TrailBend(wp, up, u_trail6) +
                 TrailBend(wp, up, u_trail7);
    float bent = min(length(trail), 1.0);
    offset += trail / max(length(trail), 1e-4) * bent * 0.07;
    // Volando bajo, el aire de las alas la aplasta y la hace ondear.
    float wash = u_wing * (1.0 - smoothstep(0.3, 1.8, near));
    offset += out_dir * wash * (0.07 + 0.02 * sin(u_time * 12.0 - near * 6.0));
    squash = max(0.65 * wash, 0.55 * bent);
  }
  // Doblada, la punta baja (no se estira).
  squash = max(squash, min(0.5 * w_lean * w_lean, 0.45));
  // La nieve la tapa: agachada y blanca (`clima.md` §10.8).
  vec4 sn = u_snow;
  if (sn.x > 0.001) {
    float buried = sn.x * smoothstep(sn.y - 8.0, sn.y + 8.0, height);
    squash = max(squash, 0.92 * buried);
    vx.grass_color = mix(vx.grass_color, vec3(0.86, 0.9, 0.95), buried * 0.8);
  }

  vertex.world_position = wp + (offset * scale - up * squash_h * scale * squash) * reach;
  vertex.world_normal = up;
}

void vertex() {
  Vtx vx;
  vx.instance_ha = vec4(unpackHalf2x16(floatBitsToUint(INSTANCE_CUSTOM.x)),
      unpackHalf2x16(floatBitsToUint(INSTANCE_CUSTOM.y)));
  vx.instance_hb = vec4(unpackHalf2x16(floatBitsToUint(INSTANCE_CUSTOM.z)),
      unpackHalf2x16(floatBitsToUint(INSTANCE_CUSTOM.w)));
  vx.instance_hc = COLOR;
  vx.instance_hc.xz = unpackHalf2x16(floatBitsToUint(COLOR.x));
  VertexInputs vertex = WlVertexInputs(VERTEX, NORMAL, UV, UV2, CUSTOM0, CUSTOM1,
      MODEL_MATRIX, CAMERA_POSITION_WORLD);
  uint tinte = floatBitsToUint(COLOR.z);
  vec3 raiz = vec3(uvec3(tinte >> 20u, tinte >> 10u, tinte) & uvec3(1023u)) / 1023.0;
  vertex.color.rgb *= raiz * raiz;
  vertex.normal = CUSTOM2.xyz;
  vertex.tangent = CUSTOM3;
  Vertex(vx, vertex);
  VERTEX = vertex.world_position;
  float away = distance(MODEL_MATRIX[3].xyz, instance_eye);
  if (away < instance_range.x || away > instance_range.y) VERTEX = vec3(0.0 / 0.0);
  WL_POSITION
  NORMAL = vertex.world_normal;
  v_position = vertex.world_position;
  v_normal = vertex.world_normal;
  v_tip_v = vx.tip_v;
  v_sway = vx.sway;
  v_grass_color = vx.grass_color;
  v_blade_normal = vx.blade_normal;
  v_ao = vx.ao;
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
  float tip_v;
  float sway;
  vec3 grass_color;
  vec3 blade_normal;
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

float CloudShadow(vec3 p) {
  return max(CloudLayerShadow(p), TitanGroundShadow(p));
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
  // Las puntas que dobla la ola se aclaran: se ve la ráfaga correr.
  // La mancha de viento: la hoja tumbada muestra el dorso, más claro y
  // apenas plateado (`clima.md` §11.8).
  // Bajo una nube la luz llega de todo el cielo y entra entre las matas: la
  // hondura se abre (si no, las raíces salían negras).
  float shade = CloudShadow(pix.world_position);
  vec3 albedo = pix.grass_color * mix(v_ao, 1.0, 0.6 * shade) * (1.0 + 0.45 * shade);
  float turned = clamp(pix.sway, 0.0, 1.3);
  // Parado adentro del prado se tiene que ver pasar: donde no hay mancha el
  // pasto queda un poco más hondo, y la mancha llega clara y plateada.
  albedo *= 1.0 - 0.3 * pix.tip_v * (1.0 - min(turned, 1.0));
  albedo = mix(albedo, albedo * 1.6 + vec3(0.12, 0.16, 0.13), 0.95 * min(turned, 1.1));
  // Bajo las nubes, como el terreno.
  material.base_color = vec4(albedo * (1.0 - 0.5 * shade), 1.0);
  // Se ilumina como el prado (el "arriba" del suelo), no brizna a
  // brizna: así se ve como un manto, como en Breath of the Wild.
  // El "arriba" del planeta y no GetWorldNormal(): esa se invierte en la
  // cara de atrás de cada brizna y la mitad salían oscuras.
  // Entre el "arriba" del suelo (manto parejo) y hacia dónde se dobla
  // la brizna (mechones claros al sol, oscuros del otro lado).
  vec3 ground_up = normalize(pix.world_position);
  material.normal = normalize(mix(ground_up, normalize(pix.blade_normal), 0.35));
  material.roughness = 0.9;
  material.specular = 0.1;
  // Cielo arriba y rebote cálido entre las briznas (como el terreno).
  vec3 ambient = mix(u_bounce_color,
                     u_fill_color, 0.6);
  // Más luz en el manto a la sombra (0,34 → 0,50, `iluminacion.md` §2).
  material.emissive = albedo * ambient * (0.5 + 0.15 * shade);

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
  // Contraluz: mirando hacia el sol, la luz atraviesa las puntas y el
  // prado se enciende en verde lima (lo que más se ve en la referencia).
  // Se mide en el plano del suelo: basta mirar hacia el lado del sol.
  vec3 to_frag = pix.world_position - u_camera;
  vec3 sun = normalize(u_sun_dir);
  vec3 flat_view = to_frag - ground_up * dot(to_frag, ground_up);
  vec3 flat_sun = sun - ground_up * dot(sun, ground_up);
  float toward = max(dot(normalize(flat_view + vec3(1e-5)),
                         normalize(flat_sun + vec3(1e-5))), 0.0);
  float glow = toward * toward * (0.3 + 0.7 * pix.tip_v) * (1.0 - shade);
  // Lima: el sol filtrado por la hoja (`iluminacion.md` §4).
  material.emissive += albedo * LcLime(u_sun_color) * glow * 1.0;
  pix.g_ndl = dot(material.normal, sun);
  // De noche: las puntas se platean con la luna y las olas del viento
  // corren como un brillo por el prado (se ve la forma del manto; sin
  // esto era una pared negra). sun_color de noche es el de la luna.
  float sheen = pix.tip_v * pix.tip_v * (0.35 + 0.65 * pix.sway) * u_night;
  material.emissive += (albedo + vec3(0.06, 0.09, 0.14)) *
      u_sun_color * sheen * 0.8;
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
  // Pasto: cada hoja cambia de tono; a la mitad para no ensuciar el manto.
  // Sin `fwidth` (da 0 en este motor, `iluminacion.md` §1).
  float edge = LcTerminator(pix.g_ndl) * u_cel * 0.5;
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
// Pasto: borde más suave (manto pintado), pero la sombra de árboles y lomas cae limpia.
LightTerms Light(inout Pix pix, MaterialInputs material, LightContext light) {
  // Luces locales (antorcha y fogata, `recursos.md` §9.2): solo difusa,
  // envuelta para que alumbre suave, sin cel ni sombra de nube. La caída
  // la da el motor: llega a 0 en el alcance, sin escalón.
  if (light.type > 0.5) {
    LightTerms local;
    float local_ndl = dot(light.normal, light.light_vector);
    local.diffuse = material.base_color.rgb * (1.0 / 3.14159265) *
        light.color * light.distance_attenuation *
        clamp((local_ndl + 1.0) / 2.0, 0.0, 1.0);
    local.specular = vec3(0.0);
    return local;
  }
  float ndl = dot(light.normal, light.light_vector);
  float grazing = WlGrazing(pix.world_position);
  ndl += WcBreath(pix) * (1.0 - 0.7 * grazing);
  float lambert = max(ndl, 0.0) * light.shadow * light.cone_attenuation;
  float soft = max(max(u_cel_soft * 2.0, 0.002), 0.12 * grazing);
  pix.sun_face = smoothstep(0.05 - soft, 0.05 + soft, ndl);
  float lit = smoothstep(0.05 - soft, 0.05 + soft, ndl) *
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
                  u_cel * (1.0 - lit));
  vec3 color = r.direct_diffuse + r.direct_specular +
      (r.indirect_diffuse + r.emissive) * tint + r.indirect_specular;
  // Contraste cálido / frío (`iluminacion.md` §5).
  color = LcTemperature(color, r.direct_diffuse, material.base_color.rgb,
                        u_fill_color, lit, 1.0);
  color = Watercolor(pix, color, material.base_color.rgb, lit);
  // Gradación final suave (`iluminacion.md` §7).
  color = LcGrade(color);
  return vec4(color * r.alpha, r.alpha);
}

// Cada hoja va una sola vez y se ve igual por los dos lados: con la normal del
// lado que antes quedaba a la vista (`GrassRingComponent.OneSided`).
#define LADO (false == (determinant(mat3(MODEL_MATRIX)) < 0.0))
void fragment() {
  Pix pix;
  pix.world_position = v_position;
  pix.front_facing = LADO;
  pix.dead = false;
  pix.world_normal = normalize(v_normal) * (LADO ? 1.0 : -1.0);
  pix.frag_coord = FRAGCOORD;
  pix.camera_position = vec4(CAMERA_POSITION_WORLD, 1.0);
  pix.view_vector = pix.camera_position.xyz - v_position;
  pix.view_direction = normalize(pix.view_vector);
  pix.screen_uv = SCREEN_UV;
  pix.view_depth = -(VIEW_MATRIX * vec4(v_position, 1.0)).z;
  pix.tip_v = v_tip_v;
  pix.sway = v_sway;
  pix.grass_color = v_grass_color;
  pix.blade_normal = v_blade_normal;
  pix.g_ndl = 1.0;
  pix.wc_breath = 1e9;
  pix.sun_face = 1.0;
  MaterialInputs material = InitMaterialInputs(pix.world_normal);
  Surface(pix, material);
  IndirectTerms ind = IndirectLight(material, pix.world_normal, pix.view_direction, WL_AO);
  m_base_color = material.base_color;
  m_normal = material.normal;
  m_side = LADO ? 1.0 : -1.0;
  m_emissive = material.emissive;
  m_surface = vec3(material.roughness, material.metallic, material.specular);
  m_indirect_diffuse = ind.diffuse;
  m_indirect_specular = ind.specular;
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
  pix.frag_coord = FRAGCOORD;
  pix.camera_position = vec4((INV_VIEW_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz, 1.0);
  pix.view_vector = pix.camera_position.xyz - v_position;
  pix.view_direction = normalize(pix.view_vector);
  pix.screen_uv = SCREEN_UV;
  pix.view_depth = -(VIEW_MATRIX * vec4(v_position, 1.0)).z;
  pix.tip_v = v_tip_v;
  pix.sway = v_sway;
  pix.grass_color = v_grass_color;
  pix.blade_normal = v_blade_normal;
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
