// Fantasma de la obra (`docs/specs/construccion.md` §7.4): la pieza que
// se va a poner, translúcida, verde o roja. Deja su profundidad a lo que
// se dibuja después de la escena (`effects_depth`): sin eso las nubes y
// los rayos de sol, que se pegan según la profundidad, lo tapaban como si
// estuviera en el cielo. No escribe profundidad dentro de la escena: lo
// de detrás se sigue viendo a través.
//
// Sale de `ghost.fmat` con `tools/fmat2gd.py`.
shader_type spatial;
render_mode cull_back, world_vertex_coords, fog_disabled, ambient_light_disabled, unshaded, blend_premul_alpha, depth_draw_never, shadows_disabled;

#include "motor.gdshaderinc"

uniform vec4 u_tint = vec4(0.45, 1.0, 0.5, 0.5);

// Lo que `vertex()` le pasa a `fragment()`.
varying vec4 wl_v0;
varying vec4 wl_v1;
varying vec4 wl_v2;
#define v_position wl_v0.xyz
#define v_normal wl_v1.xyz
#define v_ghost_color wl_v2.xyz

// ── Vértice ──

struct Vtx {
  vec3 ghost_color;
};

void Vertex(inout Vtx vx, inout VertexInputs vertex) {
  vx.ghost_color = vertex.color.rgb;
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
  v_ghost_color = vx.ghost_color;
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
  vec3 ghost_color;
};

void Surface(inout Pix pix, inout MaterialInputs material) {
  material.base_color = vec4(pix.ghost_color * u_tint.rgb,
                             u_tint.a);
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
  pix.ghost_color = v_ghost_color;
  MaterialInputs material = InitMaterialInputs(pix.world_normal);
  Surface(pix, material);
  if (pix.dead) discard;
  float a = material.base_color.a;
  vec4 color = ApplyFog(vec4(material.base_color.rgb * a, a), v_position, pix.camera_position.xyz);
  ALBEDO = color.rgb;
  ALPHA = color.a;
}
