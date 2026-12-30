// Hilos de viento (`docs/specs/clouds.md` §9): soplos blancos cortos y
// curvos que pasan a favor del viento cerca del viajero, al estilo de las
// películas de Ghibli. Sutiles: pocos, delgados y casi transparentes.
//
// Cada hilo es una tira de vértices; el color de vértice dice cuál es
// (r = índice 0..7), en qué punto del recorrido va (g = 0..1) y de qué
// lado del ancho (b = −1 / +1). `WindWisps` (Dart) decide dónde nace cada
// uno y su edad; aquí se dibuja un tramo que avanza por un camino curvo
// fijo en el mundo, así se ve que el aire pasa.
//
// Sale de `wind_wisps.fmat` con `tools/fmat2gd.py`.
shader_type spatial;
render_mode cull_disabled, world_vertex_coords, fog_disabled, ambient_light_disabled, unshaded, blend_premul_alpha, depth_draw_never, shadows_disabled;

#include "motor.gdshaderinc"

uniform vec3 u_wind = vec3(1.0, 0.0, 0.35);
uniform vec3 u_camera = vec3(0.0);
uniform float u_strength = 1.0;
uniform vec4 u_wisp0 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_wisp1 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_wisp2 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_wisp3 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_wisp4 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_wisp5 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_wisp6 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_wisp7 = vec4(0.0, 0.0, 0.0, -1.0);

// Lo que `vertex()` le pasa a `fragment()`.
varying vec4 wl_v0;
varying vec4 wl_v1;
#define v_position wl_v0.xyz
#define v_normal wl_v1.xyz
#define v_wisp_alpha wl_v0.w

// ── Vértice ──

struct Vtx {
  float wisp_alpha;
};

vec4 Pick(float index) {
  if (index < 0.5) return u_wisp0;
  if (index < 1.5) return u_wisp1;
  if (index < 2.5) return u_wisp2;
  if (index < 3.5) return u_wisp3;
  if (index < 4.5) return u_wisp4;
  if (index < 5.5) return u_wisp5;
  if (index < 6.5) return u_wisp6;
  return u_wisp7;
}

void Vertex(inout Vtx vx, inout VertexInputs vertex) {
  float index = vertex.color.r;
  float s = vertex.color.g;
  float lateral = vertex.color.b;
  vec4 wisp = Pick(index);
  float age = wisp.w;
  vec3 origin = wisp.xyz;

  vec3 up = normalize(origin);
  vec3 w = u_wind - up * dot(u_wind, up);
  w = normalize(w + vec3(1e-5));
  vec3 side = normalize(cross(up, w));

  // Camino corto (2,4 u) a favor del viento que se curva hacia un lado
  // como un arco y riza un poco de alto (cada hilo distinto y hacia su
  // lado). A la escala del viajero (~0,2 u): soplos, no rayas largas.
  float seed = index * 1.37;
  const float kLength = 2.4;
  float turn = (mod(index, 2.0) < 0.5 ? 1.0 : -1.0) * (0.35 + 0.1 * sin(seed * 3.0));
  float a = s * 7.0 + seed;
  float b = s * 5.3 + seed * 2.3;
  // Arco: el desvío de lado crece con s² (curva que se abre).
  vec3 p = origin + w * (s * kLength) +
                 side * (turn * s * s + 0.06 * sin(a)) +
                 up * (0.05 * sin(b) + 0.08 * s * s);
  vec3 tangent = w * kLength + side * (turn * 2.0 * s + 0.06 * 7.0 * cos(a)) +
                 up * (0.05 * 5.3 * cos(b) + 0.16 * s);
  vec3 to_camera = u_camera - p;
  vec3 across = normalize(cross(tangent, to_camera));

  // Un tramo de ~0,6 u que recorre el camino, más grueso al medio y
  // afinado en las puntas, que aparece y se borra suave en los extremos.
  float head = age * 1.3;
  float tail = head - 0.3;
  float inside = smoothstep(tail, tail + 0.12, s) *
                 (1.0 - smoothstep(head - 0.12, head, s));
  float mid = clamp((s - tail) / 0.3, 0.0, 1.0);
  float taper = sin(3.14159 * mid);
  p += across * lateral * 0.0065 * taper;
  // Ni el principio ni el final del camino se ven de golpe.
  float ends = smoothstep(0.0, 0.15, s) * (1.0 - smoothstep(0.85, 1.0, s));
  float life = clamp(age, 0.0, 1.0);
  float show = sin(3.14159 * life) * step(0.0, age) * step(age, 1.0);
  // Se desvanece de cerca, para que no tape la cámara, y de lejos, para
  // que no queden hilos de un píxel cruzando el pasto.
  float dist = length(to_camera);
  float near = smoothstep(0.4, 1.2, dist) * (1.0 - smoothstep(8.0, 14.0, dist));
  vx.wisp_alpha = inside * ends * show * near * u_strength;
  vertex.world_position = p;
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
  v_wisp_alpha = vx.wisp_alpha;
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
  float wisp_alpha;
};

void Surface(inout Pix pix, inout MaterialInputs material) {
  // (0,22 hasta 2026-12-13: no se veían; `clima.md` §11.7.)
  material.base_color = vec4(vec3(1.0, 1.0, 0.97), pix.wisp_alpha * 0.32);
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
  pix.wisp_alpha = v_wisp_alpha;
  MaterialInputs material = InitMaterialInputs(pix.world_normal);
  Surface(pix, material);
  if (pix.dead) discard;
  float a = material.base_color.a;
  vec4 color = ApplyFog(vec4(material.base_color.rgb * a, a), v_position, pix.camera_position.xyz);
  ALBEDO = color.rgb;
  ALPHA = color.a;
}
