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
}
info;

in vec2 v_uv;
out vec4 frag_color;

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

  // Nube premultiplicada encima de la escena (igual que la mezcla alfa del
  // material de antes).
  frag_color = vec4(cloud.rgb + scene.rgb * (1.0 - cloud.a),
                    cloud.a + scene.a * (1.0 - cloud.a));
}
