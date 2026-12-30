// Lo que ya se dibujó detrás de lo transparente: el color y la profundidad.
uniform sampler2D scene_color_texture : hint_screen_texture, filter_linear, repeat_disable;
uniform sampler2D scene_depth_texture : hint_depth_texture, filter_nearest, repeat_disable;

// Van como macro porque `Pix` es distinta en cada material.
#define WL_SCENE_FUNCTIONS \
float GetSceneDepth(inout Pix pix, vec2 off) { \
  vec2 uv = clamp(pix.screen_uv + off, vec2(0.001), vec2(0.999)); \
  float d = textureLod(scene_depth_texture, uv, 0.0).r; \
  float at = min(1.0 / max(d * pix.depth_zw.x + pix.depth_zw.y, 1e-8), 1.0e8); \
  /* Con suavizado, el borde de lo que está delante (la mano) guarda una */ \
  /* profundidad promedio que no es de nada. Al mirar corrido, si un vecino */ \
  /* está delante de la superficie, cuenta como que ese punto también. */ \
  if (off != vec2(0.0)) { \
    vec2 px = 1.0 / vec2(textureSize(scene_depth_texture, 0)); \
    vec4 n = vec4(textureLod(scene_depth_texture, uv + vec2(px.x, 0.0), 0.0).r, \
                  textureLod(scene_depth_texture, uv - vec2(px.x, 0.0), 0.0).r, \
                  textureLod(scene_depth_texture, uv + vec2(0.0, px.y), 0.0).r, \
                  textureLod(scene_depth_texture, uv - vec2(0.0, px.y), 0.0).r); \
    n = 1.0 / max(n * pix.depth_zw.x + pix.depth_zw.y, vec4(1e-8)); \
    float near = min(min(n.x, n.y), min(n.z, n.w)); \
    if (near < pix.view_depth) return near; \
  } \
  return at; \
} \
vec3 GetSceneColor(inout Pix pix, vec2 off) { \
  vec2 uv = clamp(pix.screen_uv + off, vec2(0.001), vec2(0.999)); \
  return textureLod(scene_color_texture, uv, 0.0).rgb; \
} \
vec2 ProjectWorldOffsetToScreenUv(inout Pix pix, vec3 off) { \
  /* La matriz de Godot ya trae la vertical hacia abajo, como la imagen. */ \
  vec4 a = pix.view_projection * vec4(pix.world_position, 1.0); \
  vec4 c = a + pix.view_projection * vec4(off, 0.0); \
  if (c.w <= 1e-4) return pix.screen_uv; \
  return pix.screen_uv + 0.5 * (c.xy / c.w - a.xy / a.w); \
}
