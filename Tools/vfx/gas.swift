// A small gas solver on the GPU, for explosions and smoke. make_blasts.py says what bursts where and turns the pictures into sheets; nothing in here knows about grenades.
//   gas <job.json> <folder>      reads steps.f32, jets.f32, swirl.f32 from the folder, writes shots.f32: picture after picture, each 10 planes of numbers (see `view` below)
// Metres, seconds, y up, the eye looks along -z from far away and a little down. Ground at y = 0. (dust, soot, heat) sit in the middle of the cells, each part of the speed on the cell's lower side in its own direction.
// One step: jets blow into the grid, forces, pressure (coarse grids first), then everything drifts along (MacCormack). For a picture the light is pushed through the gas slice by slice, spreading as it goes.
import Foundation
import Metal

let code = """
#include <metal_stdlib>
using namespace metal;
struct P { float dt, time, buoy, conf, turb, turbSize, settle, cool, fadeDust, fadeSoot, drag, grip, y0, floor, x0, z0; float h; uint nx, ny, nz; };
struct Jet { float4 a, b, v, q; };                 // a: from, radius. b: to, how fast the gas swells (1/s). v: speed, how much of it is taken over. q: dust, soot, heat, raggedness
struct Light { int axis, sign; float2 tilt; float spread, thin; int k, n; float h; };
struct Eye { float x0, y0, w, tall; uint px, py, plane, first; float h, dust, soot; uint nx, ny, nz; float down; };
constexpr sampler Edge(coord::normalized, address::clamp_to_edge, filter::linear);
constexpr sampler Zero(coord::normalized, address::clamp_to_zero, filter::linear);
constexpr sampler Tile(coord::normalized, address::repeat, filter::linear);
#define AT uint3 i [[thread_position_in_grid]]
static float3 wind(texture3d<float> U, float3 x, float3 inv) { return float3(U.sample(Edge, (x + float3(0.5, 0, 0)) * inv).x, U.sample(Edge, (x + float3(0, 0.5, 0)) * inv).y, U.sample(Edge, (x + float3(0, 0, 0.5)) * inv).z); }
static float3 back(texture3d<float> U, float3 x, float3 inv, float d) { float3 u = wind(U, x, inv); u = wind(U, x - u * d * 0.5, inv); return x - u * d; }
static float3 side(int k) { return float3(k == 0, k == 1, k == 2) * 0.5; }

kernel void drift(texture3d<float> U [[texture(0)]], texture3d<float> Q [[texture(1)]], texture3d<float, access::write> O [[texture(2)]], constant P& p [[buffer(0)]], constant float& way [[buffer(1)]], AT)
{ float3 inv = 1 / float3(p.nx, p.ny, p.nz); O.write(Q.sample(Zero, back(U, float3(i) + 0.5, inv, way * p.dt / p.h) * inv), i); }
kernel void driftSpeed(texture3d<float> U [[texture(0)]], texture3d<float> Q [[texture(1)]], texture3d<float, access::write> O [[texture(2)]], constant P& p [[buffer(0)]], constant float& way [[buffer(1)]], AT)
{ float3 inv = 1 / float3(p.nx, p.ny, p.nz); float4 o = 0; for (int k = 0; k < 3; k++) o[k] = Q.sample(Edge, (back(U, float3(i) + 0.5 - side(k), inv, way * p.dt / p.h) + side(k)) * inv)[k]; O.write(o, i); }
static void range(texture3d<float> Q, float3 b, int3 top, thread float4& lo, thread float4& hi) { int3 c = int3(floor(b - 0.5)); lo = 1e9; hi = -1e9; for (int k = 0; k < 8; k++) { float4 q = Q.read(uint3(clamp(c + int3(k & 1, k >> 1 & 1, k >> 2), int3(0), top))); lo = min(lo, q); hi = max(hi, q); } }
kernel void mend(texture3d<float> U [[texture(0)]], texture3d<float> Q [[texture(1)]], texture3d<float> Once [[texture(2)]], texture3d<float> Again [[texture(3)]], texture3d<float, access::write> O [[texture(4)]], constant P& p [[buffer(0)]], constant float& sharp [[buffer(1)]], AT)
{ float3 n = float3(p.nx, p.ny, p.nz); float4 lo, hi; range(Q, back(U, float3(i) + 0.5, 1 / n, p.dt / p.h), int3(n) - 1, lo, hi); O.write(clamp(Once.read(i) + sharp * 0.5 * (Q.read(i) - Again.read(i)), lo, hi), i); }
kernel void mendSpeed(texture3d<float> U [[texture(0)]], texture3d<float> Q [[texture(1)]], texture3d<float> Once [[texture(2)]], texture3d<float> Again [[texture(3)]], texture3d<float, access::write> O [[texture(4)]], constant P& p [[buffer(0)]], constant float& sharp [[buffer(1)]], AT)
{
    float3 n = float3(p.nx, p.ny, p.nz); float4 lo, hi, o = Once.read(i) + sharp * 0.5 * (Q.read(i) - Again.read(i));
    for (int k = 0; k < 3; k++) { range(Q, back(U, float3(i) + 0.5 - side(k), 1 / n, p.dt / p.h) + side(k), int3(n) - 1, lo, hi); o[k] = clamp(o[k], lo[k], hi[k]); } O.write(o, i);
}
static float3 at(texture3d<float> U, int3 i, int3 n) // the speed in the middle of a cell
{
    uint3 c = uint3(clamp(i, int3(0), n - 1)), up = min(c + 1, uint3(n - 1)); float3 u = U.read(c).xyz, v = float3(U.read(uint3(up.x, c.yz)).x, U.read(uint3(c.x, up.y, c.z)).y, U.read(uint3(c.xy, up.z)).z); return (u + v) * 0.5;
}
kernel void curl(texture3d<float> U [[texture(0)]], texture3d<float, access::write> W [[texture(1)]], constant P& p [[buffer(0)]], AT)
{
    int3 c = int3(i), n = int3(p.nx, p.ny, p.nz), X(1, 0, 0), Y(0, 1, 0), Z(0, 0, 1); float3 dx = at(U, c + X, n) - at(U, c - X, n), dy = at(U, c + Y, n) - at(U, c - Y, n), dz = at(U, c + Z, n) - at(U, c - Z, n);
    float3 w = float3(dy.z - dz.y, dz.x - dx.z, dx.y - dy.x) * 0.5 / p.h; W.write(float4(w, length(w)), i);
}
kernel void force(texture3d<float> U [[texture(0)]], texture3d<float> W [[texture(1)]], texture3d<float> Q [[texture(2)]], texture3d<float> Swirl [[texture(3)]], texture3d<float, access::write> O [[texture(4)]], constant P& p [[buffer(0)]], AT)
{
    float3 n = float3(p.nx, p.ny, p.nz), x = float3(i) + 0.5, inv = 1 / n; float3 u = at(U, int3(i), int3(n)); float4 q = Q.read(i); float4 w = W.read(i); float3 e = float3(inv.x, 0, 0), f = float3(0, inv.y, 0), g = float3(0, 0, inv.z);
    float3 N = float3(W.sample(Edge, x * inv + e).w - W.sample(Edge, x * inv - e).w, W.sample(Edge, x * inv + f).w - W.sample(Edge, x * inv - f).w, W.sample(Edge, x * inv + g).w - W.sample(Edge, x * inv - g).w); N /= length(N) + 1e-3;
    float gas = saturate((q.x + q.y) * 3); float3 a = p.conf * p.h * cross(N, w.xyz) * gas; a.y += p.buoy * q.z - p.settle * q.x;
    float3 m = x * p.h; float3 s = Swirl.sample(Tile, m / p.turbSize + float3(0.13, 0.31, 0.07) * p.time).xyz + 0.6 * Swirl.sample(Tile, m / p.turbSize * 2.3 + float3(0.4, 0.2, 0.6) - p.time * float3(0.2, 0.05, 0.11)).xyz;
    a += p.turb * s * gas * (0.25 + min(length(u), 6.0) * 0.3) - p.drag * u; O.write(float4(a, 0), i);
}
kernel void hand(texture3d<float> U [[texture(0)]], texture3d<float> F [[texture(1)]], texture3d<float, access::write> O [[texture(2)]], constant P& p [[buffer(0)]], AT)
{
    float3 n = float3(p.nx, p.ny, p.nz), x = float3(i) + 0.5, f = F.read(i).xyz, g = float3(F.read(uint3(max(int(i.x) - 1, 0), i.yz)).x, F.read(uint3(i.x, max(int(i.y) - 1, 0), i.z)).y, F.read(uint3(i.xy, max(int(i.z) - 1, 0))).z);
    float3 u = U.read(i).xyz + p.dt * 0.5 * (f + g), d = min(x, n - x) / 6; if (i.y < 2) u.xz *= exp(-p.grip * p.dt); u *= mix(0.9, 1.0, saturate(min(d.x, d.z))); if (i.y == 0 && p.floor > 0) u.y = 0; O.write(float4(u, 0), i);
}
kernel void blow(texture3d<float, access::read_write> U [[texture(0)]], texture3d<float, access::read_write> Q [[texture(1)]], texture3d<float, access::read_write> D [[texture(2)]], texture3d<float> Swirl [[texture(3)]], constant P& p [[buffer(0)]], constant Jet& e [[buffer(1)]], constant uint3& from [[buffer(2)]], uint3 g [[thread_position_in_grid]])
{
    uint3 i = g + from; if (any(i >= uint3(p.nx, p.ny, p.nz))) return; float3 mid = (float3(i) + 0.5) * p.h + float3(p.x0, p.y0, p.z0), ab = e.b.xyz - e.a.xyz; float K[4];
    for (int k = 0; k < 4; k++)
    {
        float3 x = k < 3 ? mid - side(k) * p.h : mid; float t = saturate(dot(x - e.a.xyz, ab) / max(dot(ab, ab), 1e-9)), r = length(x - e.a.xyz - ab * t) / e.a.w;
        r *= max(0.7, 1 + e.q.w * (0.55 * Swirl.sample(Tile, x * 0.45 + e.q.w * 7.1).w + 0.35 * Swirl.sample(Tile, x * 1.7 + e.q.w * 3.3).w)); K[k] = smoothstep(1.0, 0.45, r);
    }
    float4 q = Q.read(i); q.xyz = max(q.xyz, e.q.xyz * K[3]); Q.write(q, i); D.write(float4(max(D.read(i).x, K[3] * e.b.w)), i);
    float3 u = U.read(i).xyz; for (int k = 0; k < 3; k++) u[k] = mix(u[k], e.v[k], saturate(K[k] * e.v.w)); U.write(float4(u, 0), i);
}
kernel void spread(texture3d<float> U [[texture(0)]], texture3d<float> D [[texture(1)]], texture3d<float, access::write> O [[texture(2)]], constant P& p [[buffer(0)]], AT)
{
    uint3 c = i, up = min(c + 1, uint3(p.nx, p.ny, p.nz) - 1); float3 u = U.read(i).xyz, v = float3(U.read(uint3(up.x, c.yz)).x, U.read(uint3(c.x, up.y, c.z)).y, U.read(uint3(c.xy, up.z)).z);
    O.write(float4(dot(v - u, float3(1)) / p.h - D.read(i).x), i);
}
kernel void coarse(texture3d<float> A [[texture(0)]], texture3d<float, access::write> O [[texture(1)]], AT) { float s = 0; for (uint k = 0; k < 8; k++) s += A.read(i * 2 + uint3(k & 1, k >> 1 & 1, k >> 2)).x; O.write(float4(s / 8), i); }
kernel void fine(texture3d<float> A [[texture(0)]], texture3d<float, access::write> O [[texture(1)]], AT) { O.write(A.sample(Edge, (float3(i) + 0.5) / float3(O.get_width(), O.get_height(), O.get_depth())), i); }
kernel void relax(texture3d<float> A [[texture(0)]], texture3d<float> D [[texture(1)]], texture3d<float, access::write> O [[texture(2)]], constant float& h [[buffer(0)]], AT)
{
    int3 n = int3(A.get_width(), A.get_height(), A.get_depth()), c = int3(i); float s = 0;
    s += c.x > 0 ? A.read(uint3(c - int3(1, 0, 0))).x : 0; s += c.x < n.x - 1 ? A.read(uint3(c + int3(1, 0, 0))).x : 0; s += c.y > 0 ? A.read(uint3(c - int3(0, 1, 0))).x : h > 0 ? A.read(i).x : 0; // a floor, or open air below s += c.y < n.y - 1 ? A.read(uint3(c + int3(0, 1, 0))).x : 0; s += c.z > 0 ? A.read(uint3(c - int3(0, 0, 1))).x : 0; s += c.z < n.z - 1 ? A.read(uint3(c + int3(0, 0, 1))).x : 0;
    O.write(float4((s - h * h * D.read(i).x) / 6), i);
}
kernel void push(texture3d<float> U [[texture(0)]], texture3d<float> A [[texture(1)]], texture3d<float, access::write> O [[texture(2)]], constant P& p [[buffer(0)]], AT)
{
    float m = A.read(i).x; float3 l = float3(i.x > 0 ? A.read(i - uint3(1, 0, 0)).x : 0, i.y > 0 ? A.read(i - uint3(0, 1, 0)).x : m * p.floor, i.z > 0 ? A.read(i - uint3(0, 0, 1)).x : 0);
    float3 u = U.read(i).xyz - (m - l) / p.h; if (i.y == 0 && p.floor > 0) u.y = 0; O.write(float4(u, 0), i);
}
// Gas thins out unevenly: that opens holes and leaves wisps.
kernel void age(texture3d<float> Q [[texture(0)]], texture3d<float> Swirl [[texture(1)]], texture3d<float, access::write> O [[texture(2)]], constant P& p [[buffer(0)]], AT)
{
    float3 x = (float3(i) + 0.5) * p.h + float3(p.x0, p.y0, p.z0); float hole = max(0.0, 1 + 1.1 * Swirl.sample(Tile, x * 0.22 + float3(0.02, -0.05, 0.03) * p.time).w + 0.9 * Swirl.sample(Tile, x * 0.6 - float3(0.03, 0.08, 0.02) * p.time).w);
    float4 q = Q.read(i); q.x *= exp(-p.fadeDust * hole * p.dt); q.y *= exp(-p.fadeSoot * hole * p.dt); q.z *= exp(-p.cool * p.dt * (0.4 + q.z)); float3 n = float3(p.nx, p.ny, p.nz), d = min(float3(i) + 0.5, n - float3(i) - 0.5) / 5; float edge = saturate(min(min(d.x, d.z), (n.y - float(i.y)) / 5)); q.xyz *= mix(0.8, 1.0, edge); O.write(q, i);
}
// The box doubles: what was the whole of it is now a part of it, `lift` old cells above the new floor.
kernel void zoom(texture3d<float> Q [[texture(0)]], texture3d<float, access::write> O [[texture(1)]], constant int& speed [[buffer(0)]], constant float& lift [[buffer(1)]], AT)
{
    float3 n = float3(O.get_width(), O.get_height(), O.get_depth()), inv = 1 / n, x = float3(float(i.x) + 0.5 - n.x / 2, float(i.y) + 0.5, float(i.z) + 0.5 - n.z / 2) * 2 + float3(n.x / 2, -lift, n.z / 2); if (speed == 0) { O.write(Q.sample(Zero, x * inv), i); return; }
    float4 o = 0; for (int k = 0; k < 3; k++) o[k] = Q.sample(Zero, (x - 2 * side(k) + side(k)) * inv)[k]; O.write(o, i);
}
kernel void wipe(texture3d<float, access::write> O [[texture(0)]], AT) { O.write(float4(0), i); }

// ---- the picture
kernel void thick(texture3d<float> Q [[texture(0)]], texture3d<float, access::write> O [[texture(1)]], constant Eye& e [[buffer(0)]], AT)
{ float4 q = Q.read(i); float s = q.x * e.dust + q.y * e.soot; O.write(float4(s, q.y * e.soot / max(q.x * e.dust + q.y * e.soot, 1e-4), q.z, 0), i); }
static uint3 place(constant Light& l, uint2 g) { uint k = l.sign > 0 ? l.k : l.n - 1 - l.k; return l.axis == 0 ? uint3(k, g) : l.axis == 1 ? uint3(g.x, k, g.y) : uint3(g, k); }
kernel void shine(texture2d<float> In [[texture(0)]], texture3d<float> S [[texture(1)]], texture2d<float, access::write> Out [[texture(2)]], texture3d<float, access::write> L [[texture(3)]], constant Light& l [[buffer(0)]], uint2 g [[thread_position_in_grid]])
{
    float2 inv = 1 / float2(In.get_width(), In.get_height()), c = (float2(g) + 0.5 - l.tilt) * inv, d = inv * l.spread; constexpr sampler One(coord::normalized, address::clamp_to_edge, filter::linear);
    float2 v = l.k == 0 ? float2(1) : 0.5 * In.sample(One, c).xy + 0.125 * (In.sample(One, c + float2(d.x, d.y * 0.4)).xy + In.sample(One, c + float2(-d.x, -d.y * 0.4)).xy + In.sample(One, c + float2(-d.x * 0.4, d.y)).xy + In.sample(One, c + float2(d.x * 0.4, -d.y)).xy);
    uint3 i = place(l, g); float s = S.read(i).x * l.h; float2 t = exp(-s * float2(1, l.thin)); L.write(float4(v * sqrt(t), 0, 0), i); Out.write(float4(v * t, 0, 0), g);
}
// Planes: 0 to 4 light from the right, left, top, bottom and the eye's side, 5 share of soot, 6 heat, 7 optical depth, 8 and 9 speed to the right and up. Everything but the depth is a mean over what the eye sees, weighted by how much of it reaches the eye.
kernel void view(texture3d<float> S [[texture(0)]], texture3d<float> L [[texture(1)]], texture3d<float> U [[texture(2)]], device float* o [[buffer(0)]], constant Eye& e [[buffer(1)]], uint2 g [[thread_position_in_grid]])
{
    float2 m = float2(e.x0 + (g.x + 0.5) / e.px * e.w, e.y0 + (e.py - g.y - 0.5) / e.py * e.tall); float3 inv = 1 / (float3(e.nx, e.ny, e.nz) * e.h); float2 q = m * inv.xy; uint at = g.y * e.px + g.x, N = e.px * e.py; float see = 1, sum = 0, deep = 0; float2 light = 0, mix = 0, move = 0;
    for (int z = int(e.nz) - 1; z >= 0; z--)
    {
        float away = (z + 0.5 - e.nz * 0.5) * e.h; float3 c = float3(q.x, q.y + away * e.down * inv.y, (z + 0.5) / e.nz); if (c.y < 0) break; // into the floor
        float4 s = S.sample(Zero, c); float t = s.x * e.h * sqrt(1 + e.down * e.down); if (t < 1e-5) continue; float a = 1 - exp(-t), w = see * a; see *= 1 - a; deep += t; sum += w;
        light += w * L.sample(Edge, c).xy; if (e.plane == 0) { mix += w * s.yz; float3 u = wind(U, c * float3(e.nx, e.ny, e.nz), 1 / float3(e.nx, e.ny, e.nz)); move += w * float2(u.x, u.y - u.z * e.down); } if (see < 0.002) { if (e.plane != 0) break; }
    }
    float k = 1 / max(sum, 1e-5); light *= k; o[(e.first + e.plane) * N + at] = 0.74 * light.x + 0.26 * light.y;
    if (e.plane == 0) { mix *= k; move *= k; o[(e.first + 5) * N + at] = mix.x; o[(e.first + 6) * N + at] = mix.y; o[(e.first + 7) * N + at] = deep; o[(e.first + 8) * N + at] = move.x; o[(e.first + 9) * N + at] = move.y; }
}
"""

struct Job: Decodable { var n: [Int], h: Float, jets: [Int], shots: [Int], px: [Int], view: [[Float]], kappa: [Float], spread: Float, thin: Float, zoom: [Int], down: Float }
struct Step { var v: (Float, Float, Float, Float, Float, Float, Float, Float, Float, Float, Float, Float, Float, Float, Float, Float); var h: Float; var nx, ny, nz: UInt32 }
struct Jet { var a, b, v, q: SIMD4<Float> }
struct Light { var axis, sign: Int32; var tilt: SIMD2<Float>; var spread, thin: Float; var k, n: Int32; var h: Float; var pad: Float = 0 }
struct Eye { var x0, y0, w, tall: Float; var px, py, plane, first: UInt32; var h, dust, soot: Float; var nx, ny, nz: UInt32; var down: Float }

let args = CommandLine.arguments, folder = args[2], job = try! JSONDecoder().decode(Job.self, from: Data(contentsOf: URL(fileURLWithPath: args[1])))
func floats(_ n: String) -> [Float] { let d = try! Data(contentsOf: URL(fileURLWithPath: "\(folder)/\(n)")); return d.withUnsafeBytes { Array($0.bindMemory(to: Float.self)) } }
let gpu = MTLCreateSystemDefaultDevice()!, queue = gpu.makeCommandQueue()!
let lib: MTLLibrary; do { lib = try gpu.makeLibrary(source: code, options: nil) } catch { print(error); exit(1) }
var made: [String: MTLComputePipelineState] = [:]
func pipe(_ n: String) -> MTLComputePipelineState { if let p = made[n] { return p }; let p = try! gpu.makeComputePipelineState(function: lib.makeFunction(name: n)!); made[n] = p; return p }
let N = (job.n[0], job.n[1], job.n[2])
func grid(_ f: MTLPixelFormat, _ k: Int = 1) -> MTLTexture { let d = MTLTextureDescriptor(); d.textureType = .type3D; d.pixelFormat = f; d.width = N.0 / k; d.height = N.1 / k; d.depth = N.2 / k; d.usage = [.shaderRead, .shaderWrite]; d.storageMode = .private; return gpu.makeTexture(descriptor: d)! }
func sheet(_ w: Int, _ h: Int) -> MTLTexture { let d = MTLTextureDescriptor.texture2DDescriptor(pixelFormat: .rg16Float, width: w, height: h, mipmapped: false); d.usage = [.shaderRead, .shaderWrite]; d.storageMode = .private; return gpu.makeTexture(descriptor: d)! }
var U = (0..<4).map { _ in grid(.rgba16Float) }, Q = (0..<4).map { _ in grid(.rgba16Float) }, W = grid(.rgba16Float), D = grid(.r32Float), S = grid(.rgba16Float), L = grid(.rg16Float)
let levels = 4; var pr = (0..<levels).map { k in (0..<2).map { _ in grid(.r32Float, 1 << k) } }, dv = (0..<levels).map { grid(.r32Float, 1 << $0) }
let swirl: MTLTexture = { let raw = floats("swirl.f32"), n = 64; let d = MTLTextureDescriptor(); d.textureType = .type3D; d.pixelFormat = .rgba32Float; d.width = n; d.height = n; d.depth = n; d.usage = .shaderRead; d.storageMode = .shared; let t = gpu.makeTexture(descriptor: d)!
    raw.withUnsafeBytes { t.replace(region: MTLRegionMake3D(0, 0, 0, n, n, n), mipmapLevel: 0, slice: 0, withBytes: $0.baseAddress!, bytesPerRow: n * 16, bytesPerImage: n * n * 16) }; return t }()

var buf = queue.makeCommandBuffer()!, enc = buf.makeComputeCommandEncoder()!
var last: MTLCommandBuffer?
/// Short pieces of work, never more than two waiting: the screen has to stay smooth.
func go(_ wait: Bool = false) { enc.endEncoding(); buf.commit(); last?.waitUntilCompleted(); if wait { buf.waitUntilCompleted() }; if let e = buf.error { print(e); exit(1) }; last = buf; buf = queue.makeCommandBuffer()!; enc = buf.makeComputeCommandEncoder()! }
func run(_ n: String, _ t: [MTLTexture], _ size: (Int, Int, Int), _ set: (MTLComputeCommandEncoder) -> Void = { _ in }) {
    let p = pipe(n); enc.setComputePipelineState(p); for (i, x) in t.enumerated() { enc.setTexture(x, index: i) }; set(enc); let w = p.threadExecutionWidth, flat = size.2 == 1
    enc.dispatchThreads(MTLSize(width: size.0, height: size.1, depth: size.2), threadsPerThreadgroup: flat ? MTLSize(width: min(w, size.0), height: min(size.1, max(1, p.maxTotalThreadsPerThreadgroup / w / 4)), depth: 1) : MTLSize(width: min(8, size.0), height: min(8, size.1), depth: min(4, size.2)))
}
func give<T>(_ v: T, _ i: Int) { var v = v; enc.setBytes(&v, length: MemoryLayout<T>.stride, index: i) }
for t in U + Q + [W, D, S, L] + pr.flatMap({ $0 }) + dv { run("wipe", [t], (t.width, t.height, t.depth)) }; go(true)

let steps = floats("steps.f32"), jets: [Jet] = floats("jets.f32").withUnsafeBytes { Array($0.bindMemory(to: Jet.self)) }, planes = 10, X = job.px[0], Y = job.px[1]
let out = gpu.makeBuffer(length: X * Y * planes * 4, options: .storageModeShared)!; FileManager.default.createFile(atPath: "\(folder)/shots.f32", contents: nil); let file = FileHandle(forWritingAtPath: "\(folder)/shots.f32")!
var used = 0, h = job.h; let began = Date()
func shoot(_ x0: Float, _ y0: Float, _ view: [Float]) {
    var e = Eye(x0: view[0] - x0, y0: view[1] - y0, w: view[2], tall: view[3], px: UInt32(X), py: UInt32(Y), plane: 0, first: 0, h: h, dust: job.kappa[0], soot: job.kappa[1], nx: UInt32(N.0), ny: UInt32(N.1), nz: UInt32(N.2), down: job.down)
    run("thick", [Q[0], S], N) { _ in give(e, 0) }
    // Right, left, top, bottom, front. Light comes from there, so it runs the other way.
    for (plane, way) in [(0, -1), (0, 1), (1, -1), (1, 1), (2, -1)].enumerated() {
        let n = [N.0, N.1, N.2][way.0], a = way.0 == 0 ? N.1 : N.0, b = way.0 == 2 ? N.1 : N.2; var one = sheet(a, b), two = sheet(a, b)
        for k in 0..<n { run("shine", [one, S, two, L], (a, b, 1)) { _ in give(Light(axis: Int32(way.0), sign: Int32(way.1), tilt: way.0 == 2 ? [-0.25, -0.35] : way.0 == 0 ? [-0.22, 0.1] : [0.12, 0.2], spread: way.0 == 2 ? job.spread * 1.6 : job.spread, thin: job.thin, k: Int32(k), n: Int32(n), h: h), 0) }; swap(&one, &two) }
        e.plane = UInt32(plane); run("view", [S, L, U[0]], (X, Y, 1)) { $0.setBuffer(out, offset: 0, index: 0); give(e, 1) }; go()
    }
    go(true); file.write(Data(bytesNoCopy: out.contents(), count: X * Y * planes * 4, deallocator: .none))
}
for s in 0..<job.jets.count {
    if job.zoom.contains(s) { let lift = (steps[s * 16 - 4] - steps[s * 16 + 12]) / h; h *= 2; run("zoom", [Q[0], Q[1]], N) { _ in give(Int32(0), 0); give(lift, 1) }; Q.swapAt(0, 1); run("zoom", [U[0], U[1]], N) { _ in give(Int32(1), 0); give(lift, 1) }; U.swapAt(0, 1); for t in pr.flatMap({ $0 }) { run("wipe", [t], (t.width, t.height, t.depth)) }; go() }
    let v = steps[(s * 16)..<(s * 16 + 16)].map { $0 }; let p = Step(v: (v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8], v[9], v[10], v[11], v[12], v[13], v[14], v[15]), h: h, nx: UInt32(N.0), ny: UInt32(N.1), nz: UInt32(N.2))
    run("wipe", [D], N)
    for j in jets[used..<(used + job.jets[s])] {
        let r = SIMD3<Float>(repeating: j.a.w * 1.5), o = SIMD3<Float>(v[14], v[12], v[15]), one = SIMD3<Float>(j.a.x, j.a.y, j.a.z) - o, two = SIMD3<Float>(j.b.x, j.b.y, j.b.z) - o, cells = SIMD3<Float>(Float(N.0), Float(N.1), Float(N.2))
        var lo = (pointwiseMin(one, two) - r) / h, hi = (pointwiseMax(one, two) + r) / h; lo = pointwiseMax(lo.rounded(.down), SIMD3<Float>.zero); hi = pointwiseMin(hi.rounded(.up), cells); let box = hi - lo
        if box.min() <= 0 { continue }
        let from = SIMD3<UInt32>(UInt32(lo.x), UInt32(lo.y), UInt32(lo.z)); run("blow", [U[0], Q[0], D, swirl], (Int(box.x), Int(box.y), Int(box.z))) { _ in give(p, 0); give(j, 1); give(from, 2) }
    }
    used += job.jets[s]
    run("curl", [U[0], W], N) { _ in give(p, 0) }; run("force", [U[0], W, Q[0], swirl, U[2]], N) { _ in give(p, 0) }; run("hand", [U[0], U[2], U[1]], N) { _ in give(p, 0) }; U.swapAt(0, 1)
    run("spread", [U[0], D, dv[0]], N) { _ in give(p, 0) }; for k in 1..<levels { run("coarse", [dv[k - 1], dv[k]], (N.0 >> k, N.1 >> k, N.2 >> k)) }
    for k in (0..<levels).reversed() {
        let size = (N.0 >> k, N.1 >> k, N.2 >> k); if k < levels - 1 { run("fine", [pr[k + 1][0], pr[k][0]], size) }
        for _ in 0..<([10, 14, 20, 40][k]) { run("relax", [pr[k][0], dv[k], pr[k][1]], size) { _ in give((v[13] > 0 ? h : -h) * Float(1 << k), 0) }; run("relax", [pr[k][1], dv[k], pr[k][0]], size) { _ in give((v[13] > 0 ? h : -h) * Float(1 << k), 0) } }
    }
    run("push", [U[0], pr[0][0], U[1]], N) { _ in give(p, 0) }; U.swapAt(0, 1); go()
    // Both fields drift with the same wind.
    run("drift", [U[0], Q[0], Q[1]], N) { _ in give(p, 0); give(Float(1), 1) }; run("drift", [U[0], Q[1], Q[2]], N) { _ in give(p, 0); give(Float(-1), 1) }; run("mend", [U[0], Q[0], Q[1], Q[2], Q[3]], N) { _ in give(p, 0); give(Float(1), 1) }; run("age", [Q[3], swirl, Q[0]], N) { _ in give(p, 0) }
    run("driftSpeed", [U[0], U[0], U[1]], N) { _ in give(p, 0); give(Float(1), 1) }; run("driftSpeed", [U[0], U[1], U[2]], N) { _ in give(p, 0); give(Float(-1), 1) }; run("mendSpeed", [U[0], U[0], U[1], U[2], U[3]], N) { _ in give(p, 0); give(Float(0.9), 1) }; U.swapAt(0, 3); go()
    if let k = job.shots.firstIndex(of: s) { shoot(v[14], v[12], job.view[k]) }
}
go(true); file.closeFile(); print(String(format: "%d steps, %d pictures, %.1f s", job.jets.count, job.shots.count, -began.timeIntervalSinceNow))
