// Escudo de viento de las carreras (`docs/specs/coop_loop.md` §3): una
// burbuja de aire alrededor del ave, casi transparente. Se nota por el
// borde (más luz donde se mira de canto) y por unas rayitas de viento que
// giran alrededor, como los remolinos de las películas de Ghibli. Por
// dentro no se dibuja (culling de las caras de atrás): en primera persona
// no tapa nada.
//
// La esfera va con su "arriba" local alineado al arriba del planeta
// (`race_controller.dart`), así las rayitas giran acostadas.
//
// Sale de `shield.fmat` con `tools/fmat2gd.py`.
shader_type spatial;
render_mode cull_back, world_vertex_coords, fog_disabled, ambient_light_disabled, unshaded, blend_premul_alpha, depth_draw_never, shadows_disabled;

#include "motor.gdshaderinc"

uniform float u_time = 0.0;
uniform vec3 u_camera = vec3(0.0);
uniform vec3 u_tint = vec3(0.55, 0.85, 1.0);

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
  float ndv = clamp(dot(n, v), 0.0, 1.0);
  // Borde suave: casi nada de frente, luz de canto.
  float rim = pow(1.0 - ndv, 2.5);
  // Rayitas de viento: tres bandas que dan vuelta alrededor del eje
  // vertical, inclinadas y onduladas, que se afinan hacia los polos.
  vec3 l = pix.shield_local;
  float ang = atan(l.z, l.x);
  float h = l.y;
  float time = u_time;
  float swirl = 0.0;
  for (int k = 0; k < 3; k++) {
    float fk = float(k);
    float y = 0.45 * sin(ang * (1.0 + fk) + time * (1.6 + 0.5 * fk) + fk * 2.1);
    float d = abs(h - y);
    // Cada rayita es un tramo (no un anillo entero) que avanza.
    float along = fract((ang / 6.2831853) * 1.0 - time * (0.35 + 0.1 * fk) + fk * 0.37);
    float piece = smoothstep(0.0, 0.15, along) * (1.0 - smoothstep(0.45, 0.6, along));
    swirl = max(swirl, (1.0 - smoothstep(0.015, 0.05, d)) * piece);
  }
  swirl *= 1.0 - smoothstep(0.75, 0.95, abs(h));
  // Late despacio, como si respirara.
  float pulse = 0.85 + 0.15 * sin(time * 3.0);
  vec3 color = mix(u_tint, vec3(1.0), 0.35 + 0.65 * swirl);
  float alpha = (0.03 + rim * 0.45 * pulse + swirl * 0.6) ;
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
  if (pix.dead) discard;
  float a = material.base_color.a;
  vec4 color = ApplyFog(vec4(material.base_color.rgb * a, a), v_position, pix.camera_position.xyz);
  ALBEDO = color.rgb;
  ALPHA = color.a;
}
