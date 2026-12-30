// Suaviza la sombra de contacto a lo largo de un eje, sin cruzar bordes.
uniform sampler2D ao;
uniform sampler2D input_depth;
uniform BlurInfo {
  vec4 texel;  // tamaño de un píxel, cuánto salto de fondo aguanta, última vuelta
  vec4 axis;
}
info;
in vec2 v_uv;
out vec4 frag_color;
const float kWeight[5] = float[](0.153170, 0.144893, 0.122649, 0.092902, 0.062970);
void main() {
  float center = texture(input_depth, v_uv).r;
  float scale = info.texel.z;
  vec2 gradient = vec2(dFdx(center), dFdy(center));
  float sum = 0.0, weights = 0.0;
  for (int i = -4; i <= 4; i++) {
    vec2 off = info.axis.xy * float(i);
    vec2 uv = v_uv + off * info.texel.xy;
    float slope = clamp(dot(gradient, off), -scale, scale);
    float w = kWeight[abs(i)] * exp(-abs(texture(input_depth, uv).r - center - slope) / scale);
    sum += texture(ao, uv).r * w;
    weights += w;
  }
  float r = sum / max(weights, 0.0001);
  if (info.texel.w > 0.5)
    r += (fract(52.9829189 * fract(dot(floor(gl_FragCoord.xy), vec2(0.06711056, 0.00583715)))) - 0.5) / 255.0;
  frag_color = vec4(vec3(clamp(r, 0.0, 1.0)), 1.0);
}
