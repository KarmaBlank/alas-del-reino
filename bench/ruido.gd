class_name RuidoGd
static func h(s: int, x: int, y: int, z: int) -> float:
	var n: int = (s ^ x ^ y ^ z) * 0x27d4eb2d & 0xffffffff
	n = (n * n) & 0xffffffff
	n ^= n >> 15
	return float(n & 0xffff) / 32767.5 - 1.0
static func f(t: float) -> float:
	return t * t * (3.0 - 2.0 * t)
static func ruido(s: int, x: float, y: float, z: float) -> float:
	var x0: int = floori(x); var y0: int = floori(y); var z0: int = floori(z)
	var u: float = f(x - x0); var v: float = f(y - y0); var w: float = f(z - z0)
	var a: int = x0 * 501125321; var b: int = y0 * 1136930381; var c: int = z0 * 1720413743
	var a1: int = a + 501125321; var b1: int = b + 1136930381; var c1: int = c + 1720413743
	var p: float = lerpf(lerpf(h(s,a,b,c), h(s,a1,b,c), u), lerpf(h(s,a,b1,c), h(s,a1,b1,c), u), v)
	var q: float = lerpf(lerpf(h(s,a,b,c1), h(s,a1,b,c1), u), lerpf(h(s,a,b1,c1), h(s,a1,b1,c1), u), v)
	return lerpf(p, q, w)
static func corre(n: int) -> float:
	var t: float = 0.0
	for i: int in n:
		t += ruido(42, i * 0.137, i * 0.071, i * 0.053)
	return t
