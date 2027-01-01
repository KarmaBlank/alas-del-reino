// La luz de los materiales iluminados: el cielo como relleno (armónicos
// esféricos y reflejo) y la luz directa de siempre. El material puede poner
// su propia `Light` y su propia `Composite`.

// La luz del cielo que llega de cada lado, 9 términos (`Scene`).
global uniform vec4 wl_sh0;
global uniform vec4 wl_sh1;
global uniform vec4 wl_sh2;
global uniform vec4 wl_sh3;
global uniform vec4 wl_sh4;
global uniform vec4 wl_sh5;
global uniform vec4 wl_sh6;
global uniform vec4 wl_sh7;
global uniform vec4 wl_sh8;

const float kPi = 3.14159265358979;

struct LightContext {
  vec3 light_vector; // de la superficie a la luz
  vec3 radiance;
  vec3 color; // color × intensidad, sin caída
  float distance_attenuation;
  float cone_attenuation;
  float shadow;
  float type; // 0 sol, 1 local
  vec3 normal;
  vec3 view;
};

struct LightTerms {
  vec3 diffuse;
  vec3 specular;
};

struct LightingResult {
  vec3 direct_diffuse;
  vec3 direct_specular;
  vec3 indirect_diffuse;
  vec3 indirect_specular;
  vec3 emissive;
  float alpha;
};

struct IndirectTerms {
  vec3 diffuse;
  vec3 specular;
};

LightContext WlLightContext(bool sun, vec3 color, float attenuation, vec3 toward,
                            vec3 normal, vec3 view, vec3 world_normal) {
  LightContext l;
  l.normal = normal;
  l.view = view;
  if (sun) {
    l.light_vector = -normalize(wl_sun_direction.xyz);
    l.color = wl_sun_light.rgb;
    l.distance_attenuation = 1.0;
    // Lo que apenas mira a la luz se apaga suave.
    l.cone_attenuation = clamp(dot(world_normal, l.light_vector) / 0.15, 0.0, 1.0);
    l.shadow = l.cone_attenuation > 0.0 ? attenuation : 1.0;
    l.type = 0.0;
  } else {
    l.light_vector = normalize(toward);
    l.color = color / kPi; // Godot entrega la energía por π
    l.distance_attenuation = attenuation;
    l.cone_attenuation = 1.0;
    l.shadow = 1.0;
    l.type = 1.0;
  }
  l.radiance = l.color * l.distance_attenuation * l.cone_attenuation * l.shadow;
  return l;
}

// Las luces locales (antorchas, fogatas, hongos): tres píxeles por luz, lugar
// e inverso del alcance; color × fuerza y caída; radio de la llama. El primer
// número de `wl_lights_info` es cuántas hay.
global uniform sampler2D wl_lights : filter_nearest, repeat_disable;
global uniform vec4 wl_lights_info;

// Falso si a [at] no le llega.
bool WlLocalLight(int i, vec3 at, vec3 normal, vec3 view, out LightContext l) {
  vec4 a = texelFetch(wl_lights, ivec2(0, i), 0);
  vec3 to = a.xyz - at;
  float d2 = dot(to, to);
  float f = d2 * a.w * a.w;
  float window = clamp(1.0 - f * f, 0.0, 1.0);
  if (window <= 0.0) return false;
  vec4 b = texelFetch(wl_lights, ivec2(1, i), 0);
  float r = texelFetch(wl_lights, ivec2(2, i), 0).x;
  l.normal = normal;
  l.view = view;
  l.light_vector = to * inversesqrt(max(d2, 1e-8));
  l.color = b.rgb;
  l.distance_attenuation = window * window / max(pow(max(d2, r * r), b.w * 0.5), 1e-4);
  l.cone_attenuation = 1.0;
  l.shadow = 1.0;
  l.type = 1.0;
  l.radiance = l.color * l.distance_attenuation;
  return true;
}

vec3 SkyIrradiance(vec3 n) {
  return max(wl_sh0.rgb * 0.282095 + wl_sh1.rgb * (0.488603 * n.y) +
             wl_sh2.rgb * (0.488603 * n.z) + wl_sh3.rgb * (0.488603 * n.x) +
             wl_sh4.rgb * (1.092548 * n.x * n.y) + wl_sh5.rgb * (1.092548 * n.y * n.z) +
             wl_sh6.rgb * (0.315392 * (3.0 * n.z * n.z - 1.0)) +
             wl_sh7.rgb * (1.092548 * n.x * n.z) +
             wl_sh8.rgb * (0.546274 * (n.x * n.x - n.y * n.y)), vec3(0.0));
}

vec3 FresnelSchlick(float c, vec3 f0) {
  return f0 + (1.0 - f0) * pow(clamp(1.0 - c, 0.0, 1.0), 5.0);
}

// Cuánto refleja el cielo según el ángulo y la aspereza (Karis).
vec2 EnvironmentBrdf(float n_dot_v, float roughness) {
  vec4 r = roughness * vec4(-1.0, -0.0275, -0.572, 0.022) + vec4(1.0, 0.0425, 1.04, -0.04);
  float a = min(r.x * r.x, exp2(-9.28 * n_dot_v)) * r.x + r.y;
  return vec2(-1.04, 1.04) * a + r.zw;
}

IndirectTerms IndirectLight(MaterialInputs m, vec3 world_normal, vec3 view, float occlusion) {
  IndirectTerms o;
  vec3 f0 = mix(vec3(0.04), m.base_color.rgb, m.metallic);
  float n_dot_v = max(dot(world_normal, view), 0.0);
  vec3 ks = f0 + (max(vec3(1.0 - m.roughness), f0) - f0) *
      pow(clamp(1.0 - n_dot_v, 0.0, 1.0), 5.0);
  vec3 n = wl_env_transform * m.normal;
  vec3 r = wl_env_transform * reflect(-view, m.normal);
  vec3 irradiance = SkyIrradiance(n) * wl_env_intensity;
  vec3 mirror = mix(SkyRadiance(r, clamp(m.roughness * 2.0, 0.0, 1.0)), SkyIrradiance(r),
                    m.roughness * m.roughness) * wl_env_intensity;
  // La sombra de contacto y la pintada miden lo mismo: vale la mayor.
  occlusion = min(occlusion, m.occlusion);
  vec2 ab = EnvironmentBrdf(n_dot_v, m.roughness);
  vec3 single = ks * ab.x + ab.y;
  float lost = 1.0 - (ab.x + ab.y);
  vec3 avg = f0 + (1.0 - f0) / 21.0;
  vec3 multi = lost * single * avg / (1.0 - avg * lost);
  vec3 kd = m.base_color.rgb * (1.0 - m.metallic) * (1.0 - single - multi);
  o.diffuse = (multi + kd) * irradiance * occlusion;
#ifndef WL_AGUA
  // De noche el ojo casi no separa colores: lo que se suma va más gris, y lo
  // muy oscuro (la tierra arada) también se lee.
  o.diffuse += mix(vec3(dot(kd, vec3(0.3, 0.5, 0.2))), kd, 0.4) * wl_night.rgb * occlusion
      + 0.08 * (1.0 - m.metallic) * wl_night.rgb * occlusion;
#endif
  o.specular = single * mirror * m.specular * occlusion;
  return o;
}

LightTerms AnalyticLight(MaterialInputs m, LightContext l) {
  LightTerms t;
  t.diffuse = vec3(0.0);
  t.specular = vec3(0.0);
  float n_dot_l = max(dot(l.normal, l.light_vector), 0.0);
  if (n_dot_l <= 0.0) return t;
  vec3 f0 = mix(vec3(0.04), m.base_color.rgb, m.metallic);
  float n_dot_v = max(dot(l.normal, l.view), 1e-4);
  vec3 h = normalize(l.light_vector + l.view + vec3(1e-6));
  float n_dot_h = max(dot(l.normal, h), 0.0);
  float a = max(m.roughness, 0.045);
  a *= a;
  vec3 nxh = cross(l.normal, h);
  float k = a / (dot(nxh, nxh) + n_dot_h * a * n_dot_h * a);
  float d = min(k * k / kPi, 65504.0);
  float v = 0.5 / max(mix(2.0 * n_dot_l * n_dot_v, n_dot_l + n_dot_v, a), 1e-5);
  vec3 f = FresnelSchlick(max(dot(h, l.view), 0.0), f0);
  t.diffuse = (1.0 - f) * (1.0 - m.metallic) * m.base_color.rgb / kPi * l.radiance * n_dot_l;
  t.specular = min(d * v, 65504.0) * f * m.specular * l.radiance * n_dot_l;
  return t;
}

vec4 DefaultComposite(LightingResult r) {
  return vec4(r.direct_diffuse + r.direct_specular + r.indirect_diffuse +
              r.indirect_specular + r.emissive, 1.0) * r.alpha;
}
