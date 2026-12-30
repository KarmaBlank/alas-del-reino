// Líneas de viento: rayitas finas que pasan junto a la cámara cuando vas
// rápido (sensación de velocidad, `docs/specs/flight.md`).
//
// La malla es fija y va pegada a la cámara: cada rayita son 4 vértices en
// el mismo punto, y el shader la estira y la corre hacia atrás. Así no hay
// que reconstruir nada cada cuadro.
//
// Color de vértice: r = fase propia (0..1), g = 0 punta / 1 cola,
// b = −1 / +1 lado del ancho.
//
// Sale de `wind_lines.fmat` con `tools/fmat2gd.py`.
shader_type spatial;
render_mode cull_disabled, world_vertex_coords, fog_disabled, ambient_light_disabled, unshaded, blend_premul_alpha, depth_draw_never, shadows_disabled;

#include "motor.gdshaderinc"

uniform float u_time = 0.0;
uniform float u_strength = 0.0;
uniform vec3 u_flow = vec3(0.0, 0.0, -1.0);
uniform vec3 u_side = vec3(1.0, 0.0, 0.0);

// Lo que `vertex()` le pasa a `fragment()`.
varying vec4 wl_v0;
varying vec4 wl_v1;
#define v_position wl_v0.xyz
#define v_normal wl_v1.xyz
#define v_line_alpha wl_v0.w

// ── Vértice ──

struct Vtx {
  float line_alpha;
};

void Vertex(inout Vtx vx, inout VertexInputs vertex) {
  float seed = vertex.color.r;
  float tail = vertex.color.g;
  float lateral = vertex.color.b;
  float s = u_strength;
  // Recorre 14 u hacia la cámara (y se apaga antes de llegar); más rápido cuanto
  // más rápido vas.
  float phase = fract(seed * 7.13 + u_time * (0.9 + 1.6 * s) +
                      seed);
  float travel = phase * 14.0;
  float len = 0.4 + 1.8 * s;
  vertex.world_position += u_flow * (travel + tail * len) +
      u_side * lateral * 0.0045;
  // Aparecen y se van suaves; la cola se desvanece.
  // Nacen 16 u delante de la cámara (`wind_lines.dart`): se apagan antes de que la cola
  // llegue a su lado. Si no, pasaban por el plano cercano y se veían
  // cortarse de golpe (pedido del dueño, 2026-12-05).
  float tail_depth = 16.0 - travel - len;
  float fade = smoothstep(0.0, 0.15, phase) * smoothstep(1.0, 4.0, tail_depth);
  vx.line_alpha = s * fade * (1.0 - tail) * (0.35 + 0.65 * fract(seed * 13.7));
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
  v_line_alpha = vx.line_alpha;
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
  float line_alpha;
};

void Surface(inout Pix pix, inout MaterialInputs material) {
  material.base_color = vec4(vec3(1.0, 1.0, 0.98), pix.line_alpha * 0.55);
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
  pix.line_alpha = v_line_alpha;
  MaterialInputs material = InitMaterialInputs(pix.world_normal);
  Surface(pix, material);
  if (pix.dead) discard;
  float a = material.base_color.a;
  vec4 color = ApplyFog(vec4(material.base_color.rgb * a, a), v_position, pix.camera_position.xyz);
  ALBEDO = color.rgb;
  ALPHA = color.a;
}
