// Gotas de los chapuzones y del rocío (`docs/specs/water.md` §11): cada
// anillo de `WaterRipples` que levanta gotas lanza 20 gotitas que suben y
// caen. Una sola malla fija (24 × 20 rectángulos) y una llamada de dibujo;
// sin chapuzones, todas las gotas son de área cero (no pintan nada).
//
// color.r = anillo (0..23), color.g y color.b = azar de la gota,
// color.a = esquina (0..3). La posición de la malla solo sirve para que
// el recorte por vista la encuentre (está repartida en una caja grande).
//
// Sale de `splash.fmat` con `tools/fmat2gd.py`.
shader_type spatial;
render_mode cull_disabled, world_vertex_coords, fog_disabled, ambient_light_disabled, unshaded, blend_premul_alpha, depth_draw_never, shadows_disabled;

#include "motor.gdshaderinc"

uniform vec4 u_tint = vec4(0.9, 0.95, 1.0, 0.8);
uniform vec4 u_ripple0 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple1 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple2 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple3 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple4 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple5 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple6 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple7 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple8 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple9 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple10 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple11 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple12 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple13 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple14 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple15 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple16 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple17 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple18 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple19 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple20 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple21 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple22 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple23 = vec4(0.0, 0.0, 0.0, -1.0);
uniform vec4 u_ripple_str0 = vec4(0.0);
uniform vec4 u_ripple_str1 = vec4(0.0);
uniform vec4 u_ripple_str2 = vec4(0.0);
uniform vec4 u_ripple_str3 = vec4(0.0);
uniform vec4 u_ripple_str4 = vec4(0.0);
uniform vec4 u_ripple_str5 = vec4(0.0);

// Lo que `vertex()` le pasa a `fragment()`.
varying vec4 wl_v0;
varying vec4 wl_v1;
varying vec4 wl_v2;
#define v_position wl_v0.xyz
#define v_normal wl_v1.xyz
#define v_drop_alpha wl_v0.w
#define v_drop_uv wl_v2.xy

// ── Vértice ──

struct Vtx {
  float drop_alpha;
  vec2 drop_uv;
};

void Pick(float slot, out vec4 rp, out float raw) {
  if (slot < 0.5) { rp = u_ripple0; raw = u_ripple_str0.x; return; }
  if (slot < 1.5) { rp = u_ripple1; raw = u_ripple_str0.y; return; }
  if (slot < 2.5) { rp = u_ripple2; raw = u_ripple_str0.z; return; }
  if (slot < 3.5) { rp = u_ripple3; raw = u_ripple_str0.w; return; }
  if (slot < 4.5) { rp = u_ripple4; raw = u_ripple_str1.x; return; }
  if (slot < 5.5) { rp = u_ripple5; raw = u_ripple_str1.y; return; }
  if (slot < 6.5) { rp = u_ripple6; raw = u_ripple_str1.z; return; }
  if (slot < 7.5) { rp = u_ripple7; raw = u_ripple_str1.w; return; }
  if (slot < 8.5) { rp = u_ripple8; raw = u_ripple_str2.x; return; }
  if (slot < 9.5) { rp = u_ripple9; raw = u_ripple_str2.y; return; }
  if (slot < 10.5) { rp = u_ripple10; raw = u_ripple_str2.z; return; }
  if (slot < 11.5) { rp = u_ripple11; raw = u_ripple_str2.w; return; }
  if (slot < 12.5) { rp = u_ripple12; raw = u_ripple_str3.x; return; }
  if (slot < 13.5) { rp = u_ripple13; raw = u_ripple_str3.y; return; }
  if (slot < 14.5) { rp = u_ripple14; raw = u_ripple_str3.z; return; }
  if (slot < 15.5) { rp = u_ripple15; raw = u_ripple_str3.w; return; }
  if (slot < 16.5) { rp = u_ripple16; raw = u_ripple_str4.x; return; }
  if (slot < 17.5) { rp = u_ripple17; raw = u_ripple_str4.y; return; }
  if (slot < 18.5) { rp = u_ripple18; raw = u_ripple_str4.z; return; }
  if (slot < 19.5) { rp = u_ripple19; raw = u_ripple_str4.w; return; }
  if (slot < 20.5) { rp = u_ripple20; raw = u_ripple_str5.x; return; }
  if (slot < 21.5) { rp = u_ripple21; raw = u_ripple_str5.y; return; }
  if (slot < 22.5) { rp = u_ripple22; raw = u_ripple_str5.z; return; }
  rp = u_ripple23; raw = u_ripple_str5.w;
}

void Vertex(inout Vtx vx, inout VertexInputs vertex) {
  vec4 rp;
  float raw;
  Pick(vertex.color.r, rp, raw);
  float seed = vertex.color.g;
  float seed2 = vertex.color.b;
  float corner = vertex.color.a;
  vec2 c = vec2(mod(corner, 2.0) * 2.0 - 1.0, floor(corner / 2.0) * 2.0 - 1.0);
  vx.drop_uv = c;
  float age = rp.w;
  bool live = raw >= 2.0 && age >= 0.0 && age < 0.9;
  float st = raw - 2.0;
  vec3 center = rp.xyz;
  vec3 up = normalize(center + vec3(1e-3));
  vec3 ax = normalize(cross(up, abs(up.y) < 0.9 ? vec3(0.0, 1.0, 0.0)
                                                : vec3(1.0, 0.0, 0.0)));
  vec3 ay = cross(up, ax);
  float ang = seed * 6.2831853;
  vec3 out_dir = ax * cos(ang) + ay * sin(ang);
  // Salen hacia afuera y arriba, y caen (gravedad de juego, 7 u/s²).
  float vr = (0.3 + 0.9 * seed2) * (0.4 + st);
  float vu = (0.9 + 1.6 * fract(seed * 7.13)) * (0.4 + st);
  float rise = vu * age - 3.5 * age * age;
  vec3 p = center + out_dir * (vr * age) + up * rise;
  // Bajo la superficie, o sin chapuzón: gota de área cero.
  float size = live && rise > -0.02
      ? (0.012 + 0.016 * seed2) * (0.6 + st) * (1.0 - age / 0.9)
      : 0.0;
  vec3 to_cam = normalize(vertex.camera_position - p);
  vec3 right = normalize(cross(up, to_cam) + vec3(1e-6));
  vec3 top = cross(to_cam, right);
  vertex.world_position = p + (right * c.x + top * c.y) * size;
  vx.drop_alpha = size > 0.0 ? 1.0 - smoothstep(0.5, 0.9, age) : 0.0;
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
  v_drop_alpha = vx.drop_alpha;
  v_drop_uv = vx.drop_uv;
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
  float drop_alpha;
  vec2 drop_uv;
};

void Surface(inout Pix pix, inout MaterialInputs material) {
  float r = length(pix.drop_uv);
  float a = (1.0 - smoothstep(0.5, 1.0, r)) * pix.drop_alpha *
            u_tint.a;
  if (a < 0.01) { pix.dead = true; return; }
  material.base_color = vec4(u_tint.rgb, a);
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
  pix.drop_alpha = v_drop_alpha;
  pix.drop_uv = v_drop_uv;
  MaterialInputs material = InitMaterialInputs(pix.world_normal);
  Surface(pix, material);
  if (pix.dead) discard;
  float a = material.base_color.a;
  vec4 color = ApplyFog(vec4(material.base_color.rgb * a, a), v_position, pix.camera_position.xyz);
  ALBEDO = color.rgb;
  ALPHA = color.a;
}
