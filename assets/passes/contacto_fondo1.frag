// La distancia a media resolución para la sombra de contacto: de cada cuatro
// píxeles se queda con uno, salteado, para no promediar un borde.
uniform sampler2D input_depth;
uniform DepthInfo {
  vec4 range;  // cerca, lejos
}
info;
in vec2 v_uv;
out vec4 frag_color;
void main() {
  ivec2 at = ivec2(gl_FragCoord.xy);
  ivec2 from = min(at * 2 + ivec2(at.y & 1, at.x & 1), textureSize(input_depth, 0) - ivec2(1));
  float d = texelFetch(input_depth, from, 0).r;
  float n = info.range.x, f = info.range.y;
  frag_color = vec4(n * f / (n + d * (f - n)), 0.0, 0.0, 1.0);
}
