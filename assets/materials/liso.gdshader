// Color parejo, sin luz: marcas, brillos, partículas simples.
shader_type spatial;
render_mode cull_back, world_vertex_coords, fog_disabled, ambient_light_disabled, unshaded;

#include "motor.gdshaderinc"

uniform vec4 u_color = vec4(1.0);
uniform float u_vertex_color = 1.0;
uniform sampler2D u_texture : source_color, hint_default_white, filter_linear_mipmap;
varying vec3 v_position;
varying vec4 v_color;

void vertex() {
  WL_POSITION
  v_position = VERTEX;
  v_color = mix(vec4(1.0), CUSTOM1, u_vertex_color) * COLOR;
}

void fragment() {
  vec4 color = v_color * u_color * texture(u_texture, UV);
  // SALIDA
  ALBEDO = ApplyFog(vec4(color.rgb * color.a, color.a), v_position, CAMERA_POSITION_WORLD).rgb;
}
