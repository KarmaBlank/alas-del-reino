// Cascadas de los puntos de interés (`docs/specs/worldgen.md` §13.2).
//
// La cinta baja por la canaleta del terreno: bandas blancas y turquesa
// que corren hacia abajo (uv.y = distancia a lo largo, en u). Al pie, tres
// tarjetas cruzadas de niebla suave (color.g = 1) que respiran despacio,
// con la luz dorada del sol y la sombra azul (como las nubes).
//
// Sale de `waterfall.fmat` con `tools/fmat2gd.py`.
shader_type spatial;
render_mode cull_disabled, world_vertex_coords, fog_disabled, ambient_light_disabled, unshaded, blend_premul_alpha, depth_draw_never, shadows_disabled;

#include "motor.gdshaderinc"

uniform float u_time = 0.0;
uniform vec3 u_sun_dir = vec3(0.0, 1.0, 0.0);
uniform vec3 u_sun_color = vec3(1.0, 0.94, 0.82);
uniform vec3 u_shade_color = vec3(0.52, 0.62, 0.78);
uniform float u_daylight = 1.0;

// Lo que `vertex()` le pasa a `fragment()`.
varying vec4 wl_v0;
varying vec4 wl_v1;
varying vec4 wl_v2;
#define v_position wl_v0.xyz
#define v_normal wl_v1.xyz
#define v_fall_uv wl_v2.xy
#define v_fall_kind wl_v0.w
#define v_fall_seed wl_v1.w
#define v_fall_light wl_v2.z

// ── Vértice ──

struct Vtx {
  vec2 fall_uv;
  float fall_kind;
  float fall_seed;
  float fall_light;
};

void Vertex(inout Vtx vx, inout VertexInputs vertex) {
  vx.fall_uv = vertex.uv;
  vx.fall_kind = vertex.color.g;
  vx.fall_seed = vertex.color.b;
  vec3 n = normalize(vertex.world_normal);
  vx.fall_light = clamp(dot(n, u_sun_dir) * 0.5 + 0.5, 0.0, 1.0);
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
  v_fall_uv = vx.fall_uv;
  v_fall_kind = vx.fall_kind;
  v_fall_seed = vx.fall_seed;
  v_fall_light = vx.fall_light;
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
  vec2 fall_uv;
  float fall_kind;
  float fall_seed;
  float fall_light;
};

void Surface(inout Pix pix, inout MaterialInputs material) {
  float day = mix(0.22, 1.0, u_daylight);
  vec3 lit = mix(u_shade_color, u_sun_color,
                 pix.fall_light) * day;
  if (pix.fall_kind > 0.5) {
    // Niebla: un puff redondo que se abre y se cierra.
    vec2 p = pix.fall_uv * 2.0 - 1.0;
    float breathe = 0.85 + 0.15 * sin(u_time * 0.9 +
                                      pix.fall_seed * 6.28);
    float r = length(p) / breathe;
    float puff = smoothstep(1.0, 0.15, r);
    float wisp = 0.8 + 0.2 * sin(p.x * 5.0 + u_time * 0.6 +
                                 pix.fall_seed * 3.0);
    material.base_color = vec4(lit * vec3(0.96, 0.98, 1.0),
                               puff * wisp * 0.42);
    return;
  }
  float v = pix.fall_uv.y * 0.11 - u_time * 1.4;
  float bands = 0.5 + 0.5 * sin(v * 6.2832 + sin(pix.fall_uv.x * 9.0 + v) * 1.4);
  float streak = 0.5 + 0.5 * sin(pix.fall_uv.x * 21.0 + bands * 2.2);
  float foam = mix(0.45, 1.0, bands * streak);
  vec3 teal = vec3(0.55, 0.84, 0.86);
  vec3 col = mix(teal, vec3(1.0), foam) * lit;
  float edge = smoothstep(0.0, 0.16, pix.fall_uv.x) *
               smoothstep(1.0, 0.84, pix.fall_uv.x);
  material.base_color = vec4(col, (0.55 + 0.4 * foam) * edge);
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
  pix.fall_uv = v_fall_uv;
  pix.fall_kind = v_fall_kind;
  pix.fall_seed = v_fall_seed;
  pix.fall_light = v_fall_light;
  MaterialInputs material = InitMaterialInputs(pix.world_normal);
  Surface(pix, material);
  if (pix.dead) discard;
  float a = material.base_color.a;
  vec4 color = ApplyFog(vec4(material.base_color.rgb * a, a), v_position, pix.camera_position.xyz);
  ALBEDO = color.rgb;
  ALPHA = color.a;
}
