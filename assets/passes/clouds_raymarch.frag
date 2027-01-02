// Nubes volumétricas a media resolución (`docs/specs/clouds.md` §3).
//
// Es el MISMO rayo que `assets/materials/clouds.fmat` (que queda de
// respaldo si este pase no carga), pero como pase de pantalla: se calcula
// en una textura de la mitad de ancho y alto (la cuarta parte de los
// píxeles) y `clouds_composite.frag` la pega sobre la escena respetando
// los bordes. Si cambias la densidad o la luz aquí, cámbialas también en
// el .fmat y en `CloudField` (Dart).

uniform highp sampler2D input_depth;
// El clima alrededor (`WeatherMap`, §15): cuán cargado está, ahora y después.
uniform sampler2D weather_map;
// Los bollos de la prueba (`CloudPuffs`, §16): un cubo que se repite.
uniform sampler3D cloud_puffs;
// La forma de cada nube (`CloudShapes`, §19).
uniform sampler3D cloud_shapes;

// Igual que el `PostCameraInfo` del motor.
uniform PostCameraInfo {
  vec4 projection;
  vec4 camera_right;
  vec4 camera_up;
  vec4 camera_forward;
  vec4 camera_position;
}
cam_info;

// Los parámetros del material de antes, empaquetados (`CloudPass`).
uniform CloudInfo {
  vec4 shell;
  vec4 scales;
  vec4 wind;
  vec4 seed_offset;
  vec4 sun_dir;
  vec4 sun_color;
  vec4 sky_top;
  vec4 sky_bottom;
  vec4 moon_dir;  // w: moon_glow
  vec4 misc;      // x: time, y: alcance, z: sol bajo (sombra violeta)
  vec4 paint;
  vec4 wake_bounds;
  vec4 wake_size0;
  vec4 wake_size1;
  vec4 wake_size2;
  vec4 wake0;
  vec4 wake1;
  vec4 wake2;
  vec4 wake3;
  vec4 wake4;
  vec4 wake5;
  vec4 wake6;
  vec4 wake7;
  vec4 wake8;
  vec4 wake9;
  vec4 wake10;
  vec4 wake11;
  vec4 wake12;
  vec4 wake13;
  vec4 wake14;
  vec4 wake15;
  vec4 wake16;
  vec4 wake17;
  vec4 wake18;
  vec4 wake19;
  vec4 wake20;
  vec4 wake21;
  vec4 wake22;
  vec4 wake23;
  vec4 titan_shadow;  // xyz centro del titán del cielo, w medio ancho
  vec4 titan_axis;    // xyz adelante, w largo/ancho (0 = sin titán)
  // Capa alta (`clouds.md` §12): x/y radios de la cáscara, z altura de la
  // base más baja sobre el mar, w cobertura (0 = apagada).
  vec4 high_shell;
  // x tamaño de las manchas, y de las bolitas, z viento ×, w 1 = la nube
  // toca el suelo con borde suave y se pega a la ladera (§13), 0 = corte.
  vec4 high_misc;
  // Cielo (`lighting.md`, «Sol de verdad y estrellas»): x disco del sol
  // (0..1, lo apaga el cielo gris), y estrellas (0..1, 0 en calidad
  // Baja), z tamaño del disco (×), w libre.
  vec4 sky_fx;
  // El mapa del clima (§15): xyz centro, w medio lado (0 = no hay).
  vec4 map_at;
  vec4 map_x;    // w: cuánto se pasó de «ahora» a «después»
  vec4 map_y;    // w: base de la capa con cielo limpio (u sobre el mar)
  vec4 layer;    // x tope limpio, y tope de tormenta, z cuánto baja la base, w luz de aquí
}
cl;

// Las nubes de alrededor (`CloudKeeper`). Cabecera: cuántas, cuánto está adentro
// la cámara, atardecer y día; horizonte y luna; lo alto del cielo; el sol. Después,
// tres por nube: pie y tamaño; su ancho y su forma; lo que le falta crecer y su carga.
uniform CloudList {
  vec4 c[292];
}
li;

in vec2 v_uv;
out vec4 frag_color;

// Sombra del titán del cielo sobre las nubes (`colosales.md` §12.4): una
// elipse suave, la del cuerpo vista desde el sol, que apaga el sol y
// enfría el cielo de las nubes que quedan debajo (sombra azul, no gris).
// cl.titan_axis.w = 0: no hay titán cerca.
float TitanShade(highp vec3 p, vec3 sun) {
  if (cl.titan_axis.w <= 0.0) return 0.0;
  highp vec3 v = p - cl.titan_shadow.xyz;
  float along = dot(v, sun);
  if (along > -2.0) return 0.0;
  highp vec3 lat = v - sun * along;
  vec3 f = cl.titan_axis.xyz - sun * dot(cl.titan_axis.xyz, sun);
  if (dot(f, f) < 1e-6) return 0.0;
  f = normalize(f);
  vec3 side = cross(sun, f);
  float x = dot(lat, f) / (cl.titan_shadow.w * cl.titan_axis.w);
  float y = dot(lat, side) / cl.titan_shadow.w;
  float r = length(vec2(x, y));
  // Penumbra que se abre con la distancia bajo el titán.
  float soft = 0.18 + min(-along * 0.0012, 0.35);
  return (1.0 - smoothstep(1.0 - soft, 1.0 + soft, r)) *
      smoothstep(2.0, 25.0, -along);
}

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

// --- El clima de cada lugar (§15; igual que `WeatherField.FromIntensity` y
// `CloudWeather`) -------------------------------------------------------
highp vec3 Drift(highp vec3 p);
// El ruido de siempre ya calculado (`CloudPuffs`): se repite cada 32 celdas.
float SoftNoise(highp vec3 p) { return textureLod(cloud_puffs, p / 32.0, 0.0).g; }
float Charge(highp vec3 p) {
  if (cl.map_at.w <= 0.0) return 0.0;
  highp vec3 d = normalize(p) * length(cl.map_at.xyz) - cl.map_at.xyz;
  vec2 uv = vec2(dot(d, cl.map_x.xyz), dot(d, cl.map_y.xyz)) / cl.map_at.w * 0.5 + 0.5;
  vec2 w = textureLod(weather_map, uv, 0.0).rg;
  float i = mix(w.x, w.y, cl.map_x.w);
  // El mapa es liso: el contorno de la tormenta se rompe en torres y
  // entrantes de unas 300 u que viajan con ella.
  if (i > 0.3) {
    highp vec3 q = Drift(p);
    float lumps = SoftNoise(q / 310.0) * 0.65 + SoftNoise(q / 130.0 + vec3(4.7)) * 0.35;
    i = clamp(i + (lumps - 0.5) * 0.55 * smoothstep(0.3, 0.6, i), 0.0, 1.0);
  }
  return i;
}
float StormOf(float i) { return smoothstep(0.70, 0.90, i); }
float RainOf(float i) { return smoothstep(0.42, 0.77, i); }
// Un relámpago dentro de la nube: cada bulto de 600 u de una tormenta
// destella a su hora (función del lugar y del reloj: igual para todos).
float Flash(highp vec3 q, float storm) {
  if (storm < 0.25) return 0.0;
  highp vec3 cell = floor(q / 600.0);
  float h = Hash(cell);
  highp float beat = cl.misc.x * 0.45 + h * 37.0;
  if (Hash(cell + vec3(floor(beat) * 0.731, 3.1, 7.7)) > 0.3) return 0.0;
  float f = fract(beat) / 0.45;
  float on = exp(-f * 14.0) + 0.7 * step(0.22, f) * exp(-(f - 0.22) * 11.0);
  vec3 c = fract(q / 600.0) - 0.5;
  return on * exp(-dot(c, c) * 9.0) * storm;
}

highp vec3 Drift(highp vec3 p) {
  return p + cl.wind.xyz * cl.misc.x +
         cl.seed_offset.xyz;
}

float Puff(highp vec3 p) { return textureLod(cloud_puffs, p / 16.0, 0.0).r; }
// Cuánta nube hay en ese rincón: 0 hueco, 1 lleno.
float Solid(highp vec3 q, float t) {
  float n = 0.62 * SoftNoise(q / 24.0 + vec3(5.3)) + 0.26 * SoftNoise(q / 9.0 + vec3(1.9));
  n += 0.12 * (t < 30.0 ? SoftNoise(q / 2.8 + vec3(7.1)) : 0.5);
  return smoothstep(0.40, 0.62, n);
}
// Borde suave donde la nube toca algo sólido (`clouds.md` §13): se
// desvanece en los últimos metros antes del suelo en vez de cortarse.
float Contact(highp float scene_t, highp float t) {
  if (cl.high_misc.w < 0.5 || scene_t > 3700.0) return 1.0;
  float w = clamp(0.03 * t + 3.0, 3.0, 30.0);
  return smoothstep(0.0, w, scene_t - t);
}

// Dónde entra y sale un rayo de una esfera centrada en el planeta.
// Devuelve (cerca, lejos); x > y si no la toca.
highp vec2 Sphere(highp vec3 o, highp vec3 d, highp float r) {
  highp float b = dot(o, d);
  highp float ro = length(o);
  highp float c = (ro - r) * (ro + r); // |o|² − r², sin perder precisión
  highp float disc = b * b - c;
  if (disc < 0.0) return vec2(1.0, -1.0);
  highp float s = sqrt(disc);
  return vec2(-b - s, -b + s);
}

// --- Las nubes (`clouds.md` §19) ----------------------------------------
// Cada una es un cuerpo con volumen puesto en el planeta (`SkyClouds`), con la
// forma ya calculada (`CloudShapes`): en cada punto, a cuánto está la orilla y
// hacia dónde mira el bollo. El rayo salta esa distancia, así que el aire limpio
// no cuesta y cada píxel halla la orilla exacta: sin granos.
const float kLow = -0.08, kTall = 1.5, kShapes = 4.0;
const int kNear = 8;
int g_n = 0;
int g_id[kNear];
highp float g_a[kNear], g_b[kNear];

// Las que toca el rayo, de la primera a la última.
void Gather(highp vec3 cam, highp vec3 dir, highp float reach) {
  int count = int(li.c[0].x + 0.5);
  for (int i = 0; i < count; i++) {
    highp vec4 at = li.c[4 + i * 3];
    highp vec3 up = normalize(at.xyz);
    highp vec3 o = cam - at.xyz;
    // Por fuera de su esfera no hay nada que mirar.
    highp vec3 m = o - up * (0.6 * at.w);
    highp float b = dot(m, dir), c = dot(m, m) - 2.4 * at.w * at.w;
    if (c > 0.0 && (b > 0.0 || b * b < c)) continue;
    vec4 side = li.c[5 + i * 3];
    highp vec3 z = cross(side.xyz, up);
    highp vec3 lo = vec3(dot(o, side.xyz), dot(o, up), dot(o, z)) / at.w;
    highp vec3 ld = vec3(dot(dir, side.xyz), dot(dir, up), dot(dir, z)) / at.w;
    ld = mix(ld, vec3(1e-9), lessThan(abs(ld), vec3(1e-9)));
    highp vec3 p = (vec3(-1.0, kLow, -1.0) - lo) / ld, q = (vec3(1.0, kLow + kTall, 1.0) - lo) / ld;
    highp vec3 n = min(p, q), f = max(p, q);
    highp float t0 = max(max(n.x, max(n.y, n.z)), 0.0), t1 = min(min(f.x, min(f.y, f.z)), reach);
    if (t0 >= t1) continue;
    int k = min(g_n, kNear - 1);
    if (g_n == kNear && t0 > g_a[k]) continue;
    for (; k > 0 && g_a[k - 1] > t0; k--) { g_a[k] = g_a[k - 1]; g_b[k] = g_b[k - 1]; g_id[k] = g_id[k - 1]; }
    g_a[k] = t0; g_b[k] = t1; g_id[k] = i;
    g_n = min(g_n + 1, kNear);
  }
}

highp vec3 ToCloud(int i, highp vec3 p) {
  highp vec4 at = li.c[4 + i * 3];
  highp vec3 up = normalize(at.xyz), o = p - at.xyz;
  vec3 side = li.c[5 + i * 3].xyz;
  return vec3(dot(o, side), dot(o, up), dot(o, cross(side, up))) / at.w;
}
// La forma en un punto de la nube: hacia dónde mira y a cuánto está la orilla.
vec4 ShapeAt(int i, highp vec3 q) {
  highp vec3 u = vec3(q.x * 0.5 + 0.5, (q.y - kLow) / kTall, q.z * 0.5 + 0.5);
  u.z = clamp(u.z, 0.5 / 112.0, 1.0 - 0.5 / 112.0);
  vec4 s = textureLod(cloud_shapes, vec3(u.xy, (u.z + li.c[5 + i * 3].w) / kShapes), 0.0);
  // Nunca llega a la pared de su caja: los bollos que la pasaban salían cortados.
  highp float wall = min(1.0 - max(abs(q.x), abs(q.z)), kLow + kTall - q.y);
  s.w = max(s.w, 0.1 - wall) + li.c[6 + i * 3].x;
  return s;
}

// Los bollos y bollitos que cubren las masas: proporcionados a la nube, así de lejos
// y de cerca es la misma. Cada tamaño, girado: si no, quedaban en filas.
const mat3 kTurnA = mat3(0.36, -0.8, 0.48, 0.48, 0.6, 0.64, -0.8, 0.0, 0.6);
const mat3 kTurnB = mat3(0.0, 0.8, 0.6, 0.6, -0.48, 0.64, 0.8, 0.36, -0.48);
float Bumps(highp vec3 q) {
  return ((Puff(kTurnA * q / 0.21 + vec3(3.7)) - 0.4) * 0.046 +
          (Puff(kTurnB * q / 0.088 + vec3(9.1)) - 0.4) * 0.018) * mix(0.7, 1.0, smoothstep(0.0, 0.25, float(q.y)));
}
// De cerca, además, los bollos de tamaño fijo: una masa de 800 u quedaba lisa.
float Relief(highp vec3 q, float size, float near) {
  float b = Bumps(q);
  if (near > 0.01) b += near * ((Puff(kTurnA * q * size / 58.0 + vec3(1.3)) - 0.4) * 11.0 + (Puff(kTurnB * q * size / 24.0 + vec3(6.1)) - 0.4) * 4.0) / size;
  return b;
}

// La luz: pocas masas grandes de luz y de sombra, con el paso cálido entre las dos.
vec3 BunLit(int i, highp vec3 q, vec4 s, vec3 view, highp float t, vec3 sun, float titan) {
  highp vec3 up = normalize(li.c[4 + i * 3].xyz);
  vec3 side = li.c[5 + i * 3].xyz, z = cross(side, up);
  float load = li.c[6 + i * 3].y;
  float sky = clamp(length(s.xyz), 0.0, 1.0);
  vec3 n = s.xyz / max(sky, 1e-3);
  float size = li.c[4 + i * 3].w, near = 1.0 - smoothstep(350.0, 1100.0, t);
  float e = mix(0.012, 5.0 / max(size, 420.0), near);
  float b0 = Relief(q, size, near);
  vec3 tilt = vec3(Relief(q + vec3(e, 0.0, 0.0), size, near), Relief(q + vec3(0.0, e, 0.0), size, near), Relief(q + vec3(0.0, 0.0, e), size, near)) - b0;
  float flank = smoothstep(-0.02, 0.3, float(q.y));
  n = normalize(n - tilt * (mix(0.8, 1.1, flank) / e));
  sky = clamp(sky * (0.72 + 0.36 * smoothstep(-0.012, 0.016, b0)), 0.0, 1.0);
  // También la sombra tiene relieve: lo que mira abajo y los pliegues, más hondos.
  float fold = 0.16 * (n.y + 0.35) + 0.1 * mix(0.4, 1.0, flank) * (2.0 * smoothstep(-0.012, 0.02, b0) - 1.0);
  n = side * n.x + up * n.y + z * n.z;
  float dusk = li.c[0].z, daylight = li.c[0].w;
  // Con el sol muy alto todo quedaría blanco parejo: se lo baja y se lo corre a un
  // costado, y queda una mitad de luz y otra de sombra.
  vec3 flat_ = sun - up * dot(sun, up) + cl.wind.xyz * 0.08;
  vec3 light = normalize(normalize(flat_ - up * dot(flat_, up)) * max(length(flat_), 0.75) + up * clamp(dot(sun, up), 0.12, 0.6));
  float k = smoothstep(0.0, 1.0, dot(n, light) * 0.92 + 0.12);
  // Lo que tapa el resto de la nube, un poco y bastante más allá.
  vec3 ll = vec3(dot(light, side), dot(light, up), dot(light, z));
  float open = smoothstep(-0.05, 0.05, ShapeAt(i, q + ll * 0.07).w) * 0.5 + smoothstep(-0.09, 0.06, ShapeAt(i, q + ll * 0.2).w) * 0.5;
  k *= mix(0.42, 1.0, open) * (0.45 + 0.55 * sky) * (1.0 - 0.72 * titan);
  // Mirando hacia el sol, la luz cruza las orillas.
  float toward = max(dot(view, sun), 0.0);
  k += (1.0 - k) * pow(toward, 3.0) * 0.55 * sky * open;
  vec3 shade = mix(mix(vec3(0.50, 0.60, 0.86), vec3(0.36, 0.50, 0.88), flank), mix(vec3(0.34, 0.31, 0.54), vec3(0.20, 0.22, 0.56), flank), dusk);
  vec3 middle = mix(vec3(0.78, 0.71, 0.86), vec3(1.12, 0.58, 0.40), dusk);
  vec3 bright = mix(vec3(1.42, 1.27, 0.98), vec3(1.95, 1.42, 0.68), dusk);
  vec3 day = k < 0.45 ? mix(shade, middle, k / 0.45) : mix(middle, bright, (k - 0.45) / 0.55);
  day *= 0.82 + 0.18 * sky;
  // De noche, el azul del cielo y un filo de luna.
  vec3 air = li.c[1].xyz;
  vec3 night = air * (0.75 + 0.35 * sky) + li.c[3].xyz * (li.c[1].w * k * 0.35);
  vec3 color = mix(night, day, daylight) * (1.0 + (1.0 - k) * fold);
  // Cargada de lluvia: gris, y la panza más que la cima, donde todavía da el sol.
  float heavy = smoothstep(0.35, 0.85, load), belly = 1.0 - smoothstep(0.05, 0.9, float(q.y));
  vec3 grey = dot(color, vec3(0.3, 0.5, 0.2)) * vec3(0.78, 0.86, 1.0);
  color = mix(color, grey, 0.6 * heavy) * (1.0 - heavy * mix(0.25, 0.62, belly));
  // El aire de por medio: lo lejano se va al color del horizonte, la panza primero.
  float away = smoothstep(500.0, 4200.0, t);
  float veil = away * (mix(0.62, 0.3, smoothstep(0.0, 0.5, float(q.y))));
  color = mix(color, mix(air, li.c[2].xyz, 0.25 * smoothstep(0.2, 1.1, float(q.y))) * (1.0 - 0.3 * heavy), veil);
  float glare = (0.4 * pow(toward, 5.0) + 0.3 * pow(toward, 24.0)) * daylight * (1.0 - 0.6 * dusk) * (1.0 - heavy) * (0.35 + 0.65 * away);
  return mix(color, mix(air, vec3(dot(air, vec3(0.3, 0.5, 0.2))), 0.5) * 1.15, glare);
}

vec4 MarchBuns(highp vec3 cam, highp vec3 dir, highp float scene_t, highp float reach, vec3 sun) {
  Gather(cam, dir, reach);
  if (g_n == 0) return vec4(0.0, 0.0, 0.0, 1.0);
  // Cuánto está adentro la cámara: ahí no es una masa pareja, hay huecos (§16.11).
  float g_in = li.c[0].y;
  vec3 color = vec3(0.0);
  float transmit = 1.0;
  highp float t = g_a[0];
  for (int step_ = 0; step_ < 128; step_++) {
    highp vec3 p = cam + dir * t;
    // `gap`: lo que falta para entrar a la caja de la próxima.
    highp float best = 1e9, gap = 1e9;
    int who = -1;
    vec4 mine = vec4(0.0);
    highp vec3 mq = vec3(0.0);
    for (int j = 0; j < g_n; j++) {
      if (t >= g_b[j]) continue;
      if (t < g_a[j]) { gap = min(gap, g_a[j] - t + 0.05); continue; }
      highp vec3 q = ToCloud(g_id[j], p);
      vec4 s = ShapeAt(g_id[j], q);
      if (s.w < 0.06) s.w -= Bumps(q);
      highp float d = s.w * li.c[4 + g_id[j] * 3].w;
      if (d < best) { best = d; who = g_id[j]; mine = s; mq = q; }
    }
    if (who < 0 && gap > 1e8) break;
    float size = who < 0 ? 300.0 : li.c[4 + who * 3].w;
    // La orilla es de aire: más ancha en las grandes, y nunca más fina que un píxel.
    float soft = clamp(0.011 * size, 2.0, 8.0) + 0.0022 * t;
    // La que se forma o se deshace es vapor: encogida nomás, se partía en bolitas.
    float grown = who < 0 ? 1.0 : li.c[6 + who * 3].z;
    soft *= 1.0 + 5.0 * (1.0 - grown);
    float close = 1.0 - smoothstep(250.0, 900.0, t);
    if (who >= 0 && close > 0.01 && best < soft + 9.0) {
      // De cerca asoman bollitos más chicos y la orilla se deshace en hebras.
      highp vec3 w = mq * size;
      float small = Puff(w / 21.0 + vec3(3.7)) - 0.4;
      float tiny = t < 400.0 ? Puff(w / 7.5 + vec3(9.1)) - 0.4 : 0.0;
      float wisp = SoftNoise(w / 9.0 + cl.wind.xyz * (cl.misc.x * 0.02)) - 0.5;
      best -= close * (small * 6.5 + tiny * 2.0 * (1.0 - smoothstep(150.0, 400.0, t)) + wisp * soft * 0.9);
    }
    if (who < 0 || best > soft) {
      t += min(who < 0 ? gap : max((best - soft * 0.9) * 0.86, 0.3 + 0.0012 * t), gap);
      if (t >= reach) break;
      continue;
    }
    float dens = smoothstep(soft, -soft, best);
    float inner = g_in * (1.0 - smoothstep(70.0, 160.0, t));
    highp float pace = mix(soft * 0.5, clamp(0.03 * t + 1.2, 1.2, 9.0), inner);
    pace = min(pace, reach - t);
    float thick = dens * 1.5 * pace / (soft * 0.5);
    if (inner > 0.0) thick = mix(thick, dens * pace * 0.35 * (0.025 + 0.27 * Solid(mq * size, t)), inner);
    thick *= Contact(scene_t, t) * grown * grown * grown;
    float a = 1.0 - exp(-thick);
    if (a > 0.002) {
      vec3 lit = BunLit(who, mq, mine, dir, t, sun, TitanShade(p, sun));
      float load = li.c[6 + who * 3].y;
      if (load > 0.7) lit += vec3(0.75, 0.85, 1.0) * (2.2 * Flash(Drift(p), StormOf(load)));
      color += transmit * a * lit;
      transmit *= 1.0 - a;
      if (transmit < 0.03) { color /= 1.0 - transmit; transmit = 0.0; break; }
    }
    t += pace;
    if (t >= reach - 0.01) break;
  }
  return vec4(color, transmit);
}

void main() {
  highp vec3 cam = cam_info.camera_position.xyz;
  // El rayo de este píxel (perspectiva; v crece hacia abajo).
  highp vec2 ndc = vec2(2.0 * v_uv.x - 1.0, 1.0 - 2.0 * v_uv.y) -
      vec2(cam_info.camera_right.w, cam_info.camera_up.w);
  highp vec3 dir = normalize(
      cam_info.camera_right.xyz * (ndc.x * cam_info.projection.x) +
      cam_info.camera_up.xyz * (ndc.y * cam_info.projection.y) +
      cam_info.camera_forward.xyz);
  vec3 sun = normalize(cl.sun_dir.xyz);
  vec3 up = normalize(cam);
  float sun_up = smoothstep(-0.05, 0.25, dot(sun, up));

  // Hasta lo primero opaco (la escena guarda la profundidad plana).
  highp float forward = max(dot(dir, cam_info.camera_forward.xyz), 1e-3);
  highp float scene_t = texture(input_depth, v_uv).r / forward;

  // El mar no guarda profundidad para este pase: sin esto, mirando al
  // agua se verían nubes del otro lado del planeta.
  highp vec2 sea = Sphere(cam, dir, cl.shell.z);
  // Desfase por píxel con un patrón parejo y fijo (ruido de gradiente
  // intercalado): quita las bandas sin el chisporroteo del azar.
  float jitter = fract(52.9829189 * fract(dot(gl_FragCoord.xy,
                                             vec2(0.06711056, 0.00583715))));
  highp float sea_t = (sea.x <= sea.y && sea.x > 0.0) ? sea.x : 1e9;

  // Lo que está más allá de lo que alcanza la cámara es cielo: la nube sigue.
  highp float solid = scene_t > 3800.0 ? 1e9 : scene_t;
  vec4 buns = MarchBuns(cam, dir, solid, min(solid, sea_t), sun);
  vec3 color = buns.rgb;
  float cloud_a = 1.0 - buns.w;
  // La cortina de lluvia bajo la tormenta lejana (§15): de la base al suelo,
  // en franjas que el viento inclina. Cerca no: ahí ya llueve de verdad.
  if (cl.misc.y > 1201.0) {
    highp vec2 under = Sphere(cam, dir, cl.shell.z + cl.map_y.w);
    highp float from = max(under.x, 260.0);
    highp float to = min(min(under.y, cl.misc.y), min(scene_t, sea_t));
    if (under.x <= under.y && from < to) {
      const int kRain = 14;
      highp float slice = (to - from) / float(kRain);
      float thick = 0.0;
      for (int i = 0; i < kRain; i++) {
        highp float t = from + slice * (float(i) + jitter);
        highp vec3 p = cam + dir * t;
        float rain = RainOf(Charge(p));
        if (rain <= 0.0) continue;
        float h = length(p) - cl.shell.z;
        // Franjas: el ruido no cambia con la altura, solo se corre con ella.
        highp vec3 g = Drift(normalize(p) * cl.shell.z + cl.wind.xyz * (h * 0.12));
        float bands = 0.35 + 1.3 * smoothstep(0.3, 0.75, SoftNoise(g / 70.0));
        thick += rain * bands * smoothstep(260.0, 700.0, t) *
            (1.0 - smoothstep(2600.0, 3600.0, t)) * slice;
      }
      float veil = 1.0 - exp(-thick * 0.0013);
      vec3 grey = cl.sky_bottom.xyz * vec3(0.50, 0.58, 0.68);
      color = color * (1.0 - veil) + grey * veil;
      cloud_a = 1.0 - (1.0 - cloud_a) * (1.0 - veil);
    }
  }
  // La sombra de las nubes en el suelo la pone cada material (terreno,
  // pasto, árboles): aquí dependía de la cámara (`lighting.md`).
  float alpha = cloud_a;

  // Lo que se ve del cielo: nada opaco antes del lejano de la cámara (ni
  // montañas ni titanes), ni el mar ni el planeta delante.
  bool open_sky = scene_t > 3800.0 && !(sea.x <= sea.y && sea.x > 0.0);
  if (open_sky) {
    highp vec2 ground = Sphere(cam, dir, cl.shell.z - 150.0);
    open_sky = !(ground.x <= ground.y && ground.x > 0.0);
  }
  float through_sky = 1.0 - cloud_a;
  // Estrellas (`lighting.md`): puntitos fijos en el cielo, de noche y
  // detrás de las nubes; titilan a su ritmo fijo (la amplitud, no la
  // frecuencia). Se apagan hacia el horizonte.
  float night_sky = cl.moon_dir.w * cl.sky_fx.y;
  if (night_sky > 0.001 && open_sky && through_sky > 0.02) {
    highp vec3 sp = dir * 150.0;
    highp vec3 cell = floor(sp);
    float h = Hash(cell);
    if (h > 0.93) {
      vec3 off = vec3(Hash(cell + 17.1), Hash(cell + 31.7),
                      Hash(cell + 47.3)) * 0.5 + 0.25;
      float d = length(vec3(fract(sp)) - off);
      float bright = (h - 0.93) / 0.07;
      float twinkle = 0.75 + 0.25 * sin(cl.misc.x * (1.3 + 2.0 * h) +
                                        h * 91.0);
      float star = (1.0 - smoothstep(0.05, 0.22 + 0.12 * bright, d)) *
          (0.35 + 1.4 * bright * bright) * twinkle;
      float lift = smoothstep(0.02, 0.25, dot(dir, up));
      vec3 tint = mix(vec3(0.75, 0.85, 1.0), vec3(1.0, 0.92, 0.8),
                      Hash(cell + 5.3));
      float sa = clamp(star * lift * night_sky, 0.0, 1.0);
      color += through_sky * sa * tint * 1.6;
      alpha += through_sky * sa * (1.0 - alpha);
    }
  }

  // El sol (`lighting.md`): un disco chico y nítido de borde suave, con un
  // halo cálido; al bajar, más grande y naranja. Detrás de nubes,
  // montañas y titanes. El resplandor ancho lo pone el cielo del motor y
  // el brillo, el bloom.
  float sun_on = cl.sky_fx.x;
  float sun_h = dot(sun, up);
  if (sun_on > 0.001 && open_sky && sun_h > -0.06) {
    float ang = sqrt(max(2.0 * (1.0 - dot(dir, sun)), 0.0));
    float low = 1.0 - smoothstep(0.0, 0.3, sun_h);
    float r = mix(0.0105, 0.017, low) * cl.sky_fx.z;
    if (ang < r * 12.0) {
      float disk = (1.0 - smoothstep(r * 0.82, r, ang));
      float halo = exp(-ang / r * 1.4) * 0.35 + exp(-ang / r * 0.35) * 0.06;
      vec3 face = mix(vec3(1.0, 0.96, 0.86) * 3.2,
                      vec3(1.0, 0.5, 0.18) * 2.6, low * low);
      vec3 halo_col = mix(vec3(1.0, 0.85, 0.6), vec3(1.0, 0.45, 0.2), low);
      // Bajo el horizonte lo corta `ground`; esto es el fundido de la noche.
      float set = smoothstep(-0.06, 0.0, sun_h);
      float sa = max(disk, halo) * sun_on * set;
      // Se suma sin tapar: los rayos entre nubes leen de aquí cuánto tapa la nube.
      color += through_sky * sa * mix(halo_col, face, disk);
    }
  }

  // La luna, detrás de las nubes: solo donde se ve el cielo.
  float glow = cl.moon_dir.w;
  if (glow > 0.001 && open_sky) {
    {
      vec3 md = normalize(cl.moon_dir.xyz);
      // Ángulo (radianes) entre el rayo y el centro de la luna.
      float ang = sqrt(max(2.0 * (1.0 - dot(dir, md)), 0.0));
      // Chica y con un halo grande y suave (`lighting.md`, «Noche como
      // BotW»; antes 0,038 rad con el halo apretado).
      const float kMoonR = 0.026; // ~1,5°
      float disk = (1.0 - smoothstep(kMoonR * 0.88, kMoonR, ang));
      float halo = exp(-ang * 9.0) * 0.3 + exp(-ang * 2.5) * 0.09;
      vec3 face = vec3(0.0);
      if (disk > 0.0) {
        vec3 ax = normalize(cross(md, abs(md.y) < 0.9 ? vec3(0.0, 1.0, 0.0)
                                                      : vec3(1.0, 0.0, 0.0)));
        vec3 ay = cross(md, ax);
        vec2 uv = vec2(dot(dir, ax), dot(dir, ay)) / kMoonR;
        // Mares suaves y el borde algo más oscuro (se ve redonda).
        float m = Noise(vec3(uv * 2.3, 3.7)) * 0.6 +
            Noise(vec3(uv * 4.9, 9.1)) * 0.4;
        float maria = smoothstep(0.45, 0.72, m);
        float limb = sqrt(max(1.0 - dot(uv, uv), 0.0));
        face = vec3(1.0, 0.97, 0.9) * (0.78 + 0.22 * limb) *
            (1.0 - 0.2 * maria) * 2.2;
      }
      vec3 halo_col = vec3(0.5, 0.8, 0.88) * 1.3;
      float moon_a = max(disk, halo) * glow;
      vec3 moon_col = mix(halo_col, face, disk);
      // Lo que dejan pasar las nubes.
      color += through_sky * moon_a * moon_col;
      alpha += through_sky * moon_a * (1.0 - alpha);
    }
  }
  // Premultiplicado: el pase que las pega hace la mezcla alfa.
  frag_color = vec4(color, alpha);
}
