// Pega las nubes de media resolución sobre la escena (`clouds.md` §3).
//
// Cada píxel mira los 4 texeles de nube más cercanos y les da peso según
// cuánto se parece su profundidad a la suya (reescalado bilateral): así el
// borde de una montaña delante de una nube queda nítido aunque la nube se
// calculó con la mitad de los píxeles.

uniform sampler2D input_color;
uniform sampler2D input_depth;
uniform sampler2D cloud_color;

// half_size: (ancho, alto, 1/ancho, 1/alto) de la textura de nubes.
uniform CompositeInfo {
  vec4 half_size;
  vec4 sky; // x: cuánto se ven las estrellas
}
info;

in vec2 v_uv;
out vec4 frag_color;

// Pesos de una curva B cúbica: suaves y sin bordes.
vec4 Curve(float f) {
  float g = 1.0 - f;
  return vec4(g * g * g, 4.0 - 6.0 * f * f + 3.0 * f * f * f,
              4.0 - 6.0 * g * g + 3.0 * g * g * g, f * f * f) / 6.0;
}

void main() {
  vec4 scene = texture(input_color, v_uv);
  highp float d0 = texture(input_depth, v_uv).r;

  highp vec2 p = v_uv * info.half_size.xy - 0.5;
  highp vec2 base = floor(p);
  vec2 f = p - base;
  highp vec2 t = info.half_size.zw;
  highp vec2 uv00 = (base + vec2(0.5, 0.5)) * t;
  highp vec2 uv10 = (base + vec2(1.5, 0.5)) * t;
  highp vec2 uv01 = (base + vec2(0.5, 1.5)) * t;
  highp vec2 uv11 = (base + vec2(1.5, 1.5)) * t;

  // La profundidad con que se calculó cada texel de nube (el pase de nubes
  // leyó la misma textura en el centro de su texel).
  highp float inv = 1.0 / max(d0, 0.05);
  float w00 = (1.0 - f.x) * (1.0 - f.y) /
      (0.002 + abs(texture(input_depth, uv00).r - d0) * inv);
  float w10 = f.x * (1.0 - f.y) /
      (0.002 + abs(texture(input_depth, uv10).r - d0) * inv);
  float w01 = (1.0 - f.x) * f.y /
      (0.002 + abs(texture(input_depth, uv01).r - d0) * inv);
  float w11 = f.x * f.y /
      (0.002 + abs(texture(input_depth, uv11).r - d0) * inv);
  vec4 cloud = texture(cloud_color, uv00) * w00 +
      texture(cloud_color, uv10) * w10 + texture(cloud_color, uv01) * w01 +
      texture(cloud_color, uv11) * w11;
  cloud /= max(w00 + w10 + w01 + w11, 1e-6);

  // Un punto suelto no es nube: donde hay nube se mira también lo de alrededor
  // (16 texeles, con una curva suave y la misma regla de la profundidad). Las
  // estrellas, que sí son puntos, quedan como están: a su alrededor no hay nada.
  vec4 wx = Curve(f.x), wy = Curve(f.y);
  vec4 soft = vec4(0.0);
  float sum = 0.0;
  for (int j = 0; j < 4; j++) {
    for (int i = 0; i < 4; i++) {
      highp vec2 at = (base + vec2(float(i), float(j)) - 0.5) * t;
      float w = wx[i] * wy[j] / (0.002 + abs(texture(input_depth, at).r - d0) * inv);
      soft += texture(cloud_color, at) * w;
      sum += w;
    }
  }
  soft /= max(sum, 1e-6);
  cloud = mix(cloud, soft, smoothstep(0.0, mix(0.004, 0.2, clamp(info.sky.x * 4.0, 0.0, 1.0)), soft.a));

  // Nube premultiplicada encima de la escena (igual que la mezcla alfa del
  // material de antes).
  frag_color = vec4(cloud.rgb + scene.rgb * (1.0 - cloud.a),
                    cloud.a + scene.a * (1.0 - cloud.a));
}
