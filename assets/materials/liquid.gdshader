// Agua de celdas (`water.md` §12.6): canales, laguitos y cascadas que
// arma el jugador. Mismo turquesa de los lagos (`water.md` §20), con
// transparencia según el ángulo. El color de vértice trae la corriente
// en el mundo (rgb = v × ½ + ½) y el tipo de cara en el alfa (1 tapa,
// 0,5 costado, 0 cascada): las ondas finas van con la corriente y la
// cascada lleva espuma en rayas que bajan.
//
// Sale de `liquid.fmat` con `tools/fmat2gd.py`.
shader_type spatial;
render_mode cull_disabled, world_vertex_coords, fog_disabled, ambient_light_disabled, specular_disabled, blend_premul_alpha, depth_draw_never, shadows_disabled;

#define WL_AGUA
#include "motor.gdshaderinc"
#include "motor_luz.gdshaderinc"

uniform float u_time = 0.0;
uniform vec4 u_tint = vec4(0.17, 0.55, 0.57, 1.0);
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
#define v_position wl_v1.xyz
#define v_normal wl_v2.xyz
#define v_color wl_v0.xyzw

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
  float nothing;
};



void vertex() {
  Vtx vx;
  VertexInputs vertex = WlVertexInputs(VERTEX, NORMAL, UV, UV2, CUSTOM0, CUSTOM1 * COLOR,
      MODEL_MATRIX, CAMERA_POSITION_WORLD);
  VERTEX = vertex.world_position;
  WL_POSITION
  NORMAL = vertex.world_normal;
  v_position = vertex.world_position;
  v_normal = vertex.world_normal;
  v_color = vertex.color;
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
};

float Hash(vec2 p) {
  return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

// Un anillo de lo que toca el agua (igual que `water.fmat`): tuerce la
// normal con la pendiente de la onda y blanquea las crestas fuertes.
void AddTouch(vec4 rp, float raw, vec3 p, vec3 up,
              inout vec3 grad, inout float foam) {
  if (rp.w < 0.0 || rp.w > 2.6) return;
  bool splash = raw >= 2.0;
  float st = splash ? raw - 2.0 : raw;
  vec3 dv = p - rp.xyz;
  dv -= up * dot(dv, up);
  float d = length(dv);
  float k = rp.w / 2.6;
  float e = st * (1.0 - k) * (1.0 - k);
  if (splash) {
    foam = max(foam, st * (1.0 - smoothstep(0.0, 0.7, rp.w)) *
                     (1.0 - smoothstep(0.1, 0.25 + 0.4 * st, d)));
  }
  float x = d - 1.1 * rp.w;
  if (abs(x) > 0.6) return;
  float env = exp(-x * x / (0.35 * 0.35));
  const float kW = 20.943951; // 2π / 0,3
  vec3 dir = d > 1e-4 ? dv / d : vec3(0.0);
  grad += dir * (-0.05 * kW * sin(x * kW) * env * e);
  foam = max(foam, e * smoothstep(0.7, 1.0, cos(x * kW)) * env * 0.5);
}

void Surface(inout Pix pix, inout MaterialInputs material) {
  vec3 wp = pix.world_position;
  vec4 vc = pix.vertex_color;
  vec3 flow = vc.rgb * 2.0 - 1.0;
  float kind = vc.a;
  float t = u_time;
  vec3 n = normalize(pix.world_normal);
  vec3 up = normalize(wp);
  float dist = length(pix.camera_position.xyz - wp);
  float far = smoothstep(2.0, 14.0, dist);
  // Ejes de la cara (para las ondas): cualquiera perpendicular a n.
  vec3 ax = normalize(cross(n, abs(n.y) < 0.9 ? vec3(0.0, 1.0, 0.0)
                                             : vec3(1.0, 0.0, 0.0)));
  vec3 ay = cross(n, ax);
  // Lo que se movió el agua: las ondas viajan con la corriente.
  vec3 drift = flow * t * 1.6;
  vec2 p = vec2(dot(wp - drift, ax), dot(wp - drift, ay));
  float a = 0.05 * (1.0 - far);
  vec3 bump = ax * a * (sin(p.x * 26.0 + t * 1.7) +
                        0.6 * sin((p.x + p.y) * 37.0 - t * 2.3)) +
              ay * a * (sin(p.y * 23.0 - t * 1.3) +
                        0.6 * sin((p.x - p.y) * 31.0 + t * 1.9));
  n = normalize(n + bump);
  // Ondas de lo que toca el agua (`water.md` §11): solo en la tapa.
  float touch_foam = 0.0;
  if (kind > 0.75 && dist < 60.0) {
    vec3 p = wp;
    vec3 grad = vec3(0.0);
    float foam_t = 0.0;
    vec3 up_t = up;
    AddTouch(u_ripple0, u_ripple_str0.x, p, up_t, grad, foam_t);
    AddTouch(u_ripple1, u_ripple_str0.y, p, up_t, grad, foam_t);
    AddTouch(u_ripple2, u_ripple_str0.z, p, up_t, grad, foam_t);
    AddTouch(u_ripple3, u_ripple_str0.w, p, up_t, grad, foam_t);
    AddTouch(u_ripple4, u_ripple_str1.x, p, up_t, grad, foam_t);
    AddTouch(u_ripple5, u_ripple_str1.y, p, up_t, grad, foam_t);
    AddTouch(u_ripple6, u_ripple_str1.z, p, up_t, grad, foam_t);
    AddTouch(u_ripple7, u_ripple_str1.w, p, up_t, grad, foam_t);
    AddTouch(u_ripple8, u_ripple_str2.x, p, up_t, grad, foam_t);
    AddTouch(u_ripple9, u_ripple_str2.y, p, up_t, grad, foam_t);
    AddTouch(u_ripple10, u_ripple_str2.z, p, up_t, grad, foam_t);
    AddTouch(u_ripple11, u_ripple_str2.w, p, up_t, grad, foam_t);
    AddTouch(u_ripple12, u_ripple_str3.x, p, up_t, grad, foam_t);
    AddTouch(u_ripple13, u_ripple_str3.y, p, up_t, grad, foam_t);
    AddTouch(u_ripple14, u_ripple_str3.z, p, up_t, grad, foam_t);
    AddTouch(u_ripple15, u_ripple_str3.w, p, up_t, grad, foam_t);
    AddTouch(u_ripple16, u_ripple_str4.x, p, up_t, grad, foam_t);
    AddTouch(u_ripple17, u_ripple_str4.y, p, up_t, grad, foam_t);
    AddTouch(u_ripple18, u_ripple_str4.z, p, up_t, grad, foam_t);
    AddTouch(u_ripple19, u_ripple_str4.w, p, up_t, grad, foam_t);
    AddTouch(u_ripple20, u_ripple_str5.x, p, up_t, grad, foam_t);
    AddTouch(u_ripple21, u_ripple_str5.y, p, up_t, grad, foam_t);
    AddTouch(u_ripple22, u_ripple_str5.z, p, up_t, grad, foam_t);
    AddTouch(u_ripple23, u_ripple_str5.w, p, up_t, grad, foam_t);
    float near = 1.0 - smoothstep(40.0, 60.0, dist);
    // Varios anillos juntos se suman: el tope suave deja ondas, no un disco.
    n = normalize(n - grad * near * 0.45 / (1.0 + length(grad) * 4.5));
    touch_foam = foam_t * near;
  }
  vec3 v = normalize(pix.camera_position.xyz - wp);
  float facing = clamp(abs(dot(n, v)), 0.0, 1.0);
  vec3 color = u_tint.rgb;
  float alpha = mix(0.82, 0.45, facing);
  float foam = 0.0;
  if (kind < 0.25) {
    // Cascada: rayas de espuma que bajan rápido.
    float along = dot(wp, up);
    float across = dot(wp, ax) * 22.0;
    float col = floor(across);
    float speed = 2.2 + Hash(vec2(col, 3.0));
    float s = fract(along * 3.0 + t * speed + Hash(vec2(col, 7.0)));
    foam = smoothstep(0.55, 0.95, s) * (0.6 + 0.4 * Hash(vec2(col, 1.0)));
    alpha = max(alpha, 0.55);
  } else if (kind > 0.75 && dist < 50.0) {
    // Vetas de espuma que corren con el agua (`water.md` §12.11): se
    // ve hacia dónde va y qué tan rápido. Mapa de flujo de dos fases
    // (cada una corre 2 s y se funde con la otra), sin estirarse con
    // el tiempo. flow = velocidad / 1,6 u/s.
    float speed = length(flow);
    if (speed > 0.04) {
      vec3 fd = flow / speed;
      vec3 fs = normalize(cross(up, fd));
      vec2 q = vec2(dot(wp, fd), dot(wp, fs));
      float vel = speed * 1.6;
      float streak = 0.0;
      for (int k = 0; k < 2; k++) {
        float ph = fract(t * 0.5 + 0.5 * float(k));
        float w = 1.0 - abs(2.0 * ph - 1.0);
        vec2 r = q - vec2(ph * 2.0 * vel, 0.0);
        float lane = floor(r.y * 26.0);
        float h = Hash(vec2(lane, 13.0 * float(k) + 1.0));
        float seg = fract(r.x * 2.5 + h * 7.0);
        float across = fract(r.y * 26.0);
        float line = smoothstep(0.0, 0.3, across) *
                     (1.0 - smoothstep(0.55, 0.9, across));
        streak += w * step(0.5, h) * smoothstep(0.55, 0.9, seg) * line;
      }
      foam = streak * smoothstep(0.04, 0.35, speed) * 0.6 *
             (1.0 - smoothstep(30.0, 50.0, dist));
    }
  }
  foam = max(foam, touch_foam);
  color = mix(color, vec3(0.95, 0.97, 1.0), foam);
  alpha = mix(alpha, 0.9, foam);
  material.base_color = vec4(color, alpha);
  material.normal = n;
  material.roughness = mix(0.1, 0.5, foam) + 0.15 * far;
  material.specular = 0.4;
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
  MaterialInputs material = InitMaterialInputs(pix.world_normal);
  Surface(pix, material);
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
  ALPHA = material.base_color.a;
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
