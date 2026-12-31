// Trazos de viento (`docs/specs/clouds.md` §9.1): pinceladas blancas largas
// que cruzan el prado a favor del viento, ondulan y a veces dan una vuelta,
// al estilo de las películas de Ghibli.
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

// Por dónde va: [s] 0..1 a lo largo de 13 u. Se abre hacia un lado, sube y baja
// despacio, y dos de cada tres dan una vuelta en el aire (un rizo).
vec3 WispPath(float s, float seed, float index, vec3 w, vec3 side, vec3 up) {
  const float kLength = 13.0;
  float turn = (mod(index, 2.0) < 0.5 ? 1.0 : -1.0) * (1.6 + 0.6 * sin(seed * 3.0));
  vec3 p = w * (s * kLength) + side * (turn * s * s + 0.35 * sin(s * 6.0 + seed)) +
           up * (0.22 * sin(s * 7.5 + seed * 2.3) + 0.5 * s * s);
  if (mod(index, 3.0) > 0.5) {
    float at = 0.42 + 0.16 * fract(seed * 0.37);
    float q = clamp((s - at) / 0.2, 0.0, 1.0);
    float a = 6.2831853 * q * q * (3.0 - 2.0 * q);
    float r = 0.42 + 0.2 * fract(seed * 0.73);
    p += (w * sin(a) + up * (1.0 - cos(a))) * r;
  }
  return p;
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

  // El tramo que se ve recorre el camino de punta a punta; todos los puntos
  // de la tira van en él, así la vuelta sale redonda.
  const float kPiece = 0.42;
  float head = age * (1.0 + kPiece);
  float at = head - kPiece * (1.0 - s);
  float seed = index * 1.37 + origin.x * 0.7 + origin.z * 0.4;
  vec3 p = origin + WispPath(at, seed, index, w, side, up);
  vec3 tangent = WispPath(at + 0.004, seed, index, w, side, up) -
                 WispPath(at - 0.004, seed, index, w, side, up);
  vec3 to_camera = u_camera - p;
  float dist = length(to_camera);
  vec3 across = normalize(cross(tangent, to_camera));
  // Más grueso hacia adelante y afinado en las dos puntas; lejos nunca baja
  // de un píxel y medio.
  float taper = pow(sin(3.14159 * pow(s, 0.8)), 0.8);
  p += across * lateral * max(0.024, dist * 0.0021) * taper;
  // Ni el principio ni el final del camino se ven de golpe.
  float ends = smoothstep(0.0, 0.12, at) * (1.0 - smoothstep(0.86, 1.0, at));
  float show = step(0.0, age) * step(age, 1.0);
  float near = smoothstep(0.7, 2.0, dist) * (1.0 - smoothstep(24.0, 38.0, dist));
  vx.wisp_alpha = taper * ends * show * near * u_strength;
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
  material.base_color = vec4(vec3(1.0, 1.0, 0.97), pix.wisp_alpha * 0.72);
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
  float a = material.base_color.a;
  vec4 color = ApplyFog(vec4(material.base_color.rgb * a, a), v_position, pix.camera_position.xyz);
  ALBEDO = color.rgb;
  ALPHA = color.a;
}
