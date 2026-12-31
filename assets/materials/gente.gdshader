// La gente (`docs/specs/aldeas_y_liga.md` §18.2): cada copia trae su ropa, su
// fase y qué hace; aquí se mueven piernas, brazos, cabeza, ruedo y cola.
// COLOR: ropa (rgb) y fase. INSTANCE_CUSTOM: camina, trabaja, pelo y quién es.
shader_type spatial;
render_mode cull_back, world_vertex_coords, fog_disabled, ambient_light_disabled, specular_disabled;

#include "motor.gdshaderinc"
#include "motor_luz.gdshaderinc"

uniform vec4 u_color = vec4(1.0);
uniform vec4 u_emissive = vec4(0.04, 0.035, 0.03, 1.0);
uniform float u_vertex_color = 1.0;
uniform float u_metallic = 0.0;
uniform float u_roughness = 0.85;
// Hombro (alto, ancho), codo y cadera; rodilla y cuello.
uniform vec4 u_joints = vec4(0.12, 0.03, 0.09, 0.07);
uniform vec4 u_joints2 = vec4(0.04, 0.16, 0.0, 0.0);
uniform sampler2D u_texture : source_color, hint_default_white, filter_linear_mipmap;
uniform sampler2D u_emissive_texture : source_color, hint_default_white, filter_linear_mipmap;
varying vec3 v_position;
varying vec3 v_rest; // el cuerpo quieto: ahí se dibujan pliegues y mechones
varying vec3 v_kind; // tela, pelo y parte
varying float v_own;
varying vec3 v_normal;
varying vec4 v_color;
varying vec4 m_base_color;
varying vec3 m_normal;
varying vec3 m_glow; // cielo + brillo propio

// Gira hacia el frente (+Z) lo que cuelga de un eje a esa altura.
void Swing(inout vec3 p, inout vec3 n, float y, float a) {
  float c = cos(a), s = sin(a);
  p.y -= y;
  p.yz = vec2(p.y * c + p.z * s, p.z * c - p.y * s);
  p.y += y;
  n.yz = vec2(n.y * c + n.z * s, n.z * c - n.y * s);
}

// Alto del pliegue de la tela: caen del cinto y se arrugan en codos y cintura.
float Fold(vec3 p, float part, float own) {
  float turn = atan(p.x, p.z);
  if (part > 0.5 && part < 2.5) return sin(p.y * 300.0 + 3.0 * sin(p.z * 150.0 + own) + own) * 0.2;
  if (part > 2.5 && part < 4.5) return sin(p.y * 330.0 + p.x * 160.0 + own) * 0.3;
  float fall = smoothstep(u_joints.w + 0.03, u_joints.w - 0.035, p.y);
  float drape = sin(turn * 11.0 + 1.6 * sin(p.y * 45.0 + own) + own);
  float waist = sin(p.y * 380.0 + 2.4 * sin(turn * 3.0 + own)) * smoothstep(0.03, 0.0, abs(p.y - u_joints.w - 0.012));
  return drape * fall + 0.4 * waist + 0.25 * sin(turn * 5.0 + p.y * 130.0 + own) * (1.0 - fall);
}

void vertex() {
  // Al marco del cuerpo: la escala de la copia es pareja.
  mat3 turn = mat3(MODEL_MATRIX);
  float size2 = max(dot(turn[1], turn[1]), 1e-12);
  vec3 p = transpose(turn) * (VERTEX - MODEL_MATRIX[3].xyz) / size2;
  vec3 n = transpose(turn) * NORMAL / sqrt(size2);
  vec2 act = unpackHalf2x16(floatBitsToUint(INSTANCE_CUSTOM.x));
  vec2 who = unpackHalf2x16(floatBitsToUint(INSTANCE_CUSTOM.y));
  float phase = COLOR.a, walk = act.x, work = act.y, own = who.y;
  int part = int(UV.x + 0.5);
  v_rest = p;
  float k = UV.y;
  float step_a = sin(phase) * walk;
  if (part == 1 || part == 2) {
    float side = part == 1 ? 1.0 : -1.0;
    float beat = sin(phase + own);
    // Codo y después hombro.
    float elbow = smoothstep(u_joints.z + 0.006, u_joints.z - 0.006, p.y);
    Swing(p, n, u_joints.z, elbow * (0.14 + 0.4 * walk + work * (0.7 + 0.35 * beat)));
    Swing(p, n, u_joints.x, k * (-side * step_a * 0.6 + 0.03 * beat * (1.0 - walk) + work * (0.55 + 0.45 * beat)));
  } else if (part == 3 || part == 4) {
    float side = part == 3 ? 1.0 : -1.0;
    float knee = smoothstep(u_joints2.x + 0.006, u_joints2.x - 0.006, p.y);
    // La rodilla se dobla mientras esa pierna viene hacia adelante.
    Swing(p, n, u_joints2.x, -knee * walk * 0.95 * max(cos(phase) * side, 0.0));
    Swing(p, n, u_joints.w, k * side * step_a * 0.55);
  } else if (part == 5) {
    float look = 0.3 * sin(phase * 0.5 + own) * (1.0 - walk) * k;
    float c = cos(look), s = sin(look);
    p.xz = vec2(p.x * c + p.z * s, p.z * c - p.x * s);
    n.xz = vec2(n.x * c + n.z * s, n.z * c - n.x * s);
    Swing(p, n, u_joints2.y, k * (0.05 * sin(phase * 0.8 + own) + 0.18 * work));
  } else if (part == 6) {
    // El ruedo acompaña a la pierna de su lado y se mece.
    float right = smoothstep(-0.012, 0.012, p.x);
    Swing(p, n, u_joints.w, k * mix(step_a, -step_a, right) * 0.3);
    p.x += k * 0.0035 * sin(phase + own) * (0.4 + walk);
  } else if (part == 7) {
    float sway = sin(phase * 0.7 + own) * (0.25 + 0.2 * walk) * k;
    p.x -= p.z * sway;
    p.y += k * 0.006 * sin(phase * 0.9 + own);
  }
  // Se inclina apenas al andar.
  p.z += walk * 0.05 * max(p.y - u_joints.w, 0.0);
  vec3 rel = turn * p;
  VERTEX = MODEL_MATRIX[3].xyz + rel;
  NORMAL = normalize(turn * n);
  // Relativo a la cámara: lejos del centro del planeta el mundo se redondea.
  vec3 eye = INV_VIEW_MATRIX[3].xyz;
  WL_POSITION
  if (WL_MIRROR == 0u || IN_SHADOW_PASS)
    POSITION = PROJECTION_MATRIX * vec4(mat3(VIEW_MATRIX) * ((MODEL_MATRIX[3].xyz - eye) + rel), 1.0);
  v_position = VERTEX;
  v_normal = NORMAL;
  float cloth = step(0.75, CUSTOM1.a);
  float hair = step(0.25, CUSTOM1.a) * (1.0 - cloth);
  v_kind = vec3(cloth, hair, UV.x);
  v_own = own;
  v_color = vec4(CUSTOM1.rgb * mix(vec3(1.0), COLOR.rgb, cloth) * mix(1.0, who.x, hair), 1.0);
}

void fragment() {
  vec4 color = v_color * u_color;
  // SALIDA
  m_base_color = color;
  m_normal = normalize(v_normal) * ((FRONT_FACING == (determinant(mat3(MODEL_MATRIX)) < 0.0)) ? 1.0 : -1.0);
  float away = length(CAMERA_POSITION_WORLD - v_position), near = 1.0 - smoothstep(5.0, 14.0, away);
  vec3 up = normalize(v_position);
  if (v_kind.x > 0.5) {
    float f = Fold(v_rest, v_kind.z, v_own);
    color.rgb *= mix(1.0, 0.94 + 0.2 * f, near);
    // La pendiente del pliegue, medida en la pantalla, inclina la normal.
    vec3 dx = dFdx(v_position), dy = dFdy(v_position);
    vec3 r1 = cross(dy, m_normal), r2 = cross(m_normal, dx);
    float area = dot(dx, r1);
    vec3 slope = (r1 * dFdx(f) + r2 * dFdy(f)) * sign(area) * 0.0045;
    m_normal = normalize(m_normal * max(abs(area), 1e-9) - slope * near * 1.0);
  } else if (v_kind.y > 0.5) {
    float lock = sin(atan(v_rest.x, v_rest.z) * 34.0 + 3.0 * sin(v_rest.y * 90.0 + v_own));
    color.rgb *= mix(1.0, 0.92 + 0.2 * lock, near);
  }
  // Lo de abajo recibe menos cielo y algo de polvo.
  color.rgb *= mix(0.74, 1.06, smoothstep(0.0, u_joints.x, v_rest.y));
  m_base_color = color;
  vec3 view = normalize(CAMERA_POSITION_WORLD - v_position);
  MaterialInputs m = InitMaterialInputs(m_normal);
  m.base_color = color;
  m.metallic = u_metallic;
  m.roughness = u_roughness;
  IndirectTerms ind = IndirectLight(m, m_normal, view, WL_AO);
  m_glow = (ind.diffuse + ind.specular) * mix(0.62, 1.12, 0.5 + 0.5 * dot(m_normal, up)) + u_emissive.rgb * color.rgb;
  // Un filo de cielo separa la silueta del fondo.
  float edge = 1.0 - max(dot(m_normal, view), 0.0);
  m_glow += ind.diffuse * (edge * edge * edge * 0.9 * max(dot(m_normal, up) + 0.4, 0.0));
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
  m.metallic = u_metallic;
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
