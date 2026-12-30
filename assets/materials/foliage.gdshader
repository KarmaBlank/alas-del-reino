// Follaje de árboles y arbustos (`docs/specs/scenery.md` §3).
//
// Cada tarjeta (dos triángulos) lleva dibujadas, con el shader y sin
// texturas, hojas u hojas de pino; lo demás se descarta. Así los árboles
// tienen hojas y ramas, no bultos lisos. El recorte también vale para las
// sombras: la sombra de un árbol sale moteada, con huecos entre las hojas.
//
// Atributos (los arma `scenery_builder.dart`):
// - uv: coordenadas en la tarjeta (0..1);
// - color.rgb: color de la hoja; color.a: tipo (1 = racimo de hojas
//   anchas, 0 = rama de pino: uv.x a lo largo, del tronco a la punta);
// - normal: la del VOLUMEN de la copa (desde su centro), no la de la
//   tarjeta: toda la copa se sombrea como una sola masa suave.
//
// Sale de `foliage.fmat` con `tools/fmat2gd.py`.
shader_type spatial;
render_mode cull_disabled, world_vertex_coords, fog_disabled, ambient_light_disabled, specular_disabled;

#include "motor.gdshaderinc"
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
uniform float u_time = 0.0;
uniform vec3 u_wind = vec3(3.2, 0.0, 1.1);
uniform vec3 u_sun_dir = vec3(0.0, 1.0, 0.0);
uniform vec3 u_sun_color = vec3(1.0, 0.9, 0.72);
uniform vec3 u_fill_color = vec3(0.35, 0.45, 0.75);
uniform vec3 u_bounce_color = vec3(0.3, 0.32, 0.16);
uniform vec4 u_cloud_shell = vec4(12550.0, 12670.0, 12500.0, 0.45);
uniform float u_cloud_scale = 220.0;
uniform vec3 u_cloud_wind = vec3(3.2, 0.0, 1.1);
uniform vec3 u_cloud_seed = vec3(0.0);
uniform vec4 u_titan_ground = vec4(0.0, 1.0, 0.0, 0.0);
uniform vec4 u_titan_ground_axis = vec4(0.0, 0.0, 1.0, 0.0);

// Lo que `vertex()` le pasa a `fragment()`.
varying vec4 wl_v0;
varying vec4 wl_v1;
varying vec4 wl_v2;
varying vec4 wl_v3;
varying vec4 wl_v4;
#define v_position wl_v0.xyz
#define v_normal wl_v1.xyz
#define v_card_uv wl_v4.xy
#define v_card_kind wl_v0.w
#define v_crown_normal wl_v2.xyz
#define v_leaf_color wl_v3.xyz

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

// ── Vértice ──

struct Vtx {
  vec2 card_uv;
  float card_kind;
  vec3 crown_normal;
  vec3 leaf_color;
};

void Vertex(inout Vtx vx, inout VertexInputs vertex) {
  vx.card_uv = vertex.uv;
  vx.card_kind = vertex.color.a;
  vx.crown_normal = vertex.world_normal;
  vx.leaf_color = vertex.color.rgb;
  // Se mecen con el viento: más en las puntas (las tarjetas de arriba y
  // las puntas de las ramas), con fase según el lugar.
  vec3 wp = vertex.world_position;
  vec3 up = normalize(wp);
  vec3 w = u_wind - up * dot(u_wind, up);
  w = normalize(w + vec3(1e-5));
  float phase = dot(wp, vec3(0.37, 0.29, 0.41));
  float reach = vx.card_kind > 0.5 ? 0.6 + 0.4 * vertex.uv.y : vertex.uv.x;
  float sway = sin(u_time * 1.6 + phase) * 0.6 +
               sin(u_time * 3.7 + phase * 1.7) * 0.25;
  vertex.world_position = wp + (w * 0.025 + up * 0.01) * sway * reach;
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
  v_card_uv = vx.card_uv;
  v_card_kind = vx.card_kind;
  v_crown_normal = vx.crown_normal;
  v_leaf_color = vx.leaf_color;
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
  vec2 card_uv;
  float card_kind;
  vec3 crown_normal;
  vec3 leaf_color;
  float g_ndl;
  float wc_breath;
};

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

// Igual que en terrain.fmat.
float CloudLayerShadow(vec3 p) {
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

// Una hoja: almendra con punta, a lo largo de x en su marco. Devuelve
// > 0 dentro (más en el centro) y la distancia a la nervadura.
float Leaf(vec2 p, vec2 center, float angle, float size, out float vein) {
  vec2 d = p - center;
  float c = cos(angle), s = sin(angle);
  vec2 l = vec2(c * d.x + s * d.y, -s * d.x + c * d.y) / size;
  // x de -1 a 1; ancho máximo 0,42 a un tercio, punta afilada.
  float x = clamp(l.x, -1.0, 1.0);
  float width = 0.42 * pow(max(1.0 - x * x, 0.0), 0.7) *
                (1.0 - 0.25 * x);
  vein = abs(l.y) / max(width, 1e-3);
  return (abs(l.x) < 1.0) ? width - abs(l.y) : -1.0;
}

// Racimo de 14 hojas chicas alrededor del centro de la tarjeta
// (posiciones fijas pero giradas por tarjeta con su color, para no
// repetir). Chicas y apretadas: con 8 grandes la copa se veía hecha de
// estrellas sueltas.
float LeafCluster(vec2 uv, float seed, out float shade) {
  vec2 p = uv * 2.0 - 1.0;
  float best = -1.0;
  shade = 1.0;
  for (int i = 0; i < 14; i++) {
    float fi = float(i);
    float a = fi * 2.39996 + seed * 6.28;
    float r = 0.08 + 0.62 * sqrt(fract(fi * 0.618 + seed));
    vec2 center = vec2(cos(a), sin(a)) * r;
    float vein;
    // Hojas que apuntan hacia afuera del racimo.
    float inside = Leaf(p, center, a + 0.5 * sin(fi * 3.1 + seed * 9.0),
                        0.2 + 0.07 * fract(fi * 0.37 + seed * 3.0), vein);
    if (inside > best) {
      best = inside;
      // Nervadura central más oscura y hojas de distinto tono.
      shade = (0.84 + 0.28 * fract(fi * 0.73 + seed * 5.0)) *
              (0.8 + 0.2 * smoothstep(0.0, 0.3, vein));
    }
  }
  return best;
}

// Rama de pino: tallo al centro y agujas en espina de pescado que se
// acortan hacia la punta (uv.x: del tronco a la punta).
float PineFrond(vec2 uv, out float shade) {
  float x = uv.x;
  float y = uv.y * 2.0 - 1.0;
  // Contorno de la rama: ancha cerca del tronco, en punta al final, con
  // el borde mordido en mechones (no un peine perfecto).
  float lobes = 0.85 + 0.15 * sin(x * 31.0 + y * 3.0);
  float envelope = 0.95 * pow(max(1.0 - x, 0.0), 0.5) *
                   smoothstep(0.0, 0.1, x) * lobes;
  float ay = abs(y);
  float stem = 0.05 * (1.0 - x) - ay;
  // Mechones de agujas inclinados hacia la punta; huecos chicos entre
  // ellos (que se vea follaje, no un plano).
  float needle_phase = fract(x * 11.0 - ay * 1.6);
  float needle = (0.42 - abs(needle_phase - 0.5)) * 0.4;
  float inside = min(envelope - ay, max(needle, stem));
  // Más oscuro hacia el tallo y en el fondo de cada mechón.
  shade = 0.7 + 0.35 * (ay / max(envelope, 1e-3)) * (0.6 + 0.4 * needle_phase) +
          0.1 * x;
  return inside;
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
  float tone;
  float inside = pix.card_kind > 0.5
      ? LeafCluster(pix.card_uv, fract(dot(pix.leaf_color, vec3(7.1, 13.3, 3.7))), tone)
      : PineFrond(pix.card_uv, tone);
  float alpha = inside > 0.0 ? 1.0 : 0.0;
  material.base_color.a = alpha;
  if (alpha < 0.5) { pix.dead = true; return; }

  vec3 albedo = pix.leaf_color * tone;
  float shade = CloudShadow(pix.world_position);
  material.base_color = vec4(albedo * (1.0 - 0.5 * shade), 1.0);
  // La normal del volumen de la copa (la tarjeta en sí no importa).
  vec3 n = normalize(pix.crown_normal);
  material.normal = n;
  material.roughness = 0.85;
  material.specular = 0.12;
  vec3 sun = normalize(u_sun_dir);
  float lit = max(dot(n, sun), 0.0) * (1.0 - shade);
  vec3 up = normalize(pix.world_position);
  vec3 ambient = LcHemi(n, up, u_fill_color,
                        u_bounce_color);
  // Más luz en la sombra y el velo del cielo (`iluminacion.md` §2).
  vec3 fill = albedo * (ambient * (0.58 - 0.36 * lit) +
      LcVeil(u_fill_color, 0.06) * (1.0 - lit));
  // Contraluz: las hojas dejan pasar luz lima, más ancha (§4).
  vec3 to_frag = normalize(pix.world_position - u_camera);
  float through = LcThrough(to_frag, sun) * (1.0 - shade);
  material.emissive = fill + albedo * LcLime(u_sun_color) * through;
  pix.g_ndl = dot(n, sun);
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
  // Sin `fwidth` (da 0 tras el `discard` del recorte, §1).
  float edge = LcTerminator(pix.g_ndl) * u_cel;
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
// Copas: masa clara al sol y masa en sombra, sin degradé.
LightTerms Light(inout Pix pix, MaterialInputs material, LightContext light) {
  // Luces locales (antorcha y fogata, `recursos.md` §9.2): solo difusa,
  // envuelta para que alumbre suave, sin cel ni sombra de nube. La caída
  // la da el motor: llega a 0 en el alcance, sin escalón.
  if (light.type > 0.5) {
    LightTerms local;
    float local_ndl = dot(light.normal, light.light_vector);
    local.diffuse = material.base_color.rgb * (1.0 / 3.14159265) *
        light.color * light.distance_attenuation *
        clamp((local_ndl + 0.8) / 1.8, 0.0, 1.0);
    local.specular = vec3(0.0);
    return local;
  }
  float ndl = dot(light.normal, light.light_vector);
  ndl += WcBreath(pix);
  float lambert = max(ndl, 0.0) * light.shadow * light.cone_attenuation;
  float soft = max(u_cel_soft * 1.0, 0.002);
  float lit = smoothstep(0.02 - soft, 0.02 + soft, ndl) *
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
  // Brillo de contorno en las siluetas que reciben sol; más fuerte
  // mirando hacia el sol (contraluz dorado de BotW). Borde neto.
  vec3 to_eye = normalize(u_camera - pix.world_position);
  vec3 rim_n = material.normal;
  float edge = 1.0 - clamp(dot(rim_n, to_eye), 0.0, 1.0);
  float rim = smoothstep(0.72, 0.8, edge);
  float toward_sun = clamp(dot(-to_eye, normalize(u_sun_dir)) * 0.5 + 0.5, 0.0, 1.0);
  color += material.base_color.rgb * wl_sun_light.rgb *
      (rim * mix(0.25, 1.0, toward_sun) * lit * u_cel_rim * 0.7);
  color = Watercolor(pix, color, material.base_color.rgb, lit);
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
  pix.frag_coord = FRAGCOORD;
  pix.camera_position = vec4(CAMERA_POSITION_WORLD, 1.0);
  pix.view_vector = pix.camera_position.xyz - v_position;
  pix.view_direction = normalize(pix.view_vector);
  pix.screen_uv = SCREEN_UV;
  pix.view_depth = -(VIEW_MATRIX * vec4(v_position, 1.0)).z;
  pix.card_uv = v_card_uv;
  pix.card_kind = v_card_kind;
  pix.crown_normal = v_crown_normal;
  pix.leaf_color = v_leaf_color;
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
  pix.frag_coord = FRAGCOORD;
  pix.camera_position = vec4((INV_VIEW_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz, 1.0);
  pix.view_vector = pix.camera_position.xyz - v_position;
  pix.view_direction = normalize(pix.view_vector);
  pix.screen_uv = SCREEN_UV;
  pix.view_depth = -(VIEW_MATRIX * vec4(v_position, 1.0)).z;
  pix.card_uv = v_card_uv;
  pix.card_kind = v_card_kind;
  pix.crown_normal = v_crown_normal;
  pix.leaf_color = v_leaf_color;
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
