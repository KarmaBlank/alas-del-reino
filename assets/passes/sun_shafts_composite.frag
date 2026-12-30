// Rayos de sol entre las nubes, paso 3: sumarlos a la escena
// (`clouds.md` §8.2.8). Luz dorada que solo aclara (nunca oscurece),
// reescalada con filtro lineal desde el cuarto de resolución.
//
// También pone el velo blanco de estar dentro de una nube de bollos
// (§8.2.5): parejo, más espeso con la distancia, nunca más del 55 %.
// Los bollos no reciben la niebla del motor, por eso va aquí.

uniform sampler2D input_color;
uniform highp sampler2D input_depth;
uniform sampler2D shafts;

uniform ShaftComposite {
  vec4 color;  // rgb: el dorado del sol, w: fuerza total
  vec4 veil;   // rgb: el blanco de adentro, w: cuánto (0..0.55)
}
sc;

in vec2 v_uv;
out vec4 frag_color;

void main() {
  vec4 scene = texture(input_color, v_uv);
  float s = texture(shafts, v_uv).r * sc.color.w;
  // Los rayos viven en el aire lejano: sobre el pasto y lo cercano no
  // dejan velo (con el cielo despejado se volvía una niebla lechosa).
  highp float depth = texture(input_depth, v_uv).r;
  s *= smoothstep(40.0, 450.0, depth);
  // Suma suave: lo ya brillante sube menos (no quema el blanco).
  vec3 add = sc.color.rgb * s;
  vec3 color = scene.rgb + add * (1.0 - scene.rgb * 0.6);
  if (sc.veil.w > 0.0) {
    highp float d = depth;
    // Lo pegado a ti apenas; a ~40 u ya casi todo el velo.
    float v = sc.veil.w * (0.35 + 0.65 * (1.0 - exp(-d * 0.05)));
    color = mix(color, sc.veil.rgb, v);
  }
  frag_color = vec4(color, scene.a);
}
