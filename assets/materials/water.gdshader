// El agua del planeta.
//
// - Vértices: marejada (las mismas ondas que usa la física en Dart, ver
//   SeaWaves), así el mar se mueve de verdad y flotas con él.
// - Color: según cuánta agua hay entre la superficie y el fondo (profundidad
//   real de la escena): transparente y turquesa en la orilla, azul hondo mar
//   adentro, y espuma donde el agua toca la arena.
// - Refracción: el fondo se ve doblado por las olas.
// - Reflejo: el reflejo plano de la escena (orillas, montañas, el viajero),
//   torcido por las olas; si no hay captura, el reflejo del cielo.
//
// Sale de `water.fmat` con `tools/fmat2gd.py`.
shader_type spatial;
render_mode cull_disabled, world_vertex_coords, fog_disabled, ambient_light_disabled, specular_disabled, blend_premul_alpha, depth_draw_never, shadows_disabled;

#define WL_AGUA
#include "motor.gdshaderinc"
#include "motor_luz.gdshaderinc"
#include "motor_escena.gdshaderinc"

uniform float u_time = 0.0;
// Cuánto pasó desde que la malla se recentró: 0 lo de antes, 1 lo de ahora (`water.md` §25).
uniform float u_cap_blend = 1.0;
uniform vec4 u_wave_dir0 = vec4(1.0, 0.0, 0.0, 0.1);
uniform vec4 u_wave_dir1 = vec4(1.0, 0.0, 0.0, 0.1);
uniform vec4 u_wave_dir2 = vec4(1.0, 0.0, 0.0, 0.1);
uniform vec4 u_wave_dir3 = vec4(1.0, 0.0, 0.0, 0.1);
uniform vec4 u_wave_dir4 = vec4(1.0, 0.0, 0.0, 0.1);
uniform vec4 u_wave_dir5 = vec4(1.0, 0.0, 0.0, 0.1);
uniform vec4 u_wave_dir6 = vec4(1.0, 0.0, 0.0, 0.1);
uniform vec4 u_wave_dir7 = vec4(1.0, 0.0, 0.0, 0.1);
uniform vec4 u_wave_par0 = vec4(0.0, 1.0, 0.0, 0.0);
uniform vec4 u_wave_par1 = vec4(0.0, 1.0, 0.0, 0.0);
uniform vec4 u_wave_par2 = vec4(0.0, 1.0, 0.0, 0.0);
uniform vec4 u_wave_par3 = vec4(0.0, 1.0, 0.0, 0.0);
uniform vec4 u_wave_par4 = vec4(0.0, 1.0, 0.0, 0.0);
uniform vec4 u_wave_par5 = vec4(0.0, 1.0, 0.0, 0.0);
uniform vec4 u_wave_par6 = vec4(0.0, 1.0, 0.0, 0.0);
uniform vec4 u_wave_par7 = vec4(0.0, 1.0, 0.0, 0.0);
uniform vec3 u_shallow_color = vec3(0.08, 0.40, 0.40);
uniform vec3 u_deep_color = vec3(0.015, 0.085, 0.15);
uniform float u_depth_falloff = 0.22;
uniform float u_clarity = 0.035;
uniform vec3 u_sun_dir = vec3(0.0, 1.0, 0.0);
uniform float u_daylight = 1.0;
uniform float u_refraction_strength = 1.2;
uniform float u_reflection_distortion = 0.6;
uniform float u_mirror_floor = 1.0;
uniform vec4 u_cloud_shell = vec4(12550.0, 12670.0, 12500.0, 0.45);
uniform float u_cloud_scale = 220.0;
uniform vec3 u_cloud_wind = vec3(1.0, 0.0, 0.35);
uniform vec3 u_cloud_seed = vec3(0.0);
uniform vec3 u_cloud_lit = vec3(1.0);
uniform vec3 u_cloud_shade = vec3(0.45, 0.5, 0.6);
uniform vec4 u_titan_ground = vec4(0.0, 1.0, 0.0, 0.0);
uniform vec4 u_titan_ground_axis = vec4(0.0, 0.0, 1.0, 0.0);
uniform float u_water_shadow = 2.0;
uniform vec3 u_camera_pos = vec3(0.0);
uniform vec3 u_sky_zenith = vec3(0.05, 0.19, 0.62);
uniform vec3 u_sky_horizon = vec3(0.48, 0.66, 0.92);
uniform vec4 u_sea_weather = vec4(0.0);
uniform vec4 u_wave_shape = vec4(0.0, 0.075, 0.0, 0.0);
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
#define v_position wl_v0.xyz
#define v_normal wl_v1.xyz
#define v_swell_amount wl_v0.w
#define v_seabed_depth wl_v1.w
#define v_land_depth wl_v2.w
#define v_wave_at wl_v2.xyz
#define v_open_mix wl_v3.x
#define v_sea wl_v3.y
#define v_run wl_v3.z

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
#define s_swell_h wl_f2.w
#define s_swell_tight wl_f3.w
#define s_touch_foam wl_f4.w

// ── Vértice ──

struct Vtx {
  float swell_amount;
  float seabed_depth;
  float land_depth;
  vec3 wave_at;
  float open_mix;
  float sea;
  float run;
  float swell;
  float seabed;
};

// Una onda: dir.xyz = hacia dónde viaja, dir.w = número de onda k.
// par.x = altura en la costa, par.w = en mar abierto, par.y = rapidez
// angular, par.z = fase.
// Además de subir y bajar, el agua se corre hacia la cresta (ola de
// Gerstner): crestas afiladas y valles anchos, como en el mar de verdad.
void AddWaveV(vec3 p, vec3 up, vec4 dir, vec4 par,
             float open, float cell, inout float h, inout vec3 grad,
             inout vec3 slide) {
  float a = dir.w * dot(dir.xyz, p) - par.y * u_time + par.z;
  float amp = mix(par.x, par.w, open);
  float pull = mix(u_wave_shape.y / dir.w,
                   par.w * u_wave_shape.x, open);
  float c = cos(a);
  // Donde la malla ya no alcanza a dibujar esta onda, el vértice no la sube: al
  // recentrarse, cada vértice caía en otra parte de la ola y el mar daba un
  // brinco. El brillo (el píxel) la lleva igual.
  float held = smoothstep(2.5, 5.0, 6.2831853 / (dir.w * cell));
  h += amp * sin(a) * held;
  grad += amp * dir.w * c * dir.xyz;
  slide += (dir.xyz - up * dot(dir.xyz, up)) * (pull * c * held);
}

// Olas de orilla (`water.md` §23). [P] cuenta frentes: crece con el tiempo y
// con la hondura, así que cada frente (P entero) camina hacia la arena. La
// línea va torcida por zonas: derecha, calcaba el fondo como una curva de
// nivel. La usan el vértice (alto) y el píxel (espuma).
float ShorePhase(vec3 p, float bed) {
  float bend = sin(dot(p, vec3(0.11, 0.07, -0.09))) * 0.3 +
      sin(dot(p, vec3(-0.19, 0.23, 0.14)) + 1.7) * 0.16 +
      sin(dot(p, vec3(0.53, -0.37, 0.41)) + 4.1) * 0.05;
  return bed / 0.9 + u_time / 4.5 + bend;
}

// Cada frente con su fuerza: vienen en tandas. 0,45..1.
float ShoreForce(float phase) {
  return 0.45 + 0.55 * fract(sin(floor(phase) * 12.9898) * 43758.5453);
}

// Alto del frente: sube de golpe adelante y baja largo por detrás. 0..1.
float Breaker(vec3 p, float bed) {
  float shoal = smoothstep(2.6, 0.9, bed) * smoothstep(0.05, 0.35, bed);
  float phase = ShorePhase(p, bed);
  float x = fract(phase);
  return shoal * smoothstep(0.0, 0.14, x) * exp(-x * 4.5) * 1.7 *
      ShoreForce(phase);
}

// La lámina que sube por la arena cuando llega un frente y vuelve. 0..1.
float Swash(vec3 p) {
  float phase = ShorePhase(p, 0.0);
  float x = fract(phase);
  return smoothstep(0.0, 0.3, x) * (1.0 - smoothstep(0.32, 1.0, x)) *
      ShoreForce(phase);
}

void Vertex(inout Vtx vx, inout VertexInputs vertex) {
  vec3 p = vertex.world_position;
  vec3 up = normalize(p);
  float h = 0.0;
  vec3 grad = vec3(0.0);
  vec3 slide = vec3(0.0);
  float bed = max(vx.seabed, 0.0);
  float open = smoothstep(5.0, 14.0, bed) * u_wave_shape.z;
  // Ancho de la celda ahí: los anillos se abren con la distancia al centro.
  float cell = 0.3 + 0.05 * length(vertex.position.xz);
  AddWaveV(p, up, u_wave_dir0, u_wave_par0, open, cell, h, grad, slide);
  AddWaveV(p, up, u_wave_dir1, u_wave_par1, open, cell, h, grad, slide);
  AddWaveV(p, up, u_wave_dir2, u_wave_par2, open, cell, h, grad, slide);
  AddWaveV(p, up, u_wave_dir3, u_wave_par3, open, cell, h, grad, slide);
  AddWaveV(p, up, u_wave_dir4, u_wave_par4, open, cell, h, grad, slide);
  AddWaveV(p, up, u_wave_dir5, u_wave_par5, open, cell, h, grad, slide);
  AddWaveV(p, up, u_wave_dir6, u_wave_par6, open, cell, h, grad, slide);
  AddWaveV(p, up, u_wave_dir7, u_wave_par7, open, cell, h, grad, slide);
  // En lagos y cerca de la costa la marejada se apaga; también lejos de
  // la cámara (ahí la malla es tosca y las olas se veían dentadas).
  // Sobre lo bajo las olas se apagan con la hondura (`water.md` §17,
  // `SeaWaves.shore`): a 0,3 u casi nada, a 3 u enteras. Con tormenta,
  // además, la cresta no pasa la mitad de la hondura (`shoreCap`). Si
  // no, el agua subía sobre las playas a ras del mar y se veía gente
  // parada en ella.
  float shore = smoothstep(0.0, 3.0, bed);
  float calm = vx.swell * shore *
      (1.0 - smoothstep(70.0, 260.0, distance(p, u_camera_pos)));
  h = min(h * calm, 0.5 * bed);
  grad *= calm;
  slide *= calm;
  // Solo en el mar (en lagos y ríos el oleaje es 0) y cerca de la cámara;
  // con tormenta, mucho más alta.
  // Recortado a 0 como antes: en la costa el fondo va de 0 (no de −10)
  // a lo del agua, y la ola que rompe y el color quedan donde estaban.
  // La ola que rompe, nunca más alta que media hondura.
  vx.sea = smoothstep(0.0, 0.02, vx.swell) *
      (1.0 - smoothstep(60.0, 180.0, distance(p, u_camera_pos)));
  h += min(Breaker(p, bed) * vx.sea *
      (0.11 + 0.5 * u_sea_weather.x), 0.5 * bed);
  // La lámina sube a lo sumo 0,06 u (0,1 con tormenta): moja los pies.
  vx.run = Swash(p) * vx.sea;
  h += vx.run * (0.06 + 0.04 * u_sea_weather.x) *
      (1.0 - smoothstep(0.0, 0.5, bed));
  vx.swell_amount = vx.swell * shore;
  vx.seabed_depth = bed;
  vx.land_depth = vx.seabed;
  vx.wave_at = p;
  vx.open_mix = open;
  vertex.world_position = p + up * h + slide;
  vertex.world_normal = normalize(up - (grad - up * dot(grad, up)));
}

void vertex() {
  Vtx vx;
  vx.swell = mix(CUSTOM0.z, CUSTOM0.x, u_cap_blend);
  vx.seabed = mix(CUSTOM0.w, CUSTOM0.y, u_cap_blend);
  VertexInputs vertex = WlVertexInputs(VERTEX, NORMAL, UV, UV2, CUSTOM0, CUSTOM1 * COLOR,
      MODEL_MATRIX, CAMERA_POSITION_WORLD);
  Vertex(vx, vertex);
  VERTEX = vertex.world_position;
  WL_POSITION
  NORMAL = vertex.world_normal;
  v_position = vertex.world_position;
  v_normal = vertex.world_normal;
  v_swell_amount = vx.swell_amount;
  v_seabed_depth = vx.seabed_depth;
  v_land_depth = vx.land_depth;
  v_wave_at = vx.wave_at;
  v_open_mix = vx.open_mix;
  v_sea = vx.sea;
  v_run = vx.run;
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
  vec2 depth_zw;
  mat4 view_projection;
  float swell_amount;
  float seabed_depth;
  float land_depth;
  vec3 wave_at;
  float open_mix;
  float sea;
  float run;
  float swell_h;
  float swell_tight;
  float touch_foam;
};

WL_SCENE_FUNCTIONS

// cuánto se junta el agua (< 1 en la cresta)

// [m]: cuánto se junta en cada eje del plano ([e1], [e2]) y cruzado.
void AddWave(inout Pix pix, vec3 p, vec3 e1, vec3 e2, vec4 dir, vec4 par,
             inout float h, inout vec3 grad, inout vec3 m) {
  float a = dir.w * dot(dir.xyz, p) - par.y * u_time + par.z;
  float amp = mix(par.x, par.w, pix.open_mix);
  float pull = mix(u_wave_shape.y,
                   par.w * u_wave_shape.x * dir.w, pix.open_mix);
  float s = sin(a);
  h += amp * s;
  grad += amp * dir.w * cos(a) * dir.xyz;
  vec2 d = vec2(dot(dir.xyz, e1), dot(dir.xyz, e2));
  m += (pull * s) * vec3(d.x * d.x, d.y * d.y, d.x * d.y);
}

// Una onda corta de "picado": solo existe en el dibujo (es muy fina para
// la malla). Se apaga con la distancia antes de que se vuelva más chica
// que un píxel; si no, a lo lejos parpadea y hace rayas (moiré).
void AddChop(vec3 p, vec3 dir, float wavelength, float amp,
             float speed, float phase, float dist, inout vec3 grad) {
  float fade = 1.0 - smoothstep(wavelength * 8.0, wavelength * 26.0, dist);
  if (fade <= 0.0) return;
  float k = 6.2831853 / wavelength;
  // Crestas torcidas y fuerza por zonas: tres ondas rectas, vistas desde lo
  // alto, hacían una trama de cuadros en los lagos.
  float bend = 1.7 * sin(k * 0.23 * dot(dir.zxy, p) + phase * 2.0);
  float zone = 0.6 + 0.4 * sin(k * 0.13 * dot(dir.yzx, p) - phase);
  float a = k * dot(dir, p) - speed * u_time + phase + bend;
  grad += fade * zone * amp * k * cos(a) * dir;
}

// La segunda capa del mar (`water.md` §24): olas medianas de cresta filosa que
// cruzan a las grandes. Solo se dibujan. [slope]: su pendiente máxima.
void AddCross(vec3 p, vec3 dir, float wavelength, float slope, float phase,
              float dist, inout vec3 grad) {
  float fade = 1.0 - smoothstep(wavelength * 9.0, wavelength * 30.0, dist);
  if (fade <= 0.0) return;
  float k = 6.2831853 / wavelength;
  // Se tuercen y vienen por grupos: rectas y parejas hacen una trama.
  float bend = 1.3 * sin(k * 0.19 * dot(dir.yzx, p) + phase * 1.7);
  float group = 0.55 + 0.45 * sin(k * 0.11 * dot(dir.zxy, p) + k * 0.05 * dot(dir, p) - u_time * 0.35 + phase);
  // Las más largas corren más rápido, como en el agua honda.
  float a = k * dot(dir, p) - sqrt(k) * 1.9 * u_time + phase + bend;
  // exp(sin): valle ancho y cresta angosta.
  grad += fade * group * slope * 1.5 * cos(a) * exp(sin(a) - 1.0) * dir;
}

// Normal de la marejada más el picado. Todo en coordenadas del mundo: así
// no hay costuras (una textura de ondas se corta en las caras del cubo).
vec3 WaterNormal(inout Pix pix, vec3 p, vec3 up, float dist) {
  float h = 0.0;
  vec3 grad = vec3(0.0);
  vec3 e1 = normalize(cross(up, abs(up.y) < 0.9 ? vec3(0.0, 1.0, 0.0)
                                                : vec3(1.0, 0.0, 0.0)));
  vec3 e2 = cross(up, e1);
  vec3 out_dir = up;
  vec3 m = vec3(0.0);
  AddWave(pix, pix.wave_at, e1, e2, u_wave_dir0, u_wave_par0, h, grad, m);
  AddWave(pix, pix.wave_at, e1, e2, u_wave_dir1, u_wave_par1, h, grad, m);
  AddWave(pix, pix.wave_at, e1, e2, u_wave_dir2, u_wave_par2, h, grad, m);
  AddWave(pix, pix.wave_at, e1, e2, u_wave_dir3, u_wave_par3, h, grad, m);
  AddWave(pix, pix.wave_at, e1, e2, u_wave_dir4, u_wave_par4, h, grad, m);
  AddWave(pix, pix.wave_at, e1, e2, u_wave_dir5, u_wave_par5, h, grad, m);
  AddWave(pix, pix.wave_at, e1, e2, u_wave_dir6, u_wave_par6, h, grad, m);
  AddWave(pix, pix.wave_at, e1, e2, u_wave_dir7, u_wave_par7, h, grad, m);
  // Lejos, plana (como en el vértice): refleja el cielo parejo. En mar
  // abierto la pendiente pesa × 1,6 en el dibujo (`water.md` §15): las
  // olas largas son suaves y no se leían; la física no cambia.
  // Las de mar abierto ya son empinadas: sin ese aumento.
  float keep = pix.swell_amount * (1.0 - smoothstep(70.0, 260.0, dist));
  grad *= keep * (1.0 + 0.6 * smoothstep(0.0, 0.12, pix.swell_amount) *
      (1.0 - pix.open_mix));
  m *= keep;
  pix.swell_h = h;
  pix.swell_tight = (1.0 - m.x) * (1.0 - m.y) - m.z * m.z;
  // Donde el agua se junta (la cresta) la misma pendiente se empina.
  up *= mix(1.0, clamp(1.0 - m.x - m.y, 0.3, 1.6), pix.open_mix);
  // Solo tres ondas suaves de detalle, largas y bajitas: el agua se ve
  // limpia y lisa (estilo dibujado), no cuadriculada por mil ondas finas.
  AddChop(p, normalize(vec3(0.3, 0.9, -0.2)), 5.3, 0.045, 2.2, 0.0, dist, grad);
  AddChop(p, normalize(vec3(-0.7, 0.1, 0.7)), 3.7, 0.03, 2.7, 1.3, dist, grad);
  AddChop(p, normalize(vec3(0.5, -0.6, -0.6)), 2.6, 0.02, 3.3, 2.9, dist, grad);
  float cross_sea = smoothstep(0.0, 0.12, pix.swell_amount) * pix.sea;
  if (cross_sea > 0.01) {
    float s = cross_sea * (0.13 + 0.16 * u_sea_weather.x);
    AddCross(p, normalize(vec3(0.82, 0.25, 0.51)), 9.3, s, 0.4, dist, grad);
    AddCross(p, normalize(vec3(-0.31, 0.57, 0.76)), 6.4, s * 0.9, 2.1, dist, grad);
    AddCross(p, normalize(vec3(0.55, -0.79, 0.27)), 4.4, s * 0.75, 4.6, dist, grad);
    AddCross(p, normalize(vec3(-0.71, -0.36, 0.6)), 3.0, s * 0.6, 5.5, dist, grad);
    // El rizo: a los pies del que nada, las otras son más grandes que la vista.
    AddCross(p, normalize(vec3(0.12, 0.71, -0.69)), 1.9, s * 0.62, 1.2, dist, grad);
    AddCross(p, normalize(vec3(0.88, -0.17, -0.44)), 1.15, s * 0.55, 3.7, dist, grad);
    AddCross(p, normalize(vec3(-0.52, 0.8, -0.3)), 0.7, s * 0.48, 0.9, dist, grad);
  }
  return normalize(up - (grad - out_dir * dot(grad, out_dir)));
}

// Gotas de lluvia en el agua (`clima.md` §10.6): anillos que nacen y se
// abren, uno por celda de 0,35 u. Devuelve la inclinación de la normal.
float RippleHash(vec3 p) {
  p = fract(p * 0.1031);
  p += dot(p, p.zyx + 31.32);
  return fract((p.x + p.y) * p.z);
}

vec3 RainRipples(vec3 p, vec3 up, float rain) {
  vec3 ax = normalize(cross(up, abs(up.y) < 0.9 ? vec3(0.0, 1.0, 0.0)
                                                : vec3(1.0, 0.0, 0.0)));
  vec3 ay = cross(up, ax);
  // Relativo a la cámara: números chicos y precisos.
  vec3 q = p - floor(u_camera_pos / 64.0) * 64.0;
  vec2 uv = vec2(dot(q, ax), dot(q, ay)) / 0.35;
  vec3 tilt = vec3(0.0);
  for (int k = 0; k < 2; k++) {
    vec2 g = uv + vec2(float(k) * 0.5);
    vec2 cell = floor(g);
    vec2 f = g - cell;
    float h = RippleHash(vec3(cell, float(k) * 7.0));
    float h2 = RippleHash(vec3(cell + vec2(13.0), 3.0));
    if (h2 > rain) continue;
    vec2 d = f - vec2(0.25 + 0.5 * h, 0.25 + 0.5 * h2);
    float r = length(d);
    float age = fract(u_time * 0.9 + h * 7.0);
    float w = exp(-(r - age * 0.42) * (r - age * 0.42) * 900.0) * (1.0 - age);
    vec2 dir = r > 1e-4 ? d / r : vec2(0.0);
    tilt += (ax * dir.x + ay * dir.y) * w * 0.5;
  }
  return tilt;
}

// Rizos finos vistos desde abajo (`water.md` §6.2.1, tercera versión).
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

// Un anillo de `WaterRipples` (la misma forma que `height` en Dart):
// suma su pendiente a [grad] y su espuma a [foam].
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
  // El chapuzón: un disco blanco que se deshace.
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
  // Las crestas de los anillos fuertes (estela, chapuzón) blanquean.
  foam = max(foam, e * smoothstep(0.7, 1.0, cos(x * kW)) * env * 0.5);
}

void Surface(inout Pix pix, inout MaterialInputs material) {
  // Bajo tierra no hay mar (`water.md` §16): el casquete pasa también
  // bajo la tierra firme, y por una boca de cueva o un barranco que baja
  // del nivel del mar se veía su superficie. Con −10 u (la tierra ya
  // bien arriba del mar) la costa queda igual aunque el fondo se
  // interpole entre vértices.
  if (pix.land_depth < -10.0) { pix.dead = true; return; }
  vec3 p = pix.world_position;
  vec3 up = normalize(p);
  vec3 n = WaterNormal(pix, p, up, length(pix.view_vector));
  // Ondas de lo que toca el agua, cerca de la cámara.
  if (length(pix.view_vector) < 60.0) {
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
    float near = 1.0 - smoothstep(40.0, 60.0, length(pix.view_vector));
    // Varios anillos juntos se suman: el tope suave deja ondas, no un disco.
    n = normalize(n - grad * near * 0.45 / (1.0 + length(grad) * 4.5));
    pix.touch_foam = foam * near;
  }
  float rain = u_sea_weather.y;
  if (rain > 0.01 && length(pix.view_vector) < 30.0) {
    n = normalize(n + RainRipples(p, up, rain) *
                      (1.0 - smoothstep(15.0, 30.0, length(pix.view_vector))));
  }
  // Visto desde abajo (buceando), la cara de atrás mira hacia adentro.
  if (!pix.front_facing) n = -n;
  material.normal = n;
  material.base_color = vec4(u_deep_color, 1.0);
  material.roughness = 0.04;
  material.metallic = 0.0;
}

// Dónde cae un punto del mundo en la captura del espejo.
vec3 PlanarUv(vec3 world) {
  vec4 clip = reflection_matrix * vec4(world, 1.0);
  if (clip.w <= 0.0) return vec3(0.0);
  return vec3(0.5 + 0.5 * clip.x / clip.w, 0.5 - 0.5 * clip.y / clip.w, 1.0);
}

// El reflejo de la captura del espejo (un plano tangente bajo el jugador).
//
// - Curvatura: lejos, el mar se curva por debajo del plano. Se lee en la
//   dirección en que rebota la mirada con la normal real de la esfera
//   (sin olas); un punto sobre esa línea cae en el píxel correcto. Cerca
//   es lo mismo que el espejo plano, así que lo cercano queda en su lugar.
// - Olas: solo un vaivén pequeño en pantalla, para que el reflejo se
//   mueva sin despegarse de lo que refleja.
// Devuelve en .a cuánto confiar en él (0 = usar el cielo del entorno).
vec4 PlanarAt(inout Pix pix, vec3 v, vec3 up, vec3 tilt) {
  if (reflection_params.x < 0.5) return vec4(0.0);
  vec3 p = pix.world_position;
  vec3 base = PlanarUv(p + reflect(-v, up) * 60.0);
  vec3 here = PlanarUv(p);
  vec3 wobble = PlanarUv(p + tilt * u_reflection_distortion);
  if (base.z < 0.5 || here.z < 0.5 || wobble.z < 0.5) return vec4(0.0);
  vec2 uv = base.xy + (wobble.xy - here.xy);
  // Fuera de la captura: nada que leer (estirar el borde hacía manchas).
  vec2 edge = min(uv, 1.0 - uv);
  float inside = smoothstep(0.0, 0.12, min(edge.x, edge.y));
  uv = clamp((uv - reflection_crop.xy) / reflection_crop.zw, vec2(0.001), vec2(0.999));
  return vec4(texture(planar_reflection, uv).rgb, inside);
}

// Desde abajo, casi transparente (`water.md` §6.2.1.3): lo que está
// detrás de la superficie en la imagen ya dibujada (la orilla, un
// árbol, el ave), apenas corrido por los rizos ([shift]). Con la cámara
// abajo, el motor lo nubló con la niebla del agua todo el camino,
// también por el aire: se le quita, `(c − color·(1 − e)) / e`. Muy
// lejos (e < 0,02–0,06) ya no queda qué recuperar y manda el cielo
// calculado. .a: cuánto confiar en lo leído.
vec4 ThroughSurface(inout Pix pix, vec2 shift, float base_depth, float fog_k,
                    float dist) {
  if (1.0 < 0.5 || 1.0 < 0.5) {
    return vec4(0.0);
  }
  float got = GetSceneDepth(pix, shift);
  if (got < base_depth) {
    shift = vec2(0.0);
    got = GetSceneDepth(pix, shift);
  }
  float far = got * dist / max(base_depth, 0.001);
  float e = fog_k > 0.0 ? exp(-fog_k * far) : 1.0;
  vec3 c = GetSceneColor(pix, shift);
  c = max((c - wl_fog_color.rgb * (1.0 - e)) / max(e, 0.02), vec3(0.0));
  return vec4(c, smoothstep(0.02, 0.06, e));
}

// --- Ruido idéntico a CloudField / clouds.fmat ------------------------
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

// Las nubes que se ven en el agua: el espejo de la escena no las
// captura (van pegadas a la cámara), así que se sigue el rayo reflejado
// hasta dos alturas de la capa y se pregunta si ahí está el domo de una
// nube (la misma forma que `Cumulus` en `clouds.fmat`, sin bolitas).
// Antes se miraba una sola altura y la mancha plana no coincidía con la
// nube que se ve arriba. Devuelve (color, cuánta nube).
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
    // Dentro del domo: entre la panza y la cima a esta altura.
    // Orilla blanda (con ×6 salían manchas de borde duro).
    float dome = clamp(min(c * 0.82 - layer, layer - 0.06 - (1.0 - c) * 0.4) * 3.0,
                       0.0, 1.0) * clamp(c * 3.0, 0.0, 1.0);
    amount = max(amount, dome);
    spot = max(spot, c);
  }
  // Lejos se pierde en el horizonte; muy al ras manda el espejo.
  // Volando a ras del agua, subir o bajar un poco cambiaba mucho el
  // ángulo del reflejo y las manchas se prendían y apagaban: entrada
  // suave y de color claro (nube al sol).
  amount = smoothstep(0.0, 0.8, amount) * smoothstep(0.0, 0.2, rise) *
      (1.0 - smoothstep(400.0, 1200.0, first));
  vec3 color = mix(u_cloud_shade, u_cloud_lit,
                   0.65 + 0.35 * spot);
  // Las de tormenta son oscuras, también en el espejo.
  color *= mix(1.0, 0.3, clamp(max(u_sea_weather.x, u_sea_weather.y * 0.7), 0.0, 1.0));
  return vec4(color, amount);
}

// Cuánto se juntaba el agua de este punto hace [back] segundos. `wave_at`
// es el agua misma (donde nació), así que la espuma que dejó una cresta
// sigue ahí cuando la cresta ya pasó.
float TightAt(Pix pix, vec3 e1, vec3 e2, float back) {
  vec3 m = vec3(0.0);
  vec4 dirs[8] = vec4[8](u_wave_dir0, u_wave_dir1, u_wave_dir2, u_wave_dir3,
      u_wave_dir4, u_wave_dir5, u_wave_dir6, u_wave_dir7);
  vec4 pars[8] = vec4[8](u_wave_par0, u_wave_par1, u_wave_par2, u_wave_par3,
      u_wave_par4, u_wave_par5, u_wave_par6, u_wave_par7);
  for (int i = 0; i < 8; i++) {
    float s = sin(dirs[i].w * dot(dirs[i].xyz, pix.wave_at) -
        pars[i].y * (u_time - back) + pars[i].z);
    vec2 d = vec2(dot(dirs[i].xyz, e1), dot(dirs[i].xyz, e2));
    m += (pars[i].w * u_wave_shape.x * dirs[i].w * s) *
        vec3(d.x * d.x, d.y * d.y, d.x * d.y);
  }
  m *= pix.swell_amount;
  return (1.0 - m.x) * (1.0 - m.y) - m.z * m.z;
}

// Distancia al centro de burbuja más cercano: 0 en el centro, ~1 en la
// pared. Los centros se mecen despacio: la espuma está viva.
float Bubbles(vec3 p) {
  vec3 base = floor(p - 0.5);
  float best = 4.0;
  for (int i = 0; i < 8; i++) {
    vec3 c = base + vec3(float(i & 1), float((i >> 1) & 1), float(i >> 2));
    vec3 h = vec3(CloudHash(c), CloudHash(c + 17.3), CloudHash(c + 41.9));
    vec3 q = c + 0.5 + 0.36 * sin(h * 6.2831853 + u_time * 0.35) - p;
    best = min(best, dot(q, q));
  }
  return clamp(sqrt(best) * 1.25, 0.0, 1.0);
}

// Encaje de espuma: con [cover] 1 es una capa llena; al bajar se le abren
// agujeros que crecen hasta dejar solo hilos, y se va. x: cuánto tapa, y:
// qué tan gruesa. De lejos, donde un agujero mide menos que un píxel, su
// promedio.
// [open]: 1 en mar abierto (burbujas grandes), 0 en la orilla: ahí las ve uno
// a los pies y del tamaño del viajero parecían placas.
vec2 Lace(vec3 p, float cover, float dist, float open) {
  if (cover < 0.01) return vec2(0.0);
  float blur = mix(smoothstep(9.0, 40.0, dist), smoothstep(25.0, 90.0, dist), open);
  float flat_foam = cover * cover * 0.8;
  if (blur >= 1.0) return vec2(flat_foam, 0.5);
  vec3 warp = vec3(CloudNoise(p * 0.9), CloudNoise(p * 0.9 + 9.1),
                   CloudNoise(p * 0.9 + 23.7)) - 0.5;
  float big = mix(6.5, 2.4, step(0.5, open)), small = mix(17.0, 6.7, step(0.5, open));
  float web = Bubbles(p * big + warp * 1.4) * 0.62 +
      Bubbles(p * small + warp * 2.0) * 0.38;
  float th = mix(0.86, 0.06, mix(cover * 0.92, sqrt(cover), step(0.5, open)));
  float f = smoothstep(th, th + 0.2, web) * smoothstep(0.0, 0.15, cover) *
      mix(0.86, 1.0, open);
  return vec2(mix(f, flat_foam, blur), clamp((web - th) * 2.2, 0.0, 1.0));
}

vec4 Composite(inout Pix pix, MaterialInputs material, LightingResult r) {
  vec3 n = material.normal;
  float dist = length(pix.view_vector);
  vec3 v = pix.view_vector / dist;
  vec3 up = normalize(pix.world_position);
  vec3 sun = normalize(u_sun_dir);
  float ndv = clamp(dot(n, v), 0.0, 1.0);
  float fresnel = 0.02 + 0.98 * pow(1.0 - ndv, 5.0);

  // Luz propia y estable: el sol según la hora (por ahora fijo) más el
  // cielo. No usa la luz con sombras del motor: los bordes de las
  // sombras en el agua salían como manchas oscuras que aparecían de golpe.
  float sun_up = clamp(dot(up, sun), 0.0, 1.0);
  float day = u_daylight;
  // A la sombra de una nube o del titán (`water.md` §18): menos sol en
  // el color (etapa 1) y sin su brillo (etapa 2).
  float sh = WaterShadow(pix.world_position);
  float sh_glint = u_water_shadow > 1.5 ? sh : 0.0;
  vec3 light = mix(vec3(0.03, 0.045, 0.08), vec3(0.35, 0.4, 0.48), day) +
      vec3(1.0, 0.96, 0.88) * sun_up * day * (1.0 - 0.8 * sh);

  // Cuánto se inclina la superficie: tuerce refracción y reflejo.
  vec3 tilt = n - up * dot(n, up);
  vec2 shift =
      ProjectWorldOffsetToScreenUv(pix, tilt * u_refraction_strength) -
      pix.screen_uv;
  // Cerca de los bordes de la pantalla no hay nada que leer más allá: se
  // apaga el desvío para que no salgan franjas en las orillas del cuadro.
  vec2 suv = pix.screen_uv;
  vec2 room = min(suv, 1.0 - suv);
  shift *= smoothstep(0.0, 0.08, min(room.x, room.y));
  float surface_depth = pix.view_depth;
  float behind = GetSceneDepth(pix, shift);
  if (behind < surface_depth) {
    shift = vec2(0.0);
    behind = GetSceneDepth(pix, vec2(0.0));
  }
  // Agua atravesada por la mirada (largo del rayo) y profundidad vertical
  // (cuánto hay hasta el fondo justo abajo). El color depende de la
  // vertical, que no cambia al mover la cámara: así no salen bandas.
  float ray = clamp(behind - surface_depth, 0.0, 400.0) *
      dist / max(surface_depth, 0.001);
  float vertical = min(ray * max(dot(v, up), 0.08), 60.0);

  if (!pix.front_facing) {
    // Desde abajo (`water.md` §6.2.1): la superficie ondulada con el
    // cielo refractado. El rayo que sube se dobla al salir al aire por
    // la normal de las olas (la marejada × 2,5 más los rizos finos de
    // abajo): dentro de la ventana de Snell (~49°) se ven el cielo, las
    // nubes y el sol, deformados y moviéndose, con el borde roto por los
    // rizos; afuera, reflexión total: el agua honda, más oscura.
    // La segunda versión tenía el borde liso y el cielo apagado por la
    // niebla: se veía una lente azul gigante («horrible»).
    // Cuarta versión (§6.2.1.3, «casi transparente»): la superficie dobla
    // poco (marejada × 1, rizos × 0,45) y la ventana se abre a ~65°
    // (índice 1,1): mirando un árbol desde abajo se ve el árbol.
    vec3 inward = -up;
    vec3 swell_tilt = (n - inward * dot(n, inward)) * 2.5;
    vec3 fine = UnderRipples(pix.world_position, up, dist);
    vec3 nw = normalize(inward + swell_tilt * 0.4 - fine * 0.45);
    vec3 d_up = -v;
    vec3 out_dir = refract(d_up, nw, 1.1);
    float k_out = dot(out_dir, out_dir);
    vec3 rd_air = k_out > 0.0 ? normalize(out_dir) : up;
    float rise_air = clamp(dot(rd_air, up), 0.0, 1.0);
    // Borde de la ventana: corto (los rizos lo rompen en ondas); en el
    // borde mismo brilla un poco (el cielo del horizonte, aplastado).
    float window = k_out > 0.0 ? smoothstep(0.0, 0.12, rise_air) : 0.0;
    vec3 sky_air = mix(u_sky_horizon,
                       u_sky_zenith,
                       smoothstep(0.05, 0.9, rise_air));
    // El cielo visto desde abajo es lo más claro que hay: más blanco
    // que el cielo de arriba (se aclara hacia el borde de la ventana).
    sky_air = mix(sky_air, vec3(0.92, 0.97, 1.0), 0.35 + 0.3 * (1.0 - rise_air));
    vec4 cl = CloudReflection(pix.world_position, rd_air, up);
    sky_air = mix(sky_air, cl.rgb * (0.35 + 0.65 * day), cl.a);
    // El sol: un punto chico y un halo localizado (no un foco).
    float sd = max(dot(rd_air, sun), 0.0);
    sky_air += vec3(1.0, 0.96, 0.85) *
        (pow(sd, 700.0) * 2.5 + pow(sd, 60.0) * 0.35) * sun_up * day;
    // El agua tiñe lo que se ve a través (verde azulado, suave).
    vec3 through = sky_air * vec3(0.78, 0.95, 0.97) * (0.2 + 0.8 * day);
    // Lo que hay arriba (la orilla, los árboles, el ave), derecho y
    // apenas ondulado: la imagen detrás de la superficie, corrida por
    // la misma inclinación chica (antes se buscaba en la dirección
    // doblada y salía aplastado contra el borde de la ventana).
    float fog_k = wl_fog_params.w > 0.5 ? wl_fog_params.x : 0.0;
    if (window > 0.01) {
      vec3 bend = nw - inward * dot(nw, inward);
      vec2 wob = ProjectWorldOffsetToScreenUv(pix, bend * 0.5) - pix.screen_uv;
      wob *= smoothstep(0.0, 0.08, min(room.x, room.y));
      vec4 above = ThroughSurface(pix, wob, surface_depth, fog_k, dist);
      through = mix(through, above.rgb * vec3(0.86, 0.97, 0.98), above.a);
    }
    // La niebla del motor (exponencial, después de este shader) apaga
    // la superficie igual que el fondo: se le devuelve parte de lo que
    // le quita, así la ventana sigue siendo lo más claro mirando arriba.
    through *= min(exp(fog_k * dist * 0.75), 8.0);
    vec3 mirror = u_deep_color * light * 0.55;
    // Las crestas de la reflexión total, apenas más claras.
    mirror += u_shallow_color * light * 0.1 *
        clamp(dot(swell_tilt * 0.4 + fine, d_up) * 4.0 + 0.5, 0.0, 1.0);
    vec3 under_color = mix(mirror, through, window);
    return vec4(under_color, 1.0);
  }

  // Color del agua: turquesa claro en lo bajo, azul hondo mar adentro.
  // El color sale de la profundidad real del fondo (del terreno, por
  // vértice), no del búfer de profundidad: ese cambiaba de golpe cuando
  // el fondo cambiaba de detalle (manchas azules que se prendían y
  // apagaban). El búfer queda para la espuma de la orilla, donde el
  // terreno siempre está fino.
  float floor_v = max(pix.seabed_depth, 0.0);
  float floor_ray = floor_v / max(dot(v, up), 0.08);
  float deep = 1.0 - exp(-floor_v * u_depth_falloff);
  vec3 water_color = mix(u_shallow_color,
                         u_deep_color, deep) * light;
  // Cuánto del fondo se ve: agua clara, se pierde con el largo del rayo.
  float see = exp(-min(ray, floor_ray) * u_clarity * 0.25);
  // Lo hondo y lo lejano no se transparenta: los montes hundidos y las
  // islas bajo el agua se veían como manchas que distraían. La orilla
  // (poca profundidad, cerca) sigue cristalina.
  // Con lagos más hondos, el fondo de arena se apaga antes: si no, el
  // agua se veía lechosa.
  // Lo que nada cerca de la superficie (las sombras de los peces,
  // `pesca_y_cocina.md` §13.2.1) se apaga según su propia hondura, no
  // la del fondo: si no, a 5 u de hondo no se veían. Solo si está bien
  // por encima del fondo (el búfer cambia con el detalle del terreno).
  float body = clamp((floor_v - vertical - 0.6) / 0.6, 0.0, 1.0);
  see *= exp(-mix(floor_v, vertical, body) * 0.35) *
      (1.0 - smoothstep(60.0, 220.0, dist));
  // El fondo se ve teñido de turquesa (estilo Nintendo), no arena
  // amarilla: el agua le quita rojo y le suma su color.
  // Teñido fuerte: la arena clara a través del agua la hacía blanquecina.
  // La lámina que sube por la arena casi no tiñe: solo la moja.
  float film = (1.0 - smoothstep(0.02, 0.16, vertical)) * pix.sea;
  vec3 seabed = GetSceneColor(pix, shift) *
          mix(vec3(0.32, 0.72, 0.7), vec3(0.66, 0.74, 0.74), film) +
      u_shallow_color * light * 0.2 * (1.0 - film);
  vec3 below = mix(water_color, seabed, see);

  vec4 planar = PlanarAt(pix, v, up, tilt);
  // El espejo (orillas, el viajero, el cielo); si se sale de la captura,
  // el cielo del entorno.
  vec3 rd = reflect(-v, n);
  float rise = clamp(dot(rd, up), 0.0, 1.0);
  vec3 sky = mix(u_sky_horizon, u_sky_zenith,
                 smoothstep(0.0, 0.7, sqrt(rise)));
  // Agua quieta de acuarela (water.md §14.5): con espejo refleja al
  // menos un 35 % en lagos y mar en calma y un 15 % con oleaje, también
  // mirando hacia abajo desde la orilla (el Fresnel de verdad lo dejaba
  // en ~14 % a 20° y el agua «no reflejaba nada»).
  float calm_water = 1.0 - smoothstep(0.05, 0.6, pix.swell_amount *
      (1.0 + 2.0 * u_sea_weather.x));
  float mirror_k = max(fresnel, u_mirror_floor *
      mix(0.15, 0.35, calm_water) * (1.0 - smoothstep(150.0, 400.0, dist)));
  float kf = mix(fresnel, mirror_k, planar.a);
  vec3 reflection = mix(sky * fresnel, planar.rgb * mirror_k, planar.a);
  vec4 clouds = CloudReflection(pix.world_position, rd, up);
  reflection = mix(reflection, clouds.rgb * fresnel, clouds.a * 0.85);
  // A la sombra, el rayo reflejado hacia el sol choca con lo que hace
  // sombra (la nube, el titán): sin el sol del espejo (`water.md` §18).
  reflection *= 1.0 - sh_glint * 0.85 * pow(max(dot(rd, sun), 0.0), 6.0);
  // Con el Fresnel de verdad, una nube a 30° sobre el horizonte se
  // reflejaba al 5 % y no se veía. El agua quieta de las acuarelas
  // (y de los lagos de montaña) sí las muestra: piso propio.
  // Solo mirando desde abajo de la capa y no muy lejos: desde arriba
  // las nubes de verdad tapan el agua, y lejos el pase de nubes ya se
  // apagó; si no, quedaban manchas blancas planas en el mar sin su
  // nube (el dueño, en primera persona a 100°).
  float cam_h = length(u_camera_pos) - u_cloud_shell.z;
  float cloud_base = u_cloud_shell.x - u_cloud_shell.z;
  float from_below = 1.0 - smoothstep(cloud_base - 25.0, cloud_base, cam_h);
  float cloud_mirror = clouds.a * (0.22 + 0.5 * (1.0 - ndv)) *
      (1.0 - see * 0.6) * from_below *
      // El mar movido no es espejo: salían manchas grises planas que
      // borraban las olas (`water.md` §19).
      (1.0 - 0.85 * pix.open_mix) *
      // Ni el que golpea la lluvia: con tormenta el reflejo de las nubes, y
      // encima blanco, tapaba el mar entero como nieve (`water.md` §24).
      (1.0 - clamp(max(u_sea_weather.x * 1.6, u_sea_weather.y), 0.0, 1.0)) *
      (1.0 - smoothstep(250.0, 700.0, dist));

  // Brillo del sol en las olas: un reflejo fino y fuerte, más un halo
  // ancho y suave alrededor (lo que hace que el agua se vea mojada).
  vec3 h = normalize(v + sun);
  float nh = max(dot(n, h), 0.0);
  // El halo ancho (pow 60) hacía una mancha blanca grande y blanda que
  // se veía grasosa: ahora más chico y tenue.
  float glint = (pow(nh, 900.0) * 10.0 + pow(nh, 220.0) * 0.06) * sun_up *
      (1.0 - sh_glint);
  // La luna en el mar (`lighting.md`, «Noche como BotW»): del lado
  // contrario al sol, fría, con un camino ancho sobre las olas.
  vec3 moon = -sun;
  float moon_up = smoothstep(0.02, 0.2, dot(up, moon));
  float nm = max(dot(n, normalize(v + moon)), 0.0);
  vec3 moon_glint = vec3(0.75, 0.92, 1.0) *
      (pow(nm, 900.0) * 6.0 + pow(nm, 80.0) * 0.35 + pow(nm, 16.0) * 0.04) *
      moon_up * (1.0 - day);

  // Luz que atraviesa las crestas de las olas cuando miras hacia el sol:
  // el agua se ve verde-turquesa y viva en vez de plástica.
  float crest = clamp(dot(n - up * dot(n, up), -v) * 4.0, 0.0, 1.0);
  float backlit = pow(max(dot(-v, sun), 0.0), 3.0);
  vec3 sss = u_shallow_color * 0.9 * crest * (0.25 + backlit) *
      sun_up * (1.0 - sh_glint);

  // Espuma (`water.md` §23): primero cuánta hay ([cover]) y al final un solo
  // encaje la dibuja. Nada de líneas.
  vec3 wp = pix.world_position;
  float storm_sea = u_sea_weather.x;
  // Contra la arena, las rocas y lo que esté en el agua: un borde que
  // respira con la lámina. En lagos y ríos, apenas un hilo.
  float cover = mix((1.0 - smoothstep(0.01, 0.05, vertical)) * 0.4,
      (1.0 - smoothstep(0.01, 0.07 + 0.07 * pix.run, vertical)) *
          (0.34 + 0.3 * pix.run), pix.sea);
  // Las olas de orilla: el frente llega lleno y deja un encaje que se
  // deshace por detrás, también sobre la arena mojada.
  float s_phase = ShorePhase(pix.wave_at, pix.seabed_depth);
  float s_x = fract(s_phase);
  float shore = smoothstep(2.4 + storm_sea, 0.5, pix.seabed_depth) *
      smoothstep(0.0, 0.05, s_x) * exp(-s_x * mix(6.5, 3.0, storm_sea)) *
      ShoreForce(s_phase) * mix(0.72, 1.25, storm_sea) * pix.sea;
  cover = max(cover, shore);
  cover = max(cover, pix.touch_foam);

  // Espuma en las crestas: donde la ola está más alta aparecen manchas
  // blancas que se deshacen y se mueven con el agua.
  float crest_h = pix.swell_h * pix.swell_amount;
  // De lejos se apagan: si no, desde la órbita salen como puntitos.
  // Solo en la puntita de las olas más altas, y rota en manchas chicas
  // que se mueven rápido (antes salían parches demasiado grandes).
  // En mar abierto, por altura saldría en toda la cresta: ahí va donde
  // el agua se junta más (`water.md` §19).
  float cap_near = 1.0 - smoothstep(120.0, 300.0, dist);
  float whitecap = smoothstep(0.55, 0.78, crest_h) * (1.0 - pix.open_mix);
  if (pix.open_mix * cap_near > 0.01) {
    // La cresta que rompe y lo que dejaron las de hace un rato.
    vec3 e1 = normalize(cross(up, abs(up.y) < 0.9 ? vec3(0.0, 1.0, 0.0)
                                                  : vec3(1.0, 0.0, 0.0)));
    vec3 e2 = cross(up, e1);
    float pinch = 1.0 - smoothstep(0.48, 0.7, pix.swell_tight);
    pinch = max(pinch, 0.72 * (1.0 - smoothstep(0.46, 0.7, TightAt(pix, e1, e2, 0.5))));
    pinch = max(pinch, 0.5 * (1.0 - smoothstep(0.44, 0.7, TightAt(pix, e1, e2, 1.1))));
    pinch = max(pinch, 0.32 * (1.0 - smoothstep(0.42, 0.7, TightAt(pix, e1, e2, 1.9))));
    // No todas rompen igual: por zonas.
    whitecap = max(whitecap, pinch * pix.open_mix * u_wave_shape.w *
        smoothstep(0.2, 0.65, CloudNoise(pix.wave_at * 0.13) + 0.2 * storm_sea));
  }
  cover = clamp(max(cover, whitecap * cap_near), 0.0, 1.0);

  // Oleaje como líquido (§15, la hoja de cuadros del dueño): solo en el
  // mar y cerca. La cresta se vuelve turquesa translúcida (más mirando
  // hacia el sol), el valle queda azul hondo, y hay espuma en vetas
  // estiradas con la ola: más y más anchas en la cresta, se deshacen
  // al bajar. El color y los reflejos de siempre no cambian en calma.
  float amp = mix(u_wave_par0.x + u_wave_par1.x +
          u_wave_par2.x + u_wave_par3.x +
          u_wave_par4.x + u_wave_par5.x +
          u_wave_par6.x + u_wave_par7.x,
      u_wave_par0.w + u_wave_par1.w +
          u_wave_par2.w + u_wave_par3.w +
          u_wave_par4.w + u_wave_par5.w +
          u_wave_par6.w + u_wave_par7.w,
      pix.open_mix);
  // Casi todo el mar cerca de la costa tiene poco oleaje (`swell` <
  // 0,3): con llegar a 0,12 ya va entero (las olas son chicas, pero el
  // dibujo es el mismo). Lagos y ríos (`swell` 0): la versión calma,
  // pocas vetas finas al 30 % y sin cresta.
  float open_sea = smoothstep(0.0, 0.12, pix.swell_amount);
  float near = 1.0 - smoothstep(120.0, 300.0, dist);
  float sea = open_sea * near;
  float lift = clamp(crest_h / max(amp * pix.swell_amount * 0.5, 0.001), -1.0, 1.0);
  float crest01 = 0.5 + 0.5 * lift;
  // Relieve (TABLERO 13, 2.ª vuelta): el valle más oscuro, y la cara de
  // la ola que da la espalda al sol un poco más (a contraluz se lee el
  // volumen). La pendiente de las marejadas es chica (~0,1): se escala.
  vec3 sun_t = sun - up * dot(sun, up);
  sun_t = dot(sun_t, sun_t) > 1e-6 ? normalize(sun_t) : vec3(0.0);
  float facing = clamp(dot(n - up * dot(n, up), sun_t) * 9.0, -1.0, 1.0);
  float shade = mix(0.56, 1.06, crest01) * (1.0 + 0.25 * min(facing, 0.0));
  // Y sin sol (de noche, lloviendo): la cara que mira hacia acá deja ver el
  // agua honda y la que se va, el cielo. Así la ola se lee con cualquier luz.
  vec3 v_t = v - up * dot(v, up);
  v_t = dot(v_t, v_t) > 1e-6 ? normalize(v_t) : vec3(0.0);
  float lean = clamp(dot(n, v_t) * 3.5, -1.0, 1.0);
  shade *= 1.0 - 0.3 * lean;
  below *= mix(1.0, shade, sea);
  float toward_sun = pow(max(dot(-v, sun), 0.0), 2.0);
  vec3 glow = vec3(0.12, 0.62, 0.56) * light * (0.45 + 0.55 * toward_sun);
  below = mix(below, glow, smoothstep(0.62, 1.0, crest01) *
      mix(0.4, 0.62, pix.open_mix) * sea);
  // Bajo la espuma el agua va llena de aire: más clara y turquesa.
  below = mix(below, u_shallow_color * light * 1.5, cover * 0.45);
  vec2 lace = Lace(pix.wave_at, cover, dist, pix.open_mix);

  vec3 color = (below + sss) * (1.0 - kf) + reflection + vec3(glint) +
      moon_glint;
  color = mix(color, clouds.rgb, cloud_mirror);
  // Los hilos finos dejan ver el agua; lo grueso es blanco.
  color = mix(color, light * mix(0.78, 0.97, lace.y), lace.x * 0.9);
  // Muy lejos, el mar se funde con el cielo del horizonte: sin la línea
  // oscura donde se junta con el cielo.
  float horizon = smoothstep(250.0, 1100.0, dist) *
      (1.0 - smoothstep(0.0, 0.25, dot(v, up)));
  color = mix(color, u_sky_horizon * 0.95, horizon * 0.8);
  return vec4(color, 1.0);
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
  pix.depth_zw = vec2(INV_PROJECTION_MATRIX[2].w, INV_PROJECTION_MATRIX[3].w);
  pix.view_projection = PROJECTION_MATRIX * VIEW_MATRIX;
  pix.swell_amount = v_swell_amount;
  pix.seabed_depth = v_seabed_depth;
  pix.land_depth = v_land_depth;
  pix.wave_at = v_wave_at;
  pix.open_mix = v_open_mix;
  pix.sea = v_sea;
  pix.run = v_run;
  pix.swell_h = 0.0;
  pix.swell_tight = 1.0;
  pix.touch_foam = 0.0;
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
  s_swell_h = pix.swell_h;
  s_swell_tight = pix.swell_tight;
  s_touch_foam = pix.touch_foam;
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
  pix.depth_zw = vec2(INV_PROJECTION_MATRIX[2].w, INV_PROJECTION_MATRIX[3].w);
  pix.view_projection = PROJECTION_MATRIX * VIEW_MATRIX;
  pix.swell_amount = v_swell_amount;
  pix.seabed_depth = v_seabed_depth;
  pix.land_depth = v_land_depth;
  pix.wave_at = v_wave_at;
  pix.open_mix = v_open_mix;
  pix.sea = v_sea;
  pix.run = v_run;
  pix.swell_h = s_swell_h;
  pix.swell_tight = s_swell_tight;
  pix.touch_foam = s_touch_foam;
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
