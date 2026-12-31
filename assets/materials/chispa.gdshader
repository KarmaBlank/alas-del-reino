// Los efectos de pelea (`docs/specs/combate_v3.md` §7.4): cada chispa es un
// punto de luz, o un trazo si viene alargada, siempre de cara a la cámara.
// Un corazón claro y un halo del color que se desvanece; nada de bolitas.
// Los trazos terminan redondos: puestos en fila hacen un rayo continuo.
shader_type spatial;
render_mode cull_disabled, world_vertex_coords, fog_disabled, ambient_light_disabled, unshaded, blend_premul_alpha, depth_draw_never, shadows_disabled;

#include "motor.gdshaderinc"

// Hasta dónde llega el halo, en radios.
uniform float u_halo = 2.2;
uniform float u_radius = 1.0;
uniform vec4 u_tint = vec4(1.0);

varying vec3 v_position;
varying vec4 v_color;
varying vec2 v_at;
varying float v_long;

void vertex() {
  vec2 corner = vec2(float(VERTEX_ID & 1), float((VERTEX_ID >> 1) & 1)) * 2.0 - 1.0;
  vec3 mid = MODEL_MATRIX[3].xyz;
  vec3 axis = MODEL_MATRIX[1].xyz;
  float r = length(MODEL_MATRIX[0].xyz) * u_radius;
  float half_long = length(axis) * u_radius;
  vec3 view = normalize(CAMERA_POSITION_WORLD - mid);
  bool streak = half_long > r * 1.01;
  vec3 along = streak ? normalize(axis) : INV_VIEW_MATRIX[1].xyz;
  vec3 side = cross(along, view);
  side = dot(side, side) > 1e-6 ? normalize(side) : INV_VIEW_MATRIX[0].xyz;
  v_long = streak ? half_long / max(r, 1e-6) : 0.0;
  v_at = corner * vec2(u_halo, v_long + u_halo);
  VERTEX = mid + (side * v_at.x + along * v_at.y) * r;
  WL_POSITION
  v_position = VERTEX;
  v_color = CUSTOM1 * COLOR * u_tint;
}

void fragment() {
  float d = length(vec2(v_at.x, max(abs(v_at.y) - v_long, 0.0)));
  float core = exp(-d * d * 7.0);
  float halo = max(1.0 - d / u_halo, 0.0);
  halo *= halo * halo;
  // Lo que brilla se pone blanco al centro; el polvo y la espuma, no.
  float hot = smoothstep(0.95, 1.8, max(v_color.r, max(v_color.g, v_color.b)));
  vec3 heart = mix(v_color.rgb, vec3(max(max(v_color.r, v_color.g), max(v_color.b, 1.0)) * 1.4), hot * 0.45);
  float a = clamp(core + halo * mix(0.8, 0.3, hot), 0.0, 1.0) * v_color.a;
  vec3 light = heart * core + v_color.rgb * halo * (1.0 - core) * mix(0.8, 1.1, hot);
  vec4 color = ApplyFog(vec4(light * v_color.a, a), v_position, CAMERA_POSITION_WORLD);
  ALBEDO = color.rgb;
  ALPHA = color.a;
}
