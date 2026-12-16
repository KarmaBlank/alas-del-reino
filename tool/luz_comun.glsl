  // luz_comun:inicio — copia de `tool/luz_comun.glsl` (la
  // escribe `dart run tool/luz_comun.dart`; no se edita aquí). La luz
  // común de terreno, pasto y follaje (`docs/specs/iluminacion.md`).

  // §2 Ambiente de dos hemisferios: lo que mira hacia arriba recibe el
  // cielo; lo que mira de lado o hacia abajo, el rebote cálido del suelo
  // soleado. [n]: la normal; [up]: el «arriba» del planeta.
  vec3 LcHemi(vec3 n, vec3 up, vec3 sky, vec3 bounce) {
    float k = clamp(dot(n, up) * 0.5 + 0.5, 0.0, 1.0);
    return mix(bounce, sky, smoothstep(0.15, 1.0, k));
  }

  // §2 El velo de la sombra no es gris: el color del cielo con el brillo
  // [lum] (antes `vec3(lum)`). Una sombra al sol de día queda azulada.
  vec3 LcVeil(vec3 sky, float lum) {
    return sky * (lum / max(dot(sky, vec3(0.299, 0.587, 0.114)), 1e-3));
  }

  // §4 Contraluz: cuánta luz atraviesa una hoja o brizna con el sol detrás
  // (mirando desde [to_frag], de la cámara al píxel, hacia [sun]).
  float LcThrough(vec3 to_frag, vec3 sun) {
    float k = max(dot(to_frag, sun), 0.0);
    return k * k * k;
  }

  // §4 La luz que atraviesa sale lima: el sol filtrado por la clorofila.
  vec3 LcLime(vec3 sun_color) {
    return sun_color * vec3(0.85, 1.0, 0.42);
  }

  // §1 El borde de pigmento de la acuarela, sin derivadas: donde la cara
  // pasa de mirar al sol a darle la espalda ([ndl] = n · sol).
  float LcTerminator(float ndl) {
    return 1.0 - smoothstep(0.0, 0.18, abs(ndl));
  }
  // §5 Contraste de temperatura (BotW): lo que da el sol, más cálido y un
  // poco más fuerte ([direct]: la luz directa del sol); la sombra,
  // levantada con el color del cielo sobre el propio ([albedo]): azul
  // verdosa y nunca apagada. [lit]: cuánto sol recibe (0 en la sombra
  // proyectada y del lado oscuro); [open]: 0 en la cueva.
  vec3 LcTemperature(vec3 color, vec3 direct, vec3 albedo, vec3 sky,
                     float lit, float open) {
    return color + direct * (vec3(0.16, 0.08, -0.02) * open) +
        albedo * sky * (0.28 * (1.0 - lit) * open);
  }
  // luz_comun:fin
