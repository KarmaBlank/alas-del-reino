// Burbuja de aire de la montura que bucea (`docs/specs/criaturas.md`
// §18.6): pedido del dueño, «una burbuja bien transparente, bien
// transparente». Sin color: nada de frente, un borde fresnel tenue
// (más luz donde se mira de canto), un brillo chico donde da la luz y un
// leve temblor de película de jabón en el borde (solo luminosidad, sin
// arcoíris). Se dibujan las dos caras (con la cámara adentro también se
// ve el borde) y sin escribir profundidad: no tapa nada.
//
// Sale de `bubble.fmat` con `tools/fmat2gd.py`.
shader_type spatial;
render_mode cull_disabled, world_vertex_coords, fog_disabled, ambient_light_disabled, unshaded, blend_premul_alpha, depth_draw_never, shadows_disabled;

#include "motor.gdshaderinc"

uniform float u_time = 0.0;
uniform float u_fade = 0.0;
uniform vec3 u_camera = vec3(0.0);
uniform vec3 u_light = vec3(0.0, 1.0, 0.0);
uniform float u_inside = 0.0;

// Lo que `vertex()` le pasa a `fragment()`.
varying vec4 wl_v0;
varying vec4 wl_v1;
varying vec4 wl_v2;
varying vec4 wl_v3;
#define v_position wl_v0.xyz
#define v_normal wl_v1.xyz
#define v_bubble_n wl_v2.xyz
#define v_bubble_local wl_v3.xyz

// ── Vértice ──

struct Vtx {
  vec3 bubble_n;
  vec3 bubble_local;
};

void Vertex(inout Vtx vx, inout VertexInputs vertex) {
  vx.bubble_n = vertex.world_normal;
  vx.bubble_local = normalize(vertex.position);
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
  v_bubble_n = vx.bubble_n;
  v_bubble_local = vx.bubble_local;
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
  vec3 bubble_n;
  vec3 bubble_local;
};

void Surface(inout Pix pix, inout MaterialInputs material) {
  vec3 n = normalize(pix.bubble_n);
  vec3 v = normalize(u_camera - pix.world_position);
  // Las dos caras: la de atrás (la que mira lejos de la cámara) va a la
  // mitad, para que no se sume un disco lechoso.
  float facing = dot(n, v);
  float ndv = abs(facing);
  float side = facing >= 0.0 ? 1.0 : 0.5;
  float rim = pow(1.0 - ndv, 4.0);
  // Brillo chico donde se refleja la luz (solo la cara de afuera).
  vec3 h = normalize(normalize(u_light) + v);
  float glint = pow(max(dot(n, h), 0.0), 120.0) * step(0.0, facing);
  // Película que tiembla despacio: bandas suaves de luminosidad que se
  // mueven por la superficie, solo en el borde.
  vec3 l = pix.bubble_local;
  float t = u_time;
  float film = 0.5 + 0.5 * sin(l.y * 9.0 + sin(l.x * 4.0 + t * 0.7) * 2.0 + t * 0.9);
  float edge = rim * (0.7 + 0.3 * film) * side;
  // Desde adentro: un velo que tiembla (bandas finas que pasan) y el
  // brillo de la luz en la cara interior. Muy poco: se nota al moverse.
  float band = smoothstep(0.82, 1.0, film);
  vec3 hi = normalize(normalize(u_light) - v);
  float glint_in = pow(max(dot(-n, hi), 0.0), 40.0);
  float veil = (0.03 + band * 0.05 + glint_in * 0.18) * u_inside;
  float alpha = (edge * 0.16 + glint * 0.3 + veil) * u_fade;
  material.base_color = vec4(vec3(1.0), clamp(alpha, 0.0, 1.0));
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
  pix.bubble_n = v_bubble_n;
  pix.bubble_local = v_bubble_local;
  MaterialInputs material = InitMaterialInputs(pix.world_normal);
  Surface(pix, material);
  if (pix.dead) discard;
  float a = material.base_color.a;
  vec4 color = ApplyFog(vec4(material.base_color.rgb * a, a), v_position, pix.camera_position.xyz);
  ALBEDO = color.rgb;
  ALPHA = color.a;
}
