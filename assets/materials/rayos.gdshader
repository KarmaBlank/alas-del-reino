// Rayos de sol en el aire (`Rayos.cs`): cada capa mira un punto de la
// mirada y suma si ahí llega el sol.
shader_type spatial;
render_mode blend_add, depth_draw_never, depth_test_disabled, cull_disabled, fog_disabled, ambient_light_disabled, specular_disabled;

#include "motor.gdshaderinc"

uniform sampler2D fondo : hint_depth_texture, filter_nearest, repeat_disable;
uniform vec3 color;
uniform float bias;    // cuánto se junta hacia el sol
uniform float reach;   // hasta dónde
uniform float layers;
uniform vec4 splits = vec4(22.0, 47.0, 85.0, 220.0); // hasta dónde llega cada mapa de sombra
varying flat float v_layer;
varying vec3 v_glow;

void vertex() {
  POSITION = vec4(VERTEX.xy, 1.0, 1.0);
  v_layer = VERTEX.z;
}

const float WIDE = 0.9;  // fuerza del lóbulo ancho
const float GRAIN = 0.012; // lo más que suma una sola mirada, si hay de sobra
const float AIR = 30.0;   // cuánto aire hace falta para que se note (u)

// Cuánta luz manda el aire hacia quien mira (Henyey-Greenstein).
float Lobe(float c, float g) {
  return (1.0 - g * g) / (4.0 * 3.14159265 * pow(max(1.0 + g * g - 2.0 * g * c, 1e-4), 1.5));
}

void fragment() {
  vec4 p = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, texture(fondo, SCREEN_UV).r, 1.0);
  vec3 end = p.xyz / p.w;
  float len = length(end);
  vec3 ray = end / max(len, 1e-4);
  float c = dot(mat3(INV_VIEW_MATRIX) * ray, -normalize(wl_sun_direction.xyz));
  // Dos lóbulos: el resplandor junto al sol y uno ancho, que deja ver los
  // haces entre los árboles aunque el sol no esté en la pantalla.
  float phase = Lobe(c, bias) + WIDE * Lobe(c, 0.35);
  // Lo que brilla es el aire que hay en medio: delante de algo cercano casi
  // no hay. Sin esto el sol se veía a través de lo sólido.
  phase *= 1.0 - exp(-len / AIR);
  // Lejos del sol no se nota: se ahorra mirar la sombra. Y donde brilla poco
  // alcanzan menos miradas: el grano de cada una nunca pasa de GRAIN.
  float all = max(color.r, max(color.g, color.b)) * phase;
  float looks = clamp(ceil(all / GRAIN), 1.0, layers);
  if (all < 0.004 || v_layer >= looks) discard;
  v_glow = color * phase / looks;
  float noise = fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711056, 0.00583715))));
  float at = min(len, reach) * (v_layer + noise) / looks;
  // El margen de Flutter: 0,0015 del hondo de su cascada (14 radios). Bajo
  // un techo cercano el aire se ve parejo, sin rayas.
  float box = at < splits.x ? splits.x : (at < splits.y ? splits.y : (at < splits.z ? splits.z : splits.w));
  vec3 to_sun = normalize(mat3(VIEW_MATRIX) * -wl_sun_direction.xyz);
  LIGHT_VERTEX = ray * at + to_sun * (0.021 * 1.5 * box);
  ALBEDO = vec3(1.0);
  ROUGHNESS = 1.0;
  SPECULAR = 0.0;
  NORMAL = normalize(mat3(VIEW_MATRIX) * -wl_sun_direction.xyz);
  ALPHA = 1.0;
}

void light() {
  if (LIGHT_IS_DIRECTIONAL) SPECULAR_LIGHT += v_glow * ATTENUATION;
}
