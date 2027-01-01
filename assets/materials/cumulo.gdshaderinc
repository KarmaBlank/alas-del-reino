// Lo que comparten el dibujo del cúmulo y su silueta (`docs/specs/clouds.md` §18).
uniform sampler2D u_tower_map : hint_default_black, filter_linear_mipmap, repeat_disable;
// Pie (sobre el mar) y tamaño de su unidad.
uniform vec4 u_foot = vec4(0.0);
// Cuánto se alzó el pie para que la curva del planeta no lo esconda.
uniform float u_rise = 0.0;
// Forma, espejado (±1), cuánto se ve y cuánto le tapan el sol otros.
uniform vec4 u_look = vec4(0.0, 1.0, 0.0, 0.0);
uniform vec3 u_sun = vec3(0.0, 1.0, 0.0);
// El sol: su color y cuánto alumbra. El atardecer, y el día.
uniform vec4 u_light = vec4(1.0);
uniform vec2 u_hour = vec2(0.0, 1.0);
uniform vec3 u_air = vec3(0.5, 0.7, 0.9);
uniform vec3 u_zenith = vec3(0.1, 0.3, 0.8);

varying vec3 v_at;
varying vec3 v_right;
varying vec3 v_up;

void vertex() {
  vec3 foot = u_foot.xyz;
  v_up = normalize(foot);
  vec3 away = foot - CAMERA_POSITION_WORLD;
  v_right = normalize(cross(v_up, away));
  // La esquina: de lado a lado y de abajo a arriba, de 0 a 1.
  vec2 corner = UV;
  v_at = foot + v_right * ((corner.x * 2.0 - 1.0) * 1.16 * u_foot.w) + v_up * ((corner.y * 1.74 - 0.1586) * u_foot.w);
  VERTEX = v_at;
  // Detrás de todo lo que hay en el mundo, delante del cielo (la cámara llega a 4000).
  POSITION = PROJECTION_MATRIX * (VIEW_MATRIX * vec4(v_at, 1.0));
  vec4 deep = PROJECTION_MATRIX * vec4(0.0, 0.0, -3900.0, 1.0);
  POSITION.z = deep.z / deep.w * POSITION.w;
  UV = vec2((corner.x - 0.5) * u_look.y + 0.5, 1.0 - corner.y);
}

// Algo borrosa a propósito: orillas de aire, como las de las nubes de siempre.
vec4 Tower(vec2 uv) {
  float shape = floor(u_look.x + 0.5);
  vec2 cell = vec2(mod(shape, 2.0), floor(shape / 2.0));
  return texture(u_tower_map, (cell + clamp(uv, vec2(0.002), vec2(0.998))) / vec2(2.0, 3.0), 1.3);
}

float Height(vec2 uv) { return (1.0 - uv.y) * 1.74 - 0.1586; }

// Cuánto tapa: detrás del mar y de la curva del planeta no se ve.
float Cover(float a, float height, vec3 view, vec3 cam) {
  float sea = length(u_foot.xyz) - u_rise, h = length(cam);
  float horizon = -sqrt(max(1.0 - sea * sea / max(h * h, sea * sea), 0.0));
  return a * u_look.z * smoothstep(-0.14, 0.05, height) * smoothstep(horizon - 0.002, horizon + 0.012, dot(view, cam / h));
}
