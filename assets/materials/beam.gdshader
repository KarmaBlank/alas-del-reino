// Columna de luz de un santuario (`coop_loop.md` §4): un cilindro alto,
// sin luz, que se desvanece hacia arriba y hacia los bordes. Dormido es
// tenue y celeste; despierto, dorado y más fuerte.
//
// Sale de `beam.fmat` con `tools/fmat2gd.py`.
shader_type spatial;
render_mode cull_disabled, world_vertex_coords, fog_disabled, ambient_light_disabled, unshaded, blend_premul_alpha, depth_draw_never, shadows_disabled;

#include "motor.gdshaderinc"

uniform vec4 u_tint = vec4(0.6, 0.8, 1.0, 0.25);
uniform float u_time = 0.0;
uniform vec3 u_camera = vec3(0.0);

// Lo que `vertex()` le pasa a `fragment()`.
varying vec4 wl_v0;
varying vec4 wl_v1;
varying vec4 wl_v2;
#define v_position wl_v0.xyz
#define v_normal wl_v1.xyz
#define v_beam_y wl_v0.w
#define v_beam_n wl_v2.xyz

// ── Vértice ──

struct Vtx {
  float beam_y;
  vec3 beam_n;
};

void Vertex(inout Vtx vx, inout VertexInputs vertex) {
  // El cilindro va de −0,5 a 0,5 en Y.
  vx.beam_y = vertex.position.y + 0.5;
  vx.beam_n = vertex.world_normal;
}

void vertex() {
  Vtx vx;
  VertexInputs vertex = WlVertexInputs(VERTEX, NORMAL, UV, UV2, CUSTOM0, CUSTOM1 * COLOR,
      MODEL_MATRIX, CAMERA_POSITION_WORLD);
  Vertex(vx, vertex);
  VERTEX = vertex.world_position;
  WL_POSITION
  NORMAL = vertex.world_normal;
  v_position = vertex.world_position;
  v_normal = vertex.world_normal;
  v_beam_y = vx.beam_y;
  v_beam_n = vx.beam_n;
}

// ── Píxel ──

struct Pix {
  vec3 world_position;
  vec3 world_normal;
  vec3 view_direction;
  vec3 view_vector;
  vec4 vertex_color;
  vec4 frag_coord;
  vec4 camera_position;
  vec2 screen_uv;
  vec2 uv;
  vec2 uv1;
  float view_depth;
  bool front_facing;
  bool dead;
  float beam_y;
  vec3 beam_n;
};

void Surface(inout Pix pix, inout MaterialInputs material) {
  vec3 v = normalize(u_camera - pix.world_position);
  // De canto se ve transparente: la columna parece de luz, no de vidrio.
  float face = pow(clamp(abs(dot(normalize(pix.beam_n), v)), 0.0, 1.0), 1.5);
  float y = pix.beam_y;
  float fade = (1.0 - smoothstep(0.35, 1.0, y)) * smoothstep(0.0, 0.04, y);
  // Motas que suben despacio.
  float rise = fract(y * 6.0 - u_time * 0.25);
  float motes = smoothstep(0.85, 1.0, rise) * 0.5;
  float a = u_tint.a * face * fade * (0.8 + motes);
  material.base_color = vec4(mix(u_tint.rgb, vec3(1.0), motes), a);
}

void fragment() {
  Pix pix;
  pix.world_position = v_position;
  pix.front_facing = (FRONT_FACING == (determinant(mat3(MODEL_MATRIX)) < 0.0));
  pix.dead = false;
  pix.world_normal = normalize(v_normal) * ((FRONT_FACING == (determinant(mat3(MODEL_MATRIX)) < 0.0)) ? 1.0 : -1.0);
  pix.frag_coord = FRAGCOORD;
  pix.camera_position = vec4(CAMERA_POSITION_WORLD, 1.0);
  pix.view_vector = pix.camera_position.xyz - v_position;
  pix.view_direction = normalize(pix.view_vector);
  pix.screen_uv = SCREEN_UV;
  pix.view_depth = -(VIEW_MATRIX * vec4(v_position, 1.0)).z;
  pix.beam_y = v_beam_y;
  pix.beam_n = v_beam_n;
  MaterialInputs material = InitMaterialInputs(pix.world_normal);
  Surface(pix, material);
  if (pix.dead) discard;
  float a = material.base_color.a;
  vec4 color = ApplyFog(vec4(material.base_color.rgb * a, a), v_position, pix.camera_position.xyz);
  ALBEDO = color.rgb;
  ALPHA = color.a;
}
