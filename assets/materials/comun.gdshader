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
uniform sampler2D u_texture : source_color, hint_default_white, filter_linear_mipmap;
uniform sampler2D u_emissive_texture : source_color, hint_default_white, filter_linear_mipmap;
varying vec3 v_position;
varying vec3 v_normal;
varying vec4 v_color;
varying vec4 m_base_color;
varying vec3 m_normal;
varying vec3 m_glow; // cielo + brillo propio

void vertex() {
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
  float a = m_base_color.a;
  SPECULAR_LIGHT += ApplyFog(vec4((c + m_glow) * a, a), v_position, camera).rgb;
}
