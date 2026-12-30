// Rayo de tormenta (`docs/specs/clima.md` §10.4): una cinta en zigzag que
// mira a la cámara, emisiva y aditiva (el bloom hace el halo). Dart arma
// la malla de cada rayo; aquí solo se le da brillo.
//
// color.r = de qué lado de la cinta (−1 / +1), color.g = fuerza de la
// rama (1 el tronco, menos las ramas).
//
// Sale de `lightning.fmat` con `tools/fmat2gd.py`.
shader_type spatial;
render_mode cull_disabled, world_vertex_coords, fog_disabled, ambient_light_disabled, unshaded, blend_add, depth_draw_never, shadows_disabled;

#include "motor.gdshaderinc"

uniform vec4 u_glow = vec4(0.8, 0.88, 1.0, 0.0);

// Lo que `vertex()` le pasa a `fragment()`.
varying vec4 wl_v0;
varying vec4 wl_v1;
varying vec4 wl_v2;
#define v_position wl_v0.xyz
#define v_normal wl_v1.xyz
#define v_bolt_uv wl_v2.xy

// ── Vértice ──

struct Vtx {
  vec2 bolt_uv;
};

void Vertex(inout Vtx vx, inout VertexInputs vertex) {
  vx.bolt_uv = vec2(vertex.color.r, vertex.color.g);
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
  v_bolt_uv = vx.bolt_uv;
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
  vec2 bolt_uv;
};

void Surface(inout Pix pix, inout MaterialInputs material) {
  // Centro blanco y orillas azuladas que se desvanecen.
  float x = abs(pix.bolt_uv.x);
  float core = 1.0 - smoothstep(0.0, 0.35, x);
  float halo = 1.0 - smoothstep(0.2, 1.0, x);
  vec3 color = mix(u_glow.rgb, vec3(1.0), core) *
               (core * 6.0 + halo * 1.5);
  float a = u_glow.a * pix.bolt_uv.y;
  material.base_color = vec4(color * a, a * halo);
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
  pix.bolt_uv = v_bolt_uv;
  MaterialInputs material = InitMaterialInputs(pix.world_normal);
  Surface(pix, material);
  if (pix.dead) discard;
  float a = material.base_color.a;
  vec4 color = ApplyFog(vec4(material.base_color.rgb * a, a), v_position, pix.camera_position.xyz);
  ALBEDO = color.rgb;
  ALPHA = 1.0;
}
