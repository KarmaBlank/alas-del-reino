// Sombra de contacto: cuánto cielo tapa lo que cada punto tiene cerca
// (Jimenez y otros, 2016). Varios cortes por píxel; en cada uno se busca el
// horizonte hacia los dos lados y se integra el arco que queda libre.
uniform sampler2D input_depth;
uniform ContactInfo {
  vec4 viewport;  // ancho, alto y sus inversos
  vec4 proj;      // tangentes, cerca, lejos
  vec4 params;    // radio, fuerza, potencia, píxeles por unidad a 1 de distancia
  vec4 params2;   // cortes, pasos, —, cuánto cede el horizonte
}
info;
in vec2 v_uv;
out vec4 frag_color;

const float kPi = 3.14159265359;
const float kHalfPi = 1.57079632679;
const float kTiny = 0.0001;

float Noise(vec2 pixel) {
  return fract(52.9829189 * fract(dot(floor(pixel), vec2(0.06711056, 0.00583715))));
}

vec3 At(vec2 uv, float z) {
  return vec3(vec2(2.0 * uv.x - 1.0, 1.0 - 2.0 * uv.y) * info.proj.xy * z, z);
}
vec3 At(vec2 uv) { return At(uv, texture(input_depth, uv).r); }
vec3 AtPixel(ivec2 p) {
  ivec2 size = textureSize(input_depth, 0);
  p = clamp(p, ivec2(0), size - ivec2(1));
  return At((vec2(p) + 0.5) / vec2(size), texelFetch(input_depth, p, 0).r);
}

vec3 Normal(vec3 center) {
  ivec2 size = textureSize(input_depth, 0);
  ivec2 p = clamp(ivec2(v_uv * vec2(size)), ivec2(0), size - ivec2(1));
  vec3 c = AtPixel(p);
  vec3 l = AtPixel(p - ivec2(1, 0)), r = AtPixel(p + ivec2(1, 0));
  vec3 t = AtPixel(p - ivec2(0, 1)), b = AtPixel(p + ivec2(0, 1));
  float dl = abs(c.z - l.z), dr = abs(r.z - c.z), dt = abs(c.z - t.z), db = abs(b.z - c.z);
  float same = 0.02 * max(c.z, 0.1);
  vec3 dx = p.x == 0 ? r - c : p.x == size.x - 1 ? c - l
      : abs(dl - dr) < same ? (r - l) * 0.5 : dl < dr ? c - l : r - c;
  vec3 dy = p.y == 0 ? b - c : p.y == size.y - 1 ? c - t
      : abs(dt - db) < same ? (b - t) * 0.5 : dt < db ? c - t : b - c;
  vec3 n = normalize(cross(dx, dy));
  return dot(n, center) > 0.0 ? -n : n;
}

float Arc(float h, float gamma) {
  return 0.25 * (-cos(2.0 * h - gamma) + cos(gamma) + 2.0 * h * sin(gamma));
}

float Horizon(vec3 delta, vec3 view, float was, float inv_radius2) {
  float d2 = dot(delta, delta);
  float c = dot(delta, view) * inversesqrt(max(d2, kTiny));
  float falloff = clamp(d2 * inv_radius2 * 2.0, 0.0, 1.0);
  return c > was ? mix(c, was, falloff) : mix(was, c, info.params2.w);
}

void main() {
  vec3 origin = At(v_uv);
  if (origin.z >= info.proj.w * 0.999) { frag_color = vec4(1.0); return; }
  vec3 normal = Normal(origin);
  vec3 view = -normalize(origin);
  int slices = int(info.params2.x), steps = int(info.params2.y);
  float step_radius = info.params.w * info.params.x / origin.z / (float(steps) + 1.0);
  float turn = Noise(gl_FragCoord.xy), start = Noise(gl_FragCoord.xy + vec2(47.0, 17.0));
  float inv_radius2 = 1.0 / max(info.params.x * info.params.x, kTiny);
  float seen = 0.0;
  for (int i = 0; i < slices; i++) {
    float phi = (float(i) + turn) * kPi / float(slices);
    vec2 omega = vec2(cos(phi), sin(phi));
    vec3 direction = vec3(omega.x, -omega.y, 0.0);
    vec3 ortho = direction - dot(direction, view) * view;
    ortho *= inversesqrt(max(dot(ortho, ortho), kTiny));
    vec3 axis = cross(ortho, view);
    vec3 flat_normal = normal - axis * dot(normal, axis);
    float len = length(flat_normal);
    float gamma = sign(dot(ortho, flat_normal)) *
        acos(clamp(dot(flat_normal, view) / max(len, kTiny), 0.0, 1.0));
    float c0 = -1.0, c1 = -1.0;
    for (int j = 0; j < steps; j++) {
      vec2 off = omega * max((float(j) + start) * step_radius, float(j) + 1.0) * info.viewport.zw;
      c0 = Horizon(At(v_uv + off) - origin, view, c0, inv_radius2);
      c1 = Horizon(At(v_uv - off) - origin, view, c1, inv_radius2);
    }
    float h0 = gamma + clamp(-acos(c1) - gamma, -kHalfPi, kHalfPi);
    float h1 = gamma + clamp(acos(c0) - gamma, -kHalfPi, kHalfPi);
    seen += len * (Arc(h0, gamma) + Arc(h1, gamma));
  }
  float hidden = min(info.params.y * (1.0 - clamp(seen / float(slices), 0.0, 1.0)), 0.98);
  float ao = pow(clamp(1.0 - hidden, 0.0, 1.0), info.params.z);
  frag_color = vec4(ao, ao, ao, 1.0);
}
