// El color final: brillo, exposición, color, curva ACES y viñeta. Deja el
// color en lineal: Godot lo pasa a la pantalla.
uniform FinalInfo {
  vec4 base;      // exposición, brillo, contraste, saturación
  vec4 vignette;  // fuerza, radio, suavidad, —
  vec4 bloom;     // fuerza, —
  vec4 balance;   // blanco: temperatura y tinte ya hechos color
  vec4 lift;
  vec4 gamma;
  vec4 gain;
}
info;

uniform sampler2D scene_color;
uniform sampler2D bloom_color;

in vec2 v_uv;
out vec4 frag_color;

// Agranda el brillo con una curva suave: con filtro lineal se ven los cuadros.
vec3 SampleBloom(vec2 uv) {
  vec2 size = vec2(textureSize(bloom_color, 0));
  vec2 p = uv * size - 0.5;
  vec2 i = floor(p);
  vec2 f = p - i;
  vec2 f2 = f * f;
  vec2 f3 = f2 * f;
  vec2 w0 = (1.0 - 3.0 * f + 3.0 * f2 - f3) / 6.0;
  vec2 w1 = (4.0 - 6.0 * f2 + 3.0 * f3) / 6.0;
  vec2 w2 = (1.0 + 3.0 * f + 3.0 * f2 - 3.0 * f3) / 6.0;
  vec2 w3 = f3 / 6.0;
  vec2 g0 = w0 + w1;
  vec2 g1 = w2 + w3;
  vec2 c0 = (i - 0.5 + w1 / g0) / size;
  vec2 c1 = (i + 1.5 + w3 / g1) / size;
  return g0.y * (g0.x * texture(bloom_color, vec2(c0.x, c0.y)).rgb +
                 g1.x * texture(bloom_color, vec2(c1.x, c0.y)).rgb) +
         g1.y * (g0.x * texture(bloom_color, vec2(c0.x, c1.y)).rgb +
                 g1.x * texture(bloom_color, vec2(c1.x, c1.y)).rgb);
}

// ACES (ajuste de Stephen Hill).
vec3 Aces(vec3 color) {
  const mat3 to = mat3(0.59719, 0.07600, 0.02840, 0.35458, 0.90834, 0.13383,
                       0.04823, 0.01566, 0.83777);
  const mat3 back = mat3(1.60475, -0.10208, -0.00327, -0.53108, 1.10813, -0.07276,
                         -0.07367, -0.00605, 1.07602);
  vec3 v = to * (color / 0.6);
  v = (v * (v + 0.0245786) - 0.000090537) /
      (v * (0.983729 * v + 0.4329510) + 0.238081);
  return clamp(back * v, 0.0, 1.0);
}

void main() {
  vec3 color = max(texture(scene_color, v_uv).rgb, vec3(0.0));
  if (info.bloom.x > 0.0) color += SampleBloom(v_uv) * info.bloom.x;
  color *= info.base.x * info.base.y * info.balance.rgb;
  color = info.gain.rgb * (color + info.lift.rgb * (1.0 - color));
  color = pow(max(color, vec3(0.0)), 1.0 / max(info.gamma.rgb, vec3(1e-4)));
  color = max((color - 0.18) * info.base.z + 0.18, vec3(0.0));
  // Sin cortar en cero: un color muy vivo queda negativo en un canal y la
  // curva lo cuenta (es lo que da el pasto encendido a pleno sol).
  color = mix(vec3(dot(color, vec3(0.2126, 0.7152, 0.0722))), color, info.base.w);
  color = Aces(color);
  float dist = length((v_uv - 0.5) * 2.0);
  color *= 1.0 - smoothstep(info.vignette.y, info.vignette.y + info.vignette.z, dist) * info.vignette.x;
  // Para suavizar los bordes después: con la curva de pantalla (sRGB).
  if (info.vignette.w > 0.5) {
    color = mix(color * 12.92, 1.055 * pow(color, vec3(1.0 / 2.4)) - 0.055, step(0.0031308, color));
  }
  frag_color = vec4(color, 1.0);
}
