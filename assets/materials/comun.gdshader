// El material con luz de siempre: color, aspereza, metal y brillo propio.
shader_type spatial;
render_mode cull_back, world_vertex_coords, fog_disabled, ambient_light_disabled, specular_disabled;

#include "motor.gdshaderinc"
#include "motor_luz.gdshaderinc"

uniform vec4 u_color = vec4(1.0);
uniform vec4 u_emissive = vec4(0.0);
uniform float u_vertex_color = 1.0;
uniform float u_metallic = 1.0;
uniform float u_roughness = 1.0;
// Hojas y musgo de las criaturas (`criaturas.md` §21): UV2.x dice cuánto.
uniform float u_leaf_sway = 0.0;
varying float v_leaf;
uniform sampler2D u_texture : source_color, hint_default_white, filter_linear_mipmap;
uniform sampler2D u_emissive_texture : source_color, hint_default_white, filter_linear_mipmap;
varying vec3 v_position;
varying vec3 v_normal;
varying vec4 v_color;
varying vec4 m_base_color;
varying vec3 m_normal;
varying vec3 m_glow; // cielo + brillo propio

void vertex() {
  v_leaf = 0.0;
  if (u_leaf_sway > 0.0 && UV2.x > 0.0) {
    v_leaf = min(UV2.x * 4.0, 1.0);
    vec3 up = normalize(VERTEX);
    vec3 side = normalize(cross(up, vec3(0.31, 0.23, 0.92)));
    float phase = dot(VERTEX, vec3(2.3, 1.9, 2.7));
    float sway = sin(TIME * 1.6 + phase) * 0.6 + sin(TIME * 3.7 + phase * 1.7) * 0.25;
    VERTEX += (side + up * 0.35) * (sway * UV2.x * u_leaf_sway);
  }
  WL_POSITION
  v_position = VERTEX;
  v_normal = NORMAL;
  v_color = mix(vec4(1.0), CUSTOM1, u_vertex_color) * COLOR;
}

void fragment() {
  vec4 color = v_color * u_color * texture(u_texture, UV);
  // SALIDA
  m_base_color = color;
  m_normal = normalize(v_normal) * ((FRONT_FACING == (determinant(mat3(MODEL_MATRIX)) < 0.0)) ? 1.0 : -1.0);
  vec3 view = normalize(CAMERA_POSITION_WORLD - v_position);
  MaterialInputs m = InitMaterialInputs(m_normal);
  m.base_color = color;
  m.metallic = u_metallic;
  m.roughness = u_roughness;
  IndirectTerms ind = IndirectLight(m, m_normal, view, WL_AO);
  m_glow = ind.diffuse + ind.specular + u_emissive.rgb * texture(u_emissive_texture, UV).rgb;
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
  // A contraluz la hoja se enciende, como el pasto y las copas.
  if (v_leaf > 0.0 && LIGHT_IS_DIRECTIONAL) {
    vec3 sun = (INV_VIEW_MATRIX * vec4(LIGHT, 0.0)).xyz;
    float back = max(-dot(m_normal, sun), 0.0), toward = max(-dot(view, sun), 0.0);
    c += m_base_color.rgb * LIGHT_COLOR * vec3(0.85, 1.0, 0.42) * (ATTENUATION * v_leaf * back * (0.10 + 0.35 * toward * toward));
  }
  float a = m_base_color.a;
  SPECULAR_LIGHT += ApplyFog(vec4((c + m_glow) * a, a), v_position, camera).rgb;
}
