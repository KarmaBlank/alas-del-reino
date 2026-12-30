// El cielo en degradé: un triángulo que tapa la pantalla, al fondo de todo.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, fog_disabled, ambient_light_disabled, shadows_disabled;

#include "motor.gdshaderinc"

uniform float u_intensity = 1.0;
varying vec3 v_dir;

void vertex() {
  POSITION = vec4(VERTEX.xy, 0.0, 1.0);
  vec4 p = INV_PROJECTION_MATRIX * vec4(VERTEX.xy, 1.0, 1.0);
  v_dir = mat3(INV_VIEW_MATRIX) * (p.xyz / p.w);
}

void fragment() {
  ALBEDO = SkyRadiance(normalize(wl_env_transform * v_dir), 0.0) * u_intensity;
}
