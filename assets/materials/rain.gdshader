// Lluvia y nieve (`docs/specs/clima.md` §10.3): gotas solo alrededor de la
// cámara, en una caja de lado B que la sigue, y en UNA sola malla fija
// (un rectángulo por gota). La CPU no toca las gotas: Dart pasa cuánto
// se movió el aire ([shift]) y el shader envuelve cada gota dentro de la
// caja (mod), así las gotas quedan quietas en el mundo y caen.
//
// Atributos: position = dónde está la gota dentro de la caja (0..B);
// color.r = punta (0 cola, 1 cabeza), color.g = lado (−1 / +1),
// color.b y color.a = dos azares de la gota (0..1).
//
// Sale de `rain.fmat` con `tools/fmat2gd.py`.
shader_type spatial;
render_mode cull_disabled, world_vertex_coords, fog_disabled, ambient_light_disabled, unshaded, blend_premul_alpha, depth_draw_always, shadows_disabled;

#include "motor.gdshaderinc"

uniform vec3 u_center = vec3(0.0);
uniform vec3 u_shift = vec3(0.0);
uniform vec3 u_velocity = vec3(0.0, -3.0, 0.0);
uniform vec4 u_params = vec4(7.0, 0.0, 0.0, 0.12);
uniform vec4 u_tint = vec4(0.7, 0.75, 0.8, 0.35);
uniform float u_time = 0.0;
uniform vec4 u_shelter_axis1 = vec4(1.0, 0.0, 0.0, 8.0);
uniform vec4 u_shelter_axis2 = vec4(0.0, 0.0, 1.0, 4.0);
uniform vec3 u_shelter_origin = vec3(0.0);
uniform vec3 u_shelter_up = vec3(0.0, 1.0, 0.0);
uniform vec4 u_shelter_q0 = vec4(-4.0);
uniform vec4 u_shelter_q1 = vec4(-4.0);
uniform vec4 u_shelter_q2 = vec4(-4.0);
uniform vec4 u_shelter_q3 = vec4(-4.0);
uniform vec4 u_shelter_q4 = vec4(-4.0);
uniform vec4 u_shelter_q5 = vec4(-4.0);
uniform vec4 u_shelter_q6 = vec4(-4.0);
uniform vec4 u_shelter_q7 = vec4(-4.0);
uniform vec4 u_shelter_q8 = vec4(-4.0);
uniform vec4 u_shelter_q9 = vec4(-4.0);
uniform vec4 u_shelter_q10 = vec4(-4.0);
uniform vec4 u_shelter_q11 = vec4(-4.0);
uniform vec4 u_shelter_q12 = vec4(-4.0);
uniform vec4 u_shelter_q13 = vec4(-4.0);
uniform vec4 u_shelter_q14 = vec4(-4.0);
uniform vec4 u_shelter_q15 = vec4(-4.0);
uniform vec4 u_shelter_q16 = vec4(-4.0);
uniform vec4 u_shelter_q17 = vec4(-4.0);
uniform vec4 u_shelter_q18 = vec4(-4.0);
uniform vec4 u_shelter_q19 = vec4(-4.0);
uniform vec4 u_shelter_q20 = vec4(-4.0);
uniform vec4 u_shelter_q21 = vec4(-4.0);
uniform vec4 u_shelter_q22 = vec4(-4.0);
uniform vec4 u_shelter_q23 = vec4(-4.0);
uniform vec4 u_shelter_q24 = vec4(-4.0);
uniform vec4 u_shelter_q25 = vec4(-4.0);
uniform vec4 u_shelter_q26 = vec4(-4.0);
uniform vec4 u_shelter_q27 = vec4(-4.0);
uniform vec4 u_shelter_q28 = vec4(-4.0);
uniform vec4 u_shelter_q29 = vec4(-4.0);
uniform vec4 u_shelter_q30 = vec4(-4.0);
uniform vec4 u_shelter_q31 = vec4(-4.0);
uniform vec4 u_shelter_q32 = vec4(-4.0);
uniform vec4 u_shelter_q33 = vec4(-4.0);
uniform vec4 u_shelter_q34 = vec4(-4.0);
uniform vec4 u_shelter_q35 = vec4(-4.0);
uniform vec4 u_shelter_q36 = vec4(-4.0);
uniform vec4 u_shelter_q37 = vec4(-4.0);
uniform vec4 u_shelter_q38 = vec4(-4.0);
uniform vec4 u_shelter_q39 = vec4(-4.0);
uniform vec4 u_shelter_q40 = vec4(-4.0);
uniform vec4 u_shelter_q41 = vec4(-4.0);
uniform vec4 u_shelter_q42 = vec4(-4.0);
uniform vec4 u_shelter_q43 = vec4(-4.0);
uniform vec4 u_shelter_q44 = vec4(-4.0);
uniform vec4 u_shelter_q45 = vec4(-4.0);
uniform vec4 u_shelter_q46 = vec4(-4.0);
uniform vec4 u_shelter_q47 = vec4(-4.0);
uniform vec4 u_shelter_q48 = vec4(-4.0);
uniform vec4 u_shelter_q49 = vec4(-4.0);
uniform vec4 u_shelter_q50 = vec4(-4.0);
uniform vec4 u_shelter_q51 = vec4(-4.0);
uniform vec4 u_shelter_q52 = vec4(-4.0);
uniform vec4 u_shelter_q53 = vec4(-4.0);
uniform vec4 u_shelter_q54 = vec4(-4.0);
uniform vec4 u_shelter_q55 = vec4(-4.0);
uniform vec4 u_shelter_q56 = vec4(-4.0);
uniform vec4 u_shelter_q57 = vec4(-4.0);
uniform vec4 u_shelter_q58 = vec4(-4.0);
uniform vec4 u_shelter_q59 = vec4(-4.0);
uniform vec4 u_shelter_q60 = vec4(-4.0);
uniform vec4 u_shelter_q61 = vec4(-4.0);
uniform vec4 u_shelter_q62 = vec4(-4.0);
uniform vec4 u_shelter_q63 = vec4(-4.0);

// Lo que `vertex()` le pasa a `fragment()`.
varying vec4 wl_v0;
varying vec4 wl_v1;
varying vec4 wl_v2;
#define v_position wl_v0.xyz
#define v_normal wl_v1.xyz
#define v_rain_alpha wl_v0.w
#define v_rain_uv wl_v2.xy

// ── Vértice ──

struct Vtx {
  float rain_alpha;
  vec2 rain_uv;
};

// Los techos de la lluvia (`clima.md` §10.11). Un árbol de
// comparaciones en vez de `switch` (anda también en GLSL ES 1.0).
vec4 ShelterQuad(float k) {
  if (k < 31.5) {
    if (k < 15.5) {
      if (k < 7.5) {
        if (k < 3.5) {
          if (k < 1.5) {
            if (k < 0.5) {
              return u_shelter_q0;
            }
            return u_shelter_q1;
          }
          if (k < 2.5) {
            return u_shelter_q2;
          }
          return u_shelter_q3;
        }
        if (k < 5.5) {
          if (k < 4.5) {
            return u_shelter_q4;
          }
          return u_shelter_q5;
        }
        if (k < 6.5) {
          return u_shelter_q6;
        }
        return u_shelter_q7;
      }
      if (k < 11.5) {
        if (k < 9.5) {
          if (k < 8.5) {
            return u_shelter_q8;
          }
          return u_shelter_q9;
        }
        if (k < 10.5) {
          return u_shelter_q10;
        }
        return u_shelter_q11;
      }
      if (k < 13.5) {
        if (k < 12.5) {
          return u_shelter_q12;
        }
        return u_shelter_q13;
      }
      if (k < 14.5) {
        return u_shelter_q14;
      }
      return u_shelter_q15;
    }
    if (k < 23.5) {
      if (k < 19.5) {
        if (k < 17.5) {
          if (k < 16.5) {
            return u_shelter_q16;
          }
          return u_shelter_q17;
        }
        if (k < 18.5) {
          return u_shelter_q18;
        }
        return u_shelter_q19;
      }
      if (k < 21.5) {
        if (k < 20.5) {
          return u_shelter_q20;
        }
        return u_shelter_q21;
      }
      if (k < 22.5) {
        return u_shelter_q22;
      }
      return u_shelter_q23;
    }
    if (k < 27.5) {
      if (k < 25.5) {
        if (k < 24.5) {
          return u_shelter_q24;
        }
        return u_shelter_q25;
      }
      if (k < 26.5) {
        return u_shelter_q26;
      }
      return u_shelter_q27;
    }
    if (k < 29.5) {
      if (k < 28.5) {
        return u_shelter_q28;
      }
      return u_shelter_q29;
    }
    if (k < 30.5) {
      return u_shelter_q30;
    }
    return u_shelter_q31;
  }
  if (k < 47.5) {
    if (k < 39.5) {
      if (k < 35.5) {
        if (k < 33.5) {
          if (k < 32.5) {
            return u_shelter_q32;
          }
          return u_shelter_q33;
        }
        if (k < 34.5) {
          return u_shelter_q34;
        }
        return u_shelter_q35;
      }
      if (k < 37.5) {
        if (k < 36.5) {
          return u_shelter_q36;
        }
        return u_shelter_q37;
      }
      if (k < 38.5) {
        return u_shelter_q38;
      }
      return u_shelter_q39;
    }
    if (k < 43.5) {
      if (k < 41.5) {
        if (k < 40.5) {
          return u_shelter_q40;
        }
        return u_shelter_q41;
      }
      if (k < 42.5) {
        return u_shelter_q42;
      }
      return u_shelter_q43;
    }
    if (k < 45.5) {
      if (k < 44.5) {
        return u_shelter_q44;
      }
      return u_shelter_q45;
    }
    if (k < 46.5) {
      return u_shelter_q46;
    }
    return u_shelter_q47;
  }
  if (k < 55.5) {
    if (k < 51.5) {
      if (k < 49.5) {
        if (k < 48.5) {
          return u_shelter_q48;
        }
        return u_shelter_q49;
      }
      if (k < 50.5) {
        return u_shelter_q50;
      }
      return u_shelter_q51;
    }
    if (k < 53.5) {
      if (k < 52.5) {
        return u_shelter_q52;
      }
      return u_shelter_q53;
    }
    if (k < 54.5) {
      return u_shelter_q54;
    }
    return u_shelter_q55;
  }
  if (k < 59.5) {
    if (k < 57.5) {
      if (k < 56.5) {
        return u_shelter_q56;
      }
      return u_shelter_q57;
    }
    if (k < 58.5) {
      return u_shelter_q58;
    }
    return u_shelter_q59;
  }
  if (k < 61.5) {
    if (k < 60.5) {
      return u_shelter_q60;
    }
    return u_shelter_q61;
  }
  if (k < 62.5) {
    return u_shelter_q62;
  }
  return u_shelter_q63;
}

float ShelterCell(float i, float j) {
  i = clamp(i, 0.0, 15.0);
  j = clamp(j, 0.0, 15.0);
  float qi = floor(i / 4.0 + 0.01);
  vec4 q = ShelterQuad(j * 4.0 + qi);
  float c = i - qi * 4.0;
  return c < 1.5 ? (c < 0.5 ? q.x : q.y) : (c < 2.5 ? q.z : q.w);
}

// El techo (u) en g, en columnas desde la esquina del mapa (la columna
// i tiene su centro en i + 0,5), interpolado entre columnas.
float ShelterRoof(vec2 g) {
  vec2 f = g - 0.5;
  vec2 b = floor(f);
  vec2 t = f - b;
  float a = mix(ShelterCell(b.x, b.y), ShelterCell(b.x + 1.0, b.y), t.x);
  float c = mix(ShelterCell(b.x, b.y + 1.0),
                ShelterCell(b.x + 1.0, b.y + 1.0), t.x);
  return mix(a, c, t.y);
}

// Cuánto se ve una gota en d = p − shelter_origin (0 bajo techo, 1 al
// aire): cuatro muestras a 0,3 u alrededor (como `RainShelter.openAt`),
// así la cortina de la boca de un túnel o del borde de un techo se
// funde en vez de cortarse.
float ShelterOpen(vec3 d) {
  float span = u_shelter_axis1.w;
  float cell = span / 16.0;
  vec2 g = (vec2(dot(d, u_shelter_axis1.xyz),
                 dot(d, u_shelter_axis2.xyz)) + 0.5 * span) /
           cell;
  float h = dot(d, u_shelter_up);
  float o = 0.3 / cell;
  float s = smoothstep(-0.05, 0.25, h - ShelterRoof(g + vec2(o, o))) +
            smoothstep(-0.05, 0.25, h - ShelterRoof(g + vec2(-o, o))) +
            smoothstep(-0.05, 0.25, h - ShelterRoof(g + vec2(o, -o))) +
            smoothstep(-0.05, 0.25, h - ShelterRoof(g + vec2(-o, -o)));
  return 0.25 * s;
}

void Vertex(inout Vtx vx, inout VertexInputs vertex) {
  float box = u_params.x;
  float snow = u_params.z;
  float seed = vertex.color.b;
  float seed2 = vertex.color.a;
  vec3 rel = mod(vertex.position - u_shift, vec3(box)) -
             vec3(0.5 * box);
  // Copos: vaivén lento, cada uno a su ritmo.
  float t = u_time;
  rel += snow * 0.09 *
         vec3(sin(t * 1.3 + seed * 40.0), sin(t * 0.7 + seed2 * 23.0) * 0.4,
              cos(t * 1.1 + seed2 * 40.0));
  vec3 p = u_center + rel;
  vec3 up = normalize(u_center);
  vec3 v = u_velocity;
  float speed = length(v);
  vec3 dir = speed > 1e-4 ? v / speed : -up;
  vec3 to_cam = -rel;
  float dist = length(rel);
  vec3 across = normalize(cross(dir, to_cam) + vec3(1e-6, 2e-6, 3e-6));
  // La nieve es un cuadradito que mira a la cámara.
  vec3 face_up = normalize(cross(across, to_cam) + vec3(3e-6, 1e-6, 2e-6));
  vec3 along = normalize(mix(dir, face_up, snow));
  float len = mix(u_params.w * (0.7 + 0.6 * seed2),
                  0.014 * (0.7 + 0.6 * seed2), snow);
  // Ancho casi fijo en píxeles: de lejos no se vuelve un hilo que
  // parpadea.
  float width = mix(0.0012, 0.007, snow) * (0.7 + 0.6 * seed) *
                max(1.0, dist / 1.6);
  p += along * (vertex.color.r - 0.5) * len + across * vertex.color.g * width;
  // Cuántas se ven: la lluvia fina deja ver unas pocas.
  float show = step(seed, u_params.y);
  // Se apagan en el borde de la caja (no se ven aparecer) y muy cerca
  // de la cámara (no tapan la vista).
  float fade = (1.0 - smoothstep(0.36 * box, 0.5 * box, dist)) *
               smoothstep(0.12, 0.45, dist);
  // Bajo techo no caen (`clima.md` §10.11): se mira el centro de la gota.
  float open = show * fade > 0.0
      ? ShelterOpen(u_center + rel -
                    u_shelter_origin)
      : 0.0;
  vx.rain_alpha = show * fade * open;
  vx.rain_uv = vec2(vertex.color.r, vertex.color.g);
  // La que no se ve no se dibuja: sus cuatro puntas van al mismo lugar.
  vertex.world_position = vx.rain_alpha < 0.004 ? u_center : p;
}

void vertex() {
  Vtx vx;
  VertexInputs vertex = WlVertexInputs(VERTEX, NORMAL, UV, UV2, CUSTOM0, CUSTOM1 * COLOR,
      MODEL_MATRIX, CAMERA_POSITION_WORLD);
  Vertex(vx, vertex);
  VERTEX = vertex.world_position;
  WL_POSITION
  NORMAL = vertex.world_normal;
  v_position = vertex.world_position;
  v_normal = vertex.world_normal;
  v_rain_alpha = vx.rain_alpha;
  v_rain_uv = vx.rain_uv;
}

// ── Píxel ──

struct Pix {
  vec3 world_position;
  vec3 world_normal;
  vec3 view_direction;
  vec3 view_vector;
  vec4 vertex_color;
  vec4 frag_coord;
  vec4 camera_position;
  vec2 screen_uv;
  vec2 uv;
  vec2 uv1;
  float view_depth;
  bool front_facing;
  bool dead;
  float rain_alpha;
  vec2 rain_uv;
};

void Surface(inout Pix pix, inout MaterialInputs material) {
  float snow = u_params.z;
  // Gota: un trazo que se afina en las puntas y en los lados.
  float streak = sin(3.14159 * pix.rain_uv.x) * (1.0 - abs(pix.rain_uv.y));
  // Copo: un puntito redondo.
  vec2 c = vec2(pix.rain_uv.x * 2.0 - 1.0, pix.rain_uv.y);
  float flake = 1.0 - smoothstep(0.4, 1.0, length(c));
  float shape = mix(streak, flake, snow);
  vec3 color = mix(u_tint.rgb,
                   vec3(0.95, 0.97, 1.0) * max(u_tint.r, 0.4) * 1.4,
                   snow);
  float a = u_tint.a * pix.rain_alpha * shape *
            mix(1.0, 2.2, snow);
  if (a < 0.004) { pix.dead = true; return; }
  material.base_color = vec4(color, a);
}

void fragment() {
  Pix pix;
  pix.world_position = v_position;
  pix.front_facing = (FRONT_FACING == (determinant(mat3(MODEL_MATRIX)) < 0.0));
  pix.dead = false;
  pix.world_normal = normalize(v_normal) * ((FRONT_FACING == (determinant(mat3(MODEL_MATRIX)) < 0.0)) ? 1.0 : -1.0);
  pix.frag_coord = FRAGCOORD;
  pix.camera_position = vec4(CAMERA_POSITION_WORLD, 1.0);
  pix.view_vector = pix.camera_position.xyz - v_position;
  pix.view_direction = normalize(pix.view_vector);
  pix.screen_uv = SCREEN_UV;
  pix.view_depth = -(VIEW_MATRIX * vec4(v_position, 1.0)).z;
  pix.rain_alpha = v_rain_alpha;
  pix.rain_uv = v_rain_uv;
  MaterialInputs material = InitMaterialInputs(pix.world_normal);
  Surface(pix, material);
  if (pix.dead) discard;
  float a = material.base_color.a;
  vec4 color = ApplyFog(vec4(material.base_color.rgb * a, a), v_position, pix.camera_position.xyz);
  ALBEDO = color.rgb;
  ALPHA = color.a;
}
