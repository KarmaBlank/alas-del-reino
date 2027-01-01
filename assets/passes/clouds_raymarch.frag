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

float Fbm2(highp vec3 p) {
  return Noise(p) * 0.65 + Noise(p * 2.03 + vec3(17.1)) * 0.35;
}

// smoothstep(from, from + wide, Fbm2(p)), sin calcular la segunda octava cuando
// la primera ya decide: pasa en casi la mitad del cielo.
float Ramp(float from, float wide, highp vec3 p) {
  float n = Noise(p) * 0.65;
  if (n + 0.35 <= from) return 0.0;
  if (n >= from + wide) return 1.0;
  return smoothstep(from, from + wide, n + Noise(p * 2.03 + vec3(17.1)) * 0.35);
}

float Fbm3(highp vec3 p) {
  return Noise(p) * 0.55 + Noise(p * 2.07 + vec3(5.3)) * 0.3 +
         Noise(p * 4.11 + vec3(11.7)) * 0.15;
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
// Todo el cuerpo de la torre, también su orilla: es lo que se ve de lejos.
float TowerOf(float i) { return smoothstep(0.50, 0.68, i); }
float StormOf(float i) { return smoothstep(0.70, 0.90, i); }
// En plena tormenta se cierra del todo: una sola masa, sin claros.
float CoverOf(float i) {
  // Bajo cero: el cielo se abre alrededor de una montaña grande (`MountainSky`).
  return 0.45 + 0.41 * smoothstep(0.1, 0.9, i) + 0.2 * TowerOf(i) + 0.36 * min(i, 0.0);
}
float RainOf(float i) { return smoothstep(0.42, 0.77, i); }
float LightOf(float i) {
  return 1.0 - 0.55 * StormOf(i) - 0.15 * smoothstep(0.16, 0.88, i);
}
// La panza de la tormenta es más oscura que su cima, donde todavía da el sol.
float Belly(float i, float hf) {
  return mix(1.0, mix(0.48, 0.95, smoothstep(0.1, 0.95, hf)), TowerOf(i));
}
// Base y tope de la capa ahí (u sobre el mar).
vec2 LayerOf(float i) {
  if (cl.map_at.w <= 0.0) return cl.shell.xy - cl.shell.z;
  return vec2(cl.map_y.w - cl.layer.z * smoothstep(0.35, 1.0, i),
              mix(cl.layer.x, cl.layer.y, smoothstep(0.6, 0.95, i)));
}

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

// Qué tan adentro de una mancha de nubes está q (0 orilla, 1 centro).
float Patch(highp vec3 q, float cov) {
  // En plena tormenta está casi todo lleno: alcanza con el ruido ya calculado.
  if (cov >= 1.0) {
    highp vec3 s = q / cl.scales.x;
    return smoothstep(1.0 - cov, 1.2 - cov, SoftNoise(s) * 0.65 + SoftNoise(s * 2.03 + vec3(17.1)) * 0.35);
  }
  return Ramp(1.0 - cov, 0.2, q / cl.scales.x);
}

float LayerT(float h, vec2 layer) {
  return (h - layer.x) / (layer.y - layer.x);
}

// Un cúmulo: domo más alto en el centro de la mancha, con base y cima
// abultadas por las bolitas.
// lod (0 cerca, 1 lejos) suaviza las orillas: de lejos los pasos son
// largos y con orillas filosas cada píxel "atinaba" o no (pixelado).
float Cumulus(float c, float t, float shape, float lod) {
  // La cima no llega al tope de la capa (si no, se ve cortada plana).
  float top_edge = c * 0.82 - t + (shape - 0.5) * 0.5;
  float base_edge = t - 0.06 - (1.0 - c) * 0.4 - (0.5 - shape) * 0.3;
  // Huecos adentro: un racimo de nubecitas, no un bloque.
  float gaps = smoothstep(0.42 - 0.12 * lod, 0.54 + 0.06 * lod, shape);
  return clamp(min(top_edge, base_edge) * mix(6.0, 2.0, lod), 0.0, 1.0) *
         smoothstep(1.0, 0.9, t) *
         clamp(c * 5.0, 0.0, 1.0) * gaps;
}

highp vec3 Drift(highp vec3 p) {
  return p + cl.wind.xyz * cl.misc.x +
         cl.seed_offset.xyz;
}

// El hueco que abren al pasar (`CloudWakes.carve` en Dart, igual):
// un tubo por tramo de estela. Recién abierto es más grande y su centro
// sube (el ¡pum!); la nube apartada se amontona en el borde (`rim`).
float WakeTube(highp vec3 p, vec4 a, vec4 b, float size, inout float rim) {
  highp vec3 ab = b.xyz - a.xyz;
  float len2 = dot(ab, ab);
  float t = len2 < 1e-6 ? 0.0 : clamp(dot(p - a.xyz, ab) / len2, 0.0, 1.0);
  float w = mix(a.w, b.w, t);
  if (w <= 0.0) return 1.0;
  float burst = smoothstep(0.8, 1.0, w);
  float r = 6.5 * size * sqrt(w) * (1.0 + 0.5 * burst);
  highp vec3 c = a.xyz + ab * t + normalize(p) * (r * 0.3 * burst);
  float d = distance(p, c);
  rim = max(rim, w * smoothstep(r * 0.7, r, d) * smoothstep(r * 1.5, r, d));
  return smoothstep(r * 0.45, r, d);
}

// Cuánta nube queda (1 intacta); los pasos fuera de la esfera que
// envuelve las estelas no miran los tubos.
float Carve(highp vec3 p, out float rim) {
  rim = 0.0;
  vec4 bounds = cl.wake_bounds;
  if (bounds.w <= 0.0 || distance(p, bounds.xyz) > bounds.w) return 1.0;
  float keep = 1.0;
  vec4 s0 = cl.wake_size0;
  vec4 s1 = cl.wake_size1;
  vec4 s2 = cl.wake_size2;
  if (s0.x > 0.0) keep *= WakeTube(p, cl.wake0, cl.wake1, s0.x, rim);
  if (s0.y > 0.0) keep *= WakeTube(p, cl.wake2, cl.wake3, s0.y, rim);
  if (s0.z > 0.0) keep *= WakeTube(p, cl.wake4, cl.wake5, s0.z, rim);
  if (s0.w > 0.0) keep *= WakeTube(p, cl.wake6, cl.wake7, s0.w, rim);
  if (s1.x > 0.0) keep *= WakeTube(p, cl.wake8, cl.wake9, s1.x, rim);
  if (s1.y > 0.0) keep *= WakeTube(p, cl.wake10, cl.wake11, s1.y, rim);
  if (s1.z > 0.0) keep *= WakeTube(p, cl.wake12, cl.wake13, s1.z, rim);
  if (s1.w > 0.0) keep *= WakeTube(p, cl.wake14, cl.wake15, s1.w, rim);
  if (s2.x > 0.0) keep *= WakeTube(p, cl.wake16, cl.wake17, s2.x, rim);
  if (s2.y > 0.0) keep *= WakeTube(p, cl.wake18, cl.wake19, s2.y, rim);
  if (s2.z > 0.0) keep *= WakeTube(p, cl.wake20, cl.wake21, s2.z, rim);
  if (s2.w > 0.0) keep *= WakeTube(p, cl.wake22, cl.wake23, s2.w, rim);
  return keep;
}

// Nivel de detalle: lod 0 = todo el detalle (cerca), 1 = sin el detalle
// fino (lejos o para la luz). Lejos el detalle fino solo daba granitos.
float ShapeScaled(highp vec3 s, float lod) {
  float base = Noise(s) * 0.55 + Noise(s * 2.07 + vec3(5.3)) * 0.3;
  // 0.075 es el promedio de la octava que falta.
  if (lod >= 0.99) return base + 0.075;
  return base + mix(Noise(s * 4.11 + vec3(11.7)) * 0.15, 0.075, lod);
}

// La misma, con el ruido ya calculado: los bultos enormes de la tormenta (§16.12).
float SoftShape(highp vec3 s, float lod) {
  float base = SoftNoise(s) * 0.55 + SoftNoise(s * 2.07 + vec3(5.3)) * 0.3;
  if (lod >= 0.99) return base + 0.075;
  return base + mix(SoftNoise(s * 4.11 + vec3(11.7)) * 0.15, 0.075, lod);
}

float Shape(highp vec3 q, float lod) {
  return ShapeScaled(q / cl.scales.y, lod);
}

// Densidad para mirar hacia el sol: la mancha (cover) cambia muy
// despacio, así que se reusa la del punto de partida; sin detalle fino.
// La forma de los bultos: en la torre de tormenta, cinco veces los de
// siempre (de lejos los chicos eran granos).
float BodyShape(highp vec3 q, float lod, float charge) {
  float tower = TowerOf(charge);
  float shape = tower < 0.99 ? Shape(q, lod) : 0.0;
  return tower > 0.01 ? mix(shape, SoftShape(q / 90.0, lod) + 0.14, tower) : shape;
}

// --- Prueba: cúmulos pintados (`clouds.md` §16) -------------------------
// Cuánto de la prueba va aquí: nada donde el aire está cargado (la tormenta
// queda como está).
float PaintedOf(float charge) {
  return cl.sky_fx.w;
}
// Un bollo por celda, corrido y de tamaño al azar (parejos parecían
// palomitas): 1 en el centro, 0 lejos. Ya calculados (`CloudPuffs`).
float Puff(highp vec3 p) { return textureLod(cloud_puffs, p / 16.0, 0.0).r; }
// Tres ruidos ya calculados de una vez, para torcer.
vec3 SoftSwirl(highp vec3 p) {
  return vec3(SoftNoise(p), SoftNoise(p + vec3(9.3, 4.1, 17.7)), SoftNoise(p + vec3(21.9, 13.3, 6.7))) - 0.5;
}
// La torre: domos anchos que no cambian con la altura; unos suben mucho más
// que otros. Es la silueta de la nube.
float Tower(highp vec3 q, highp vec3 up, float size) {
  highp vec3 flat_ = q - up * (dot(q, up) - cl.shell.z);
  float d = Puff(flat_ / size);
  return sqrt(clamp(d * 1.35, 0.0, 1.0));
}
// Lo último que midió [Heap]: la luz lo usa para redondear las masas grandes.
float g_puffs = 0.5;
// Qué tan adentro de la nube quedó ese punto (sin cortar: negativo, afuera).
// La sombra sale de aquí, continua: con la densidad cortada se veía una trama.
float g_depth = 0.0;
// Cuánta nube hay encima de esa panza (0 fina, 1 torre entera).
float g_thick = 0.0;
// Cuánto falta hacia abajo para que pueda haber nube (en altos de capa).
float g_high = 0.0;
// La nube pintada: base casi plana, torres de domos enormes y bollos chicos
// solo arriba y en la orilla (§16). [t] 0 base, 1 tope.
const float kPuffLow = 66.0;
const float kPuffHigh = 104.0;
float Heap(highp vec3 q, highp vec3 up, float c, float t, float size, float lod, float charge) {
  // Más arriba que la torre más alta posible: nada que calcular.
  g_puffs = 0.5;
  g_depth = -0.5;
  if (t < 0.02) { g_depth = 0.0; return 0.0; }
  float roof = smoothstep(0.02, 0.55, c + 0.24 * smoothstep(0.0, 0.3, c)) * 0.92 + 0.45;
  g_high = max(t - roof, 0.0);
  if (t > roof) return 0.0;
  float peak = Tower(q, up, size * 1.9);
  // Los domos también redondean la planta: desde abajo no es una tira.
  // Con el cielo más cubierto se abren claros entre torre y torre: si no,
  // la mancha se cierra en una sábana sin forma.
  float open = smoothstep(0.08, 0.3, charge) * (1.0 - TowerOf(charge));
  c += (peak - mix(0.6, 0.86, open)) * mix(0.6, 1.9, open) * smoothstep(0.0, 0.3, c);
  // Cada domo corta su pedazo de la mancha y la ladera baja hasta la base: si no,
  // eran tiras largas y planas y no masas redondas apiladas (§18.1).
  float dome = smoothstep(0.34, 0.74, peak);
  float body = smoothstep(0.02, 0.55, c) * mix(1.0, dome, 0.85 * (1.0 - TowerOf(charge)));
  float top = body * (0.2 + 0.72 * peak);
  g_depth = top - t;
  g_thick = top;
  if (g_depth < -0.5) return 0.0;
  // Que los bollos no queden como bolas de billar: el aire los tuerce un poco.
  if (lod < 0.9) q += SoftSwirl(q / (size * 0.8)) * (size * 0.22);
  float big = Puff(q / size);
  // Los bollos crecen con la altura: la base queda tranquila.
  float up_t = smoothstep(0.05, 0.5, t);
  float grow = mix(0.35, 1.0, up_t);
  g_depth += (big - 0.4) * 0.6 * grow;
  g_puffs = clamp(0.3 * peak + 0.6 * big + 0.24, 0.0, 1.0);
  if (g_depth < -0.31) return 0.0;
  // Los medianos y chicos solo donde pueden mover la orilla o la sombra.
  if (g_depth < 0.45) {
    float mid = Puff(q / (size * 0.46) + vec3(5.1));
    g_puffs = clamp(g_puffs + 0.6 * mid - 0.24, 0.0, 1.0);
    // La planta también se ondula: con la nube encima, su orilla era una pared recta.
    g_depth += (mid - 0.4) * 0.52 * max(up_t * grow, 0.3);
    if (lod < 0.9 && abs(g_depth) < 0.2) {
      g_depth += (Puff(q / (size * 0.17) + vec3(9.4)) - 0.4) * 0.045 * up_t * grow * (1.0 - lod);
    }
  }
  float top_edge = g_depth;
  float base_edge = (t - 0.07) * 1.4 + (g_puffs - 0.62) * 0.9 + (body - 1.0) * 0.25;
  // La panza entra de a poco: vista casi de canto, un borde duro deja dientes.
  float k = lod > 0.99 ? 1.7 : mix(5.0, 3.0, lod);
  return clamp(min(top_edge * k, base_edge * min(k, 2.0)), 0.0, 1.0) *
         smoothstep(0.0, 0.4, c) *
         smoothstep(1.0, 0.94, t);
}
// La orilla se deshace en hebras de humo (la de §15, más corta): el cuerpo
// es de Ghibli y el borde, blando.
// Lo que mide un píxel a esa distancia: una hebra más fina que eso solo da granos.
float g_pixel = 0.0;
float Seen(float size) { return 1.0 - smoothstep(0.15, 0.4, g_pixel / size); }
float Wisps(highp vec3 q, float d, float near, float size) {
  if (d <= 0.0 || d >= 0.98 || near < 0.01) return d;
  float a = mix(0.3, abs(SoftNoise(q / (13.0 * size) + vec3(3.1)) * 2.0 - 1.0), Seen(13.0 * size));
  float b = mix(0.3, abs(SoftNoise(q / (5.0 * size) + vec3(8.7)) * 2.0 - 1.0), Seen(5.0 * size));
  float edge = 1.0 - d;
  return clamp(d - (a * 0.65 + b * 0.35) * 0.65 * near * edge, 0.0, 1.0);
}
// La torre de tormenta: los mismos bollos, cinco veces más grandes. En la orilla
// de la tormenta las dos formas se funden.
const float kPuffStorm = 290.0;
float HeapHere(highp vec3 q, highp vec3 up, float c, float t, float lod, float charge) {
  float tower = TowerOf(charge);
  if (tower <= 0.01) return Heap(q, up, c, t, kPuffLow, lod, charge);
  float big = Heap(q, up, c, t, kPuffStorm, lod * 0.4, charge);
  if (tower >= 0.99) return big;
  vec4 was = vec4(g_puffs, g_depth, g_thick, g_high);
  float small = Heap(q, up, c, t, kPuffLow, lod, charge);
  vec4 now = mix(vec4(g_puffs, g_depth, g_thick, g_high), was, tower);
  g_puffs = now.x; g_depth = now.y; g_thick = now.z; g_high = now.w;
  return mix(small, big, tower);
}

float LightDensity(highp vec3 p, float cover, vec2 layer, float charge) {
  float t = LayerT(length(p) - cl.shell.z, layer);
  g_depth = -1.0;
  if (cover <= 0.01 || t <= 0.0 || t >= 1.0) return 0.0;
  // Donde el aire se va cargando, las dos formas se funden.
  float w = PaintedOf(charge);
  float d = w > 0.0 ? HeapHere(Drift(p), normalize(p), cover, t, 1.0, charge) : 0.0;
  return w >= 1.0 ? d : mix(Cumulus(cover, t, BodyShape(Drift(p), 1.0, charge), 0.0), d, w);
}

// La mancha cambia despacio (340 u) y cuesta: a pasos cortos se calcula cada 24 u
// del rayo y entre medio se interpola. Negativo: no se está recorriendo un rayo.
highp float g_t = -1.0;
highp vec3 g_from, g_dir;
float g_knot = -1e6, g_c0 = 0.0, g_c1 = 0.0;
float PatchAt(highp float t) {
  highp vec3 p = g_from + g_dir * t;
  return Patch(Drift(p), CoverOf(Charge(p)));
}
float PatchHere(highp vec3 q, float charge) {
  if (g_t < 0.0 || g_t > 620.0) return Patch(q, CoverOf(charge));
  float k = floor(g_t / 24.0);
  if (k != g_knot) {
    g_c0 = k == g_knot + 1.0 ? g_c1 : PatchAt(k * 24.0);
    g_c1 = PatchAt((k + 1.0) * 24.0);
    g_knot = k;
  }
  return mix(g_c0, g_c1, g_t / 24.0 - k);
}

// A cuánto (u, hacia arriba o abajo) queda como poco la nube más cercana de esa
// columna: fuera de ahí no puede haber, sea cual sea la forma de los bultos.
float g_gap = 0.0;

// Humo (§15): el aire tuerce la nube (remolinos de 34 u) y le deshace las
// orillas en hebras (de 11 y 4 u) que se abren y se transparentan; el
// corazón queda blando y lleno. Sin bolitas redondas ni contorno.
float Density(highp vec3 p, float h, out float cover, float lod, float charge) {
  highp vec3 q = Drift(p);
  vec2 layer = LayerOf(charge);
  float t = LayerT(h, layer);
  cover = 0.0;
  // Fuera de la capa de este lugar no hay nada (el cascarón abarca la más
  // alta y la más baja que haya a la vista): se pasa a pasos largos.
  if (t <= 0.0 || t >= 1.0) return 0.0;
  cover = PatchHere(q, charge);
  if (cover <= 0.01) return 0.0;
  float painted = PaintedOf(charge);
  float heap = painted > 0.0
      ? Wisps(q, HeapHere(q, normalize(p), cover, t, min(lod, 0.98), charge), 1.0 - 0.45 * lod, 1.0 + 5.0 * TowerOf(charge)) : 0.0;
  if (painted >= 1.0) { g_gap = g_high * (layer.y - layer.x); return heap; }
  float near = 1.0 - lod;
  if (near > 0.01) q += SoftSwirl(q / 34.0) * (20.0 * near);
  // Un poco más llena: lo que se llevan las hebras vuelve por el cuerpo.
  float shape = BodyShape(q, lod, charge) + 0.035 * near;
  float d = Cumulus(cover, t, shape, max(lod, 0.4));
  g_gap = max(0.0, max(t - cover * 0.82 - 0.27, 0.06 + (1.0 - cover) * 0.4 - 0.17 - t)) * (layer.y - layer.x);
  if (d > 0.0 && near > 0.01) {
    float a = SoftNoise(q / 11.0 + vec3(3.1));
    float b = SoftNoise(q / 4.0 + vec3(8.7));
    // La cresta del ruido (|2n−1|) son hebras, no bolitas.
    float strands = abs(a * 2.0 - 1.0) * 0.65 + abs(b * 2.0 - 1.0) * 0.35;
    float edge = 1.0 - d;
    d = clamp(d - strands * near * 1.0 * edge * edge, 0.0, 1.0);
  }
  return mix(d, heap, painted);
}

// --- Capa alta (`clouds.md` §12; igual que `HighClouds` en Dart) -------
// Más rala, entre los titanes del cielo (~450 u): cada mancha flota a su
// altura (base de 360 a 510 u) y es un domo de 80 u: unas quedan enteras
// bajo los titanes y otras encima. Corre más rápido que la de abajo (se
// nota la distancia). Siempre algo suave (lod 0,5).
const float kHighSpan = 150.0;
const float kHighThick = 80.0;
const float kHighLod = 0.5;

highp vec3 HighDrift(highp vec3 p) {
  return p + cl.wind.xyz * (cl.misc.x * cl.high_misc.z) +
         cl.seed_offset.xyz + vec3(531.7, 211.3, 97.1);
}

float HighPatch(highp vec3 q, float charge) {
  float cov = cl.map_at.w <= 0.0 ? cl.high_shell.w
      : clamp(0.42 + (CoverOf(charge) - 0.45) * 0.5, 0.25, 0.65);
  // Orilla más corta que la de abajo (0,1): con la cobertura baja, si no,
  // ninguna mancha llegaba a tener corazón y las nubes salían enanas.
  return Ramp(1.0 - cov, 0.1, q / cl.high_misc.x);
}

// Altura dentro del domo de su mancha (0 base, 1 tope).
float HighT(highp vec3 q, float h) {
  float base = cl.high_shell.z +
      kHighSpan * smoothstep(0.3, 0.7, Noise(q / 900.0 + vec3(7.7)));
  // En la prueba, el doble de altos: torres, no losas.
  return (h - base) / (kHighThick * (1.0 + cl.sky_fx.w));
}

float HighDensity(highp vec3 p, float h, out float cover, float lod, float charge) {
  highp vec3 q = HighDrift(p);
  cover = HighPatch(q, charge);
  if (cover <= 0.01) return 0.0;
  float t = HighT(q, h);
  if (t <= 0.0 || t >= 1.0) return 0.0;
  float painted = PaintedOf(charge);
  float heap = 0.0;
  if (painted > 0.0) {
    // Se ven enteras y contra el cielo: con la orilla de las bajas parecían un
    // líquido (el dueño, 2026-12-30). Se adelgazan despacio hacia afuera y el
    // aire las deshila, a cualquier distancia.
    float d = Heap(q, normalize(p), cover, t, kPuffHigh, min(lod, 0.98), charge);
    float body = min(d, smoothstep(0.0, 0.85, cover));
    float a = abs(SoftNoise(q / 34.0 + vec3(3.1)) * 2.0 - 1.0);
    float b = abs(SoftNoise(q / 13.0 + vec3(8.7)) * 2.0 - 1.0);
    body = clamp(body - (a * 0.6 + b * 0.4) * 0.6 * (1.0 - body), 0.0, 1.0);
    // Los mismos bollos que las demás (§18.1), apenas más anchos: enteros, con el
    // sol bajo parecían burbujas.
    g_puffs = mix(g_puffs, 0.72, 0.2);
    heap = body * body * (0.3 + 0.5 * body);
    if (painted >= 1.0) return heap;
  }
  float l = max(lod, kHighLod);
  q += SoftSwirl(q / 52.0) * 30.0;
  float d = Cumulus(cover, t, SoftShape(q / cl.high_misc.y, l), l);
  if (d > 0.0) {
    float edge = 1.0 - d;
    d = clamp(d - abs(SoftNoise(q / 16.0 + vec3(3.1)) * 2.0 - 1.0) * 0.7 * edge * edge, 0.0, 1.0);
  }
  return mix(d, heap, painted);
}

// La luz de la capa baja y de la alta (la misma receta: sol dorado,
// sombra lavanda, cimas con el cielo, borde plateado).
vec3 CloudLit(float d, float hf, float optical, float titan, float sun_up,
              float phase) {
  // La luz que rebota dentro de la nube: lo de adentro no queda negro.
  float sun_t = max(exp(-optical), 0.42 * exp(-optical * 0.2));
  // Bajo el titán del cielo: menos sol y un cielo más frío.
  sun_t *= 1.0 - 0.72 * titan;
  // Bordes delgados más oscuros que el corazón: se ven esponjosas.
  float powder = mix(1.0 - exp(-d * 3.0), 1.0, cl.paint.x * 0.5);
  // Acuarela: la sombra no es gris sino azul lavanda clara, y las cimas
  // reciben todo el cielo; pintadas, sol dorado y sombra azul.
  float warm = cl.paint.y;
  vec3 ambient = mix(cl.sky_bottom.xyz *
                         mix(vec3(0.82, 0.86, 1.05), vec3(0.74, 0.84, 1.14), warm),
                     cl.sky_top.xyz * 1.2, hf);
  ambient *= mix(vec3(1.0), vec3(0.8, 0.88, 1.04), titan);
  // Pliegues: lo más denso recibe menos cielo (suave, sin manchas).
  float crease = 1.0 - 0.25 * smoothstep(0.3, 1.0, d);
  return ambient * (0.5 + 0.5 * hf) * crease +
      cl.sun_color.xyz * mix(vec3(1.0), vec3(1.08, 1.0, 0.84), warm) *
      sun_up * sun_t * (0.5 + 0.5 * powder) * phase * 3.1;
}

// La luz de la prueba (§16): lo que mira al sol es lo más blanco del cuadro y
// la sombra, pocas manchas grandes y claras que viran a turquesa. Todo con
// degradé: ni tonos planos ni contornos.
vec3 PaintedLit(float puffs, float depth, float hf, float titan, float sun_up, float phase) {
  // La masa grande se redondea sola: lo salido, claro; los pliegues, sombra.
  float round_ = smoothstep(0.36, 0.95, puffs);
  // Hacia el sol: afuera de la nube, luz; cuanto más adentro, más sombra.
  float shade = smoothstep(-0.16, 0.24, depth);
  float day = (1.0 - 0.92 * shade) * mix(0.62, 1.0, round_) * (1.0 - 0.72 * titan);
  // Sol bajo: la sombra toma el azul violeta de lo alto del cielo.
  float low = cl.misc.z;
  vec3 cool = mix(cl.sky_bottom.xyz, cl.sky_top.xyz, 0.25) * vec3(1.35, 1.12, 1.05);
  float grey = dot(cool, vec3(0.3, 0.5, 0.2));
  cool = mix(cool, grey * vec3(0.6, 0.54, 0.74), low) +
      vec3(0.1, 0.105, 0.115) * (sun_up * (1.0 - 0.75 * low));
  // La panza, vista desde abajo, con más relieve: si no, es una losa lisa.
  float belly = 1.0 - smoothstep(0.0, 0.35, hf);
  // También a contraluz se ve cada bollo: los pliegues, más hondos y azulados,
  // como en los cúmulos del horizonte (§18). Si no, era una mancha gris lisa.
  cool *= mix(vec3(0.58, 0.66, 0.86) - 0.12 * belly, vec3(1.16 + 0.04 * belly), round_);
  // Donde la nube es gruesa pasa menos luz: la orilla queda clara y el medio, sombra.
  cool *= 1.0 + belly * mix(0.14, -0.34, smoothstep(0.2, 0.85, g_thick));
  vec3 warm = mix(vec3(dot(cl.sun_color.xyz, vec3(0.33))), cl.sun_color.xyz, mix(0.55, 0.95, low)) *
      mix(vec3(1.0), vec3(1.2, 1.12, 0.66), low) *
      (sun_up * (1.55 + 0.35 * phase));
  // Y lo que da al sol se dora, con degradé hacia adentro.
  vec3 gold = cl.sun_color.xyz * (sun_up * low * (0.5 + phase) * (1.0 - shade) * (1.0 - shade));
  // De noche, del mismo verde azulado que las torres lejanas: si no, las de
  // cerca salían blancas al lado de ellas.
  vec3 moonlit = mix(vec3(1.0), vec3(0.42, 0.68, 0.72), cl.moon_dir.w);
  vec3 lit = moonlit * (cool * (0.86 + 0.2 * hf) + warm * (day * (1.0 - 0.2 * low)) + gold * vec3(1.7, 1.5, 0.75) +
      // El sol bajo también enciende la panza, del lado de donde viene.
      cl.sun_color.xyz * vec3(1.0, 0.92, 0.55) * (belly * low * sun_up * (0.1 + 0.22 * phase) * (1.0 - 0.6 * smoothstep(0.2, 0.85, g_thick))));
  // Los tres tonos de los cúmulos del horizonte (`cumulo.gdshader`): sombra azul,
  // paso lila y luz crema. Con blanco y celeste parecían de otro cielo (§18.1).
  float k = clamp(0.62 * round_ + 0.58 * day + 0.12 * phase - 0.1 * belly, 0.0, 1.0);
  vec3 tone = k < 0.45 ? mix(vec3(0.20, 0.33, 0.74), vec3(0.78, 0.71, 0.86), k / 0.45)
                       : mix(vec3(0.78, 0.71, 0.86), vec3(1.42, 1.27, 0.98), (k - 0.45) / 0.55);
  return mix(lit, tone * (1.0 - 0.5 * titan), 0.7 * sun_up * (1.0 - low) * (1.0 - cl.moon_dir.w));
}

// --- Dentro de una nube (`clouds.md` §16.11) ---------------------------
// Por dentro no es una masa pareja: hay huecos, jirones que pasan cerca y luz
// que entra por donde la nube es rala. Solo cuando la cámara está adentro y
// hasta ~160 u: por fuera se ve igual que siempre.
float g_in = 0.0;       // cuánto está adentro la cámara
vec3 g_in_dir = vec3(0.0, 1.0, 0.0);
vec3 g_in_light = vec3(0.0);

// Cuánta nube hay en ese rincón: 0 hueco, 1 lleno.
float Solid(highp vec3 q, float t) {
  float n = 0.62 * SoftNoise(q / 24.0 + vec3(5.3)) + 0.26 * SoftNoise(q / 9.0 + vec3(1.9));
  n += 0.12 * (t < 30.0 ? SoftNoise(q / 2.8 + vec3(7.1)) : 0.5);
  return smoothstep(0.40, 0.62, n);
}
float InsideAt(float t) { return g_in * (1.0 - smoothstep(70.0, 160.0, t)); }
// La luz que llega a [q] cruzando los huecos, más fuerte mirando hacia ella.
vec3 InsideLit(highp vec3 q, vec3 lit, float k, float mu) {
  float way = Solid(q + g_in_dir * 8.0, 99.0) + Solid(q + g_in_dir * 24.0, 99.0);
  float open = exp(-way * 1.5);
  float toward = max(mu, 0.0);
  float beam = 0.28 + 0.5 * toward * toward + 1.5 * pow(toward, 10.0);
  return mix(lit, lit * (0.62 + 0.55 * open) + g_in_light * (open * beam), k);
}
void LookInside(vec3 sun, float sun_up) {
  bool day = sun_up > 0.02;
  g_in_dir = day ? sun : normalize(cl.moon_dir.xyz);
  g_in_light = day ? cl.sun_color.xyz * (sun_up * 0.75)
      : vec3(0.42, 0.62, 0.72) * (cl.moon_dir.w * 0.55 * (1.0 - smoothstep(0.0, 0.02, sun_up)));
}

// Borde suave donde la nube toca algo sólido (`clouds.md` §13): se
// desvanece en los últimos metros antes del suelo en vez de cortarse.
float Contact(highp float scene_t, highp float t) {
  if (cl.high_misc.w < 0.5 || scene_t > 3700.0) return 1.0;
  float w = clamp(0.03 * t + 3.0, 3.0, 30.0);
  return smoothstep(0.0, w, scene_t - t);
}

// Lo que falta se reparte entre los pasos que quedan: ningún paso es más corto
// que eso. Si no, el rayo que roza una nube gastaba los suyos en aire vacío y
// terminaba a zancadas de 150 u: la tormenta de atrás salía a granos (§17).
float Share(highp float left, int steps) {
  return left / float(max(steps, 1));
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

// Los tramos del rayo que pasan por la capa. Mirando hacia el horizonte
// desde dentro o desde encima, el rayo baja de la capa y, por la curva
// del planeta, vuelve a entrar más adelante: ese es el segundo tramo
// (x > y si no hay).
highp vec2 ShellSegmentR(highp vec3 o, highp vec3 d, highp float ri,
                         highp float rout, out highp vec2 second) {
  highp float rc = length(o);
  highp vec2 outer = Sphere(o, d, rout);
  highp vec2 inner = Sphere(o, d, ri);
  bool hitsInner = inner.x <= inner.y && inner.x > 0.0;
  second = hitsInner ? vec2(inner.y, outer.y) : vec2(1.0, -1.0);
  if (rc < ri) {
    // Bajo la capa: sale de la esfera de abajo y luego de la de arriba.
    second = vec2(1.0, -1.0);
    return vec2(inner.y, outer.y);
  }
  if (rc <= rout) {
    // Dentro de la capa.
    return vec2(0.0, hitsInner ? inner.x : outer.y);
  }
  // Encima de la capa.
  if (outer.x > outer.y || outer.y < 0.0) {
    second = vec2(1.0, -1.0);
    return vec2(1.0, -1.0);
  }
  return vec2(max(outer.x, 0.0), hitsInner ? inner.x : outer.y);
}

highp vec2 ShellSegment(highp vec3 o, highp vec3 d, out highp vec2 second) {
  return ShellSegmentR(o, d, cl.shell.x, cl.shell.y, second);
}

// Recorre la capa alta (§12): pocos pasos, largos en aire limpio y finos
// dentro de una mancha. Devuelve el color (premultiplicado) y en w la luz
// que deja pasar.
vec4 MarchHigh(highp vec3 cam, highp vec3 dir, highp float scene_t,
               highp float sea_t, vec3 sun, float sun_up, float phase,
               float jitter) {
  const float kHighFar = 2400.0;
  LookInside(sun, sun_up);
  {
    float hc = length(cam);
    g_in = 0.0;
    if (hc > cl.high_shell.x && hc < cl.high_shell.y) {
      float cc;
      g_in = smoothstep(0.02, 0.16, HighDensity(cam, hc - cl.shell.z, cc, 0.0, Charge(cam)));
    }
  }
  float mu_in = dot(dir, g_in_dir);
  highp vec2 seg2;
  highp vec2 seg = ShellSegmentR(cam, dir, cl.high_shell.x, cl.high_shell.y,
                                 seg2);
  highp float reach = min(min(scene_t, sea_t), kHighFar);
  seg.y = min(seg.y, reach);
  seg2.y = min(seg2.y, reach);
  highp float end = seg2.x < seg2.y ? seg2.y : seg.y;
  if (!(seg.x < end)) return vec4(0.0, 0.0, 0.0, 1.0);
  float entry_fade = 1.0 - smoothstep(kHighFar * 0.45, kHighFar, seg.x);
  vec3 color = vec3(0.0);
  float transmit = 1.0;
  highp float t = seg.x + clamp(0.03 * seg.x + 6.0, 6.0, 70.0) * jitter;
  // Hasta dónde ya se contó la niebla (ver la capa de abajo).
  highp float done = seg.x;
  highp float last_step = 0.0;
  bool was_coarse = false;
  highp float fine_until = -1.0;
  bool inside = false;
  bool found = false;
  // Ya se miró el punto donde el rayo toca lo sólido (§17).
  bool touched = scene_t > end + 1.0;
  for (int i = 0; i < 64; i++) {
    if (t >= seg.y && t < seg2.x) t = done = seg2.x;
    if (t >= end) break;
    highp vec3 p = cam + dir * t;
    float h = length(p) - cl.shell.z;
    float cover;
    float lod = smoothstep(150.0, 600.0, t);
    float charge = Charge(p);
    float d = HighDensity(p, h, cover, lod, charge);
    float puffs = g_puffs;
    if (cover > 0.01 && was_coarse && last_step > 4.0) {
      fine_until = t;
      touched = scene_t > end + 1.0;
      t -= last_step * 0.95;
      done = t;
      was_coarse = false;
      continue;
    }
    // La prueba (§16): al entrar en la nube se busca la orilla exacta. Si no,
    // píxeles vecinos la tocaban a distinta hondura y se veía una trama.
    bool edge = found;
    found = false;
    if (d <= 0.0) { if (!edge) inside = false; }
    else if (!inside && cl.sky_fx.w > 0.5) {
      inside = true;
      if (last_step > 0.8) {
        found = true;
        highp float lo = t - last_step, hi = t;
        for (int k = 0; k < 5; k++) {
          highp float m = 0.5 * (lo + hi);
          highp vec3 pm = cam + dir * m;
          float cm;
          g_t = m;
          if (HighDensity(pm, length(pm) - cl.shell.z, cm, lod, Charge(pm)) > 0.0) hi = m; else lo = m;
          g_t = -1.0;
        }
        t = done = hi;
        last_step = 0.0;
        continue;
      }
    }
    bool fine = cover > 0.01 || t < fine_until;
    highp float step = fine ? clamp(0.008 * t + 2.0, 2.0, 12.0)
                            : clamp(0.03 * t + 6.0, 6.0, 70.0);
    was_coarse = !fine;
    step *= max(cl.scales.z, 1.0);
    // Lejos de la orilla se avanza más: al tocarla, se busca hacia atrás.
    if (cl.sky_fx.w > 0.5 && d <= 0.0 && !edge && cover > 0.01 && PaintedOf(charge) >= 1.0) {
      step *= 1.0 + clamp((-g_depth - 0.29) * 6.0, 0.0, 1.3);
    }
    step = max(step, Share(end - t, 64 - i));
    highp float next = min(t + step, end);
    if (d > 0.0) {
      d *= Contact(scene_t, 0.5 * (done + next));
      float inner = InsideAt(t);
      if (inner > 0.0) d *= mix(1.0, 0.08 + 0.85 * Solid(HighDrift(p), t), inner);
      // Lejos se adelgazan y toman el color del horizonte, como las de
      // abajo pero más tarde (están más altas: se ven desde más lejos).
      float haze = smoothstep(450.0, kHighFar, t);
      d *= (1.0 - haze) * (1.0 - haze);
      highp vec3 q = HighDrift(p);
      float ht = HighT(q, h);
      float hf = clamp(ht, 0.0, 1.0);
      // Sombra propia: una mirada al sol con la forma y una larga con la
      // cobertura (como abajo).
      highp vec3 s2 = p + sun * 8.0;
      highp vec3 q2 = HighDrift(s2);
      float t2 = HighT(q2, length(s2) - cl.shell.z);
      float d2 = (t2 <= 0.0 || t2 >= 1.0) ? 0.0
          : Cumulus(cover, t2, SoftShape(q2 / cl.high_misc.y, 1.0), kHighLod);
      float t3 = ht + dot(sun, normalize(p)) * 40.0 / kHighThick;
      float c3 = cover * smoothstep(cover + 0.12, cover - 0.08, t3);
      float optical = d2 * 4.8 + c3 * 1.2;
      float painted = PaintedOf(charge);
      vec3 lit = painted < 1.0
          ? CloudLit(d, hf, optical, TitanShade(p, sun), sun_up, phase) : vec3(0.0);
      if (painted > 0.0) {
        highp vec3 s4 = p + sun * 26.0;
        highp vec3 q4 = HighDrift(s4);
        float t4 = HighT(q4, length(s4) - cl.shell.z);
        g_depth = -1.0;
        if (t4 > 0.0 && t4 < 1.0) Heap(q4, normalize(s4), cover, t4, kPuffHigh, 1.0, charge);
        lit = mix(lit, PaintedLit(puffs, g_depth, hf, TitanShade(p, sun), sun_up, phase), painted);
      }
      lit *= LightOf(charge) / cl.layer.w;
      if (inner > 0.0) lit = InsideLit(q, lit, inner, mu_in);
      float a = 1.0 - exp(-d * (next - done) * 0.35);
      lit = mix(lit, cl.sky_bottom.xyz * 1.25, haze * 0.85);
      if (transmit * (1.0 - a) < 0.06) {
        color += transmit * lit;
        transmit = 0.0;
        break;
      }
      color += transmit * a * lit;
      transmit *= 1.0 - a;
    }
    last_step = step;
    t += step;
    // El último salto no se pasa de largo: se mira justo antes de la ladera. Si
    // no, según el desfase un píxel hallaba la nube y el de al lado no: a granos.
    if (!touched && t >= end - 0.2) {
      touched = true;
      highp float at = end - 0.2;
      last_step = max(at - (t - step), 0.0);
      t = max(at, t - step);
    }
    done = t;
  }
  return vec4(color * entry_fade, 1.0 - (1.0 - transmit) * entry_fade);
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

  highp vec2 seg2;
  highp vec2 seg = ShellSegment(cam, dir, seg2);
  // Con una tormenta a la vista se busca más lejos (§15); las nubes de
  // siempre se siguen apagando donde siempre (1200 u).
  highp float reach = min(scene_t, cl.misc.y);
  // Si la nube más cercana de este píxel ya está lejos, toda se apaga
  // parejo: el borde del alcance nunca se ve como una línea. Pesa cada
  // muestra con su alcance.
  float fade_sum = 0.0;
  float fade_weight = 0.0;
  // El mar no guarda profundidad para este pase: sin esto, mirando al
  // agua se verían nubes del otro lado del planeta.
  highp vec2 sea = Sphere(cam, dir, cl.shell.z);
  if (sea.x <= sea.y && sea.x > 0.0) reach = min(reach, sea.x);
  seg.y = min(seg.y, reach);
  seg2.y = min(seg2.y, reach);
  // Dónde termina todo el recorrido (al final del segundo tramo si hay).
  highp float end = seg2.x < seg2.y ? seg2.y : seg.y;

  // Desfase por píxel con un patrón parejo y fijo (ruido de gradiente
  // intercalado): quita las bandas sin el chisporroteo del azar.
  float jitter = fract(52.9829189 * fract(dot(gl_FragCoord.xy,
                                             vec2(0.06711056, 0.00583715))));
  // Luz que rebota hacia adelante: bordes plateados mirando al sol.
  float mu = dot(dir, sun);
  float g = 0.55;
  float phase = 0.35 + 0.65 * (1.0 - g * g) /
      pow(1.0 + g * g - 2.0 * g * mu, 1.5) * 0.25;
  highp float sea_t = (sea.x <= sea.y && sea.x > 0.0) ? sea.x : 1e9;

  // Capa alta (§12): por encima de la de abajo, se ve primero si la cámara
  // ya pasó la de abajo; si no, queda detrás.
  bool high_on = cl.high_shell.w > 0.001;
  bool high_first = high_on && length(cam) > cl.shell.y;
  vec4 high = vec4(0.0, 0.0, 0.0, 1.0);
  if (high_first) {
    high = MarchHigh(cam, dir, scene_t, sea_t, sun, sun_up, phase, jitter);
  }

  LookInside(sun, sun_up);
  {
    float hc = length(cam);
    g_in = 0.0;
    if (hc > cl.shell.x && hc < cl.shell.y) {
      float cc;
      g_in = smoothstep(0.05, 0.45, Density(cam, hc - cl.shell.z, cc, cl.paint.x * 0.6, Charge(cam)));
    }
  }
  float mu_in = dot(dir, g_in_dir);
  vec3 color = vec3(0.0);
  float transmit = 1.0;
  if (seg.x < end && high.w > 0.02) {
    // Pasos cortos cerca (se ven las bolitas) y largos lejos; en aire
    // limpio se salta más rápido.
    const int kSteps = 200;
    highp float t = seg.x + (0.045 * seg.x + 0.8) * jitter;
    // Hasta dónde ya se contó la niebla: cada muestra vale por el tramo justo
    // que le toca, del final de la anterior hasta lo que hay detrás. Con el paso
    // entero, lo que está cerca dentro de una nube salía con puntitos.
    highp float done = seg.x;
    // Pasos largos en aire limpio: al caer dentro de una mancha, se
    // vuelve atrás y se recorre ese tramo con pasos finos. Sin esto, desde
    // lo alto el rayo saltaba por encima de pedazos de nube y
    // «desaparecían» partes con borde duro (el dueño, 2026-12-05).
    highp float last_step = 0.0;
    bool was_coarse = false;
    highp float fine_until = -1.0;
    bool inside = false;
    bool found = false;
    // Ya se miró el punto donde el rayo toca lo sólido (§17).
    bool touched = scene_t > end + 1.0;
    for (int i = 0; i < kSteps; i++) {
      // Bajo la capa entre los dos tramos no hay nube: se salta.
      if (t >= seg.y && t < seg2.x) t = done = seg2.x;
      if (t >= end) break;
      // Crecen con la distancia: desde cualquier altura (aun dentro de la
      // capa) el rayo alcanza el horizonte en kSteps pasos.
      highp vec3 p = cam + dir * t;
      float h = length(p) - cl.shell.z;
      g_pixel = t * cam_info.projection.y * 0.0037;
      float cover;
      // El detalle fino se apaga con la distancia.
      // Pintadas: bultos grandes y blandos, sin el detalle fino.
      float lod = max(smoothstep(150.0, 500.0, t), cl.paint.x * 0.6);
      float charge = Charge(p);
      // Hasta dónde llega esta nube: la tormenta se ve desde mucho más lejos.
      float heavy = smoothstep(0.45, 0.8, charge);
      float far = mix(1200.0, 3600.0, heavy);
      g_from = cam; g_dir = dir; g_t = t;
      float d = t < far ? Density(p, h, cover, lod, charge) : 0.0;
      g_t = -1.0;
      float puffs = g_puffs;
      if (t >= far) cover = 0.0;
      if (cover > 0.01 && was_coarse && last_step > 2.0) {
        fine_until = t;
        touched = scene_t > end + 1.0;
        t -= last_step * 0.95;
      done = t;
        was_coarse = false;
        continue;
      }
    // La prueba (§16): al entrar en la nube se busca la orilla exacta. Si no,
    // píxeles vecinos la tocaban a distinta hondura y se veía una trama.
    // Justo en la orilla hallada el redondeo puede decir «afuera»: no se vuelve a buscar.
    bool edge = found;
    found = false;
    if (d <= 0.0) { if (!edge) inside = false; }
    else if (!inside && cl.sky_fx.w > 0.5) {
      inside = true;
      if (last_step > 0.8) {
        found = true;
        highp float lo = t - last_step, hi = t;
        // Los bultos de la tormenta son enormes y blandos: con cuatro mitades alcanza.
        int halves = PaintedOf(charge) > 0.0 ? 6 : 4;
        for (int k = 0; k < halves; k++) {
          highp float m = 0.5 * (lo + hi);
          highp vec3 pm = cam + dir * m;
          float cm;
          // Con la carga de ese punto, no la del paso: si no, cada píxel hallaba otra orilla.
          g_t = m;
          if (Density(pm, length(pm) - cl.shell.z, cm, lod, Charge(pm)) > 0.0) hi = m; else lo = m;
          g_t = -1.0;
        }
        t = done = hi;
        last_step = 0.0;
        continue;
      }
    }
      // En aire limpio (fuera de toda mancha) pasos largos; dentro de una
      // mancha, finos: así cada píxel encuentra la orilla de la nube en el
      // mismo lugar. Con pasos largos la orilla salía dentada (granitos).
      bool fine = cover > 0.01 || t < fine_until;
      highp float step = fine
          // Las pintadas son de bultos grandes: con pasos de 0,012 no llegaban
          // al fondo (haría falta dar 280). La niebla de la nube en que se está
          // es blanda: ahí más largos, y quedan pasos para las de atrás (§16.10).
          ? (PaintedOf(charge) >= 1.0 ? clamp(mix(0.021, 0.034, InsideAt(t)) * t + 0.7, 0.7, t > 900.0 ? 26.0 : 14.0)
                                      : clamp(0.012 * t + 0.5, 0.5, t > 900.0 ? 26.0 : 9.0))
          : clamp(0.045 * t + 0.8, 0.8, t > 900.0 ? 60.0 : 28.0) * 1.6;
      was_coarse = !fine;
      // Calidad baja: menos muestras por píxel (misma niebla total,
      // porque la opacidad de cada paso usa su largo).
      step *= max(cl.scales.z, 1.0);
      // Los bultos de la torre son cinco veces los de siempre: ahí el paso
      // fino sobraba (la orilla se busca aparte, exacta).
      if (fine) step *= 1.0 + 1.2 * TowerOf(charge);
      if (cl.sky_fx.w > 0.5 && d <= 0.0 && !edge && cover > 0.01 && PaintedOf(charge) >= 1.0) {
        step *= 1.0 + clamp((-g_depth - 0.29) * 6.0, 0.0, 1.3);
      }
      // Los bultos de la torre son enormes: a [g_depth] de la orilla no puede haber nube cerca.
      if (d <= 0.0 && !edge && cover > 0.01) step = max(step, TowerOf(charge) * clamp((-g_depth - 0.12) * 60.0, 0.0, 40.0));
      // Muy por encima o por debajo de donde puede haber nube se salta lo que falta
      // para llegar: la capa de tormenta es diez veces más alta que la de siempre.
      if (d <= 0.0 && !edge && cover > 0.01) step = max(step, min(0.7 * g_gap, 90.0));
      // Dentro de una nube de atrás nunca se apura: a zancadas, píxeles vecinos
      // caían a distinta hondura y salía a granos. Son pocos: ahí se tapa pronto.
      // En las de tormenta, igual: el paso sale del lugar y no de cuántos se gastaron.
      if ((d > 0.0 || edge) && InsideAt(t) < 0.35) step = mix(min(step, clamp(0.012 * t + 0.5, 0.5, 9.0)), mix(9.0, 5.5, smoothstep(500.0, 1100.0, t)), TowerOf(charge));
      else step = max(step, Share(end - t, kSteps - i));
      highp float next = min(t + step, end);
      if (d > 0.0) {
        float rim;
        d *= Carve(p, rim) * (1.0 + 0.8 * rim);
        d *= Contact(scene_t, 0.5 * (done + next));
        float inner = InsideAt(t);
        if (inner > 0.0) d *= mix(1.0, 0.025 + 0.27 * Solid(Drift(p), t), inner);
        // Lejos se adelgazan y toman el color del horizonte (como la
        // neblina del aire): así, volando a su altura, las del fondo no
        // forman una pared cortada por la base de la capa.
        // La tormenta guarda su cuerpo: es la masa oscura del horizonte.
        float haze = smoothstep(150.0, far, t);
        d *= mix((1.0 - haze) * (1.0 - haze), 1.0 - haze * haze * haze, heavy);
        vec2 layer = LayerOf(charge);
        float bottom = layer.x, top = layer.y;
        float hf = clamp((h - bottom) / (top - bottom), 0.0, 1.0);
        // Sombra propia: cuánta nube hay entre este punto y el sol (una
        // mirada corta con la forma y una larga con la cobertura). Es lo
        // que da volumen a las bolitas. Antes eran dos miradas con la
        // forma (a 3 y 8 u); una a 5 u con el mismo peso total se ve
        // casi igual y cuesta un tercio menos (`clouds.md` §6).
        float painted = PaintedOf(charge);
        highp vec3 s2 = p + sun * (mix(mix(5.0, 40.0, TowerOf(charge)), mix(18.0, 90.0, TowerOf(charge)), painted));
        highp vec3 s3 = p + sun * mix(30.0, 120.0, TowerOf(charge));
        float d2 = LightDensity(s2, cover, layer, charge);
        float t3 = LayerT(length(s3) - cl.shell.z, layer);
        float c3 = cover * smoothstep(cover + 0.12, cover - 0.08, t3);
        // Fuerte a propósito: cada bolita le hace sombra a la de atrás y
        // se notan los contornos; por los huecos entra el sol.
        float optical = d2 * 4.8 + c3 * 1.2;
        float titan = TitanShade(p, sun);
        vec3 lit = painted > 0.0 ? PaintedLit(puffs, g_depth, hf, titan, sun_up, phase) : vec3(0.0);
        if (painted < 1.0) lit = mix(CloudLit(d, hf, optical, titan, sun_up, phase), lit, painted);
        lit *=
            (mix(LightOf(charge), 1.0, TowerOf(charge) * smoothstep(0.25, 0.75, hf)) / cl.layer.w) *
            Belly(charge, (h - bottom) / 620.0);
        // La torre lejana es lo más alto del cielo: cima crema y sombra azul violeta.
        float tall = TowerOf(charge) * painted * (1.0 - cl.misc.z);
        if (tall > 0.0) {
          float glow = dot(lit, vec3(0.3, 0.5, 0.2));
          lit *= mix(vec3(1.0), mix(vec3(0.84, 0.95, 1.28), vec3(1.14, 1.04, 0.86), smoothstep(0.35, 0.95, glow)), tall);
        }
        if (inner > 0.0) lit = InsideLit(Drift(p), lit, inner, mu_in);
        lit += vec3(0.75, 0.85, 1.0) * (2.2 * Flash(Drift(p), StormOf(charge)));
        float a = 1.0 - exp(-d * (next - done) * 0.35 * (1.0 - 0.82 * TowerOf(charge)));
        lit = mix(lit, cl.sky_bottom.xyz * mix(1.25, 0.7, heavy), haze * mix(0.85, 0.35, heavy));
        float entry = 1.0 - smoothstep(far * 0.35, far, seg.x);
        fade_sum += transmit * a * entry;
        fade_weight += transmit * a;
        // Corte temprano: casi opaca, lo que falta se pinta con esta misma
        // luz y se termina (lo de atrás ya no se vería).
        if (transmit * (1.0 - a) < 0.06) {
          color += transmit * lit;
          transmit = 0.0;
          break;
        }
        color += transmit * a * lit;
        transmit *= 1.0 - a;
      }
      last_step = step;
      t += step;
      // El último salto no se pasa de largo: se mira justo antes de la ladera. Si
      // no, según el desfase un píxel hallaba la nube y el de al lado no: a granos.
      if (!touched && t >= end - 0.2) {
        touched = true;
        highp float at = end - 0.2;
        last_step = max(at - (t - step), 0.0);
        t = max(at, t - step);
      }
      done = t;
    }
    // La nube que choca con una montaña (§13): lo que quedaría dentro del
    // cerro no se pierde, se pega a la ladera como un manto (la nube la
    // rodea en vez de desaparecer). Solo en lo sólido dentro de la capa y
    // no pegado a la cámara (el ave, el viajero).
    if (transmit > 0.02 && cl.high_misc.w > 0.5 && scene_t < 3700.0 &&
        scene_t <= reach + 0.5 && scene_t > 15.0) {
      highp vec3 ps = cam + dir * scene_t;
      float hs = length(ps) - cl.shell.z;
      float charge = Charge(ps);
      vec2 layer = LayerOf(charge);
      float bottom = layer.x, top = layer.y;
      if (hs > bottom && hs < top) {
        float cs;
        float lod_s = max(smoothstep(150.0, 500.0, scene_t), 0.6);
        float ds = Density(ps, hs, cs, lod_s, charge);
        if (cs > 0.01) {
          float w = clamp(0.03 * scene_t + 3.0, 3.0, 30.0);
          highp vec3 pi = ps + dir * w;
          float ci;
          float di = Density(pi, length(pi) - cl.shell.z, ci, lod_s, charge);
          float dw = 0.5 * (ds + di);
          float haze = smoothstep(150.0, 1200.0, scene_t);
          float a = (1.0 - exp(-dw * w * 0.5)) *
              smoothstep(15.0, 40.0, scene_t) * (1.0 - haze) * (1.0 - haze);
          if (a > 0.003) {
            float hf = clamp((hs - bottom) / (top - bottom), 0.0, 1.0);
            highp vec3 s3 = ps + sun * 30.0;
            float t3 = LayerT(length(s3) - cl.shell.z, layer);
            float c3 = cs * smoothstep(cs + 0.12, cs - 0.08, t3);
            float optical = LightDensity(ps + sun * 5.0, cs, layer, charge) * 4.8 + c3 * 1.2;
            vec3 lit = mix(CloudLit(dw, hf, optical, TitanShade(ps, sun), sun_up, phase),
                PaintedLit(0.5, g_depth, hf, TitanShade(ps, sun), sun_up, phase), PaintedOf(charge)) *
                (LightOf(charge) / cl.layer.w);
            lit = mix(lit, cl.sky_bottom.xyz * 1.25, haze * 0.85);
            color += transmit * a * lit;
            transmit *= 1.0 - a;
          }
        }
      }
    }
  }

  float entry_fade = fade_weight > 0.0 ? fade_sum / fade_weight : 1.0;
  float cloud_a = (1.0 - transmit) * entry_fade;
  color *= entry_fade;
  // La capa alta, detrás (vista desde abajo) o delante (desde arriba).
  if (high_on && !high_first && cloud_a < 0.98) {
    high = MarchHigh(cam, dir, scene_t, sea_t, sun, sun_up, phase, jitter);
    color += (1.0 - cloud_a) * high.rgb;
    cloud_a = 1.0 - (1.0 - cloud_a) * high.w;
  } else if (high_first) {
    color = high.rgb + high.w * color;
    cloud_a = 1.0 - high.w * (1.0 - cloud_a);
  }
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
  // Un cúmulo del horizonte (§18, a 3900) tapa las estrellas y los discos; el resplandor lo cruza.
  float bare = smoothstep(3930.0, 3970.0, texture(input_depth, v_uv).r);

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
      float sa = clamp(star * lift * night_sky * bare, 0.0, 1.0);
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
      float disk = (1.0 - smoothstep(r * 0.82, r, ang)) * bare;
      float halo = exp(-ang / r * 1.4) * 0.35 + exp(-ang / r * 0.35) * 0.06;
      vec3 face = mix(vec3(1.0, 0.96, 0.86) * 3.2,
                      vec3(1.0, 0.5, 0.18) * 2.6, low * low);
      vec3 halo_col = mix(vec3(1.0, 0.85, 0.6), vec3(1.0, 0.45, 0.2), low);
      // Bajo el horizonte lo corta `ground`; esto es el fundido de la noche.
      float set = smoothstep(-0.06, 0.0, sun_h);
      float sa = max(disk, halo) * sun_on * set;
      color += through_sky * sa * mix(halo_col, face, disk);
      alpha += through_sky * sa * (1.0 - alpha);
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
      float disk = (1.0 - smoothstep(kMoonR * 0.88, kMoonR, ang)) * bare;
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
