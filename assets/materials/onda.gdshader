// La onda de un impacto (`docs/specs/combate_v3.md` §7.4): el anillo del
// suelo y la cúpula. Se lee el borde; el medio queda casi transparente.
shader_type spatial;
render_mode cull_disabled, world_vertex_coords, fog_disabled, ambient_light_disabled, unshaded, blend_premul_alpha, depth_draw_never, shadows_disabled;

#include "motor.gdshaderinc"

// 0: anillo plano (el alfa del vértice da su grosor). 1: cúpula.
uniform float u_dome = 0.0;

varying vec3 v_position;
varying vec3 v_normal;
varying vec4 v_color;

void vertex() {
  WL_POSITION
  v_position = VERTEX;
  v_normal = NORMAL;
  v_color = CUSTOM1 * COLOR;
}

void fragment() {
  float rim = 1.0 - abs(dot(normalize(v_normal), normalize(CAMERA_POSITION_WORLD - v_position)));
  float a = v_color.a * mix(1.0, rim * rim * rim * 1.6, u_dome);
  a = mix(a * a, a, u_dome);
  vec4 color = ApplyFog(vec4(v_color.rgb * a * 1.25, clamp(a, 0.0, 1.0) * 0.7), v_position, CAMERA_POSITION_WORLD);
  ALBEDO = color.rgb;
  ALPHA = color.a;
}
