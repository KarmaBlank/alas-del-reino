// Rayos de sol entre las nubes, paso 2: estirar la máscara hacia el sol
// (`clouds.md` §8.2.8). Desenfoque radial de 24 miradas desde cada píxel
// hacia el sol en pantalla, cada una un poco más débil: la luz de los
// huecos se alarga en rayos. A un cuarto de resolución.

uniform sampler2D shaft_mask;

// Igual que el `PostCameraInfo` del motor.
uniform PostCameraInfo {
  vec4 projection;
  vec4 camera_right;
  vec4 camera_up;
  vec4 camera_forward;
  vec4 camera_position;
}
cam_info;

uniform BlurInfo {
  vec4 sun_dir;  // xyz: hacia el sol
  vec4 params;   // x: largo (fracción del camino al sol), y: caída
}
bl;

in vec2 v_uv;
out vec4 frag_color;

void main() {
  // El sol en pantalla (la cuenta del rayo de cámara, al revés).
  vec3 sun = normalize(bl.sun_dir.xyz);
  float front = dot(sun, cam_info.camera_forward.xyz);
  if (front <= 0.02) {
    frag_color = vec4(0.0, 0.0, 0.0, 1.0);
    return;
  }
  vec2 ndc = vec2(
      dot(sun, cam_info.camera_right.xyz) / (front * cam_info.projection.x),
      dot(sun, cam_info.camera_up.xyz) / (front * cam_info.projection.y)) +
      vec2(cam_info.camera_right.w, cam_info.camera_up.w);
  vec2 sun_uv = vec2(ndc.x * 0.5 + 0.5, 0.5 - ndc.y * 0.5);
  // Se apagan al darle la espalda al sol o si queda muy fuera de cuadro.
  float facing = smoothstep(0.02, 0.35, front) *
      (1.0 - smoothstep(0.9, 1.8, max(abs(ndc.x), abs(ndc.y))));
  vec2 to_sun = sun_uv - v_uv;
  // El largo se acorta lejos del sol (no cruza toda la pantalla).
  float reach = bl.params.x;
  vec2 step_uv = to_sun * (reach / 24.0);
  // Desfase fijo por píxel: sin bandas, sin chisporroteo.
  float jitter = fract(52.9829189 * fract(dot(gl_FragCoord.xy,
                                             vec2(0.06711056, 0.00583715))));
  vec2 uv = v_uv + step_uv * jitter;
  float decay = bl.params.y;
  float weight = 1.0;
  float sum = 0.0;
  float norm = 0.0;
  for (int i = 0; i < 24; i++) {
    sum += texture(shaft_mask, uv).r * weight;
    norm += weight;
    weight *= decay;
    uv += step_uv;
  }
  frag_color = vec4(vec3(sum / norm * facing), 1.0);
}
