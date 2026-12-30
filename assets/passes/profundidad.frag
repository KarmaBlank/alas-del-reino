// De la profundidad de Godot (1 cerca, 0 lejos) a metros delante del ojo.
uniform sampler2D input_depth;
uniform DepthInfo {
  vec4 range;  // cerca, lejos
}
info;
in vec2 v_uv;
out vec4 frag_color;
void main() {
  float d = texture(input_depth, v_uv).r;
  float n = info.range.x, f = info.range.y;
  frag_color = vec4(n * f / (n + d * (f - n)), 0.0, 0.0, 1.0);
}
