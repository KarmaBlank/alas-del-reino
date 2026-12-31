// Los edificios de cada pueblo (`docs/specs/aldeas_y_liga.md` §19.7): piedra,
// tablas, paja, revoque, tela, corteza y hojas, por fórmula. La UV trae el
// material (x / 256) y las medidas de la cara; el rincón viene en el color.
shader_type spatial;
render_mode cull_back, world_vertex_coords, fog_disabled, ambient_light_disabled, specular_disabled;

#include "motor.gdshaderinc"
#include "motor_luz.gdshaderinc"

uniform float u_roughness = 0.92;
varying vec3 v_position;
varying vec3 v_normal;
varying vec4 v_color;
varying vec4 m_base_color;
varying vec3 m_normal;
varying vec3 m_glow; // cielo + brillo propio

float Rnd(vec2 p) {
  uvec2 q = uvec2(ivec2(p) + 4096);
  uint h = q.x * 374761393u + q.y * 668265263u;
  h = (h ^ (h >> 13u)) * 1274126177u;
  return float((h ^ (h >> 16u)) & 4095u) / 4095.0;
}

float Soft(vec2 p) {
  vec2 i = floor(p), f = fract(p);
  f = f * f * (3.0 - 2.0 * f);
  return mix(mix(Rnd(i), Rnd(i + vec2(1.0, 0.0)), f.x), mix(Rnd(i + vec2(0.0, 1.0)), Rnd(i + vec2(1.0, 1.0)), f.x), f.y);
}

// Tono (x: multiplica) y alto (y: relieve, en unidades del edificio).
vec2 Look(int kind, vec2 p) {
  if (kind == 1) {
    // Piedra: hiladas corridas, junta hundida y cada bloque con su tono.
    float row = floor(p.y / 0.085);
    vec2 q = vec2(p.x / 0.15 + 0.5 * mod(row, 2.0) + 0.3 * Rnd(vec2(row, 7.0)), p.y / 0.085);
    vec2 f = abs(fract(q) - 0.5);
    float joint = smoothstep(0.5, 0.43, f.x) * smoothstep(0.5, 0.4, f.y);
    float own = Rnd(floor(q));
    return vec2(mix(0.62, 0.86 + 0.26 * own, joint) * (0.94 + 0.12 * Soft(p * 42.0)), 0.012 * joint * (0.7 + 0.5 * own));
  }
  if (kind == 2) {
    // Tabla: veta a lo largo.
    float grain = Soft(vec2(p.x * 95.0, p.y * 7.0)), knot = Soft(vec2(p.x * 24.0, p.y * 3.0));
    return vec2(0.8 + 0.26 * grain + 0.16 * knot, 0.003 * grain);
  }
  if (kind == 3) {
    // Paja o teja: capas que se montan, cada una con su sombra.
    float wave = 0.02 * Soft(vec2(p.x * 16.0, floor(p.y / 0.1))), q = (p.y + wave) / 0.1, f = fract(q);
    float straw = Soft(vec2(p.x * 80.0 + floor(q) * 17.0, p.y * 9.0));
    return vec2((0.7 + 0.32 * smoothstep(0.0, 0.3, f) * (1.12 - 0.22 * f)) * (0.86 + 0.28 * straw), 0.018 * (1.0 - f) + 0.004 * straw);
  }
  if (kind == 4) {
    // Revoque: manchas suaves, brochazos y humedad que sube del zócalo.
    float blot = Soft(p * 5.0) * 0.6 + Soft(p * 13.0) * 0.4, brush = Soft(vec2(p.x * 34.0, p.y * 80.0));
    return vec2((0.86 + 0.2 * blot + 0.05 * brush) * mix(0.8, 1.0, smoothstep(-0.02, 0.22, p.y + 0.1 * blot)), 0.005 * blot);
  }
  if (kind == 5) {
    float fold = 0.5 + 0.5 * sin(p.x * 60.0 + 2.5 * Soft(p * 9.0));
    return vec2(0.86 + 0.2 * fold, 0.005 * fold);
  }
  if (kind == 6) {
    float ridge = Soft(vec2(p.x * 34.0 + 3.0 * Soft(p * 6.0), p.y * 4.5));
    ridge = smoothstep(0.25, 0.7, ridge);
    return vec2(0.62 + 0.5 * ridge, 0.016 * ridge);
  }
  if (kind == 7) return vec2(0.8 + 0.4 * Soft(p * vec2(26.0, 20.0)), 0.006 * Soft(p * 26.0));
  if (kind == 8) return vec2(0.86 + 0.18 * Soft(p * 6.0) + 0.1 * Soft(p * 30.0), 0.006 * Soft(p * 22.0));
  if (kind == 9) {
    float barb = abs(fract(p.x * 30.0 + abs(fract(p.x * 5.0) - 0.5) * 3.0 + p.y * 14.0) - 0.5);
    return vec2(0.84 + 0.36 * barb, 0.004 * barb);
  }
  return vec2(1.0, 0.0);
}

void vertex() {
  // El pasto (material 10) se mece; la UV trae cuánto.
  if (UV.x >= 2560.0) {
    float at = dot(MODEL_MATRIX[3].xyz, vec3(0.31, 0.17, 0.23));
    VERTEX += (MODEL_MATRIX[0].xyz * sin(TIME * 1.6 + at) + MODEL_MATRIX[2].xyz * 0.6 * sin(TIME * 2.3 + at * 1.7)) * (UV.y * 0.22);
  }
  WL_POSITION
  v_position = VERTEX;
  v_normal = NORMAL;
  v_color = CUSTOM1 * COLOR;
}

void fragment() {
  vec4 color = v_color;
  m_normal = normalize(v_normal) * ((FRONT_FACING == (determinant(mat3(MODEL_MATRIX)) < 0.0)) ? 1.0 : -1.0);
  int kind = int(floor(UV.x / 256.0));
  vec2 at = vec2(UV.x - float(kind) * 256.0 - 128.0, UV.y);
  // Se apaga antes de que el dibujo mida menos que un píxel: nunca hace grano.
  vec2 px = max(abs(dFdx(at)), abs(dFdy(at)));
  float near = 1.0 - smoothstep(0.012, 0.05, max(px.x, px.y));
  if (kind > 0) {
    vec2 here = Look(kind, at);
    color.rgb *= mix(0.95, here.x, near);
    float fine = 1.0 - smoothstep(0.003, 0.014, max(px.x, px.y));
    if (fine > 0.0) {
      // Relieve: la pendiente del dibujo inclina la normal.
      const float e = 0.004;
      vec2 slope = vec2(Look(kind, at + vec2(e, 0.0)).y - here.y, Look(kind, at + vec2(0.0, e)).y - here.y) / e;
      vec3 up = normalize(v_position), side = cross(up, m_normal);
      side = dot(side, side) < 0.02 ? normalize(cross(m_normal, vec3(0.31, 0.77, 0.56))) : normalize(side);
      m_normal = normalize(m_normal - (side * slope.x + cross(m_normal, side) * slope.y) * 0.55 * fine);
    }
  }
  // SALIDA
  m_base_color = color;
  vec3 view = normalize(CAMERA_POSITION_WORLD - v_position);
  MaterialInputs m = InitMaterialInputs(m_normal);
  m.base_color = color;
  m.metallic = 0.0;
  m.roughness = u_roughness;
  IndirectTerms ind = IndirectLight(m, m_normal, view, WL_AO);
  m_glow = (ind.diffuse + ind.specular) * mix(0.72, 1.08, 0.5 + 0.5 * dot(m_normal, normalize(v_position))) + vec3(0.03, 0.028, 0.026) * color.rgb;
  ALBEDO = vec3(1.0);
  NORMAL = normalize((VIEW_MATRIX * vec4(m_normal, 0.0)).xyz);
  WL_SHADOW_FROM(m_normal)
  ROUGHNESS = 1.0;
  SPECULAR = 0.0;
}

void light() {
  vec3 camera = (INV_VIEW_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
  vec3 view = normalize(camera - v_position);
  MaterialInputs m = InitMaterialInputs(m_normal);
  m.base_color = m_base_color;
  m.metallic = 0.0;
  m.roughness = u_roughness;
  LightContext l = WlLightContext(LIGHT_IS_DIRECTIONAL, LIGHT_COLOR, ATTENUATION,
      (INV_VIEW_MATRIX * vec4(LIGHT, 0.0)).xyz, m_normal, view, m_normal);
  LightTerms t = AnalyticLight(m, l);
  vec3 c = t.diffuse + t.specular;
  for (int i = 0; i < int(wl_lights_info.x); i++) {
    if (!WlLocalLight(i, v_position, m_normal, view, l)) continue;
    t = AnalyticLight(m, l);
    c += t.diffuse + t.specular;
  }
  float a = m_base_color.a;
  SPECULAR_LIGHT += ApplyFog(vec4((c + m_glow) * a, a), v_position, camera).rgb;
}
