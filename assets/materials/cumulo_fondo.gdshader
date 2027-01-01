// La silueta del cúmulo, solo en la profundidad (`docs/specs/clouds.md` §18): así el
// pase de las nubes sabe que ahí no van ni estrellas, ni el disco del sol, ni la luna.
shader_type spatial;
render_mode cull_disabled, world_vertex_coords, fog_disabled, ambient_light_disabled, unshaded, blend_premul_alpha, depth_draw_always, shadows_disabled;

#include "motor.gdshaderinc"

#include "cumulo.gdshaderinc"

void fragment() {
  vec3 view = normalize(v_at - CAMERA_POSITION_WORLD);
  if (Cover(Tower(UV).a, Height(UV), view, CAMERA_POSITION_WORLD) < 0.5) discard;
  ALBEDO = vec3(0.0);
  ALPHA = 0.0;
}
