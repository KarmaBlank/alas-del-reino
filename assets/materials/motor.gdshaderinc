// Lo común a todos los materiales: lo que recibe el vértice, lo que llena
// `Surface`, el cielo y la neblina. Los `wl_…` son de todo el juego y los
// pone `Scene` una vez por cuadro (`src/Motor/Scene.cs`).

// El sol o la luna: hacia dónde va su luz, y color × intensidad.
global uniform vec4 wl_sun_direction;
global uniform vec4 wl_sun_light;
// Fuerza de la luz del cielo.
global uniform float wl_env_intensity;
// La luz pareja de la noche, para que lo que no alcanza la luna se lea (`lighting.md`).
global uniform vec4 wl_night;
// Mundo → cielo: lleva el arriba del jugador a +Y.
global uniform mat3 wl_env_transform;
// El cielo en degradé.
global uniform vec4 wl_sky_zenith;
global uniform vec4 wl_sky_horizon;
global uniform vec4 wl_sky_ground;
global uniform vec4 wl_sky_sun_direction; // w: qué tan chico es el disco
global uniform vec4 wl_sky_sun_color;
// Neblina: color y tope; densidad, comienzo, influencia del cielo y si va;
// brillo hacia el sol (color × fuerza, exponente).
global uniform vec4 wl_fog_color;
global uniform vec4 wl_fog_params;
global uniform vec4 wl_fog_sun;
// Los planos de los espejos de agua (`Espejo.cs`) y la sombra de contacto.
global uniform vec4 wl_mirror_a;
global uniform vec4 wl_mirror_b;
global uniform sampler2D wl_ao : filter_linear, repeat_disable, hint_default_white;

// Dibujando para un espejo: qué cámara es lo dicen sus capas.
#define WL_MIRROR (CAMERA_VISIBLE_LAYERS & 786432u)
#define WL_AO (WL_MIRROR != 0u ? 1.0 : texture(wl_ao, SCREEN_UV).r)
// En el espejo, el plano del agua hace de plano cercano: lo de abajo se va.
#define WL_POSITION POSITION = PROJECTION_MATRIX * vec4(mat3(VIEW_MATRIX) * (VERTEX - INV_VIEW_MATRIX[3].xyz), 1.0); \
  if (WL_MIRROR != 0u && !IN_SHADOW_PASS) \
    POSITION.z = POSITION.w - dot(WL_MIRROR == 262144u ? wl_mirror_a : wl_mirror_b, vec4(VERTEX, 1.0));

// Cuánto roza el sol el suelo llano (0 arriba, 1 rasante).
float WlGrazing(vec3 p) { return 1.0 - smoothstep(0.2, 0.5, dot(normalize(p), -wl_sun_direction.xyz)); }
// Hacia dónde mira el suelo para el sol: con el sol rasante, la forma general y
// no cada ondulación, que al mirar apenas al otro lado dejaba una mancha oscura
// (`iluminacion.md` §11). La sombra de las lomas la da el mapa de sombras.
vec3 WlGroundNormal(vec3 n, vec3 p) { return normalize(mix(n, normalize(p), 0.85 * WlGrazing(p))); }

// Dónde se busca la sombra del sol: apartado de la superficie según cuánto la
// roza la luz, igual que en el juego de Flutter (penumbra 0,16 y margen 0,02).
vec3 WlShadowOffset(vec3 n) {
  float ndotl = max(dot(n, -wl_sun_direction.xyz), 0.15);
  float slope = min(sqrt(max(1.0 - ndotl * ndotl, 0.0)) / (ndotl * ndotl), 8.0);
  return n * (0.02 + 0.16 * slope);
}
#define WL_SHADOW_FROM(n) LIGHT_VERTEX = VERTEX + (VIEW_MATRIX * vec4(WlShadowOffset(n), 0.0)).xyz;

struct VertexInputs {
  vec3 position;
  vec3 normal;
  vec3 world_position;
  vec3 world_normal;
  vec2 uv;
  vec2 uv1;
  vec4 color;
  vec4 tangent;
  vec3 camera_position;
  mat4 model_transform;
};

struct MaterialInputs {
  vec4 base_color;
  vec3 normal;
  vec3 emissive;
  float metallic;
  float roughness;
  float specular;
  float occlusion;
};

MaterialInputs InitMaterialInputs(vec3 normal) {
  MaterialInputs material;
  material.base_color = vec4(1.0);
  material.normal = normal;
  material.emissive = vec3(0.0);
  material.metallic = 0.0;
  material.roughness = 1.0;
  material.specular = 1.0;
  material.occlusion = 1.0;
  return material;
}

// [world]: la posición ya en el mundo. [packed]: el vértice compacto del
// terreno trae ahí la normal y el color; en lo demás, atributos propios.
VertexInputs WlVertexInputs(vec3 world, vec3 world_normal, vec2 uv, vec2 uv1,
                            vec4 packed, vec4 color, mat4 model, vec3 camera) {
  VertexInputs v;
  mat3 m = mat3(model);
  vec3 off = world - model[3].xyz;
  v.position = inverse(m) * off;
  v.normal = world_normal * m;
  v.world_position = world;
  v.world_normal = world_normal;
  if (packed.z > 1000000.0) v.normal = packed.xyz;
  v.uv = uv;
  v.uv1 = uv1;
  v.color = color;
  v.tangent = vec4(0.0);
  v.camera_position = camera;
  v.model_transform = model;
  return v;
}

// El cielo en la dirección [dir] (ya en el marco del cielo). [soft]: 0 el
// disco como es; 1 repartido (para reflejos ásperos y la neblina).
vec3 SkyRadiance(vec3 dir, float soft) {
  vec3 color = dir.y >= 0.0
      ? mix(wl_sky_horizon.rgb, wl_sky_zenith.rgb, sqrt(dir.y))
      : mix(wl_sky_horizon.rgb, wl_sky_ground.rgb, sqrt(-dir.y));
  float s = max(dot(dir, normalize(wl_sky_sun_direction.xyz)), 0.0);
  // Un lóbulo más ancho con la misma energía: cos^n junta 1/(n + 1).
  float n = mix(wl_sky_sun_direction.w, 24.0, soft);
  color += wl_sky_sun_color.rgb * pow(s, n) * ((n + 1.0) / (wl_sky_sun_direction.w + 1.0));
  color += wl_sky_sun_color.rgb * (0.15 * pow(s, 8.0));
  return color;
}

// Cuánta neblina tapa a [p] y de qué color es.
vec4 FogAt(vec3 p, vec3 camera) {
  if (wl_fog_params.w < 0.5) return vec4(0.0);
  vec3 ray = p - camera;
  float d = length(ray);
  ray /= max(d, 1e-5);
  float f = 1.0 - exp(-wl_fog_params.x * max(d - wl_fog_params.y, 0.0));
  f = min(f, wl_fog_color.w);
  vec3 color = wl_fog_color.rgb;
  if (wl_fog_params.z > 0.0) {
    color = mix(color, SkyRadiance(wl_env_transform * ray, 0.5) * wl_env_intensity,
                wl_fog_params.z);
  }
  float toward = max(dot(ray, -normalize(wl_sun_direction.xyz)), 0.0);
  color += wl_fog_sun.rgb * pow(toward, max(wl_fog_sun.w, 0.01));
  return vec4(color, f);
}

// La neblina sobre un color ya multiplicado por su alfa.
vec4 ApplyFog(vec4 color, vec3 p, vec3 camera) {
  vec4 fog = FogAt(p, camera);
  return vec4(mix(color.rgb, fog.rgb * color.a, fog.w), color.a);
}

// Lo que queda de una luz que se suma a través de la neblina.
vec3 FogOver(vec3 color, vec3 p, vec3 camera) {
  return color * (1.0 - FogAt(p, camera).w);
}

// --- La sombra de las nubes (`clouds.md` §19.4) --------------------------
// El plano que dibuja `CloudShade`: la sombra de cada nube que se ve (rojo) y la
// misma nube vista desde abajo (verde).
global uniform sampler2D wl_cloud_map : filter_linear, repeat_disable, hint_default_black;
global uniform vec4 wl_cloud_at;
global uniform vec4 wl_cloud_x;
global uniform vec4 wl_cloud_y;

vec2 WlCloudMap(vec3 p) {
  if (wl_cloud_at.w <= 0.0) return vec2(0.0);
  vec3 d = p - wl_cloud_at.xyz;
  vec2 uv = vec2(dot(d, wl_cloud_x.xyz), dot(d, wl_cloud_y.xyz)) / wl_cloud_at.w;
  vec2 rim = abs(uv);
  return textureLod(wl_cloud_map, uv * 0.5 + 0.5, 0.0).rg * (1.0 - smoothstep(0.85, 1.0, max(rim.x, rim.y)));
}
// 0 al sol, 1 a la sombra. Las cimas que asoman entre las nubes la pierden de a poco.
float WlCloudShade(vec3 p, vec3 sun, float sea) {
  float r = length(p);
  float high = dot(sun, p / r);
  float under = (1.0 - smoothstep(sea + 130.0, sea + 420.0, r)) * smoothstep(0.05, 0.3, high);
  if (under <= 0.0 || wl_cloud_at.w <= 0.0) return 0.0;
  vec3 up = normalize(wl_cloud_at.xyz);
  return WlCloudMap(p + sun * (dot(wl_cloud_at.xyz - p, up) / max(dot(sun, up), 0.05))).r * under;
}
