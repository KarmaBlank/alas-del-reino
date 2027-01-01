// La Barrera del mago (`docs/specs/forja_y_hechizos.md` §2.7): una cúpula de
// luz que llega hasta donde cubre a los suyos. Se nota por el borde, por el aro
// que deja en el suelo y por el lado hacia donde mira el mago, que es el que
// para los golpes. Se dibuja también por dentro, casi transparente: el mago ve
// hasta dónde cubre sin que le tape la pelea.
//
// La esfera va con su "arriba" local hacia el arriba del planeta.
shader_type spatial;
render_mode cull_disabled, world_vertex_coords, fog_disabled, ambient_light_disabled, unshaded, blend_premul_alpha, depth_draw_never, shadows_disabled;

#include "motor.gdshaderinc"

uniform float u_time = 0.0;
uniform vec3 u_camera = vec3(0.0);
uniform vec3 u_tint = vec3(0.95, 0.82, 0.48);
// Hacia dónde mira el mago, lo que lleva abierta (0 a 1) y el último golpe parado (1 a 0).
uniform vec3 u_aim = vec3(0.0, 0.0, 1.0);
uniform float u_fade = 0.0;
uniform float u_hit = 0.0;

// Lo que `vertex()` le pasa a `fragment()`.
varying vec4 wl_v0;
varying vec4 wl_v1;
varying vec4 wl_v2;
varying vec4 wl_v3;
#define v_position wl_v0.xyz
#define v_normal wl_v1.xyz
#define v_shield_n wl_v2.xyz
#define v_shield_local wl_v3.xyz

// ── Vértice ──

struct Vtx {
  vec3 shield_n;
  vec3 shield_local;
};

void Vertex(inout Vtx vx, inout VertexInputs vertex) {
  vx.shield_n = vertex.world_normal;
  vx.shield_local = normalize(vertex.position);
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
  v_shield_n = vx.shield_n;
  v_shield_local = vx.shield_local;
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
  vec3 shield_n;
  vec3 shield_local;
};

void Surface(inout Pix pix, inout MaterialInputs material) {
  vec3 n = normalize(pix.shield_n);
  vec3 v = normalize(u_camera - pix.world_position);
  float ndv;
  // Por dentro la normal mira al otro lado: cuenta lo mismo.
  ndv = abs(dot(n, v));
  float inside = step(dot(n, v), 0.0);
  float rim = pow(1.0 - ndv, 2.2);
  vec3 l = pix.shield_local;
  float front = smoothstep(-0.25, 0.65, dot(n, u_aim));
  // Aros de luz que suben despacio desde el suelo, más finos cerca del polo.
  float up = clamp(l.y, 0.0, 1.0);
  float ring = fract(up * 3.0 - u_time * 0.22);
  float line = smoothstep(0.93, 0.985, ring) * (1.0 - smoothstep(0.985, 1.0, ring)) * (1.0 - smoothstep(0.7, 0.95, up));
  // El aro donde toca el suelo.
  float ground = 1.0 - smoothstep(0.0, 0.05, abs(l.y));
  // El golpe parado corre por la cúpula desde el frente.
  float wave = u_hit * (1.0 - smoothstep(0.0, 0.35, abs(dot(n, u_aim) - (2.0 * u_hit - 1.0))));
  float glow = rim * mix(0.5, 0.22, inside) + front * mix(0.10, 0.05, inside) + line * (0.25 + 0.35 * front) + ground * 0.45 + wave * 0.6;
  vec3 color = mix(u_tint, vec3(1.0), 0.25 + 0.5 * max(line, wave));
  float alpha = glow * u_fade;
  material.base_color = vec4(color, clamp(alpha, 0.0, 1.0));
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
  pix.shield_n = v_shield_n;
  pix.shield_local = v_shield_local;
  MaterialInputs material = InitMaterialInputs(pix.world_normal);
  Surface(pix, material);
  float a = material.base_color.a;
  vec4 color = ApplyFog(vec4(material.base_color.rgb * a, a), v_position, pix.camera_position.xyz);
  ALBEDO = color.rgb;
  ALPHA = color.a;
}
