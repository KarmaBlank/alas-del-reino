// Lo que va pegado a los ojos (las manos): su lugar llega medido desde la
// cámara y no desde el centro del planeta. Allá lejos las posiciones van en
// pasos de 1 mm, que a un palmo de los ojos son varios píxeles: la mano
// temblaba (`primera_persona.md` §12.3).
shader_type spatial;
render_mode cull_back, skip_vertex_transform, fog_disabled, ambient_light_disabled, unshaded;

#include "motor.gdshaderinc"

uniform vec4 u_color = vec4(1.0);
uniform float u_vertex_color = 1.0;
uniform sampler2D u_texture : source_color, hint_default_white, filter_linear_mipmap;
varying vec3 v_position;
varying vec4 v_color;

void vertex() {
  vec3 from_eye = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
  v_position = INV_VIEW_MATRIX[3].xyz + from_eye;
  VERTEX = mat3(VIEW_MATRIX) * from_eye;
  NORMAL = mat3(VIEW_MATRIX) * (MODEL_NORMAL_MATRIX * NORMAL);
  v_color = mix(vec4(1.0), CUSTOM1, u_vertex_color) * COLOR;
}

void fragment() {
  vec4 color = v_color * u_color * texture(u_texture, UV);
  // SALIDA
  ALBEDO = ApplyFog(vec4(color.rgb * color.a, color.a), v_position, CAMERA_POSITION_WORLD).rgb;
}
