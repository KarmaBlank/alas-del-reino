// Rayos de sol entre las nubes, paso 1: la máscara (`clouds.md` §8.2.8).
//
// A un cuarto de resolución, cada píxel dice cuánta luz del sol deja pasar
// en su dirección: cielo abierto (lo opaco de la escena, árboles y
// montañas, la tapa) por lo que deja la capa de nubes en ese rayo. La capa
// se mira con `CoverageAt` (la misma cuenta barata de `CloudField` y de
// las sombras en el suelo): por eso los rayos salen justo de los huecos
// entre las nubes que se ven, sean de bollos o de rayo.
// `sun_shafts_blur.frag` la estira hacia el sol.

uniform highp sampler2D input_depth;

// Igual que el `PostCameraInfo` del motor.
uniform PostCameraInfo {
  vec4 projection;
  vec4 camera_right;
  vec4 camera_up;
  vec4 camera_forward;
  vec4 camera_position;
}
cam_info;

uniform ShaftInfo {
  vec4 shell;        // radio de abajo, de arriba, del mar, cobertura
  vec4 scales;       // x: escala de las manchas
  vec4 wind;         // xyz viento, w tiempo
  vec4 seed_offset;
  vec4 sun_dir;
}
sh;

in vec2 v_uv;
out vec4 frag_color;

// --- Ruido idéntico a CloudField (Dart) --------------------------------
highp float Hash(highp vec3 p) {
  p = fract(p * 0.1031);
  p += dot(p, p.zyx + 31.32);
  return fract((p.x + p.y) * p.z);
}

highp float Noise(highp vec3 p) {
  highp vec3 i = floor(p);
  highp vec3 f = p - i;
  f = f * f * (3.0 - 2.0 * f);
  float x00 = mix(Hash(i), Hash(i + vec3(1, 0, 0)), f.x);
  float x10 = mix(Hash(i + vec3(0, 1, 0)), Hash(i + vec3(1, 1, 0)), f.x);
  float x01 = mix(Hash(i + vec3(0, 0, 1)), Hash(i + vec3(1, 0, 1)), f.x);
  float x11 = mix(Hash(i + vec3(0, 1, 1)), Hash(i + vec3(1, 1, 1)), f.x);
  return mix(mix(x00, x10, f.y), mix(x01, x11, f.y), f.z);
}

float Fbm2(highp vec3 p) {
  return Noise(p) * 0.65 + Noise(p * 2.03 + vec3(17.1)) * 0.35;
}

float Patch(highp vec3 q) {
  float cov = sh.shell.w;
  return smoothstep(1.0 - cov, 1.0 - cov + 0.2, Fbm2(q / sh.scales.x));
}

float LayerT(float h) {
  float bottom = sh.shell.x - sh.shell.z;
  float top = sh.shell.y - sh.shell.z;
  return (h - bottom) / (top - bottom);
}

// `CloudField.coverageAt`: nube sin bolitas (la de las sombras).
float CoverageAt(highp vec3 p) {
  highp vec3 q = p + sh.wind.xyz * sh.wind.w + sh.seed_offset.xyz;
  float c = Patch(q);
  float t = LayerT(length(p) - sh.shell.z);
  return c * smoothstep(c + 0.12, c - 0.08, t);
}

highp vec2 Sphere(highp vec3 o, highp vec3 d, highp float r) {
  highp float b = dot(o, d);
  highp float ro = length(o);
  highp float c = (ro - r) * (ro + r);
  highp float disc = b * b - c;
  if (disc < 0.0) return vec2(1.0, -1.0);
  highp float s = sqrt(disc);
  return vec2(-b - s, -b + s);
}

void main() {
  highp vec3 cam = cam_info.camera_position.xyz;
  highp vec2 ndc = vec2(2.0 * v_uv.x - 1.0, 1.0 - 2.0 * v_uv.y) -
      vec2(cam_info.camera_right.w, cam_info.camera_up.w);
  highp vec3 dir = normalize(
      cam_info.camera_right.xyz * (ndc.x * cam_info.projection.x) +
      cam_info.camera_up.xyz * (ndc.y * cam_info.projection.y) +
      cam_info.camera_forward.xyz);
  vec3 sun = normalize(sh.sun_dir.xyz);

  // Solo el cielo abierto da luz: lo opaco (árboles, lomas, titanes) la
  // tapa, y así también salen rayos entre las copas. Cielo es lo que está
  // más allá de 3000–3800 u, como el sol del pase de nubes: con 600–1500
  // un titán del cielo contaba como cielo y el resplandor del sol salía
  // encima de su cuerpo (`clouds.md`, `colosales.md` §12.3).
  highp float forward = max(dot(dir, cam_info.camera_forward.xyz), 1e-3);
  highp float scene_t = texture(input_depth, v_uv).r / forward;
  float open = smoothstep(3000.0, 3800.0, scene_t);

  // Lo que deja pasar la capa de nubes en este rayo: 4 miradas en el
  // tramo dentro de la capa (los primeros 700 u).
  float occl = 0.0;
  highp float rc = length(cam);
  highp vec2 outer = Sphere(cam, dir, sh.shell.y);
  highp vec2 inner = Sphere(cam, dir, sh.shell.x);
  highp vec2 seg = vec2(1.0, -1.0);
  if (rc < sh.shell.x) {
    seg = vec2(inner.y, outer.y);
  } else if (rc <= sh.shell.y) {
    seg = vec2(0.0, (inner.x <= inner.y && inner.x > 0.0) ? inner.x : outer.y);
  } else if (outer.x <= outer.y && outer.y > 0.0) {
    seg = vec2(max(outer.x, 0.0), outer.y);
  }
  if (seg.x < seg.y && open > 0.0) {
    highp float len = min(seg.y - seg.x, 700.0);
    for (int i = 0; i < 4; i++) {
      highp float t = seg.x + len * (float(i) + 0.5) / 4.0;
      occl = max(occl, CoverageAt(cam + dir * t));
    }
  }
  float pass_light = open * (1.0 - smoothstep(0.08, 0.45, occl));

  // Más fuerte cerca del sol (de ahí salen los rayos).
  float mu = max(dot(dir, sun), 0.0);
  float glow = pow(mu, 32.0) * 0.35 + pow(mu, 160.0) * 1.0;
  frag_color = vec4(vec3(pass_light * glow), 1.0);
}
