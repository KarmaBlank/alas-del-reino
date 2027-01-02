// Rayos de sol entre las nubes, paso 1: la máscara (`clouds.md` §8.2.8).
//
// A un cuarto de resolución, cada píxel dice cuánta luz del sol deja pasar
// en su dirección: cielo abierto (lo opaco de la escena, árboles y
// montañas, la tapa) por lo que dejan pasar las nubes ya dibujadas: por eso
// los rayos salen justo de los huecos entre las que se ven.
// `sun_shafts_blur.frag` la estira hacia el sol.

uniform highp sampler2D input_depth;
// Las nubes ya dibujadas: en alfa, cuánto tapan.
uniform sampler2D cloud_color;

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

  // Lo que deja pasar la nube que se ve ahí: los rayos salen justo de sus huecos.
  float pass_light = open * (1.0 - smoothstep(0.05, 0.7, texture(cloud_color, v_uv).a));

  // Más fuerte cerca del sol (de ahí salen los rayos).
  float mu = max(dot(dir, sun), 0.0);
  float glow = pow(mu, 32.0) * 0.35 + pow(mu, 160.0) * 1.0;
  frag_color = vec4(vec3(pass_light * glow), 1.0);
}
