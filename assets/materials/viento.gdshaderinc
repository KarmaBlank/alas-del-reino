// Las manchas de viento que cruzan el prado (`clima.md` §11.8): la misma
// cuenta que `WindWaves.ValueAt`. Las usan el pasto, el suelo, los árboles y
// sus dibujos de lejos: por donde pasa la mancha se mueve todo junto.
float WindSpeck(vec2 i, float period) {
  i = mod(i, period);
  vec3 p = fract(vec3(i.xyx) * vec3(0.1031, 0.1030, 0.0973));
  p += dot(p, p.yzx + 33.33);
  return fract((p.x + p.y) * p.z);
}

float WindNoise(vec2 p, float period) {
  vec2 i = floor(p), f = p - i;
  f = f * f * (3.0 - 2.0 * f);
  return mix(mix(WindSpeck(i, period), WindSpeck(i + vec2(1.0, 0.0), period), f.x),
             mix(WindSpeck(i + vec2(0.0, 1.0), period), WindSpeck(i + vec2(1.0, 1.0), period), f.x), f.y);
}

// [along], [across]: u desde la cámara, a favor del viento y de costado;
// [here]: el casillero de la cámara (da la vuelta cada 64).
float WindPatch(float along, float across, vec2 here) {
  vec2 p = vec2(along / 4.5, across / 13.0) + here;
  p.x += 0.35 * sin(p.y * 2.0 * 3.14159265 * 0.5);
  // Un vaivén de fondo: siempre viene otra ola detrás; el ruido la rompe.
  float n = 0.45 * WindNoise(p, 64.0) + 0.25 * WindNoise(p * 2.0, 128.0) + 0.3 * (0.5 + 0.5 * sin(p.x * 3.14159265));
  return smoothstep(0.48, 0.74, n);
}
