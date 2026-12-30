// Cubitos de voxel (`docs/specs/micro_voxels.md`).
//
// Dos escalas: el cubito de la física (voxel_size, 0,0125 u) y, encima,
// GRANOS 10 veces más chicos (0,00125 u) dibujados aquí, cada uno con su
// tono y una pizca de relieve: de cerca se ve como arena o tierra de
// granitos. Se funden en un tono parejo cuando un grano mide menos de un
// píxel (si no, titilan).
//
// La malla une caras iguales en rectángulos grandes (mallado greedy); aquí
// se vuelve a ver cada cubito: cada uno con su tono propio (sacado de su
// posición) y una línea finita y oscura en su borde. Color de vértice =
// material; uv.x = número de material.
//
// Sale de `voxel.fmat` con `tools/fmat2gd.py`.
shader_type spatial;
render_mode cull_back, world_vertex_coords, fog_disabled, ambient_light_disabled, specular_disabled;

#include "motor.gdshaderinc"
#include "motor_luz.gdshaderinc"

uniform vec3 u_sun_dir = vec3(0.4, 0.8, 0.3);
uniform float u_voxel_size = 0.0125;

// Lo que `vertex()` le pasa a `fragment()`.
varying vec4 wl_v0;
varying vec4 wl_v1;
varying vec4 wl_v2;
#define v_position wl_v1.xyz
#define v_normal wl_v2.xyz
#define v_color wl_v0.xyzw
#define v_material_id wl_v1.w

// Lo que `fragment()` le pasa a `light()`.
varying vec4 wl_f0;
varying vec4 wl_f1;
varying vec4 wl_f2;
varying vec4 wl_f3;
varying vec4 wl_f4;
varying vec4 wl_f5;
#define m_base_color wl_f0.xyzw
#define m_normal wl_f1.xyz
#define m_side wl_f1.w
#define m_emissive wl_f2.xyz
#define m_surface wl_f3.xyz
#define m_indirect_diffuse wl_f4.xyz
#define m_indirect_specular wl_f5.xyz

// ── Vértice ──

struct Vtx {
  float material_id;
};

void Vertex(inout Vtx vx, inout VertexInputs vertex) {
  vx.material_id = vertex.uv.x;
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
  v_color = vertex.color;
  v_material_id = vx.material_id;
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
  float material_id;
};

float Hash(vec3 p) {
  p = fract(p * 0.1031);
  p += dot(p, p.zyx + 31.32);
  return fract((p.x + p.y) * p.z);
}

void Surface(inout Pix pix, inout MaterialInputs material) {
  vec3 wp = pix.world_position;
  vec3 n = normalize(pix.world_normal);
  float vs = u_voxel_size;
  // El cubito al que pertenece el píxel (medio voxel hacia adentro).
  vec3 q = wp / vs - n * 0.5;
  vec3 cell = floor(q + vec3(1e-3));
  float h = Hash(cell + vec3(17.0));
  float h2 = Hash(cell * 1.7 + vec3(3.0));
  vec3 albedo = pix.vertex_color.rgb;
  float id = floor(pix.material_id + 0.5);
  // Cada cubito con su tono: variación de brillo y algo de tinte.
  albedo *= 0.88 + 0.24 * h;
  if (id == 3.0 || id == 7.0 || id == 6.0) {
    // Pasto, briznas y hojas: más amarillos o más verdes.
    albedo *= vec3(1.0 + 0.25 * (h2 - 0.5), 1.0, 1.0 - 0.3 * (h2 - 0.5));
    if (id == 7.0) albedo *= 1.0 + 0.25 * h2;
  }

  // Granos: 10 por arista de cubito, en el plano de la cara. Solo se
  // calculan donde se alcanzan a ver (un grano de un píxel o más): lo
  // lejano se salta todo esto (costaba ~20 FPS en toda la pantalla).
  vec3 axes = vec3(1.0) - abs(n);
  vec3 g = wp / (vs * 0.1) - n * 0.5;
  float footprint = length(fwidth(g));
  float grains = 1.0 - smoothstep(0.5, 1.5, footprint);
  vec3 bumped = n;
  if (grains > 0.0) {
    vec3 gcell = floor(g + vec3(1e-3));
    float gh = Hash(gcell + vec3(5.0));
    float gh2 = fract(gh * 37.31);
    float loose = (id == 4.0 || id == 2.0 || id == 8.0) ? 1.0 : 0.6;
    albedo *= mix(1.0, 0.72 + 0.56 * gh, grains * loose);
    albedo *= mix(1.0, gh2 > 0.92 ? 0.6 : (gh2 < 0.05 ? 1.25 : 1.0), grains);
    vec3 gf = fract(g) - 0.5;
    vec3 tilt = gf * axes * 0.6 + (vec3(gh, gh2, fract(gh * 91.7)) - 0.5) * axes * 0.5;
    bumped = normalize(n + tilt * grains * loose);
  }

  // Borde de cada cubito: oscuro y fino, de cerca.
  vec3 f = fract(q);
  vec3 edge = min(f, 1.0 - f);
  float e = 1.0;
  if (axes.x > 0.5) e = min(e, edge.x);
  if (axes.y > 0.5) e = min(e, edge.y);
  if (axes.z > 0.5) e = min(e, edge.z);
  float dist = length(wp - pix.camera_position.xyz);
  float line = (1.0 - smoothstep(0.04, 0.1, e)) *
               (1.0 - smoothstep(2.0, 7.0, dist));
  albedo *= 1.0 - 0.2 * line;
  material.base_color = vec4(albedo, 1.0);
  material.normal = bumped;
  material.roughness = id == 6.0 ? 0.7 : 0.92;
  material.specular = 0.15;
}

void fragment() {
  Pix pix;
  pix.world_position = v_position;
  pix.front_facing = (FRONT_FACING == (determinant(mat3(MODEL_MATRIX)) < 0.0));
  pix.dead = false;
  pix.world_normal = normalize(v_normal) * ((FRONT_FACING == (determinant(mat3(MODEL_MATRIX)) < 0.0)) ? 1.0 : -1.0);
  pix.vertex_color = v_color;
  pix.frag_coord = FRAGCOORD;
  pix.camera_position = vec4(CAMERA_POSITION_WORLD, 1.0);
  pix.view_vector = pix.camera_position.xyz - v_position;
  pix.view_direction = normalize(pix.view_vector);
  pix.screen_uv = SCREEN_UV;
  pix.view_depth = -(VIEW_MATRIX * vec4(v_position, 1.0)).z;
  pix.material_id = v_material_id;
  MaterialInputs material = InitMaterialInputs(pix.world_normal);
  Surface(pix, material);
  if (pix.dead) discard;
  IndirectTerms ind = IndirectLight(material, pix.world_normal, pix.view_direction, WL_AO);
  m_base_color = material.base_color;
  m_normal = material.normal;
  m_side = (FRONT_FACING == (determinant(mat3(MODEL_MATRIX)) < 0.0)) ? 1.0 : -1.0;
  m_emissive = material.emissive;
  m_surface = vec3(material.roughness, material.metallic, material.specular);
  m_indirect_diffuse = ind.diffuse;
  m_indirect_specular = ind.specular;
  ALBEDO = vec3(1.0);
  NORMAL = normalize((VIEW_MATRIX * vec4(material.normal, 0.0)).xyz);
  WL_SHADOW_FROM(pix.world_normal)
  ROUGHNESS = 1.0;
  SPECULAR = 0.0;
}

void light() {
  Pix pix;
  pix.world_position = v_position;
  pix.front_facing = true;
  pix.dead = false;
  pix.world_normal = normalize(v_normal) * m_side;
  pix.vertex_color = v_color;
  pix.frag_coord = FRAGCOORD;
  pix.camera_position = vec4((INV_VIEW_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz, 1.0);
  pix.view_vector = pix.camera_position.xyz - v_position;
  pix.view_direction = normalize(pix.view_vector);
  pix.screen_uv = SCREEN_UV;
  pix.view_depth = -(VIEW_MATRIX * vec4(v_position, 1.0)).z;
  pix.material_id = v_material_id;
  MaterialInputs material = InitMaterialInputs(m_normal);
  material.base_color = m_base_color;
  material.emissive = m_emissive;
  material.roughness = m_surface.x;
  material.metallic = m_surface.y;
  material.specular = m_surface.z;
  LightContext light = WlLightContext(LIGHT_IS_DIRECTIONAL, LIGHT_COLOR, ATTENUATION,
      (INV_VIEW_MATRIX * vec4(LIGHT, 0.0)).xyz, m_normal, pix.view_direction, pix.world_normal);
  LightTerms terms = AnalyticLight(material, light);
  for (int i = 0; i < int(wl_lights_info.x); i++) {
    if (!WlLocalLight(i, v_position, m_normal, pix.view_direction, light)) continue;
    LightTerms local = AnalyticLight(material, light);
    terms.diffuse += local.diffuse;
    terms.specular += local.specular;
  }
  {
    LightingResult r;
    r.direct_diffuse = terms.diffuse;
    r.direct_specular = terms.specular;
    r.indirect_diffuse = m_indirect_diffuse;
    r.indirect_specular = m_indirect_specular;
    r.emissive = m_emissive;
    r.alpha = m_base_color.a;
    vec4 color = DefaultComposite(r);
    SPECULAR_LIGHT += ApplyFog(color, v_position, pix.camera_position.xyz).rgb;
  }
}
