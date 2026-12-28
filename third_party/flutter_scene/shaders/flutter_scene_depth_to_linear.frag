#version 460 core

// Worldloom: planar view-space depth from the scene pass's own depth buffer,
// in place of the depth prepass. With `near` on the clear side of the
// projection, window depth d maps to B / ((d - clear) + B / far), which keeps
// float precision far away (d - clear is exact).

precision highp float;

uniform highp sampler2D scene_depth;

uniform DepthToLinearInfo {
  // x: clip depth's constant term (B). y: far distance. z: clear depth.
  vec4 terms;
}
info;

in vec2 v_uv;

out vec4 frag_color;

void main() {
  float d = texture(scene_depth, v_uv).r - info.terms.z;
  float z = d == 0.0
      ? info.terms.y
      : info.terms.x / (d + info.terms.x / info.terms.y);
  frag_color = vec4(z, 0.0, 0.0, 1.0);
}
