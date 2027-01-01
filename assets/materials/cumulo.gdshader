// Un cúmulo gigante del horizonte (`docs/specs/clouds.md` §18): un cartel que
// siempre mira a la cámara. La imagen trae hacia dónde mira cada bollo, cuánto
// cielo le llega y cuánto tapa (`CloudTowers`); la luz se pone aquí.
shader_type spatial;
render_mode cull_disabled, world_vertex_coords, fog_disabled, ambient_light_disabled, unshaded, blend_premul_alpha, depth_draw_never, shadows_disabled;

#include "motor.gdshaderinc"

#include "cumulo.gdshaderinc"

void fragment() {
  vec4 m = Tower(UV);
  vec3 view = normalize(v_at - CAMERA_POSITION_WORLD);
  vec2 xy = m.rg * 2.0 - 1.0;
  vec3 n = v_right * (xy.x * u_look.y) + v_up * xy.y - normalize(view - v_up * dot(view, v_up)) * sqrt(max(1.0 - dot(xy, xy), 0.0));
  float height = Height(UV);

  // Pocas masas grandes de luz y de sombra, con el paso cálido entre las dos.
  // Con el sol a la espalda o muy alto todo quedaría blanco parejo: se lo corre a
  // un costado y se lo baja, y queda una mitad de luz y otra de sombra.
  vec3 ahead = normalize(view - v_up * dot(view, v_up));
  float across = dot(u_sun, v_right), front = dot(u_sun, ahead);
  float side = across + clamp(across * 6.0, -1.0, 1.0) * 0.55 * (1.0 - abs(across));
  vec3 sun = normalize(v_right * side + v_up * min(dot(u_sun, v_up), 0.5) + ahead * (front > 0.0 ? front : front * 0.25));
  float k = smoothstep(0.0, 1.0, (dot(n, sun) + 0.08) / 1.0);
  k *= (0.45 + 0.55 * m.b) * (1.0 - u_look.w);
  // Mirando hacia el sol, la luz cruza los bordes.
  float toward = max(dot(view, u_sun), 0.0);
  k += (1.0 - k) * pow(toward, 6.0) * 0.55 * (1.0 - m.a * 0.6) * m.b;
  float low = u_hour.x;
  vec3 shade = mix(vec3(0.20, 0.33, 0.74), vec3(0.20, 0.22, 0.56), low);
  vec3 middle = mix(vec3(0.78, 0.71, 0.86), vec3(1.12, 0.58, 0.40), low);
  vec3 bright = mix(vec3(1.42, 1.27, 0.98), vec3(1.95, 1.42, 0.68), low);
  vec3 day = k < 0.45 ? mix(shade, middle, k / 0.45) : mix(middle, bright, (k - 0.45) / 0.55);
  day *= 0.82 + 0.18 * m.b;
  // De noche, el azul del cielo y un filo de luna.
  vec3 night = u_air * (0.75 + 0.35 * m.b) + u_light.rgb * (u_light.a * k * 0.35);
  vec3 color = mix(night, day, u_hour.y);
  // El aire de por medio: la base se pierde en el horizonte.
  float far = length(v_at - CAMERA_POSITION_WORLD);
  float air = mix(0.5, 0.02, smoothstep(0.0, 0.45, height)) + 0.1 * smoothstep(2500.0, 6500.0, far);
  color = mix(color, mix(u_air, u_zenith, 0.25 * smoothstep(0.2, 1.1, height)), clamp(air, 0.0, 0.85));
  // El resplandor del sol las lava igual que a las nubes de siempre: a contraluz
  // quedaban azules y nítidas al lado de otras casi blancas.
  float glare = (0.55 * pow(toward, 5.0) + 0.3 * pow(toward, 24.0)) * u_hour.y * (1.0 - 0.6 * low);
  color = mix(color, mix(u_air, vec3(dot(u_air, vec3(0.3, 0.5, 0.2))), 0.5) * 1.15, glare);

  float a = Cover(m.a, height, view, CAMERA_POSITION_WORLD);
  ALBEDO = color * a;
  ALPHA = a;
}
