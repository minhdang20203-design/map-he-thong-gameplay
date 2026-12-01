import Foundation
import CoreGraphics
import ImageIO
import UniformTypeIdentifiers

// =============================================================================
// OVERWORLD 448x320 — LAYER-1 BASE MAP GENERATOR (V1.3 APPROVED V1 EARTH + W-B WATER)
// Pure Layer-1 Base ONLY (Đồng bằng + Đường nước W-B Ngọc Lam + 10 Cầu gỗ + Đường mòn
// V1 Sunlit Valley Earth + Pack Cỏ Gốc + Thảm hoa tròn + Đá Granite + Đá nước + Chí Thắm)
// =============================================================================

let MW = 448
let MH = 320
let UW = MW / 2 // 224 macro-columns (2 tiles wide each -> exact 2:1 diagonal water slopes!)
let TILE = 32

let approvedPackRoot = "/Users/minhdak/RenderMap/ArtSource/Approved_V1_SunlitEarth_WB_Water"
let texRoot = "/Users/minhdak/RenderMap/map-he-thong-gameplay/RenderMap/ForgeOfTheFae_Complete_Handoff/03_Textures_Approved_ValleyV2_GraniteGrey"
let texFallbackRoot = "/Users/minhdak/RenderMap/map-he-thong-gameplay/RenderMap/ForgeOfTheFae_Complete_Handoff/02_Textures_ForgeOfTheFae_01A_32px"
let chiThamPath = "/Users/minhdak/RenderMap/Assets/_Project/Art/Characters/chitham_8dir_walk_32x64_PPU32.png"
let outDir = "/Users/minhdak/RenderMap/ArtSource/Overworld_448x320_Layer1_Base"

// -----------------------------------------------------------------------------
// Fast Pixel Surface (RGBA8888, top-down y=0..h-1)
// -----------------------------------------------------------------------------
final class PixelBuf {
    let w: Int
    let h: Int
    var data: [UInt8]

    init(w: Int, h: Int, fillR: UInt8 = 0, fillG: UInt8 = 0, fillB: UInt8 = 0, fillA: UInt8 = 0) {
        self.w = w
        self.h = h
        self.data = [UInt8](repeating: 0, count: w * h * 4)
        if fillA != 0 || fillR != 0 || fillG != 0 || fillB != 0 {
            for i in stride(from: 0, to: data.count, by: 4) {
                data[i] = fillR; data[i+1] = fillG; data[i+2] = fillB; data[i+3] = fillA
            }
        }
    }

    static func load(_ path: String) -> PixelBuf? {
        guard let src = CGImageSourceCreateWithURL(URL(fileURLWithPath: path) as CFURL, nil),
              let cg = CGImageSourceCreateImageAtIndex(src, 0, nil) else {
            return nil
        }
        let w = cg.width, h = cg.height
        let buf = PixelBuf(w: w, h: h)
        let cs = CGColorSpaceCreateDeviceRGB()
        let info = CGBitmapInfo.byteOrder32Big.rawValue | CGImageAlphaInfo.premultipliedLast.rawValue
        buf.data.withUnsafeMutableBytes { raw in
            if let ctx = CGContext(data: raw.baseAddress, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4, space: cs, bitmapInfo: info) {
                ctx.interpolationQuality = .none
                ctx.draw(cg, in: CGRect(x: 0, y: 0, width: w, height: h))
            }
        }
        for i in stride(from: 0, to: buf.data.count, by: 4) {
            let a = Int(buf.data[i+3])
            if a > 0 && a < 255 {
                buf.data[i]   = UInt8(min(255, (Int(buf.data[i])   * 255 + a/2) / a))
                buf.data[i+1] = UInt8(min(255, (Int(buf.data[i+1]) * 255 + a/2) / a))
                buf.data[i+2] = UInt8(min(255, (Int(buf.data[i+2]) * 255 + a/2) / a))
            }
        }
        return buf
    }

    func flippedX() -> PixelBuf {
        let out = PixelBuf(w: w, h: h)
        for y in 0..<h {
            let rowOff = y * w * 4
            for x in 0..<w {
                let s = rowOff + (w - 1 - x) * 4
                let d = rowOff + x * 4
                out.data[d] = data[s]; out.data[d+1] = data[s+1]; out.data[d+2] = data[s+2]; out.data[d+3] = data[s+3]
            }
        }
        return out
    }

    func blitRect(src: PixelBuf, sx: Int, sy: Int, sw: Int, sh: Int, dx: Int, dy: Int) {
        let x0 = max(0, -dx), y0 = max(0, -dy)
        let x1 = min(sw, w - dx), y1 = min(sh, h - dy)
        if x0 >= x1 || y0 >= y1 { return }
        for ry in y0..<y1 {
            let sRow = (sy + ry) * src.w * 4
            let dRow = (dy + ry) * w * 4
            for rx in x0..<x1 {
                let si = sRow + (sx + rx) * 4
                let sa = Int(src.data[si+3])
                if sa == 0 { continue }
                let di = dRow + (dx + rx) * 4
                if sa == 255 {
                    data[di]   = src.data[si]
                    data[di+1] = src.data[si+1]
                    data[di+2] = src.data[si+2]
                    data[di+3] = 255
                } else {
                    let inv = 255 - sa
                    data[di]   = UInt8((Int(src.data[si])   * sa + Int(data[di])   * inv) / 255)
                    data[di+1] = UInt8((Int(src.data[si+1]) * sa + Int(data[di+1]) * inv) / 255)
                    data[di+2] = UInt8((Int(src.data[si+2]) * sa + Int(data[di+2]) * inv) / 255)
                    data[di+3] = UInt8(min(255, sa + (Int(data[di+3]) * inv) / 255))
                }
            }
        }
    }

    func blitFull(src: PixelBuf, dx: Int, dy: Int) {
        blitRect(src: src, sx: 0, sy: 0, sw: src.w, sh: src.h, dx: dx, dy: dy)
    }

    func fillRect(x: Int, y: Int, rw: Int, rh: Int, r: UInt8, g: UInt8, b: UInt8, a: UInt8 = 255) {
        let x0 = max(0, x), y0 = max(0, y), x1 = min(w, x + rw), y1 = min(h, y + rh)
        if x0 >= x1 || y0 >= y1 { return }
        for py in y0..<y1 {
            let row = py * w * 4
            for px in x0..<x1 {
                let di = row + px * 4
                if a == 255 {
                    data[di] = r; data[di+1] = g; data[di+2] = b; data[di+3] = 255
                } else {
                    let sa = Int(a), inv = 255 - sa
                    data[di]   = UInt8((Int(r) * sa + Int(data[di])   * inv) / 255)
                    data[di+1] = UInt8((Int(g) * sa + Int(data[di+1]) * inv) / 255)
                    data[di+2] = UInt8((Int(b) * sa + Int(data[di+2]) * inv) / 255)
                    data[di+3] = 255
                }
            }
        }
    }

    func drawBox(x: Int, y: Int, rw: Int, rh: Int, thickness: Int, r: UInt8, g: UInt8, b: UInt8, a: UInt8 = 255) {
        fillRect(x: x, y: y, rw: rw, rh: thickness, r: r, g: g, b: b, a: a)
        fillRect(x: x, y: y + rh - thickness, rw: rw, rh: thickness, r: r, g: g, b: b, a: a)
        fillRect(x: x, y: y, rw: thickness, rh: rh, r: r, g: g, b: b, a: a)
        fillRect(x: x + rw - thickness, y: y, rw: thickness, rh: rh, r: r, g: g, b: b, a: a)
    }

    func savePNG(_ path: String) {
        var premul = [UInt8](repeating: 0, count: data.count)
        for i in stride(from: 0, to: data.count, by: 4) {
            let a = Int(data[i+3])
            premul[i]   = UInt8((Int(data[i])   * a + 127) / 255)
            premul[i+1] = UInt8((Int(data[i+1]) * a + 127) / 255)
            premul[i+2] = UInt8((Int(data[i+2]) * a + 127) / 255)
            premul[i+3] = data[i+3]
        }
        let cs = CGColorSpaceCreateDeviceRGB()
        let info = CGBitmapInfo.byteOrder32Big.rawValue | CGImageAlphaInfo.premultipliedLast.rawValue
        guard let prov = CGDataProvider(data: Data(premul) as CFData),
              let cg = CGImage(width: w, height: h, bitsPerComponent: 8, bitsPerPixel: 32, bytesPerRow: w * 4, space: cs, bitmapInfo: CGBitmapInfo(rawValue: info), provider: prov, decode: nil, shouldInterpolate: false, intent: .defaultIntent),
              let dst = CGImageDestinationCreateWithURL(URL(fileURLWithPath: path) as CFURL, UTType.png.identifier as CFString, 1, nil) else {
            print("ERROR: Failed to save PNG \(path)")
            return
        }
        CGImageDestinationAddImage(dst, cg, nil)
        CGImageDestinationFinalize(dst)
    }
}

let font5x7: [Character: [UInt8]] = [
    "A":[0x0E,0x11,0x11,0x1F,0x11,0x11,0x11],"B":[0x1E,0x11,0x11,0x1E,0x11,0x11,0x1E],
    "C":[0x0E,0x11,0x10,0x10,0x10,0x11,0x0E],"D":[0x1C,0x12,0x11,0x11,0x11,0x12,0x1C],
    "E":[0x1F,0x10,0x10,0x1E,0x10,0x10,0x1F],"F":[0x1F,0x10,0x10,0x1E,0x10,0x10,0x10],
    "G":[0x0E,0x11,0x10,0x17,0x11,0x11,0x0F],"H":[0x11,0x11,0x11,0x1F,0x11,0x11,0x11],
    "I":[0x0E,0x04,0x04,0x04,0x04,0x04,0x0E],"J":[0x07,0x02,0x02,0x02,0x12,0x12,0x0C],
    "K":[0x11,0x12,0x14,0x18,0x14,0x12,0x11],"L":[0x10,0x10,0x10,0x10,0x10,0x10,0x1F],
    "M":[0x11,0x1B,0x15,0x15,0x11,0x11,0x11],"N":[0x11,0x19,0x15,0x13,0x11,0x11,0x11],
    "O":[0x0E,0x11,0x11,0x11,0x11,0x11,0x0E],"P":[0x1E,0x11,0x11,0x1E,0x10,0x10,0x10],
    "Q":[0x0E,0x11,0x11,0x11,0x15,0x12,0x0D],"R":[0x1E,0x11,0x11,0x1E,0x14,0x12,0x11],
    "S":[0x0F,0x10,0x10,0x0E,0x01,0x01,0x1E],"T":[0x1F,0x04,0x04,0x04,0x04,0x04,0x04],
    "U":[0x11,0x11,0x11,0x11,0x11,0x11,0x0E],"V":[0x11,0x11,0x11,0x11,0x11,0x0A,0x04],
    "W":[0x11,0x11,0x11,0x15,0x15,0x1B,0x11],"X":[0x11,0x11,0x0A,0x04,0x0A,0x11,0x11],
    "Y":[0x11,0x11,0x0A,0x04,0x04,0x04,0x04],"Z":[0x1F,0x01,0x02,0x04,0x08,0x10,0x1F],
    "0":[0x0E,0x11,0x13,0x15,0x19,0x11,0x0E],"1":[0x04,0x0C,0x04,0x04,0x04,0x04,0x0E],
    "2":[0x0E,0x11,0x01,0x06,0x08,0x10,0x1F],"3":[0x1E,0x01,0x01,0x0E,0x01,0x01,0x1E],
    "4":[0x02,0x06,0x0A,0x12,0x1F,0x02,0x02],"5":[0x1F,0x10,0x1E,0x01,0x01,0x11,0x0E],
    "6":[0x0E,0x10,0x1E,0x11,0x11,0x11,0x0E],"7":[0x1F,0x01,0x02,0x04,0x08,0x08,0x08],
    "8":[0x0E,0x11,0x11,0x0E,0x11,0x11,0x0E],"9":[0x0E,0x11,0x11,0x0F,0x01,0x02,0x0C],
    " ":[0,0,0,0,0,0,0], "-":[0,0,0,0x1F,0,0,0], ":":[0,0x04,0x04,0,0x04,0x04,0],
    "(":[0x02,0x04,0x08,0x08,0x08,0x04,0x02], ")":[0x08,0x04,0x02,0x02,0x02,0x04,0x08],
    "+":[0,0x04,0x04,0x1F,0x04,0x04,0], "/":[0x01,0x02,0x02,0x04,0x08,0x08,0x10],
    ".":[0,0,0,0,0,0x0C,0x0C], ",":[0,0,0,0,0,0x04,0x08], "|":[0x04,0x04,0x04,0x04,0x04,0x04,0x04],
    "[":[0x0E,0x08,0x08,0x08,0x08,0x08,0x0E], "]":[0x0E,0x02,0x02,0x02,0x02,0x02,0x0E],
    "!":[0x04,0x04,0x04,0x04,0x04,0,0x04], "%":[0x19,0x19,0x02,0x04,0x08,0x13,0x13],
    "&":[0x0C,0x12,0x14,0x08,0x15,0x12,0x0D], ">":[0x10,0x08,0x04,0x02,0x04,0x08,0x10],
    "#":[0x0A,0x1F,0x0A,0x0A,0x1F,0x0A,0]
]

func drawText(_ buf: PixelBuf, _ text: String, x: Int, y: Int, scale: Int = 2, r: UInt8 = 240, g: UInt8 = 245, b: UInt8 = 250) {
    var cx = x
    for ch in text.uppercased() {
        let rows = font5x7[ch] ?? font5x7[" "]!
        for ry in 0..<7 {
            let bits = rows[ry]
            for rx in 0..<5 {
                if (bits & (1 << (4 - rx))) != 0 {
                    buf.fillRect(x: cx + rx * scale, y: y + ry * scale, rw: scale, rh: scale, r: r, g: g, b: b)
                }
            }
        }
        cx += 6 * scale
    }
}

// -----------------------------------------------------------------------------
// Deterministic Hash, Noise & Spline Helpers
// -----------------------------------------------------------------------------
@inline(__always)
func hash2(_ x: Int, _ y: Int, _ seed: Int) -> Int {
    var h = UInt64(bitPattern: Int64(x)) &* 374761393
    h = h &+ (UInt64(bitPattern: Int64(y)) &* 668265263)
    h = h &+ (UInt64(bitPattern: Int64(seed)) &* 2147483647)
    h = (h ^ (h >> 13)) &* 1274126177
    h = h ^ (h >> 16)
    return Int(h & 0x7FFF_FFFF)
}

func sNoise(_ x: Double, _ y: Double, _ seed: Int) -> Double {
    let xi = Int(floor(x)), yi = Int(floor(y))
    let fx = x - Double(xi), fy = y - Double(yi)
    let ux = fx * fx * (3.0 - 2.0 * fx)
    let uy = fy * fy * (3.0 - 2.0 * fy)
    let h00 = Double(hash2(xi, yi, seed) & 0xFFFF) / 65535.0
    let h10 = Double(hash2(xi + 1, yi, seed) & 0xFFFF) / 65535.0
    let h01 = Double(hash2(xi, yi + 1, seed) & 0xFFFF) / 65535.0
    let h11 = Double(hash2(xi + 1, yi + 1, seed) & 0xFFFF) / 65535.0
    return (h00 * (1.0 - ux) + h10 * ux) * (1.0 - uy) + (h01 * (1.0 - ux) + h11 * ux) * uy
}

func fbm(_ x: Double, _ y: Double, _ seed: Int) -> Double {
    var v = 0.0, amp = 0.5, freq = 0.032
    for o in 0..<4 {
        v += sNoise(x * freq, y * freq, seed + o * 97) * amp
        freq *= 2.05
        amp *= 0.5
    }
    return v
}

struct Pt { let x: Double; let y: Double }

func sampleSpline(_ ctrl: [Pt], _ segs: Int = 24) -> [Pt] {
    guard ctrl.count >= 2 else { return ctrl }
    var pts: [Pt] = []
    for i in 0..<(ctrl.count - 1) {
        let p0 = ctrl[max(0, i - 1)]
        let p1 = ctrl[i]
        let p2 = ctrl[i + 1]
        let p3 = ctrl[min(ctrl.count - 1, i + 2)]
        for s in 0..<segs {
            let t = Double(s) / Double(segs)
            let t2 = t * t, t3 = t2 * t
            let x = 0.5 * ((2*p1.x) + (-p0.x+p2.x)*t + (2*p0.x-5*p1.x+4*p2.x-p3.x)*t2 + (-p0.x+3*p1.x-3*p2.x+p3.x)*t3)
            let y = 0.5 * ((2*p1.y) + (-p0.y+p2.y)*t + (2*p0.y-5*p1.y+4*p2.y-p3.y)*t2 + (-p0.y+3*p1.y-3*p2.y+p3.y)*t3)
            pts.append(Pt(x: x, y: y))
        }
    }
    pts.append(ctrl.last!)
    return pts
}

// -----------------------------------------------------------------------------
// World Data Structures (448 x 320, Bottom-Up Unity Coordinates)
// -----------------------------------------------------------------------------
@inline(__always) func idx(_ x: Int, _ y: Int) -> Int { y * MW + x }
@inline(__always) func inB(_ x: Int, _ y: Int) -> Bool { x >= 0 && x < MW && y >= 0 && y < MH }
@inline(__always) func mIdx(_ u: Int, _ y: Int) -> Int { y * UW + u }
@inline(__always) func inM(_ u: Int, _ y: Int) -> Bool { u >= 0 && u < UW && y >= 0 && y < MH }

let SH_NONE: UInt8     = 0
let SH_CLIFFS: UInt8   = 1
let SH_WATER: UInt8    = 2
let SH_GRASS: UInt8    = 3
let SH_TUFTS: UInt8    = 4
let SH_FLOWERS: UInt8  = 5
let SH_SOIL_DRY: UInt8     = 6
let SH_SOIL_WET: UInt8     = 7
let SH_DIRT_DETAILS: UInt8 = 8
let SH_WATER_GRASS: UInt8  = 9 // Grass-covered rocky shores & islets (only tiny 2-5px Valley dirt peeks along rock edge!)

@inline(__always) func packTile(_ sh: UInt8, _ c: Int, _ r: Int) -> UInt32 {
    return (UInt32(sh) << 16) | (UInt32(c & 0xFF) << 8) | UInt32(r & 0xFF)
}
@inline(__always) func tileSh(_ v: UInt32) -> UInt8 { UInt8((v >> 16) & 0xFF) }
@inline(__always) func tileCol(_ v: UInt32) -> Int { Int((v >> 8) & 0xFF) }
@inline(__always) func tileRow(_ v: UInt32) -> Int { Int(v & 0xFF) }

let L00_UNDER_BRIDGE = 0
let L01_GROUND0      = 1
let L02_WATER0       = 2
let L03_GRASS_LIGHT0 = 3
let L04_GRASS_SHAD0  = 4
let L05_GROUND_STK0  = 5
let L06_FLOWERS0     = 6
let L07_FARM_SOIL    = 7
let LAYER_COUNT      = 8

var layers = Array(repeating: [UInt32](repeating: 0, count: MW * MH), count: LAYER_COUNT)

var waterM = [Bool](repeating: false, count: UW * MH)
var elev = [UInt8](repeating: 1, count: MW * MH)
var surf = [UInt8](repeating: 2, count: MW * MH)
var farmSoil = [UInt8](repeating: 0, count: MW * MH)
var bridgeWalk = [Bool](repeating: false, count: MW * MH)
var bridgeZone = [Bool](repeating: false, count: MW * MH)
var waterShoreLand = [Bool](repeating: false, count: MW * MH)
var solidProp = [Bool](repeating: false, count: MW * MH)
var waterRapidZone = [Bool](repeating: false, count: MW * MH)
var waterIsletZone = [Bool](repeating: false, count: MW * MH)

struct BridgeSpec {
    let name: String
    let x0: Int
    let y0: Int
    let bw: Int
    let bh: Int
    let isArch: Bool
    let isVertical: Bool
}

struct PropItem {
    let relPath: String
    let ux: Double
    let uy: Double
    let sortLayer: String
    let sortOrder: Int
    let flipX: Bool
}

var bridges: [BridgeSpec] = []
var props: [PropItem] = []

@inline(__always) func setTile(_ l: Int, _ ux: Int, _ uy: Int, _ sh: UInt8, _ c: Int, _ r: Int) {
    if inB(ux, uy) { layers[l][idx(ux, uy)] = packTile(sh, c, r) }
}
@inline(__always) func getTile(_ l: Int, _ ux: Int, _ uy: Int) -> UInt32 {
    inB(ux, uy) ? layers[l][idx(ux, uy)] : 0
}

// -----------------------------------------------------------------------------
// Macro Water Sculpting (Asymmetric, Organic RPG Geography!)
// -----------------------------------------------------------------------------
func paintWaterLobe(cx: Double, cy: Double, rx: Double, ry: Double, seed: Int, val: Bool = true) {
    let u0 = max(0, Int(floor((cx - rx * 1.55) / 2.0)))
    let u1 = min(UW - 1, Int(ceil((cx + rx * 1.55) / 2.0)))
    let y0 = max(0, Int(floor(cy - ry * 1.55)))
    let y1 = min(MH - 1, Int(ceil(cy + ry * 1.55)))
    for y in y0...y1 {
        for u in u0...u1 {
            let x = Double(u * 2) + 0.5
            let wx = x + (sNoise(x * 0.055, Double(y) * 0.055, seed) - 0.5) * rx * 0.52
            let wy = Double(y) + (sNoise(x * 0.055, Double(y) * 0.055, seed + 19) - 0.5) * ry * 0.52
            let dx = (wx - cx) / rx
            let dy = (wy - cy) / ry
            let d = sqrt(dx * dx + dy * dy) + (sNoise(x * 0.11, Double(y) * 0.11, seed + 43) - 0.5) * 0.25
            if d <= 1.0 {
                waterM[mIdx(u, y)] = val
            }
        }
    }
}

func paintWaterRibbon(ctrl: [Pt], halfW: Double, seed: Int) {
    let pts = sampleSpline(ctrl, 28)
    for i in 0..<(pts.count - 1) {
        let a = pts[i], b = pts[i+1]
        let steps = max(1, Int(ceil(hypot(b.x - a.x, b.y - a.y) * 1.6)))
        for k in 0...steps {
            let t = Double(k) / Double(steps)
            let px = a.x + (b.x - a.x) * t
            let py = a.y + (b.y - a.y) * t
            let rw = halfW + (sNoise(px * 0.075, py * 0.075, seed) - 0.5) * max(1.4, halfW * 0.36)
            let u0 = max(0, Int(floor((px - rw - 2) / 2.0)))
            let u1 = min(UW - 1, Int(ceil((px + rw + 2) / 2.0)))
            let y0 = max(0, Int(floor(py - rw - 1)))
            let y1 = min(MH - 1, Int(ceil(py + rw + 1)))
            for y in y0...y1 {
                for u in u0...u1 {
                    let tx = Double(u * 2) + 0.5
                    if hypot(tx - px, Double(y) - py) <= rw {
                        waterM[mIdx(u, y)] = true
                    }
                }
            }
        }
    }
}

func sanitizeWaterMacro() {
    for _ in 0..<5 {
        var next = waterM
        for y in 1..<(MH - 1) {
            for u in 1..<(UW - 1) {
                let w = waterM[mIdx(u, y)]
                let n = waterM[mIdx(u, y+1)], s = waterM[mIdx(u, y-1)]
                let l = waterM[mIdx(u-1, y)], r = waterM[mIdx(u+1, y)]
                let cnt = (n ? 1:0) + (s ? 1:0) + (l ? 1:0) + (r ? 1:0)
                if w && ((!n && !s) || (!l && !r) || cnt <= 1) {
                    next[mIdx(u, y)] = false
                } else if !w && ((n && s) || (l && r) || cnt >= 3) {
                    next[mIdx(u, y)] = true
                }
            }
        }
        for y in 1..<(MH - 2) {
            for u in 1..<(UW - 2) {
                let a = next[mIdx(u, y)], b = next[mIdx(u+1, y)]
                let c = next[mIdx(u, y+1)], d = next[mIdx(u+1, y+1)]
                if a == d && b == c && a != b {
                    next[mIdx(u, y)] = true; next[mIdx(u+1, y)] = true
                    next[mIdx(u, y+1)] = true; next[mIdx(u+1, y+1)] = true
                }
            }
        }
        waterM = next
    }
    for u in 0..<UW {
        waterM[mIdx(u, 0)] = waterM[mIdx(u, 1)]
        waterM[mIdx(u, MH - 1)] = waterM[mIdx(u, MH - 2)]
    }
    for y in 0..<MH {
        for u in 0..<18 { waterM[mIdx(u, y)] = false }
        for u in (UW - 18)..<UW { waterM[mIdx(u, y)] = false }
    }
}

func refineBridgeAbutments() {
    // Gently ensure solid land at exact bridge abutments and clean water under the span
    // WITHOUT carving ugly deep square notches into surrounding diagonal shores!
    for b in bridges {
        if !b.isVertical {
            let midY = b.y0 + b.bh / 2
            let uW = b.x0 / 2
            let uE = (b.x0 + b.bw - 1) / 2
            for y in max(1, midY - 2)...min(MH - 2, midY + 1) {
                waterM[mIdx(max(0, uW - 1), y)] = false
                waterM[mIdx(uW, y)] = false
                waterM[mIdx(uE, y)] = false
                waterM[mIdx(min(UW - 1, uE + 1), y)] = false
                for u in (uW + 1)...(uE - 1) {
                    waterM[mIdx(u, y)] = true
                }
            }
        } else {
            let midX = b.x0 + b.bw / 2
            let u0 = max(1, (midX - 3) / 2)
            let u1 = min(UW - 2, (midX + 3) / 2)
            let yS = b.y0
            let yN = b.y0 + b.bh - 1
            for u in u0...u1 {
                waterM[mIdx(u, max(1, yS - 1))] = false
                waterM[mIdx(u, yS)] = false
                waterM[mIdx(u, yS + 1)] = false
                waterM[mIdx(u, yN - 1)] = false
                waterM[mIdx(u, yN)] = false
                waterM[mIdx(u, min(MH - 2, yN + 1))] = false
                for y in (yS + 2)...(yN - 2) {
                    waterM[mIdx(u, y)] = true
                }
            }
        }
    }
    sanitizeWaterMacro()
}

// -----------------------------------------------------------------------------
// Build Natural Asymmetric World Layout (Inspired by Lakeside, RiverBend, RiverCrossing)
// -----------------------------------------------------------------------------
func buildWorldLayout() {
    print("1. Sculpting asymmetric natural RPG water network (Central Lake + World Tree Island + S-Rivers)...")

    // A. Central Grand Lake (asymmetric organic heart of the map — larger NW bay, curved SE cove!)
    paintWaterLobe(cx: 230, cy: 168, rx: 44, ry: 30, seed: 101, val: true)
    paintWaterLobe(cx: 198, cy: 188, rx: 24, ry: 16, seed: 103, val: true) // Broad NW Bay
    paintWaterLobe(cx: 262, cy: 184, rx: 22, ry: 14, seed: 105, val: true) // NE Forest Bay
    paintWaterLobe(cx: 236, cy: 136, rx: 24, ry: 14, seed: 107, val: true) // South Outflow Basin

    // Central World Tree Island (organic slightly asymmetric island with cozy 12-tile straits on W & E!)
    paintWaterLobe(cx: 228, cy: 166, rx: 22, ry: 15, seed: 111, val: false)
    paintWaterLobe(cx: 236, cy: 170, rx: 14, ry: 11, seed: 113, val: false) // Gently asymmetrical East shoulder

    // B. North Headwater River (graceful diagonal S-curve from NW-North uy=319 -> Central Lake!)
    paintWaterRibbon(ctrl: [
        Pt(x: 184, y: 319), Pt(x: 196, y: 294), Pt(x: 204, y: 270),
        Pt(x: 202, y: 248), Pt(x: 214, y: 222), Pt(x: 216, y: 198)
    ], halfW: 5.0, seed: 201)
    paintWaterLobe(cx: 202, cy: 282, rx: 11, ry: 7, seed: 203, val: true) // Headwater Pool

    // C. West River & Lakeside Basin (natural diagonal meander NW -> West Grand Lake -> RiverBend -> SW Lagoon -> South!)
    paintWaterRibbon(ctrl: [
        Pt(x: 96, y: 319), Pt(x: 84, y: 286), Pt(x: 68, y: 252),
        Pt(x: 78, y: 218), Pt(x: 74, y: 188), Pt(x: 84, y: 156)
    ], halfW: 4.8, seed: 211)
    paintWaterLobe(cx: 88, cy: 148, rx: 25, ry: 17, seed: 213, val: true) // West Grand Lake (homage to Lakeside!)
    paintWaterLobe(cx: 108, cy: 136, rx: 14, ry: 10, seed: 215, val: true)
    // West Scenic River Bend (S-curve connecting West Lake -> Central Lake — homage to RiverBend!)
    paintWaterRibbon(ctrl: [
        Pt(x: 108, y: 136), Pt(x: 128, y: 128), Pt(x: 146, y: 132),
        Pt(x: 168, y: 144), Pt(x: 190, y: 156)
    ], halfW: 4.8, seed: 221)
    // SW Winding River & Lagoon exiting South-West (asymmetric curve!)
    paintWaterLobe(cx: 82, cy: 84, rx: 18, ry: 12, seed: 217, val: true)
    paintWaterRibbon(ctrl: [
        Pt(x: 88, y: 138), Pt(x: 98, y: 110), Pt(x: 82, y: 84),
        Pt(x: 70, y: 56), Pt(x: 88, y: 26), Pt(x: 98, y: 0)
    ], halfW: 4.8, seed: 219)

    // D. East River & Forest Lake (starts further NE, sweeps organically Westward then SE!)
    paintWaterRibbon(ctrl: [
        Pt(x: 348, y: 319), Pt(x: 362, y: 286), Pt(x: 378, y: 248),
        Pt(x: 366, y: 212), Pt(x: 374, y: 180), Pt(x: 356, y: 152)
    ], halfW: 4.8, seed: 231)
    paintWaterLobe(cx: 368, cy: 216, rx: 16, ry: 11, seed: 233, val: true) // NE Forest Cove
    paintWaterLobe(cx: 352, cy: 150, rx: 22, ry: 15, seed: 235, val: true) // East Grand Lake
    // East River Crossing Strait (Central Lake -> East Lake — homage to RiverCrossing!)
    paintWaterRibbon(ctrl: [
        Pt(x: 266, y: 148), Pt(x: 288, y: 138), Pt(x: 306, y: 138),
        Pt(x: 328, y: 144), Pt(x: 344, y: 150)
    ], halfW: 4.8, seed: 239)
    // SE River meandering smoothly out SE border
    paintWaterRibbon(ctrl: [
        Pt(x: 354, y: 140), Pt(x: 366, y: 108), Pt(x: 350, y: 76),
        Pt(x: 334, y: 42), Pt(x: 348, y: 16), Pt(x: 342, y: 0)
    ], halfW: 4.8, seed: 237)

    // E. South Outflow River (Central Lake South Bay -> gentle S-curve to South Exit / Ocean Map!)
    paintWaterRibbon(ctrl: [
        Pt(x: 236, y: 128), Pt(x: 224, y: 98), Pt(x: 234, y: 70),
        Pt(x: 224, y: 46), Pt(x: 236, y: 22), Pt(x: 226, y: 0)
    ], halfW: 4.8, seed: 245)

    // Define 10 proportional, stout wooden bridges matching exact river channel widths!
    bridges = [
        BridgeSpec(name: "WestIslandArch",    x0: 190, y0: 163, bw: 16, bh: 6,  isArch: true,  isVertical: false),
        BridgeSpec(name: "EastIslandPlank",   x0: 250, y0: 163, bw: 16, bh: 6,  isArch: false, isVertical: false),
        BridgeSpec(name: "FarmSouthVert",     x0: 142, y0: 124, bw: 8,  bh: 15, isArch: false, isVertical: true),
        BridgeSpec(name: "EastStraitVert",    x0: 298, y0: 131, bw: 8,  bh: 15, isArch: false, isVertical: true),
        BridgeSpec(name: "WestGatePlank",     x0: 66,  y0: 185, bw: 16, bh: 6,  isArch: false, isVertical: false),
        BridgeSpec(name: "EastVillageArch",   x0: 364, y0: 179, bw: 16, bh: 6,  isArch: true,  isVertical: false),
        BridgeSpec(name: "NorthRiverArch",    x0: 194, y0: 247, bw: 16, bh: 6,  isArch: true,  isVertical: false),
        BridgeSpec(name: "SouthOutflowArch",  x0: 216, y0: 44,  bw: 16, bh: 6,  isArch: true,  isVertical: false),
        BridgeSpec(name: "SWRiverPlank",      x0: 62,  y0: 54,  bw: 16, bh: 6,  isArch: false, isVertical: false),
        BridgeSpec(name: "SERiverPlank",      x0: 342, y0: 74,  bw: 16, bh: 6,  isArch: false, isVertical: false)
    ]

    // Make North Rapid (y=242..244) & South Rapid (y=56..58) have a clean 3-row straight vertical channel!
    for y in 241...244 {
        for u in 98...104 { waterM[mIdx(u, y)] = (u >= 99 && u <= 103) }
    }
    for y in 55...58 {
        for u in 110...117 { waterM[mIdx(u, y)] = (u >= 111 && u <= 116) }
    }

    sanitizeWaterMacro()
    refineBridgeAbutments()

    for y in 0..<MH {
        for u in 0..<UW {
            let isW = waterM[mIdx(u, y)]
            let e: UInt8 = isW ? 0 : 1
            let s: UInt8 = isW ? 0 : 2
            elev[idx(u*2, y)] = e;   surf[idx(u*2, y)] = s
            elev[idx(u*2+1, y)] = e; surf[idx(u*2+1, y)] = s
        }
    }

    // Mark bridge footprints & dirt landings
    for b in bridges {
        if !b.isVertical {
            let midY = b.y0 + b.bh / 2
            for ux in (b.x0 - 2)...(b.x0 + b.bw + 1) {
                for uy in (midY - 3)...(midY + 2) { if inB(ux, uy) { bridgeZone[idx(ux, uy)] = true } }
                for uy in (midY - 1)...midY       { if inB(ux, uy) { bridgeWalk[idx(ux, uy)] = true } }
            }
            for dy in -2...2 {
                for dx in -3...1 {
                    let lx = b.x0 + dx, rx = b.x0 + b.bw - 1 - dx, ty = midY + dy
                    if inB(lx, ty) && elev[idx(lx, ty)] == 1 { surf[idx(lx, ty)] = 4 }
                    if inB(rx, ty) && elev[idx(rx, ty)] == 1 { surf[idx(rx, ty)] = 4 }
                }
            }
        } else {
            let midX = b.x0 + b.bw / 2
            for uy in (b.y0 - 2)...(b.y0 + b.bh + 1) {
                for ux in (midX - 3)...(midX + 2) { if inB(ux, uy) { bridgeZone[idx(ux, uy)] = true } }
                for ux in (midX - 1)...midX       { if inB(ux, uy) { bridgeWalk[idx(ux, uy)] = true } }
            }
            for dy in -3...1 {
                for dx in -2...2 {
                    let sy = b.y0 + dy, ny = b.y0 + b.bh - 1 - dy, tx = midX + dx
                    if inB(tx, sy) && elev[idx(tx, sy)] == 1 { surf[idx(tx, sy)] = 4 }
                    if inB(tx, ny) && elev[idx(tx, ny)] == 1 { surf[idx(tx, ny)] = 4 }
                }
            }
        }
    }

    // =========================================================================
    // 2. NATURAL MEANDERING VALLEY V2 DIRT ROADS, STARTER FARM & FLOWER MEADOWS
    // =========================================================================
    print("2. Painting natural meandering Valley V2 trails, Starter Farm, Central Plaza & meadows...")

    func paintLandLobe(cx: Double, cy: Double, rx: Double, ry: Double, seed: Int, setS: UInt8) {
        let x0 = max(1, Int(cx - rx * 1.5)), x1 = min(MW - 2, Int(cx + rx * 1.5))
        let y0 = max(1, Int(cy - ry * 1.5)), y1 = min(MH - 2, Int(cy + ry * 1.5))
        for y in y0...y1 {
            for x in x0...x1 {
                if elev[idx(x, y)] == 0 { continue }
                let wx = Double(x) + (sNoise(Double(x)*0.09, Double(y)*0.09, seed) - 0.5) * rx * 0.65
                let wy = Double(y) + (sNoise(Double(x)*0.09, Double(y)*0.09, seed + 17) - 0.5) * ry * 0.65
                let d = hypot((wx - cx)/rx, (wy - cy)/ry) + (sNoise(Double(x)*0.16, Double(y)*0.16, seed + 41) - 0.5) * 0.30
                if d <= 1.0 {
                    if setS == 5 && (surf[idx(x, y)] == 4 || surf[idx(x, y)] == 9) { continue }
                    surf[idx(x, y)] = setS
                }
            }
        }
    }

    func paintRoadRibbon(ctrl: [Pt], radius: Double, seed: Int) {
        let pts = sampleSpline(ctrl, 24)
        for i in 0..<(pts.count - 1) {
            let a = pts[i], b = pts[i+1]
            let steps = max(1, Int(ceil(hypot(b.x - a.x, b.y - a.y) * 2.0)))
            for k in 0...steps {
                let t = Double(k) / Double(steps)
                let px = a.x + (b.x - a.x) * t
                let py = a.y + (b.y - a.y) * t
                let rw = radius + (sNoise(px * 0.14, py * 0.14, seed) - 0.5) * 1.15
                let r = Int(ceil(rw + 1.0))
                for dy in -r...r {
                    for dx in -r...r {
                        let gx = Int(round(px)) + dx, gy = Int(round(py)) + dy
                        if inB(gx, gy) && elev[idx(gx, gy)] == 1 && hypot(Double(dx), Double(dy)) <= rw {
                            if surf[idx(gx, gy)] != 9 { surf[idx(gx, gy)] = 4 }
                        }
                    }
                }
            }
        }
    }

    // Starter Farm Homestead clearing (ux=116..152, uy=156..184)
    paintLandLobe(cx: 134, cy: 170, rx: 16, ry: 11, seed: 330, setS: 9)
    for uy in 162...176 {
        for ux in 122...146 {
            if elev[idx(ux, uy)] == 1 { surf[idx(ux, uy)] = 9 }
        }
    }

    // Central World Tree Island Plaza clearing (organic warm-earth heart of island!)
    paintLandLobe(cx: 229, cy: 167, rx: 8.0, ry: 6.0, seed: 335, setS: 4)

    // Main East-West Valley Highway (natural gentle curves — NOT a rigid ruler!)
    paintRoadRibbon(ctrl: [
        Pt(x: 0, y: 192), Pt(x: 28, y: 184), Pt(x: 52, y: 188), Pt(x: 66, y: 188),
        Pt(x: 82, y: 188), Pt(x: 106, y: 182), Pt(x: 134, y: 170),
        Pt(x: 164, y: 164), Pt(x: 190, y: 166)
    ], radius: 2.2, seed: 401)
    paintRoadRibbon(ctrl: [
        Pt(x: 206, y: 166), Pt(x: 229, y: 167), Pt(x: 250, y: 166)
    ], radius: 2.2, seed: 402)
    paintRoadRibbon(ctrl: [
        Pt(x: 266, y: 166), Pt(x: 294, y: 164), Pt(x: 326, y: 178),
        Pt(x: 364, y: 182), Pt(x: 380, y: 182), Pt(x: 414, y: 174), Pt(x: 447, y: 182)
    ], radius: 2.2, seed: 403)

    // Organic North Highland Road (winds past NW meadow & forest -> North Arch Bridge -> Boss Gate Exit!)
    paintRoadRibbon(ctrl: [
        Pt(x: 108, y: 184), Pt(x: 118, y: 218), Pt(x: 148, y: 234),
        Pt(x: 168, y: 254), Pt(x: 194, y: 250)
    ], radius: 1.9, seed: 409)
    paintRoadRibbon(ctrl: [
        Pt(x: 210, y: 250), Pt(x: 238, y: 256), Pt(x: 232, y: 286), Pt(x: 236, y: 319)
    ], radius: 2.1, seed: 410)
    // NE Forest Trail connecting North Fork -> NE Forest Cove -> East Village Road
    paintRoadRibbon(ctrl: [
        Pt(x: 238, y: 256), Pt(x: 274, y: 242), Pt(x: 312, y: 248),
        Pt(x: 334, y: 218), Pt(x: 328, y: 180)
    ], radius: 1.85, seed: 411)

    // Starter Farm South Branch -> Farm South Vertical Bridge -> SW Valley -> South Arch Bridge -> South Exit!
    paintRoadRibbon(ctrl: [
        Pt(x: 144, y: 160), Pt(x: 146, y: 142), Pt(x: 146, y: 120),
        Pt(x: 158, y: 94), Pt(x: 148, y: 66), Pt(x: 184, y: 52), Pt(x: 216, y: 47)
    ], radius: 2.0, seed: 404)
    paintRoadRibbon(ctrl: [
        Pt(x: 232, y: 47), Pt(x: 258, y: 42), Pt(x: 266, y: 20), Pt(x: 262, y: 0)
    ], radius: 2.1, seed: 405)

    // South-East Valley Trail -> East Strait Vertical Bridge -> East Crossroads
    paintRoadRibbon(ctrl: [
        Pt(x: 258, y: 42), Pt(x: 288, y: 64), Pt(x: 304, y: 94),
        Pt(x: 302, y: 128), Pt(x: 302, y: 150), Pt(x: 294, y: 164)
    ], radius: 1.95, seed: 406)

    // SE Farmland Side-Trail across SE River Plank Bridge
    paintRoadRibbon(ctrl: [
        Pt(x: 304, y: 84), Pt(x: 326, y: 78), Pt(x: 342, y: 77),
        Pt(x: 358, y: 77), Pt(x: 386, y: 96), Pt(x: 404, y: 138), Pt(x: 392, y: 178)
    ], radius: 1.75, seed: 407)

    // SW Forest Side-Trail across SW River Plank Bridge
    paintRoadRibbon(ctrl: [
        Pt(x: 148, y: 66), Pt(x: 112, y: 56), Pt(x: 78, y: 57), Pt(x: 62, y: 57),
        Pt(x: 42, y: 88), Pt(x: 46, y: 142), Pt(x: 52, y: 186)
    ], radius: 1.75, seed: 408)

    // Varied Organic Boulder Clearings (only 10 natural irregular rocky pockets — NOT 20 identical dots!)
    let boulderClearings: [(Int, Int, Double, Double)] = [
        (166, 206, 6.5, 4.0), (118, 108, 5.5, 4.5), (192, 92, 6.0, 4.0),
        (278, 214, 6.5, 4.5), (274, 102, 5.5, 4.0), (324, 48, 6.0, 4.0),
        (44,  238, 6.0, 4.5), (124, 34,  6.5, 4.0), (406, 232, 6.0, 4.5),
        (162, 286, 6.0, 4.5)
    ]
    for (k, bc) in boulderClearings.enumerated() {
        paintLandLobe(cx: Double(bc.0), cy: Double(bc.1), rx: bc.2, ry: bc.3, seed: 800 + k * 7, setS: 4)
    }

    // 22 Lush Organic Dandelion & Wildflower Meadows (placed visibly near meadows, riverbanks & closeups!)
    let flowerMeadows: [(Int, Int, Int, Int)] = [
        (114, 158, 9, 6),  (164, 184, 11, 8), (132, 114, 10, 6), (176, 86, 13, 8),
        (228, 156, 7, 4),  (282, 194, 13, 8), (320, 162, 10, 7), (284, 122, 11, 7),
        (276, 76, 12, 8),  (326, 108, 11, 7), (108, 246, 14, 9), (168, 268, 12, 8),
        (274, 272, 14, 9), (322, 258, 13, 8), (116, 40, 12, 8),  (196, 36, 11, 7),
        (302, 34, 12, 8),  (412, 208, 12, 8), (414, 152, 11, 8), (34, 208, 11, 8),
        (184, 244, 9, 6),  (242, 58, 10, 6)
    ]
    for (k, fm) in flowerMeadows.enumerated() {
        paintLandLobe(cx: Double(fm.0), cy: Double(fm.1), rx: Double(fm.2), ry: Double(fm.3), seed: 500 + k * 11, setS: 5)
    }

    // Farm tilled soil demo plots intentionally omitted (clean sunlit Starter Farm yard!)
}

// -----------------------------------------------------------------------------
// ZERO-DEFECT 2:1 DIAGONAL WATER SHORE COMPILER (V1.2 PIXEL-ALIGNED CONVEX + RAPIDS!)
// -----------------------------------------------------------------------------
func compileWaterLayer() {
    print("3. Compiling zero-defect 2:1 diagonal rocky water shorelines, aligned corners, islets & rapids...")

    // Pass 1: Deep water base fill
    for uy in 0..<MH {
        for ux in 0..<MW {
            if elev[idx(ux, uy)] == 0 {
                let h = hash2(ux, uy, 17) % 10
                let wc = (h < 7) ? 10 : (2 + (ux & 1))
                let wr = (h < 7) ? 3  : (2 + (uy & 1))
                setTile(L00_UNDER_BRIDGE, ux, uy, SH_WATER, wc, wr)
                setTile(L02_WATER0, ux, uy, SH_WATER, wc, wr)
            }
        }
    }

    @inline(__always) func isW(_ u: Int, _ y: Int) -> Bool {
        if u < 0 || u >= UW { return false }
        let cy = max(0, min(MH - 1, y))
        return waterM[mIdx(u, cy)]
    }

    func stampWaterShore(_ ux: Int, _ uy: Int, _ c: Int, _ r: Int, markLand: Bool = false) {
        if !inB(ux, uy) { return }
        setTile(L02_WATER0, ux, uy, SH_WATER, c, r)
        if markLand && elev[idx(ux, uy)] == 1 {
            waterShoreLand[idx(ux, uy)] = true
        }
    }

    // Pass 2: Straight N / S / W / E Water Banks
    for y in 0..<MH {
        for u in 0..<UW {
            if !isW(u, y) { continue }
            let lN = !isW(u, y + 1), lS = !isW(u, y - 1)
            let lW = !isW(u - 1, y), lE = !isW(u + 1, y)
            let x = u * 2
            if lN && !lS && !lW && !lE {
                stampWaterShore(x,   y + 1, 2, 0, markLand: true)
                stampWaterShore(x+1, y + 1, 3, 0, markLand: true)
                stampWaterShore(x,   y,     2, 1)
                stampWaterShore(x+1, y,     3, 1)
            } else if lS && !lN && !lW && !lE {
                stampWaterShore(x,   y,     2, 4)
                stampWaterShore(x+1, y,     3, 4)
                stampWaterShore(x,   y - 1, 2, 5, markLand: true)
                stampWaterShore(x+1, y - 1, 3, 5, markLand: true)
            } else if lW && !lE && !lN && !lS {
                let rr = 2 + (y & 1)
                stampWaterShore(x - 1, y, 0, rr, markLand: true)
                stampWaterShore(x,     y, 1, rr)
            } else if lE && !lW && !lN && !lS {
                let rr = 2 + (y & 1)
                stampWaterShore(x + 1, y, 4, rr)
                stampWaterShore(x + 2, y, 5, rr, markLand: true)
            }
        }
    }

    // Pass 3: Concave 2:1 Diagonal Slopes & Clean 90° Inner Corners (ZERO orphan edge tiles!)
    for y in 1..<(MH - 1) {
        for u in 1..<(UW - 1) {
            if !isW(u, y) { continue }
            let lN = !isW(u, y + 1), lS = !isW(u, y - 1)
            let lW = !isW(u - 1, y), lE = !isW(u + 1, y)
            let x = u * 2

            if lN && lW && !lS && !lE {
                let straightS = isW(u, y - 1) && !isW(u - 1, y - 1)
                if straightS {
                    // Clean 90° inner NW corner matching straight West bank (0,2)(1,2) directly below!
                    stampWaterShore(x - 1, y + 1, 0, 0, markLand: true)
                    stampWaterShore(x,     y + 1, 1, 0, markLand: true)
                    stampWaterShore(x + 1, y + 1, 2, 0, markLand: true)
                    stampWaterShore(x - 1, y,     0, 1, markLand: true)
                    stampWaterShore(x,     y,     1, 1)
                    stampWaterShore(x + 1, y,     2, 1)
                } else {
                    // True 2:1 Diagonal NW Shore (exact RiverBend 2x3 block!)
                    stampWaterShore(x,   y + 1, 8, 0, markLand: true)
                    stampWaterShore(x+1, y + 1, 9, 0, markLand: true)
                    stampWaterShore(x,   y,     8, 1)
                    stampWaterShore(x+1, y,     9, 1)
                    if isW(u, y - 1) {
                        stampWaterShore(x,   y - 1, 8, 2)
                        stampWaterShore(x+1, y - 1, 9, 2)
                    }
                }
            } else if lN && lE && !lS && !lW {
                let straightS = isW(u, y - 1) && !isW(u + 1, y - 1)
                if straightS {
                    // Clean 90° inner NE corner matching straight East bank (4,2)(5,2) directly below!
                    stampWaterShore(x,     y + 1, 3, 0, markLand: true)
                    stampWaterShore(x + 1, y + 1, 4, 0, markLand: true)
                    stampWaterShore(x + 2, y + 1, 5, 0, markLand: true)
                    stampWaterShore(x,     y,     3, 1)
                    stampWaterShore(x + 1, y,     4, 1)
                    stampWaterShore(x + 2, y,     5, 1, markLand: true)
                } else {
                    stampWaterShore(x,   y + 1, 11, 0, markLand: true)
                    stampWaterShore(x+1, y + 1, 12, 0, markLand: true)
                    stampWaterShore(x,   y,     11, 1)
                    stampWaterShore(x+1, y,     12, 1)
                    if isW(u, y - 1) {
                        stampWaterShore(x,   y - 1, 11, 2)
                        stampWaterShore(x+1, y - 1, 12, 2)
                    }
                }
            } else if lS && lW && !lN && !lE {
                let straightN = isW(u, y + 1) && !isW(u - 1, y + 1)
                if straightN {
                    // Clean 90° inner SW corner matching straight West bank (0,2)(1,2) directly above!
                    stampWaterShore(x - 1, y,     0, 4, markLand: true)
                    stampWaterShore(x,     y,     1, 4)
                    stampWaterShore(x + 1, y,     2, 4)
                    stampWaterShore(x - 1, y - 1, 0, 5, markLand: true)
                    stampWaterShore(x,     y - 1, 1, 5, markLand: true)
                    stampWaterShore(x + 1, y - 1, 2, 5, markLand: true)
                } else {
                    if isW(u, y + 1) {
                        stampWaterShore(x,   y + 1, 8, 3)
                        stampWaterShore(x+1, y + 1, 9, 3)
                    }
                    stampWaterShore(x,   y,     8, 4)
                    stampWaterShore(x+1, y,     9, 4)
                    stampWaterShore(x,   y - 1, 8, 5, markLand: true)
                    stampWaterShore(x+1, y - 1, 9, 5, markLand: true)
                }
            } else if lS && lE && !lN && !lW {
                let straightN = isW(u, y + 1) && !isW(u + 1, y + 1)
                if straightN {
                    // Clean 90° inner SE corner matching straight East bank (4,2)(5,2) directly above!
                    stampWaterShore(x,     y,     3, 4)
                    stampWaterShore(x + 1, y,     4, 4)
                    stampWaterShore(x + 2, y,     5, 4, markLand: true)
                    stampWaterShore(x,     y - 1, 3, 5, markLand: true)
                    stampWaterShore(x + 1, y - 1, 4, 5, markLand: true)
                    stampWaterShore(x + 2, y - 1, 5, 5, markLand: true)
                } else {
                    if isW(u, y + 1) {
                        stampWaterShore(x,   y + 1, 11, 3)
                        stampWaterShore(x+1, y + 1, 12, 3)
                    }
                    stampWaterShore(x,   y,     11, 4)
                    stampWaterShore(x+1, y,     12, 4)
                    stampWaterShore(x,   y - 1, 11, 5, markLand: true)
                    stampWaterShore(x+1, y - 1, 12, 5, markLand: true)
                }
            }
        }
    }

    // Pass 4: PIXEL-ALIGNED Convex Land Headland & 1-Macro-Step Jog Corners (Exact Forge of the Fae Alignment!)
    // - Wide headlands (horizontal coast >= 2 macro-cols): Full 3-col Large Islet curves (15..17 / 18..20)
    // - 1-macro-col jogs (2-tile river step, e.g. BUG_02):
    //     * SW/SE: 2-col Large Islet curves (15..16, 2..4) & (19..20, 2..4) flowing directly into Pass 3 (4..5, 0..1) / (0..1, 0..1)!
    //     * NW/NE: 2-col Small Islet curves (17..18, 5..6) & (19..20, 5..6) flowing directly into Pass 3 (4..5, 4..5) / (0..1, 4..5)!
    for y in 2..<(MH - 2) {
        for u in 2..<(UW - 2) {
            if isW(u, y) { continue } // Must be LAND
            let wN = isW(u, y + 1), wS = isW(u, y - 1)
            let wW = isW(u - 1, y), wE = isW(u + 1, y)
            let x = u * 2

            // NW Convex Land Corner (Water N, W, NW; Land S, E; straight West coast directly below!)
            if wN && wW && isW(u - 1, y + 1) && !wS && !wE && isW(u - 1, y - 1) {
                let wideEast = isW(u + 1, y + 1)
                if wideEast {
                    // Sweeping 3-col Large Islet NW headland joining (2..3, 4..5) at x+2 & (4..5, 2..3) at y-1
                    stampWaterShore(x - 1, y + 1, 15, 0)
                    stampWaterShore(x,     y + 1, 16, 0)
                    stampWaterShore(x + 1, y + 1, 17, 0)
                    stampWaterShore(x - 1, y,     15, 1)
                    stampWaterShore(x,     y,     16, 1, markLand: true)
                    stampWaterShore(x + 1, y,     17, 1, markLand: true)
                } else {
                    // Compact 2-col Small Islet NW curve joining Pass 3 inner SE (4..5, 4..5) at x+1, x+2!
                    stampWaterShore(x - 1, y + 1, 17, 5)
                    stampWaterShore(x,     y + 1, 18, 5)
                    stampWaterShore(x - 1, y,     17, 6)
                    stampWaterShore(x,     y,     18, 6, markLand: true)
                }
            }
            // NE Convex Land Corner (Water N, E, NE; Land S, W; straight East coast directly below!)
            if wN && wE && isW(u + 1, y + 1) && !wS && !wW && isW(u + 1, y - 1) {
                let wideWest = isW(u - 1, y + 1)
                if wideWest {
                    // Sweeping 3-col Large Islet NE headland joining (2..3, 4..5) at x-1 & (0..1, 2..3) at y-1
                    stampWaterShore(x,     y + 1, 18, 0)
                    stampWaterShore(x + 1, y + 1, 19, 0)
                    stampWaterShore(x + 2, y + 1, 20, 0)
                    stampWaterShore(x,     y,     18, 1, markLand: true)
                    stampWaterShore(x + 1, y,     19, 1, markLand: true)
                    stampWaterShore(x + 2, y,     20, 1)
                } else {
                    // Compact 2-col Small Islet NE curve joining Pass 3 inner SW (0..1, 4..5) at x-1, x!
                    stampWaterShore(x + 1, y + 1, 19, 5)
                    stampWaterShore(x + 2, y + 1, 20, 5)
                    stampWaterShore(x + 1, y,     19, 6, markLand: true)
                    stampWaterShore(x + 2, y,     20, 6)
                }
            }
            // SW Convex Land Corner (Water S, W, SW; Land N, E; straight West coast directly above!)
            if wS && wW && isW(u - 1, y - 1) && !wN && !wE && isW(u - 1, y + 1) {
                let wideEast = isW(u + 1, y - 1)
                let roomNorth = !isW(u, y + 2) && !isW(u + 1, y + 2)
                if wideEast && roomNorth {
                    // Sweeping 3-col Large Islet SW headland: (15..17, 3) aligns with (2..3, 0) on row y; (15..17, 4) with (2..3, 1) on row y-1!
                    stampWaterShore(x - 1, y + 1, 15, 2)
                    stampWaterShore(x,     y + 1, 16, 2, markLand: true)
                    stampWaterShore(x + 1, y + 1, 17, 2, markLand: true)
                    stampWaterShore(x - 1, y,     15, 3)
                    stampWaterShore(x,     y,     16, 3, markLand: true)
                    stampWaterShore(x + 1, y,     17, 3, markLand: true)
                    stampWaterShore(x - 1, y - 1, 15, 4)
                    stampWaterShore(x,     y - 1, 16, 4)
                    stampWaterShore(x + 1, y - 1, 17, 4)
                } else if roomNorth {
                    // 1-macro-col jog east: 2-col Large Islet SW curve flowing seamlessly into Pass 3 inner NE (4..5, 0..1) at x+1, x+2!
                    stampWaterShore(x - 1, y + 1, 15, 2)
                    stampWaterShore(x,     y + 1, 16, 2, markLand: true)
                    stampWaterShore(x - 1, y,     15, 3)
                    stampWaterShore(x,     y,     16, 3, markLand: true)
                    stampWaterShore(x - 1, y - 1, 15, 4)
                    stampWaterShore(x,     y - 1, 16, 4)
                } else {
                    // Tight 2-tile vertical peninsula: use 2-row Small Islet SW corner on y, y-1 without touching y+1!
                    stampWaterShore(x - 1, y,     17, 7)
                    stampWaterShore(x,     y,     18, 7, markLand: true)
                    stampWaterShore(x - 1, y - 1, 17, 8)
                    stampWaterShore(x,     y - 1, 18, 8)
                }
            }
            // SE Convex Land Corner (Water S, E, SE; Land N, W; straight East coast directly above!)
            if wS && wE && isW(u + 1, y - 1) && !wN && !wW && isW(u + 1, y + 1) {
                let wideWest = isW(u - 1, y - 1)
                let roomNorth = !isW(u, y + 2) && !isW(u - 1, y + 2)
                if wideWest && roomNorth {
                    // Sweeping 3-col Large Islet SE headland: (18..20, 3) aligns with (2..3, 0) on row y; (18..20, 4) with (2..3, 1) on row y-1!
                    stampWaterShore(x,     y + 1, 18, 2, markLand: true)
                    stampWaterShore(x + 1, y + 1, 19, 2, markLand: true)
                    stampWaterShore(x + 2, y + 1, 20, 2)
                    stampWaterShore(x,     y,     18, 3, markLand: true)
                    stampWaterShore(x + 1, y,     19, 3, markLand: true)
                    stampWaterShore(x + 2, y,     20, 3)
                    stampWaterShore(x,     y - 1, 18, 4)
                    stampWaterShore(x + 1, y - 1, 19, 4)
                    stampWaterShore(x + 2, y - 1, 20, 4)
                } else if roomNorth {
                    // 1-macro-col jog west: 2-col Large Islet SE curve flowing seamlessly into Pass 3 inner NW (0..1, 0..1) at x-1, x!
                    stampWaterShore(x + 1, y + 1, 19, 2, markLand: true)
                    stampWaterShore(x + 2, y + 1, 20, 2)
                    stampWaterShore(x + 1, y,     19, 3, markLand: true)
                    stampWaterShore(x + 2, y,     20, 3)
                    stampWaterShore(x + 1, y - 1, 19, 4)
                    stampWaterShore(x + 2, y - 1, 20, 4)
                } else {
                    // Tight 2-tile vertical peninsula: use 2-row Small Islet SE corner on y, y-1 without touching y+1!
                    stampWaterShore(x + 1, y,     19, 7, markLand: true)
                    stampWaterShore(x + 2, y,     20, 7)
                    stampWaterShore(x + 1, y - 1, 19, 8)
                    stampWaterShore(x + 2, y - 1, 20, 8)
                }
            }
        }
    }

    // Pass 5: Scenic Mini Water Islets (6x5 Large & 4x4 Small in wide open lake basins!)
    func stampMiniIslet(cx: Int, cy: Int, large: Bool) {
        let wSz = large ? 6 : 4
        let hSz = large ? 5 : 4
        let c0  = large ? 15 : 17
        let r0  = large ? 0  : 5
        let x0  = cx - wSz / 2
        let yTop = cy + hSz / 2
        for dy in -2...(hSz + 1) {
            for dx in -2...(wSz + 1) {
                let gx = x0 + dx, gy = yTop - dy
                if !inB(gx, gy) || elev[idx(gx, gy)] != 0 || bridgeZone[idx(gx, gy)] || waterIsletZone[idx(gx, gy)] {
                    return
                }
                let cur = getTile(L02_WATER0, gx, gy)
                let cc = tileCol(cur), rr = tileRow(cur)
                if !((cc == 10 && rr == 3) || ((cc == 2 || cc == 3) && (rr == 2 || rr == 3))) {
                    return
                }
            }
        }
        for r in 0..<hSz {
            for c in 0..<wSz {
                let gx = x0 + c, gy = yTop - r
                setTile(L02_WATER0, gx, gy, SH_WATER, c0 + c, r0 + r)
                waterIsletZone[idx(gx, gy)] = true
            }
        }
    }

    let isletSpecs: [(Int, Int, Bool)] = [
        (196, 190, false), // Central Lake NW Bay (4x4)
        (262, 184, true),  // Central Lake NE Bay (6x5)
        (238, 136, false), // Central Lake South Bay (4x4)
        (88,  148, true),  // West Grand Lake centerpiece (6x5)
        (106, 137, false), // West Grand Lake East cove (4x4)
        (82,  84,  false), // SW Scenic Lagoon (4x4)
        (352, 150, true),  // East Grand Lake centerpiece (6x5)
        (368, 216, false), // NE Forest Cove (4x4)
        (202, 282, false)  // North Headwater Pool (4x4)
    ]
    for sp in isletSpecs {
        stampMiniIslet(cx: sp.0, cy: sp.1, large: sp.2)
    }

    // Pass 6: ZERO-GAP Whitewater Rapids anchored Bank-to-Bank!
    // Exact RiverBend y=-24 rule: (0,2..3) [West land] -> (3,6) [replaces (1,2..3)!] -> (4,6)... -> (5,6) [replaces (4,2..3)!] -> (5,2..3) [East land]!
    func stampBankToBankRapid(yTarget: Int, yRange: Int, xSearch0: Int, xSearch1: Int) {
        // Search near yTarget for a row where West bank is clean (1,2..3) and East bank is clean (4,2..3)!
        for dy in 0...yRange {
            for sign in [0, 1, -1] {
                if dy == 0 && sign != 0 { continue }
                let uy = yTarget + dy * sign
                if uy < 2 || uy >= MH - 2 { continue }
                var xL = -1, xR = -1
                for ux in xSearch0...xSearch1 {
                    let v = getTile(L02_WATER0, ux, uy)
                    let cc = tileCol(v), rr = tileRow(v)
                    if elev[idx(ux, uy)] == 0 && cc == 1 && (rr == 2 || rr == 3) { xL = ux }
                    if elev[idx(ux, uy)] == 0 && cc == 4 && (rr == 2 || rr == 3) && xL >= 0 {
                        // Verify all tiles between xL+1 .. ux-1 are pure deep water & clear of bridges!
                        var allDeep = (ux - xL >= 4) && (ux - xL <= 14)
                        for mx in (xL + 1)..<ux where allDeep {
                            let mv = getTile(L02_WATER0, mx, uy)
                            let mc = tileCol(mv), mr = tileRow(mv)
                            if elev[idx(mx, uy)] != 0 || bridgeZone[idx(mx, uy)] || waterIsletZone[idx(mx, uy)] { allDeep = false; break }
                            if !((mc == 10 && mr == 3) || ((mc == 2 || mc == 3) && (mr == 2 || mr == 3))) { allDeep = false; break }
                        }
                        if allDeep { xR = ux; break }
                    }
                }
                if xL >= 0 && xR > xL {
                    for ux in xL...xR {
                        let tc = (ux == xL) ? 3 : ((ux == xR) ? 5 : 4)
                        setTile(L02_WATER0, ux, uy, SH_WATER, tc, 6)
                        waterRapidZone[idx(ux, uy)] = true
                    }
                    return
                }
            }
        }
    }
    stampBankToBankRapid(yTarget: 242, yRange: 10, xSearch0: 192, xSearch1: 224) // North Headwater Rapid (inside C5!)
    stampBankToBankRapid(yTarget: 296, yRange: 10, xSearch0: 180, xSearch1: 214) // Upper North Rapid
    stampBankToBankRapid(yTarget: 56,  yRange: 10, xSearch0: 214, xSearch1: 246) // South Outflow Rapid (inside C8!)
    stampBankToBankRapid(yTarget: 24,  yRange: 10, xSearch0: 216, xSearch1: 248) // Lower South Rapid
    stampBankToBankRapid(yTarget: 234, yRange: 10, xSearch0: 60,  xSearch1: 92)  // West River Rapid
    stampBankToBankRapid(yTarget: 106, yRange: 10, xSearch0: 344, xSearch1: 378) // East River Rapid
}

// -----------------------------------------------------------------------------
// ZERO-BUG DUAL-GRID 45° FLUSH-BEVEL GRASS COMPILER
// -----------------------------------------------------------------------------
var vLight = [Bool](repeating: false, count: (MW + 1) * (MH + 1))
var vShad  = [Bool](repeating: false, count: (MW + 1) * (MH + 1))
@inline(__always) func vIdx(_ vx: Int, _ vy: Int) -> Int { vy * (MW + 1) + vx }

func smoothVertexMask(_ mask: inout [Bool], passes: Int) {
    let vw = MW + 1, vh = MH + 1
    for _ in 0..<passes {
        var tmp = mask
        for vy in 1..<(vh - 1) {
            for vx in 1..<(vw - 1) {
                let c = mask[vIdx(vx, vy)]
                let n = mask[vIdx(vx, vy+1)], s = mask[vIdx(vx, vy-1)]
                let w = mask[vIdx(vx-1, vy)], e = mask[vIdx(vx+1, vy)]
                let n4 = (n ? 1:0) + (s ? 1:0) + (w ? 1:0) + (e ? 1:0)
                if c && n4 <= 1 { tmp[vIdx(vx, vy)] = false }
                else if !c && n4 >= 3 { tmp[vIdx(vx, vy)] = true }
            }
        }
        for vy in 0..<(vh - 1) {
            for vx in 0..<(vw - 1) {
                let a = tmp[vIdx(vx, vy)], b = tmp[vIdx(vx+1, vy)]
                let c = tmp[vIdx(vx, vy+1)], d = tmp[vIdx(vx+1, vy+1)]
                if a == d && b == c && a != b {
                    tmp[vIdx(vx, vy)] = false; tmp[vIdx(vx+1, vy+1)] = false
                }
            }
        }
        mask = tmp
    }
}

func compileGroundAndDualGridGrass() {
    print("4. Compiling Valley V2 ground, 45° Dual-Grid 2-shade grass, tufts & rounded flower meadows...")

    for uy in 0..<MH {
        for ux in 0..<MW {
            if elev[idx(ux, uy)] >= 1 {
                setTile(L01_GROUND0, ux, uy, SH_CLIFFS, 2 + (ux & 1), 2 + (uy & 1))
            }
        }
    }

    // =========================================================================
    // GRASS-TO-SHORE & CLIFF DESIGN RULE (LOCKED — VALLEY STYLE):
    //   Grass covers land ALL THE WAY up to rocky waterbanks, islets & future
    //   Layer-2+ cliffs, leaving only tiny organic 2-5px dirt peeks along the
    //   rock rim (SH_WATER_GRASS / wildernessTilesCliffsGrass_ValleyLip.png).
    //   Full dirt is reserved ONLY for roads (surf==4), Starter Farm (surf==9),
    //   and bridge landings (bridgeZone)!
    // =========================================================================
    for vy in 0...MH {
        for vx in 0...MW {
            var okLight = true
            var nearWaterForShad = false
            var flowerBias = false
            for dy in -2...1 {
                for dx in -2...1 {
                    let tx = vx + dx, ty = vy + dy
                    if !inB(tx, ty) { continue }
                    let i = idx(tx, ty)
                    if elev[i] == 0 || waterShoreLand[i] {
                        nearWaterForShad = true
                    }
                    if dx >= -1 && dx <= 0 && dy >= -1 && dy <= 0 {
                        if surf[i] == 4 || surf[i] == 9 || bridgeZone[i] { okLight = false }
                        if surf[i] == 5 { flowerBias = true }
                    }
                }
            }
            vLight[vIdx(vx, vy)] = okLight
            if okLight && !nearWaterForShad {
                let n = fbm(Double(vx), Double(vy), 404) - (flowerBias ? 0.22 : 0.0)
                let borderCool = (vy > 268 || vx < 44 || vx > 404) ? 0.055 : 0.0
                vShad[vIdx(vx, vy)] = (n + borderCool) >= 0.525
            }
        }
    }

    smoothVertexMask(&vLight, passes: 2)
    smoothVertexMask(&vShad, passes: 2)

    for vy in 1..<MH {
        for vx in 1..<MW {
            if vShad[vIdx(vx, vy)] {
                let allLight = vLight[vIdx(vx, vy)] &&
                               vLight[vIdx(vx-1, vy)] && vLight[vIdx(vx+1, vy)] &&
                               vLight[vIdx(vx, vy-1)] && vLight[vIdx(vx, vy+1)] &&
                               vLight[vIdx(vx-1, vy-1)] && vLight[vIdx(vx+1, vy-1)] &&
                               vLight[vIdx(vx-1, vy+1)] && vLight[vIdx(vx+1, vy+1)]
                if !allLight { vShad[vIdx(vx, vy)] = false }
            }
        }
    }
    smoothVertexMask(&vShad, passes: 1)

    // Upgrade ALL grassy waterbanks & lake islets on L02_WATER0 from SH_WATER -> SH_WATER_GRASS!
    // Only bridge approaches & roads touching water keep SH_WATER (clean dirt landing)!
    for uy in 0..<MH {
        for ux in 0..<MW {
            let i = idx(ux, uy)
            let wv = layers[L02_WATER0][i]
            if wv == 0 || tileSh(wv) != SH_WATER { continue }
            let col = tileCol(wv), row = tileRow(wv)
            if waterIsletZone[i] {
                setTile(L02_WATER0, ux, uy, SH_WATER_GRASS, col, row)
                continue
            }
            // Check whether this waterbank tile sits in grass territory (not a bridge landing or road!)
            let sw = vLight[vIdx(ux, uy)], se = vLight[vIdx(ux + 1, uy)]
            let nw = vLight[vIdx(ux, uy + 1)], ne = vLight[vIdx(ux + 1, uy + 1)]
            let gCount = (sw ? 1:0) + (se ? 1:0) + (nw ? 1:0) + (ne ? 1:0)
            if gCount == 4 && !bridgeZone[i] && surf[i] != 4 && surf[i] != 9 {
                setTile(L02_WATER0, ux, uy, SH_WATER_GRASS, col, row)
            }
        }
    }

    func emitDualGrass(_ vMask: [Bool], colOff: Int, targetLayer: Int, emitClumps: Bool) {
        for uy in 0..<MH {
            for ux in 0..<MW {
                let i = idx(ux, uy)
                let wv = layers[L02_WATER0][i]
                let isWaterBankTile = (wv != 0) && (tileSh(wv) == SH_WATER || tileSh(wv) == SH_WATER_GRASS)
                if elev[i] == 0 && !(colOff == 0 && isWaterBankTile && tileSh(wv) == SH_WATER) { continue }
                // Already fully grass-covered by SH_WATER_GRASS -> skip L03 overwrite so shore rocks & tiny Valley dirt peeks shine through!
                if isWaterBankTile && tileSh(wv) == SH_WATER_GRASS { continue }
                let sw = vMask[vIdx(ux, uy)], se = vMask[vIdx(ux + 1, uy)]
                let nw = vMask[vIdx(ux, uy + 1)], ne = vMask[vIdx(ux + 1, uy + 1)]
                let bits = (nw ? 8:0) | (ne ? 4:0) | (sw ? 2:0) | (se ? 1:0)
                if bits == 0 {
                    if emitClumps && !waterShoreLand[i] && elev[i] >= 1 && surf[i] != 9 && !bridgeZone[i] {
                        let nearG = (ux > 0 && vMask[vIdx(ux, uy)]) || (ux < MW - 1 && vMask[vIdx(ux+1, uy)])
                        if nearG && (hash2(ux, uy, 733) % 100 < 10) {
                            setTile(L05_GROUND_STK0, ux, uy, SH_GRASS, 13 + (hash2(ux, uy, 739) % 3), 2)
                        }
                    }
                    continue
                }
                // On shaded grass layer, stay strictly off waterShoreLand & water bank tiles
                if colOff == 16 && (waterShoreLand[i] || isWaterBankTile) { continue }
                var c = 0, r = 0
                switch bits {
                case 15:
                    let h = hash2(ux, uy, 911) % 100
                    if colOff == 16 && h < 14 { c = 27 + (h % 3); r = 0 }
                    else { c = colOff + 1 + (hash2(ux, uy, 19) & 1); r = 1 + (hash2(ux, uy, 31) & 1) }
                case 12: c = colOff + 7 + (ux & 1); r = 4
                case 3:  c = colOff + 7 + (ux & 1); r = 7
                case 10: c = colOff + 6; r = 5 + (uy & 1)
                case 5:  c = colOff + 9; r = 5 + (uy & 1)
                case 1:  c = colOff + 10; r = 7
                case 2:  c = colOff + 11; r = 7
                case 4:  c = colOff + 10; r = 8
                case 8:  c = colOff + 11; r = 8
                case 14: c = colOff + 6;  r = 4
                case 13: c = colOff + 9;  r = 4
                case 11: c = colOff + 6;  r = 7
                case 7:  c = colOff + 9;  r = 7
                case 9:  c = colOff + 6;  r = 4
                case 6:  c = colOff + 9;  r = 4
                default: continue
                }
                setTile(targetLayer, ux, uy, SH_GRASS, c, r)
            }
        }
    }

    emitDualGrass(vLight, colOff: 0,  targetLayer: L03_GRASS_LIGHT0, emitClumps: true)
    emitDualGrass(vShad,  colOff: 16, targetLayer: L04_GRASS_SHAD0,  emitClumps: false)

    // Sparse Valley Storytelling Earth Details (Circular Pits, Cream Pebbles, Grey-Olive Gravel) & Grass Tufts
    var placedDirtDetail = [Bool](repeating: false, count: MW * MH)
    for uy in 1..<(MH - 1) {
        for ux in 1..<(MW - 1) {
            let i = idx(ux, uy)
            if elev[i] == 0 || waterShoreLand[i] || bridgeZone[i] || farmSoil[i] != 0 { continue }
            if getTile(L05_GROUND_STK0, ux, uy) != 0 { continue }
            let h = hash2(ux, uy, 557) % 100
            let fullGrass = vLight[vIdx(ux, uy)] && vLight[vIdx(ux+1, uy)] && vLight[vIdx(ux, uy+1)] && vLight[vIdx(ux+1, uy+1)]
            let fullShad  = vShad[vIdx(ux, uy)]  && vShad[vIdx(ux+1, uy)]  && vShad[vIdx(ux, uy+1)]  && vShad[vIdx(ux+1, uy+1)]
            let pureDirt  = getTile(L03_GRASS_LIGHT0, ux, uy) == 0 && getTile(L04_GRASS_SHAD0, ux, uy) == 0
            if pureDirt {
                // Ensure no adjacent tile already has a dirt detail so pits/pebbles stay organically sparse!
                let nearD = placedDirtDetail[idx(ux-1, uy)] || placedDirtDetail[idx(ux+1, uy)]
                         || placedDirtDetail[idx(ux, uy-1)] || placedDirtDetail[idx(ux, uy+1)]
                         || placedDirtDetail[idx(ux-1, uy-1)] || placedDirtDetail[idx(ux+1, uy-1)]
                let nearWaterShore = waterShoreLand[idx(ux-1, uy)] || waterShoreLand[idx(ux+1, uy)]
                                  || waterShoreLand[idx(ux, uy-1)] || waterShoreLand[idx(ux, uy+1)]
                if !nearD && !nearWaterShore && h < 16 {
                    let pick = hash2(ux, uy, 607) % 100
                    let dc: Int, dr: Int
                    if pick < 48 {
                        // Row 0 (cols 0..7): Crisp Valley circular pits & 3-pit clusters
                        dc = hash2(ux, uy, 613) % 8; dr = 0
                    } else if pick < 76 {
                        // Row 1 (cols 0..3): Cream-Beige pebble clusters
                        dc = hash2(ux, uy, 619) % 4; dr = 1
                    } else {
                        // Row 1 (cols 4..7): Grey-Olive gravel clusters
                        dc = 4 + (hash2(ux, uy, 631) % 4); dr = 1
                    }
                    setTile(L05_GROUND_STK0, ux, uy, SH_DIRT_DETAILS, dc, dr)
                    placedDirtDetail[i] = true
                }
            } else if fullGrass && h < 14 {
                setTile(L05_GROUND_STK0, ux, uy, SH_TUFTS, (fullShad ? 4 : 0) + (hash2(ux, uy, 571) % 4), 0)
            }
        }
    }

    // Rounded Organic Dandelion & Wildflower Meadows + Row 4/9 Perimeter Sprigs!
    var fMask = [Bool](repeating: false, count: MW * MH)
    for uy in 2..<(MH - 2) {
        for ux in 2..<(MW - 2) {
            let i = idx(ux, uy)
            if elev[i] == 1 && surf[i] == 5 && !waterShoreLand[i] && !bridgeZone[i] {
                let fullGrass = vLight[vIdx(ux, uy)] && vLight[vIdx(ux+1, uy)] && vLight[vIdx(ux, uy+1)] && vLight[vIdx(ux+1, uy+1)]
                if fullGrass && sNoise(Double(ux) * 0.24, Double(uy) * 0.24, 919) > 0.34 {
                    fMask[i] = true
                }
            }
        }
    }
    for _ in 0..<2 {
        var tmp = fMask
        for uy in 2..<(MH - 2) {
            for ux in 2..<(MW - 2) {
                let c = fMask[idx(ux, uy)]
                let n4 = (fMask[idx(ux, uy+1)] ? 1:0) + (fMask[idx(ux, uy-1)] ? 1:0) +
                         (fMask[idx(ux-1, uy)] ? 1:0) + (fMask[idx(ux+1, uy)] ? 1:0)
                if c && n4 <= 1 { tmp[idx(ux, uy)] = false }
                else if !c && n4 >= 3 && surf[idx(ux, uy)] == 5 { tmp[idx(ux, uy)] = true }
            }
        }
        fMask = tmp
    }
    for uy in 2..<(MH - 2) {
        for ux in 2..<(MW - 2) {
            let i = idx(ux, uy)
            if elev[i] != 1 || waterShoreLand[i] || bridgeZone[i] { continue }
            let fullGrass = vLight[vIdx(ux, uy)] && vLight[vIdx(ux+1, uy)] && vLight[vIdx(ux, uy+1)] && vLight[vIdx(ux+1, uy+1)]
            if !fullGrass { continue }
            let dark = vShad[vIdx(ux, uy)] && vShad[vIdx(ux+1, uy)] && vShad[vIdx(ux, uy+1)] && vShad[vIdx(ux+1, uy+1)]
            let rOff = dark ? 5 : 0
            if fMask[i] {
                let n = fMask[idx(ux, uy+1)], s = fMask[idx(ux, uy-1)]
                let w = fMask[idx(ux-1, uy)], e = fMask[idx(ux+1, uy)]
                let c: Int, r: Int
                if !n && !w      { c = 0; r = rOff + 0 }
                else if !n && !e { c = 3; r = rOff + 0 }
                else if !s && !w { c = 0; r = rOff + 2 }
                else if !s && !e { c = 3; r = rOff + 2 }
                else if !n       { c = 1 + (ux & 1); r = rOff + 0 }
                else if !s       { c = 1 + (ux & 1); r = rOff + 2 }
                else if !w       { c = 0; r = rOff + 1 }
                else if !e       { c = 3; r = rOff + 1 }
                else             { c = 1 + (hash2(ux, uy, 811) & 1); r = rOff + 1 }
                setTile(L06_FLOWERS0, ux, uy, SH_FLOWERS, c, r)
            } else {
                let nearF = fMask[idx(ux, uy+1)] || fMask[idx(ux, uy-1)] || fMask[idx(ux-1, uy)] || fMask[idx(ux+1, uy)]
                let roll = hash2(ux, uy, 823) % 100
                if (nearF && roll < 54) || (surf[i] == 5 && roll < 26) || (roll < 3) {
                    setTile(L06_FLOWERS0, ux, uy, SH_FLOWERS, hash2(ux, uy, 829) % 7, rOff + 4)
                }
            }
        }
    }

    // Starter Farm 4x4 Rounded Soil
    for uy in 1..<(MH - 1) {
        for ux in 1..<(MW - 1) {
            let t = farmSoil[idx(ux, uy)]
            if t == 0 { continue }
            let n = farmSoil[idx(ux, uy + 1)] == t
            let e = farmSoil[idx(ux + 1, uy)] == t
            let s = farmSoil[idx(ux, uy - 1)] == t
            let w = farmSoil[idx(ux - 1, uy)] == t
            let mask = (n ? 1:0) | (e ? 2:0) | (s ? 4:0) | (w ? 8:0)
            let sh = (t == 1) ? SH_SOIL_DRY : SH_SOIL_WET
            setTile(L07_FARM_SOIL, ux, uy, sh, mask % 4, mask / 4)
        }
    }
}

// -----------------------------------------------------------------------------
// Place Bridges, Paired Granite Boulders + Shadows, Water Rocks, Flora & Chi Tham
// -----------------------------------------------------------------------------
func placeProps() {
    print("5. Placing 10 wooden bridges, water rocks, granite boulders + shadows, flora & Chi Tham...")

    for b in bridges {
        if b.isArch && !b.isVertical {
            let yBase = Double(b.y0 + b.bh / 2) - 2.0
            let midCount = max(0, b.bw - 4)
            props.append(PropItem(relPath: "03_Bridges/MODULAR_ArchBridge_01A_Hor_W_Base.png",  ux: Double(b.x0), uy: yBase, sortLayer: "Bridges",  sortOrder: 0, flipX: false))
            props.append(PropItem(relPath: "03_Bridges/MODULAR_ArchBridge_01A_Hor_W_Above.png", ux: Double(b.x0), uy: yBase, sortLayer: "Overhead", sortOrder: 0, flipX: false))
            for i in 0..<midCount {
                let pil = (midCount >= 4 && (i == midCount / 3 || i == (midCount * 2) / 3))
                let basePath = pil ? "03_Bridges/MODULAR_ArchBridge_01A_Hor_MidPillar_Base.png" : "03_Bridges/MODULAR_ArchBridge_01A_Hor_Mid_Base.png"
                props.append(PropItem(relPath: basePath, ux: Double(b.x0 + 2 + i), uy: yBase, sortLayer: "Bridges",  sortOrder: 0, flipX: false))
                props.append(PropItem(relPath: "03_Bridges/MODULAR_ArchBridge_01A_Hor_Mid_Above.png", ux: Double(b.x0 + 2 + i), uy: yBase, sortLayer: "Overhead", sortOrder: 0, flipX: false))
            }
            props.append(PropItem(relPath: "03_Bridges/MODULAR_ArchBridge_01A_Hor_E_Base.png",  ux: Double(b.x0 + 2 + midCount), uy: yBase, sortLayer: "Bridges",  sortOrder: 0, flipX: false))
            props.append(PropItem(relPath: "03_Bridges/MODULAR_ArchBridge_01A_Hor_E_Above.png", ux: Double(b.x0 + 2 + midCount), uy: yBase, sortLayer: "Overhead", sortOrder: 0, flipX: false))
        } else if !b.isVertical {
            let yMid = Double(b.y0 + b.bh / 2) - 2.0
            let yEnd = yMid - 1.0
            let midCount = max(0, b.bw - 4)
            props.append(PropItem(relPath: "03_Bridges/wildernessObjectsBridgePlankHorW.png",        ux: Double(b.x0), uy: yEnd, sortLayer: "Bridges",  sortOrder: 0, flipX: false))
            props.append(PropItem(relPath: "03_Bridges/wildernessObjectsBridgePlankRailingHorW.png", ux: Double(b.x0), uy: yMid, sortLayer: "Overhead", sortOrder: 0, flipX: false))
            for i in 0..<midCount {
                let v = i % 6
                props.append(PropItem(relPath: "03_Bridges/wildernessObjectsBridgePlankHor0\(v).png",        ux: Double(b.x0 + 2 + i), uy: yMid, sortLayer: "Bridges",  sortOrder: 0, flipX: false))
                props.append(PropItem(relPath: "03_Bridges/wildernessObjectsBridgePlankRailingHor0\(v).png", ux: Double(b.x0 + 2 + i), uy: yMid, sortLayer: "Overhead", sortOrder: 0, flipX: false))
            }
            props.append(PropItem(relPath: "03_Bridges/wildernessObjectsBridgePlankHorE.png",        ux: Double(b.x0 + 2 + midCount), uy: yEnd, sortLayer: "Bridges",  sortOrder: 0, flipX: false))
            props.append(PropItem(relPath: "03_Bridges/wildernessObjectsBridgePlankRailingHorE.png", ux: Double(b.x0 + 2 + midCount), uy: yMid, sortLayer: "Overhead", sortOrder: 0, flipX: false))
        } else {
            let xLeft = Double(b.x0 + b.bw / 2) - 2.0
            let midCount = max(0, b.bh - 4)
            props.append(PropItem(relPath: "03_Bridges/wildernessBridgePlankVertBottom.png", ux: xLeft, uy: Double(b.y0), sortLayer: "Bridges", sortOrder: 0, flipX: false))
            for i in 0..<midCount {
                props.append(PropItem(relPath: "03_Bridges/wildernessBridgePlankVert0\(i % 6).png", ux: xLeft, uy: Double(b.y0 + 2 + i), sortLayer: "Bridges", sortOrder: 0, flipX: false))
            }
            props.append(PropItem(relPath: "03_Bridges/wildernessBridgePlankVertTop.png", ux: xLeft, uy: Double(b.y0 + 2 + midCount), sortLayer: "Bridges", sortOrder: 0, flipX: false))
        }
    }

    // Set-Pieces (Starter Farm, Central Island Plaza, Crossroads)
    let setPieces: [(String, Double, Double)] = [
        ("06_SetPieces_Campsite_CaveEntrance/wildernessObjectsCratesBarrelsSetPieceA.png", 120, 174),
        ("06_SetPieces_Campsite_CaveEntrance/wildernessObjectsBarrelLarge.png",            124.5, 174.2),
        ("06_SetPieces_Campsite_CaveEntrance/wildernessObjectsCrateSmallA.png",            138.5, 172.5),
        ("06_SetPieces_Campsite_CaveEntrance/wildernessSignPost.png",                      141.5, 170.5),
        ("06_SetPieces_Campsite_CaveEntrance/wildernessSignPost.png",                      221, 169.5),
        ("06_SetPieces_Campsite_CaveEntrance/wildernessObjectsBarrelSmallA.png",           233.5, 169.0),
        ("06_SetPieces_Campsite_CaveEntrance/wildernessObjectsCratesBarrelsSetPieceA.png", 292, 150),
        ("06_SetPieces_Campsite_CaveEntrance/wildernessSignPost.png",                      306, 149),
        ("06_SetPieces_Campsite_CaveEntrance/wildernessSignPost.png",                      88, 191),
        ("06_SetPieces_Campsite_CaveEntrance/wildernessSignPost.png",                      238, 50),
        ("06_SetPieces_Campsite_CaveEntrance/wildernessSignPost.png",                      214, 253),
        ("06_SetPieces_Campsite_CaveEntrance/wildernessObjectsCratesBarrelsSetPieceA.png", 386, 184)
    ]
    for sp in setPieces {
        let ix = Int(sp.1), iy = Int(sp.2)
        if inB(ix, iy) && elev[idx(ix, iy)] == 1 && !bridgeZone[idx(ix, iy)] {
            props.append(PropItem(relPath: sp.0, ux: sp.1, uy: sp.2, sortLayer: "Objects", sortOrder: 0, flipX: false))
            for dy in 0...2 { for dx in 0...3 { if inB(ix+dx, iy+dy) { solidProp[idx(ix+dx, iy+dy)] = true } } }
        }
    }

    // Chi Tham at the Starter Farm Homestead!
    props.append(PropItem(relPath: "__CHITHAM__", ux: 129.8, uy: 169.0, sortLayer: "Objects", sortOrder: 0, flipX: false))

    // Animated 4f Water Boulders strictly in open deep water
    let waterRocks = ["03", "04", "05", "11"]
    for uy in stride(from: 6, to: MH - 6, by: 6) {
        for ux in stride(from: 6, to: MW - 6, by: 6) {
            let jx = ux + (hash2(ux, uy, 1201) % 4) - 2
            let jy = uy + (hash2(ux, uy, 1207) % 4) - 2
            if !inB(jx, jy) || elev[idx(jx, jy)] != 0 { continue }
            var clear = true
            for dy in -2...3 where clear {
                for dx in -2...3 {
                    let gx = jx + dx, gy = jy + dy
                    if !inB(gx, gy) || elev[idx(gx, gy)] != 0 || bridgeZone[idx(gx, gy)] || waterIsletZone[idx(gx, gy)] || waterRapidZone[idx(gx, gy)] {
                        clear = false; break
                    }
                    let v = getTile(L02_WATER0, gx, gy)
                    let cc = tileCol(v), rr = tileRow(v)
                    if !((cc == 10 && rr == 3) || ((cc == 2 || cc == 3) && (rr == 2 || rr == 3))) {
                        clear = false; break
                    }
                }
            }
            if clear && (hash2(jx, jy, 1213) % 100 < 30) {
                let wr = waterRocks[hash2(jx, jy, 1217) % waterRocks.count]
                props.append(PropItem(relPath: "04_Rocks_And_Cliffs/wildernessRockWater\(wr)a.png", ux: Double(jx), uy: Double(jy), sortLayer: "WaterRock", sortOrder: 0, flipX: false))
                for dy in -1...2 { for dx in -1...2 { if inB(jx+dx, jy+dy) { waterIsletZone[idx(jx+dx, jy+dy)] = true } } }
            }
        }
    }

    // Paired Granite Grey Boulders + Exact Shadows!
    func placeBoulder(cx: Int, cy: Int, seed: Int, forceBig: Bool) {
        if !inB(cx, cy) { return }
        for dy in -1...2 {
            for dx in -1...2 {
                let gx = cx + dx, gy = cy + dy
                if !inB(gx, gy) || elev[idx(gx, gy)] != 1 || waterShoreLand[idx(gx, gy)] || bridgeZone[idx(gx, gy)] || surf[idx(gx, gy)] == 9 || farmSoil[idx(gx, gy)] != 0 || solidProp[idx(gx, gy)] {
                    return
                }
            }
        }
        let rk = forceBig ? (seed % 4) : ((hash2(cx, cy, 1327) % 100 < 42) ? (seed % 4) : (4 + (seed % 8)))
        let rkStr = String(format: "%02d", rk)
        props.append(PropItem(relPath: "04_Rocks_And_Cliffs/wildernessObjectsRocks\(rkStr)Shadow.png", ux: Double(cx) - 0.1, uy: Double(cy) - 0.1, sortLayer: "RockShadow", sortOrder: 0, flipX: false))
        props.append(PropItem(relPath: "04_Rocks_And_Cliffs/wildernessObjectsRocks\(rkStr).png", ux: Double(cx), uy: Double(cy), sortLayer: "Objects", sortOrder: 0, flipX: false))
        for dy in -1...2 { for dx in -1...2 { if inB(cx+dx, cy+dy) { solidProp[idx(cx+dx, cy+dy)] = true } } }
    }

    let heroBoulderSpots: [(Int, Int)] = [
        (166, 206), (118, 108), (192, 92),  (278, 214), (274, 102),
        (324, 48),  (44, 238),  (124, 34),  (406, 232), (162, 286),
        // Scenic riverbank & meadow accent boulders visible in close-ups!
        (184, 174), (213, 174), (268, 158), (132, 138), (154, 122),
        (184, 240), (214, 238), (288, 146), (312, 130), (212, 54), (242, 42),
        (76,  166), (108, 150)
    ]
    for (k, pt) in heroBoulderSpots.enumerated() {
        placeBoulder(cx: pt.0, cy: pt.1, seed: k, forceBig: true)
        placeBoulder(cx: pt.0 + ((k & 1) == 0 ? 3 : -3), cy: pt.1 - 1, seed: k + 5, forceBig: false)
    }

    for uy in stride(from: 6, to: MH - 6, by: 8) {
        for ux in stride(from: 6, to: MW - 6, by: 8) {
            let jx = ux + (hash2(ux, uy, 1301) % 5) - 2
            let jy = uy + (hash2(ux, uy, 1303) % 5) - 2
            if !inB(jx, jy) || surf[idx(jx, jy)] == 4 || surf[idx(jx, jy)] == 9 { continue }
            if hash2(jx, jy, 1319) % 100 < 36 {
                placeBoulder(cx: jx, cy: jy, seed: hash2(jx, jy, 1361), forceBig: false)
            }
        }
    }

    // Lush Living Flora (Wildflowers, Greenery, Ferns, Mushrooms in Shade, Bushes)
    let sunnyFlowers = [
        "05_Plants_Flowers_Mushrooms/wildernessObjectsPlantsFlower01.png",
        "05_Plants_Flowers_Mushrooms/wildernessObjectsPlantsFlower02.png",
        "05_Plants_Flowers_Mushrooms/wildernessObjectsPlantsFlower03.png",
        "05_Plants_Flowers_Mushrooms/wildernessObjectsPlantsFlower04.png",
        "05_Plants_Flowers_Mushrooms/wildernessObjectsPlantsFlower05.png",
        "05_Plants_Flowers_Mushrooms/wildernessObjectsPlantsFlower06.png",
        "05_Plants_Flowers_Mushrooms/wildernessObjectsPlantsFlower07.png",
        "05_Plants_Flowers_Mushrooms/wildernessObjectsPlantsFlower08.png",
        "05_Plants_Flowers_Mushrooms/wildernessObjectsPlantsFlower09.png",
        "05_Plants_Flowers_Mushrooms/wildernessObjectsPlantsGreenery01.png",
        "05_Plants_Flowers_Mushrooms/wildernessObjectsPlantsGreenery02.png"
    ]
    let shadowFlora = [
        "05_Plants_Flowers_Mushrooms/wildernessObjectsMushroom01a.png",
        "05_Plants_Flowers_Mushrooms/wildernessObjectsMushroom01b.png",
        "05_Plants_Flowers_Mushrooms/wildernessObjectsMushroom02a.png",
        "05_Plants_Flowers_Mushrooms/wildernessObjectsMushroom02b.png",
        "05_Plants_Flowers_Mushrooms/wildernessObjectsMushroom03a.png",
        "05_Plants_Flowers_Mushrooms/wildernessObjectsMushroom03b.png",
        "05_Plants_Flowers_Mushrooms/wildernessObjectsPlantsFern01.png",
        "05_Plants_Flowers_Mushrooms/wildernessObjectsPlantsBushSmall.png",
        "05_Plants_Flowers_Mushrooms/wildernessObjectsPlantsBushMedium.png",
        "05_Plants_Flowers_Mushrooms/wildernessObjectsPlantsBuckthorn.png"
    ]

    for uy in stride(from: 4, to: MH - 4, by: 2) {
        for ux in stride(from: 4, to: MW - 4, by: 2) {
            let jx = ux + (hash2(ux, uy, 1409) & 1)
            let jy = uy + (hash2(ux, uy, 1423) & 1)
            if !inB(jx, jy) { continue }
            let i = idx(jx, jy)
            if elev[i] != 1 || waterShoreLand[i] || surf[i] == 4 || surf[i] == 9 || bridgeZone[i] || solidProp[i] || farmSoil[i] != 0 { continue }
            let fullGrass = vLight[vIdx(jx, jy)] && vLight[vIdx(jx+1, jy)] && vLight[vIdx(jx, jy+1)] && vLight[vIdx(jx+1, jy+1)]
            if !fullGrass { continue }
            let inShad = vShad[vIdx(jx, jy)] && vShad[vIdx(jx+1, jy)] && vShad[vIdx(jx, jy+1)] && vShad[vIdx(jx+1, jy+1)]
            let chance = (surf[i] == 5) ? 44 : (inShad ? 30 : 21)
            let roll = hash2(jx, jy, 1439) % 100
            if roll >= chance { continue }
            var pick = inShad ? shadowFlora[hash2(jx, jy, 1447) % shadowFlora.count]
                              : sunnyFlowers[hash2(jx, jy, 1451) % sunnyFlowers.count]
            if pick.contains("BushMedium") || pick.contains("Fern01") {
                if !vLight[vIdx(jx+2, jy)] || !vLight[vIdx(jx, jy+2)] {
                    pick = sunnyFlowers[hash2(jx, jy, 1451) % sunnyFlowers.count]
                }
            }
            let subX = Double(jx) + Double((hash2(jx, jy, 1453) % 5) - 2) * 0.12
            let subY = Double(jy) + Double((hash2(jx, jy, 1459) % 5) - 2) * 0.12
            props.append(PropItem(relPath: pick, ux: subX, uy: subY, sortLayer: "Objects", sortOrder: 0, flipX: (roll & 1) == 1))
        }
    }
}

// -----------------------------------------------------------------------------
// Load Assets (with clean fallback to 02_Textures_ForgeOfTheFae_01A_32px for shadows!)
// -----------------------------------------------------------------------------
var sheets: [UInt8: PixelBuf] = [:]
var spriteCache: [String: PixelBuf] = [:]
var spriteFlipCache: [String: PixelBuf] = [:]
var rawWaterMaskSheet: PixelBuf? = nil // Used for exact 100% pixel-accurate W-B world-space water & water-rock foam!

func loadAssets() {
    print("0. Loading Approved V1 Sunlit Earth + W-B Water + User Original Grass Pack...")
    sheets[SH_CLIFFS]       = PixelBuf.load("\(approvedPackRoot)/01_Tiles/wildernessTilesCliffs.png")!
    sheets[SH_WATER]        = PixelBuf.load("\(approvedPackRoot)/01_Tiles/wildernessTilesCliffsWater.png")!
    sheets[SH_WATER_GRASS]  = PixelBuf.load("\(approvedPackRoot)/01_Tiles/wildernessTilesCliffsWaterGrass.png")!
    sheets[SH_GRASS]        = PixelBuf.load("\(approvedPackRoot)/01_Tiles/wildernessTilesGrass.png")!
    sheets[SH_TUFTS]        = PixelBuf.load("\(approvedPackRoot)/01_Tiles/wildernessTilesGrass_Tufts01A.png")!
    sheets[SH_FLOWERS]      = PixelBuf.load("\(approvedPackRoot)/01_Tiles/wildernessTilesFlowers.png")!
    sheets[SH_DIRT_DETAILS] = PixelBuf.load("\(approvedPackRoot)/01_Tiles/valleyEarthDetails_Transparent.png")!
    sheets[SH_SOIL_DRY]     = PixelBuf.load("\(texRoot)/01_Tiles/FARM_Soil_01A_Dry_16tile.png")!
    sheets[SH_SOIL_WET]     = PixelBuf.load("\(texRoot)/01_Tiles/FARM_Soil_01A_Wet_16tile.png")!
    rawWaterMaskSheet       = PixelBuf.load("\(texRoot)/01_Tiles/wildernessTilesCliffsWater.png")

    if let full = PixelBuf.load(chiThamPath) {
        let ct = PixelBuf(w: 32, h: 64)
        ct.blitRect(src: full, sx: 0, sy: 0, sw: 32, sh: 64, dx: 0, dy: 0)
        spriteCache["__CHITHAM__"] = ct
    }
}

func getSprite(_ relPath: String, flipX: Bool) -> PixelBuf? {
    if !flipX {
        if let s = spriteCache[relPath] { return s }
        if let s = PixelBuf.load("\(texRoot)/\(relPath)") ?? PixelBuf.load("\(texFallbackRoot)/\(relPath)") {
            spriteCache[relPath] = s
            return s
        }
        print("WARN: Missing sprite \(relPath)")
        return nil
    } else {
        if let s = spriteFlipCache[relPath] { return s }
        guard let base = getSprite(relPath, flipX: false) else { return nil }
        let f = base.flippedX()
        spriteFlipCache[relPath] = f
        return f
    }
}

// -----------------------------------------------------------------------------
// 1:1 Pixel-Exact Region Renderer (with World-Space W-B Water, WaterRock Foam,
// Subtle Bridge Water Shadow & Soft Grass-Edge Grounding — User's Grass 100% Intact!)
// -----------------------------------------------------------------------------
let flatWaterRefKeys: Set<UInt32> = [0x216291, 0x216190, 0x205F8E, 0x216392, 0x226492, 0x226593]
let rapidRefKeys: Set<UInt32>     = [0x368FB0, 0x5EBDD2, 0x2B77A6, 0x3D94B0, 0x58B0C6, 0x3186A6, 0x2E80A2, 0x338AA8, 0xE6F7FF]

@inline(__always)
func lerpRGB(_ r0: Int, _ g0: Int, _ b0: Int, _ r1: Int, _ g1: Int, _ b1: Int, _ t: Double) -> (UInt8, UInt8, UInt8) {
    let c = max(0.0, min(1.0, t))
    return (
        UInt8(max(0, min(255, Int(round(Double(r0) + Double(r1 - r0) * c))))),
        UInt8(max(0, min(255, Int(round(Double(g0) + Double(g1 - g0) * c))))),
        UInt8(max(0, min(255, Int(round(Double(b0) + Double(b1 - b0) * c)))))
    )
}

func renderCrop1to1(x0: Int, y0: Int, cw: Int, ch: Int) -> PixelBuf {
    let W = cw * TILE, H = ch * TILE
    let canvas = PixelBuf(w: W, h: H, fillR: 20, fillG: 30, fillB: 45, fillA: 255)

    // 1. Base Ground & Water Tile Layers
    for l in [L00_UNDER_BRIDGE, L01_GROUND0, L02_WATER0] {
        for uy in y0..<(y0 + ch) {
            let py = (y0 + ch - 1 - uy) * TILE
            for ux in x0..<(x0 + cw) {
                if !inB(ux, uy) { continue }
                let v = layers[l][idx(ux, uy)]
                if v == 0 { continue }
                guard let sh = sheets[tileSh(v)] else { continue }
                canvas.blitRect(src: sh, sx: tileCol(v) * TILE, sy: tileRow(v) * TILE, sw: TILE, sh: TILE, dx: (ux - x0) * TILE, dy: py)
            }
        }
    }

    // 1B. Track pure V1 dirt pixels BEFORE water/grass passes (used for world-space mottling AND masking partial bridge-edge grass transitions so grass NEVER paints over granite shore rocks or water!)
    let v1BaseKeys: Set<UInt32> = [0xC28E44, 0xCA974C, 0xB8843C]
    var isBaseDirtPx = [Bool](repeating: false, count: W * H)
    let worldOffX0 = x0 * TILE
    let worldOffY0 = (MH - (y0 + ch)) * TILE
    for y in 0..<H {
        let wy = worldOffY0 + y
        let by = Double((wy / 2) * 2)
        for x in 0..<W {
            let i = y * W + x
            let di = i * 4
            let k = (UInt32(canvas.data[di]) << 16) | (UInt32(canvas.data[di+1]) << 8) | UInt32(canvas.data[di+2])
            if !v1BaseKeys.contains(k) { continue }
            isBaseDirtPx[i] = true
            let wx = worldOffX0 + x
            let bx = Double((wx / 2) * 2)
            let n = sNoise(bx * 0.045, by * 0.055, 211) * 0.58
                  + sNoise(bx * 0.115, by * 0.130, 223) * 0.28
                  + sNoise(Double(wx) * 0.24, Double(wy) * 0.24, 229) * 0.14
            if n > 0.59 {
                canvas.data[di] = 0xCA; canvas.data[di+1] = 0x97; canvas.data[di+2] = 0x4C
            } else if n < 0.42 {
                canvas.data[di] = 0xB8; canvas.data[di+1] = 0x84; canvas.data[di+2] = 0x3C
            } else {
                canvas.data[di] = 0xC2; canvas.data[di+1] = 0x8E; canvas.data[di+2] = 0x44
            }
        }
    }

    let subProps = props.filter {
        $0.ux >= Double(x0 - 6) && $0.ux <= Double(x0 + cw + 6) &&
        $0.uy >= Double(y0 - 6) && $0.uy <= Double(y0 + ch + 6)
    }

    // 2. Exact World-Space W-B Turquoise Water Pass (with smooth lake depth, horizontal shimmer & crisp foam hugging shores, islets & WaterRocks!)
    var isOpenWater = [Bool](repeating: false, count: W * H)
    if let refWater = rawWaterMaskSheet {
        var isShoreObs = [Bool](repeating: false, count: W * H)
        // Inspect raw water sheet for every tile in L00/L01/L02 to get 100% pixel-exact open-water vs shore mask!
        for uy in y0..<(y0 + ch) {
            let py0 = (y0 + ch - 1 - uy) * TILE
            for ux in x0..<(x0 + cw) {
                if !inB(ux, uy) { continue }
                let px0 = (ux - x0) * TILE
                let wv = layers[L02_WATER0][idx(ux, uy)]
                let gv = layers[L01_GROUND0][idx(ux, uy)]
                if wv != 0 && (tileSh(wv) == SH_WATER || tileSh(wv) == SH_WATER_GRASS) {
                    let sx0 = tileCol(wv) * TILE, sy0 = tileRow(wv) * TILE
                    for ry in 0..<TILE {
                        let sRow = (sy0 + ry) * refWater.w * 4
                        let dRow = (py0 + ry) * W
                        for rx in 0..<TILE {
                            let si = sRow + (sx0 + rx) * 4
                            let a = refWater.data[si+3]
                            let di = dRow + px0 + rx
                            if a < 20 {
                                if gv != 0 { isShoreObs[di] = true }
                                continue
                            }
                            let k = (UInt32(refWater.data[si]) << 16) | (UInt32(refWater.data[si+1]) << 8) | UInt32(refWater.data[si+2])
                            if flatWaterRefKeys.contains(k) {
                                isOpenWater[di] = true
                            } else if !rapidRefKeys.contains(k) {
                                isShoreObs[di] = true
                            }
                        }
                    }
                } else if gv != 0 {
                    for ry in 0..<TILE {
                        let dRow = (py0 + ry) * W
                        for rx in 0..<TILE { isShoreObs[dRow + px0 + rx] = true }
                    }
                }
            }
        }

        // Also stamp WaterRock silhouettes as shoreline obstacles so crisp white foam hugs every lake boulder!
        for p in subProps where p.sortLayer == "WaterRock" {
            guard let sp = getSprite(p.relPath, flipX: p.flipX) else { continue }
            let dx0 = Int(round((p.ux - Double(x0)) * Double(TILE)))
            let dy0 = Int(round((Double(y0 + ch) - p.uy) * Double(TILE))) - sp.h
            for ry in 0..<sp.h {
                let ty = dy0 + ry; if ty < 0 || ty >= H { continue }
                for rx in 0..<sp.w {
                    let tx = dx0 + rx; if tx < 0 || tx >= W { continue }
                    if sp.data[(ry * sp.w + rx) * 4 + 3] >= 128 {
                        isShoreObs[ty * W + tx] = true
                        isOpenWater[ty * W + tx] = false
                    }
                }
            }
        }

        // Fast 2-pass Chamfer distance from shore/islets/water rocks
        var dist = [Float](repeating: 9999.0, count: W * H)
        for i in 0..<(W * H) { if isShoreObs[i] { dist[i] = 0 } }
        let dyS: Float = 1.25, diagS: Float = 1.60
        for y in 0..<H {
            for x in 0..<W {
                let i = y * W + x; var d = dist[i]
                if x > 0 { d = min(d, dist[i - 1] + 1.0) }
                if y > 0 { d = min(d, dist[i - W] + dyS) }
                if x > 0 && y > 0 { d = min(d, dist[i - W - 1] + diagS) }
                if x < W - 1 && y > 0 { d = min(d, dist[i - W + 1] + diagS) }
                dist[i] = d
            }
        }
        for y in stride(from: H - 1, through: 0, by: -1) {
            for x in stride(from: W - 1, through: 0, by: -1) {
                let i = y * W + x; var d = dist[i]
                if x < W - 1 { d = min(d, dist[i + 1] + 1.0) }
                if y < H - 1 { d = min(d, dist[i + W] + dyS) }
                if x < W - 1 && y < H - 1 { d = min(d, dist[i + W + 1] + diagS) }
                if x > 0 && y < H - 1 { d = min(d, dist[i + W - 1] + diagS) }
                dist[i] = d
            }
        }

        // Paint exact approved W-B Turquoise Water in world pixel coordinates!
        let worldOffX = x0 * TILE
        let worldOffY = (MH - (y0 + ch)) * TILE
        for y in 0..<H {
            let wy = worldOffY + y
            let rowG = wy / 3
            for x in 0..<W {
                let i = y * W + x
                if !isOpenWater[i] { continue }
                let wx = worldOffX + x
                let dRaw = Double(dist[i])
                let wobble = (sNoise(Double(wx) * 0.085, Double(wy) * 0.10, 601) - 0.5) * 3.8
                let d = max(0.0, dRaw + wobble)

                var rgb: (UInt8, UInt8, UInt8)
                if d < 26.0 {
                    rgb = lerpRGB(0x36, 0xBC, 0xC2, 0x20, 0xA2, 0xAA, d / 26.0)
                } else {
                    rgb = lerpRGB(0x20, 0xA2, 0xAA, 0x18, 0x8C, 0x98, min(1.0, (d - 26.0) / 64.0))
                }
                let sunBand = sNoise(Double(wx) * 0.020 + Double(wy) * 0.010, Double(wy) * 0.036, 709)
                if sunBand > 0.56 && dRaw > 8.0 {
                    rgb = lerpRGB(Int(rgb.0), Int(rgb.1), Int(rgb.2), 0x36, 0xBC, 0xC2, (sunBand - 0.56) * 0.95)
                }
                let fw = (sNoise(Double(wx) * 0.16, Double(wy) * 0.16, 719) - 0.5) * 1.5
                let df = dRaw + fw
                if df >= 0.8 && df <= 2.7 {
                    rgb = (0xEC, 0xFC, 0xFF)
                } else if df > 2.7 && df <= 4.3 {
                    rgb = (0x7E, 0xE6, 0xEC)
                } else if df >= 7.5 && df <= 8.8 && sNoise(Double(wx) * 0.13, Double(wy) * 0.13, 727) > 0.50 {
                    rgb = (0x7E, 0xE6, 0xEC)
                }
                let wv = sNoise(Double(wx) * 0.036, Double(rowG) * 0.58, 739)
                if wv > 0.72 && (wy % 3 == 0) && dRaw > 7.0 {
                    rgb = lerpRGB(Int(rgb.0), Int(rgb.1), Int(rgb.2), 0x9C, 0xF0, 0xF4, 0.62)
                }
                if wv > 0.835 && (wy % 3 == 0) && dRaw > 9.0 {
                    rgb = (0xEC, 0xFC, 0xFF)
                }
                let di = i * 4
                canvas.data[di] = rgb.0; canvas.data[di+1] = rgb.1; canvas.data[di+2] = rgb.2; canvas.data[di+3] = 255
            }
        }
    }

    // 3. User's ORIGINAL Grass Pack (100% untouched pixels!) with a gentle 1-2px warm contact shadow tucked softly onto dirt beneath overhanging grass edges!
    let grassBuf = PixelBuf(w: W, h: H, fillR: 0, fillG: 0, fillB: 0, fillA: 0)
    for l in [L03_GRASS_LIGHT0, L04_GRASS_SHAD0] {
        for uy in y0..<(y0 + ch) {
            let py = (y0 + ch - 1 - uy) * TILE
            for ux in x0..<(x0 + cw) {
                if !inB(ux, uy) { continue }
                let v = layers[l][idx(ux, uy)]
                if v == 0 { continue }
                guard let sh = sheets[tileSh(v)] else { continue }
                grassBuf.blitRect(src: sh, sx: tileCol(v) * TILE, sy: tileRow(v) * TILE, sw: TILE, sh: TILE, dx: (ux - x0) * TILE, dy: py)
            }
        }
    }
    // Mask out any partial-bevel grass pixels on waterbank tiles (both land-side & water-side corners!) that would spill onto Granite shore rocks or water!
    for uy in y0..<(y0 + ch) {
        let py0 = (y0 + ch - 1 - uy) * TILE
        for ux in x0..<(x0 + cw) {
            if !inB(ux, uy) { continue }
            let iTile = idx(ux, uy)
            if !waterShoreLand[iTile] && layers[L02_WATER0][iTile] == 0 { continue }
            let px0 = (ux - x0) * TILE
            for ry in 0..<TILE {
                let row = (py0 + ry) * W
                for rx in 0..<TILE {
                    let i = row + px0 + rx
                    if !isBaseDirtPx[i] {
                        grassBuf.data[i * 4 + 3] = 0
                    }
                }
            }
        }
    }
    // Subtle grounded 1-2px warm earth shadow directly beneath grass edges (strictly onto exposed dirt pixels!)
    for y in 1..<H {
        for x in 0..<W {
            let i = y * W + x
            if grassBuf.data[i * 4 + 3] >= 128 || !isBaseDirtPx[i] { continue }
            let n1 = grassBuf.data[((y - 1) * W + x) * 4 + 3] >= 128
            let n2 = (y >= 2) && grassBuf.data[((y - 2) * W + x) * 4 + 3] >= 128
            let side = (x > 0 && grassBuf.data[(y * W + (x - 1)) * 4 + 3] >= 128) || (x < W - 1 && grassBuf.data[(y * W + (x + 1)) * 4 + 3] >= 128)
            if n1 || n2 || side {
                let di = i * 4
                let sa = n1 ? 92 : 52
                let inv = 255 - sa
                canvas.data[di]   = UInt8((0x8A * sa + Int(canvas.data[di])   * inv) / 255)
                canvas.data[di+1] = UInt8((0x5C * sa + Int(canvas.data[di+1]) * inv) / 255)
                canvas.data[di+2] = UInt8((0x20 * sa + Int(canvas.data[di+2]) * inv) / 255)
            }
        }
    }
    canvas.blitFull(src: grassBuf, dx: 0, dy: 0)

    // 4. Valley Earth Details (pits/cream pebbles/grey gravel), Grass Tufts & Flowers (NO tilled farm soil!)
    for l in [L05_GROUND_STK0, L06_FLOWERS0] {
        for uy in y0..<(y0 + ch) {
            let py = (y0 + ch - 1 - uy) * TILE
            for ux in x0..<(x0 + cw) {
                if !inB(ux, uy) { continue }
                let v = layers[l][idx(ux, uy)]
                if v == 0 { continue }
                guard let sh = sheets[tileSh(v)] else { continue }
                canvas.blitRect(src: sh, sx: tileCol(v) * TILE, sy: tileRow(v) * TILE, sw: TILE, sh: TILE, dx: (ux - x0) * TILE, dy: py)
            }
        }
    }

    func drawPropPass(_ layerName: String) {
        let list = subProps.filter { $0.sortLayer == layerName }.sorted { a, b in
            if a.sortOrder != b.sortOrder { return a.sortOrder < b.sortOrder }
            return a.uy > b.uy
        }
        for p in list {
            guard let sp = getSprite(p.relPath, flipX: p.flipX) else { continue }
            let px = Int(round((p.ux - Double(x0)) * Double(TILE)))
            let py = Int(round((Double(y0 + ch) - p.uy) * Double(TILE))) - sp.h
            canvas.blitFull(src: sp, dx: px, dy: py)
        }
    }

    drawPropPass("WaterRock")
    drawPropPass("RockShadow")

    // 5. Soft cool-teal cast shadow on water directly under wooden Bridges!
    let bridgeBuf = PixelBuf(w: W, h: H, fillR: 0, fillG: 0, fillB: 0, fillA: 0)
    for p in subProps where p.sortLayer == "Bridges" {
        guard let sp = getSprite(p.relPath, flipX: p.flipX) else { continue }
        let px = Int(round((p.ux - Double(x0)) * Double(TILE)))
        let py = Int(round((Double(y0 + ch) - p.uy) * Double(TILE))) - sp.h
        bridgeBuf.blitFull(src: sp, dx: px, dy: py)
    }
    for y in 0..<H {
        for x in 0..<W {
            let i = y * W + x
            if !isOpenWater[i] || bridgeBuf.data[i * 4 + 3] >= 128 { continue }
            var underB = false
            for dy in 1...7 where !underB {
                if y - dy >= 0 && bridgeBuf.data[((y - dy) * W + x) * 4 + 3] >= 128 { underB = true }
            }
            if !underB {
                for dx in 1...5 where !underB {
                    if x - dx >= 0 && bridgeBuf.data[(y * W + (x - dx)) * 4 + 3] >= 128 { underB = true }
                }
            }
            if underB {
                let di = i * 4
                let sa = 92, inv = 255 - sa
                canvas.data[di]   = UInt8((0x13 * sa + Int(canvas.data[di])   * inv) / 255)
                canvas.data[di+1] = UInt8((0x6E * sa + Int(canvas.data[di+1]) * inv) / 255)
                canvas.data[di+2] = UInt8((0x7A * sa + Int(canvas.data[di+2]) * inv) / 255)
            }
        }
    }
    canvas.blitFull(src: bridgeBuf, dx: 0, dy: 0)

    drawPropPass("Objects")
    drawPropPass("Overhead")
    return canvas
}

// -----------------------------------------------------------------------------
// Crisp Full-Map Overview Renderer (6px/tile -> 2688 x 1974)
// -----------------------------------------------------------------------------
func renderFullMapOverview(scale: Int, annotated: Bool, crops: [(String, Int, Int, Int, Int, Bool)]) -> PixelBuf {
    let mapW = MW * scale
    let mapH = MH * scale
    let headerH = 54
    let out = PixelBuf(w: mapW, h: mapH + headerH, fillR: 16, fillG: 22, fillB: 32, fillA: 255)

    var tileMini: [UInt32: [UInt8]] = [:]
    func getMini(_ packed: UInt32) -> [UInt8]? {
        if let m = tileMini[packed] { return m }
        guard let sh = sheets[tileSh(packed)] else { return nil }
        let sx0 = tileCol(packed) * TILE
        let sy0 = tileRow(packed) * TILE
        var buf = [UInt8](repeating: 0, count: scale * scale * 4)
        for dy in 0..<scale {
            let sy = sy0 + (dy * TILE + TILE / (2 * scale)) / scale
            for dx in 0..<scale {
                let sx = sx0 + (dx * TILE + TILE / (2 * scale)) / scale
                let si = (sy * sh.w + sx) * 4
                let di = (dy * scale + dx) * 4
                buf[di] = sh.data[si]; buf[di+1] = sh.data[si+1]; buf[di+2] = sh.data[si+2]; buf[di+3] = sh.data[si+3]
            }
        }
        tileMini[packed] = buf
        return buf
    }

    let drawOrder = [L00_UNDER_BRIDGE, L01_GROUND0, L02_WATER0, L03_GRASS_LIGHT0, L04_GRASS_SHAD0, L05_GROUND_STK0, L06_FLOWERS0, L07_FARM_SOIL]
    for l in drawOrder {
        for uy in 0..<MH {
            let py0 = headerH + (MH - 1 - uy) * scale
            for ux in 0..<MW {
                let v = layers[l][idx(ux, uy)]
                if v == 0 { continue }
                guard let mini = getMini(v) else { continue }
                let px0 = ux * scale
                for dy in 0..<scale {
                    let dRow = (py0 + dy) * out.w * 4
                    let mRow = dy * scale * 4
                    for dx in 0..<scale {
                        let mi = mRow + dx * 4
                        let sa = Int(mini[mi+3])
                        if sa == 0 { continue }
                        let di = dRow + (px0 + dx) * 4
                        if sa == 255 {
                            out.data[di] = mini[mi]; out.data[di+1] = mini[mi+1]; out.data[di+2] = mini[mi+2]; out.data[di+3] = 255
                        } else {
                            let inv = 255 - sa
                            out.data[di]   = UInt8((Int(mini[mi])   * sa + Int(out.data[di])   * inv) / 255)
                            out.data[di+1] = UInt8((Int(mini[mi+1]) * sa + Int(out.data[di+1]) * inv) / 255)
                            out.data[di+2] = UInt8((Int(mini[mi+2]) * sa + Int(out.data[di+2]) * inv) / 255)
                            out.data[di+3] = 255
                        }
                    }
                }
            }
        }
    }

    let propLayers = ["WaterRock", "Bridges", "Objects", "Overhead"]
    for pl in propLayers {
        let list = props.filter { $0.sortLayer == pl }.sorted { $0.uy > $1.uy }
        for p in list {
            if pl == "Objects" && (p.relPath.contains("Flower") || p.relPath.contains("Mushroom") || p.relPath.contains("Greenery")) { continue }
            guard let sp = getSprite(p.relPath, flipX: p.flipX) else { continue }
            let dw = max(1, (sp.w * scale) / TILE)
            let dh = max(1, (sp.h * scale) / TILE)
            let px0 = Int(round(p.ux * Double(scale)))
            let py0 = headerH + Int(round((Double(MH) - p.uy) * Double(scale))) - dh
            for dy in 0..<dh {
                let ty = py0 + dy
                if ty < headerH || ty >= out.h { continue }
                let sy = min(sp.h - 1, (dy * sp.h) / dh)
                for dx in 0..<dw {
                    let tx = px0 + dx
                    if tx < 0 || tx >= out.w { continue }
                    let sx = min(sp.w - 1, (dx * sp.w) / dw)
                    let si = (sy * sp.w + sx) * 4
                    if Int(sp.data[si+3]) < 128 { continue }
                    let di = (ty * out.w + tx) * 4
                    out.data[di] = sp.data[si]; out.data[di+1] = sp.data[si+1]; out.data[di+2] = sp.data[si+2]; out.data[di+3] = 255
                }
            }
        }
    }

    out.fillRect(x: 0, y: 0, rw: out.w, rh: headerH, r: 18, g: 24, b: 36)
    let title = annotated
        ? "OVERWORLD 448x320 LAYER-1 BASE V1.3 [V1 EARTH + W-B WATER + ORIGINAL GRASS + 8 CLOSE-UPS]"
        : "OVERWORLD 448x320 LAYER-1 BASE V1.3 (DAT V1 VALLEY #C28E44 + NUOC W-B NGOC LAM + PACK CO GOC)"
    drawText(out, title, x: 20, y: 18, scale: 3, r: 235, g: 245, b: 255)

    if annotated {
        for cx in 1..<7 { out.fillRect(x: cx * 64 * scale, y: headerH, rw: 2, rh: mapH, r: 255, g: 255, b: 255, a: 55) }
        for cy in 1..<5 { out.fillRect(x: 0, y: headerH + cy * 64 * scale, rw: mapW, rh: 2, r: 255, g: 255, b: 255, a: 55) }
        for (idxC, c) in crops.enumerated() {
            let bx = c.1 * scale
            let by = headerH + (MH - (c.2 + c.4)) * scale
            let bw = c.3 * scale
            let bh = c.4 * scale
            let labelBelow = c.5
            out.drawBox(x: bx, y: by, rw: bw, rh: bh, thickness: 3, r: 255, g: 225, b: 70, a: 235)
            let lbl = "C\(idxC+1): \(c.0)"
            let lw = 14 + lbl.count * 12
            let ly = labelBelow ? (by + bh + 2) : max(headerH, by - 25)
            out.fillRect(x: bx, y: ly, rw: lw, rh: 24, r: 16, g: 22, b: 34, a: 225)
            drawText(out, lbl, x: bx + 6, y: ly + 5, scale: 2, r: 255, g: 230, b: 95)
        }
        func badge(_ txt: String, _ tx: Int, _ ty: Int) {
            let bw = txt.count * 12 + 16
            let bx = max(8, min(mapW - bw - 8, tx))
            let by = max(headerH + 8, min(headerH + mapH - 32, ty))
            out.fillRect(x: bx, y: by, rw: bw, rh: 26, r: 12, g: 45, b: 70, a: 230)
            out.drawBox(x: bx, y: by, rw: bw, rh: 26, thickness: 2, r: 110, g: 215, b: 255, a: 240)
            drawText(out, txt, x: bx + 8, y: by + 6, scale: 2, r: 240, g: 252, b: 255)
        }
        badge("NORTH EXIT -> BOSS GATE", 215 * scale, headerH + 10)
        badge("SOUTH EXIT -> OCEAN MAP", 232 * scale, headerH + mapH - 38)
        badge("WEST EXIT -> DEEP FOREST", 10, headerH + (MH - 204) * scale)
        badge("EAST EXIT -> VILLAGE MAP", mapW - 315, headerH + (MH - 194) * scale)
    }
    return out
}

func saveLayer1State(_ path: String) {
    var bin = Data()
    func appendInt32(_ v: Int32) { var x = v.littleEndian; withUnsafeBytes(of: &x) { bin.append(contentsOf: $0) } }
    bin.append(contentsOf: "L1B4".utf8)
    appendInt32(Int32(MW))
    appendInt32(Int32(MH))
    appendInt32(Int32(LAYER_COUNT))
    bin.append(contentsOf: elev)
    bin.append(contentsOf: surf)
    bin.append(contentsOf: farmSoil)
    for l in 0..<LAYER_COUNT {
        layers[l].withUnsafeBufferPointer { ptr in
            bin.append(UnsafeBufferPointer(start: UnsafeRawPointer(ptr.baseAddress!).assumingMemoryBound(to: UInt8.self), count: ptr.count * 4))
        }
    }
    try? bin.write(to: URL(fileURLWithPath: path))
}

func exportUnityLayer1Bundle(toDir dstDir: String) {
    try? FileManager.default.createDirectory(atPath: dstDir, withIntermediateDirectories: true)

    // 1. Binary bundle: Layer1_448x320_UnityBundle.bytes
    var bin = Data()
    func appendInt32(_ v: Int32) { var x = v.littleEndian; withUnsafeBytes(of: &x) { bin.append(contentsOf: $0) } }
    func appendFloat32(_ v: Float) { var x = v.bitPattern.littleEndian; withUnsafeBytes(of: &x) { bin.append(contentsOf: $0) } }
    func appendString(_ s: String) {
        let utf8 = Array(s.utf8)
        var len = UInt16(utf8.count).littleEndian
        withUnsafeBytes(of: &len) { bin.append(contentsOf: $0) }
        bin.append(contentsOf: utf8)
    }

    bin.append(contentsOf: "L1U1".utf8)
    appendInt32(Int32(MW))
    appendInt32(Int32(MH))
    appendInt32(Int32(LAYER_COUNT))
    bin.append(contentsOf: elev)
    bin.append(contentsOf: surf)

    var flags = [UInt8](repeating: 0, count: MW * MH)
    for i in 0..<(MW * MH) {
        var f: UInt8 = 0
        if bridgeWalk[i]     { f |= 1 }
        if bridgeZone[i]     { f |= 2 }
        if waterShoreLand[i] { f |= 4 }
        if solidProp[i]      { f |= 8 }
        if waterRapidZone[i] { f |= 16 }
        if waterIsletZone[i] { f |= 32 }
        flags[i] = f
    }
    bin.append(contentsOf: flags)

    for l in 0..<LAYER_COUNT {
        layers[l].withUnsafeBufferPointer { ptr in
            bin.append(UnsafeBufferPointer(start: UnsafeRawPointer(ptr.baseAddress!).assumingMemoryBound(to: UInt8.self), count: ptr.count * 4))
        }
    }

    appendInt32(Int32(bridges.count))
    for b in bridges {
        appendString(b.name)
        appendInt32(Int32(b.x0))
        appendInt32(Int32(b.y0))
        appendInt32(Int32(b.bw))
        appendInt32(Int32(b.bh))
        bin.append(b.isArch ? 1 : 0)
        bin.append(b.isVertical ? 1 : 0)
    }

    appendInt32(Int32(props.count))
    for p in props {
        appendString(p.relPath)
        appendFloat32(Float(p.ux))
        appendFloat32(Float(p.uy))
        appendString(p.sortLayer)
        appendInt32(Int32(p.sortOrder))
        bin.append(p.flipX ? 1 : 0)
    }

    let bundlePath = "\(dstDir)/Layer1_448x320_UnityBundle.bytes"
    try? bin.write(to: URL(fileURLWithPath: bundlePath))
    print("UNITY EXPORT: Wrote \(bundlePath) (\(bin.count) bytes, bridges=\(bridges.count), props=\(props.count))")

    // 2. WorldData_448x320_Layer1_MasterMask.png (bottom-up Unity GetPixel format for ChunkedFarmSoilInteractor!)
    let maskImg = PixelBuf(w: MW, h: MH, fillR: 0, fillG: 0, fillB: 0, fillA: 255)
    for uy in 0..<MH {
        let py = MH - 1 - uy
        for ux in 0..<MW {
            let i = idx(ux, uy)
            let di = (py * MW + ux) * 4
            let isBlocked = bridgeZone[i] || waterShoreLand[i] || solidProp[i]
            maskImg.data[di]   = UInt8(min(255, Int(elev[i]) * 50))
            maskImg.data[di+1] = UInt8(min(255, isBlocked ? 10 * 16 : Int(surf[i]) * 16))
            maskImg.data[di+2] = bridgeZone[i] ? 255 : 0
            maskImg.data[di+3] = 255
        }
    }
    maskImg.savePNG("\(dstDir)/WorldData_448x320_Layer1_MasterMask.png")

    // 3. TEX_Layer1_WaterData_1792x1280.png (4 sub-pixels/tile = 8 world-px/texel!)
    //    R = shore/islet/WaterRock Chamfer distance (0..1 -> 0..160 world pixels)
    //    G = soft bridge water cast shadow (0..1)
    //    B = land mask (255 = land, 0 = water)
    let S = 4
    let SW = MW * S, SH = MH * S
    let stepPx = TILE / S // 8 world px per texel
    var isShoreObs = [Bool](repeating: false, count: SW * SH)

    if let refWater = rawWaterMaskSheet {
        for uy in 0..<MH {
            let syBase = (MH - 1 - uy) * S
            for ux in 0..<MW {
                let sxBase = ux * S
                let iTile = idx(ux, uy)
                let wv = layers[L02_WATER0][iTile]
                let gv = layers[L01_GROUND0][iTile]
                if wv != 0 && (tileSh(wv) == SH_WATER || tileSh(wv) == SH_WATER_GRASS) {
                    let tx0 = tileCol(wv) * TILE, ty0 = tileRow(wv) * TILE
                    for by in 0..<S {
                        for bx in 0..<S {
                            var obsCount = 0
                            for dy in 0..<stepPx {
                                let sRow = (ty0 + by * stepPx + dy) * refWater.w * 4
                                for dx in 0..<stepPx {
                                    let si = sRow + (tx0 + bx * stepPx + dx) * 4
                                    let a = refWater.data[si+3]
                                    if a < 20 {
                                        if gv != 0 { obsCount += 1 }
                                    } else {
                                        let k = (UInt32(refWater.data[si]) << 16) | (UInt32(refWater.data[si+1]) << 8) | UInt32(refWater.data[si+2])
                                        if !flatWaterRefKeys.contains(k) && !rapidRefKeys.contains(k) {
                                            obsCount += 1
                                        }
                                    }
                                }
                            }
                            if obsCount >= 16 {
                                isShoreObs[(syBase + by) * SW + (sxBase + bx)] = true
                            }
                        }
                    }
                } else if gv != 0 {
                    for by in 0..<S {
                        for bx in 0..<S {
                            isShoreObs[(syBase + by) * SW + (sxBase + bx)] = true
                        }
                    }
                }
            }
        }
    }

    // Stamp WaterRock silhouettes into shore SDF so water lightens smoothly around every lake rock!
    for p in props where p.sortLayer == "WaterRock" {
        guard let sp = getSprite(p.relPath, flipX: p.flipX) else { continue }
        let dx0 = Int(round(p.ux * Double(TILE)))
        let dy0 = Int(round((Double(MH) - p.uy) * Double(TILE))) - sp.h
        for ry in stride(from: 0, to: sp.h, by: 2) {
            let wy = dy0 + ry
            if wy < 0 || wy >= MH * TILE { continue }
            for rx in stride(from: 0, to: sp.w, by: 2) {
                let wx = dx0 + rx
                if wx < 0 || wx >= MW * TILE { continue }
                if sp.data[(ry * sp.w + rx) * 4 + 3] >= 128 {
                    isShoreObs[(wy / stepPx) * SW + (wx / stepPx)] = true
                }
            }
        }
    }

    // 2-pass Chamfer distance on 1792 x 1280 grid
    var dist = [Float](repeating: 9999.0, count: SW * SH)
    for i in 0..<(SW * SH) { if isShoreObs[i] { dist[i] = 0 } }
    let dyS: Float = 1.25, diagS: Float = 1.60
    for y in 0..<SH {
        for x in 0..<SW {
            let i = y * SW + x; var d = dist[i]
            if x > 0 { d = min(d, dist[i - 1] + 1.0) }
            if y > 0 { d = min(d, dist[i - SW] + dyS) }
            if x > 0 && y > 0 { d = min(d, dist[i - SW - 1] + diagS) }
            if x < SW - 1 && y > 0 { d = min(d, dist[i - SW + 1] + diagS) }
            dist[i] = d
        }
    }
    for y in stride(from: SH - 1, through: 0, by: -1) {
        for x in stride(from: SW - 1, through: 0, by: -1) {
            let i = y * SW + x; var d = dist[i]
            if x < SW - 1 { d = min(d, dist[i + 1] + 1.0) }
            if y < SH - 1 { d = min(d, dist[i + SW] + dyS) }
            if x < SW - 1 && y < SH - 1 { d = min(d, dist[i + SW + 1] + diagS) }
            if x > 0 && y < SH - 1 { d = min(d, dist[i + SW - 1] + diagS) }
            dist[i] = d
        }
    }

    // Stamp bridge cast shadows (exact opaque bridge silhouettes shifted slightly S & E onto open water!)
    var bridgeSolid = [Bool](repeating: false, count: SW * SH)
    for p in props where p.sortLayer == "Bridges" {
        guard let sp = getSprite(p.relPath, flipX: p.flipX) else { continue }
        let dx0 = Int(round(p.ux * Double(TILE)))
        let dy0 = Int(round((Double(MH) - p.uy) * Double(TILE))) - sp.h
        for ry in stride(from: 0, to: sp.h, by: 2) {
            let wy = dy0 + ry
            if wy < 0 || wy >= MH * TILE { continue }
            for rx in stride(from: 0, to: sp.w, by: 2) {
                let wx = dx0 + rx
                if wx < 0 || wx >= MW * TILE { continue }
                if sp.data[(ry * sp.w + rx) * 4 + 3] >= 128 {
                    bridgeSolid[(wy / stepPx) * SW + (wx / stepPx)] = true
                }
            }
        }
    }

    let waterTex = PixelBuf(w: SW, h: SH, fillR: 0, fillG: 0, fillB: 0, fillA: 255)
    for y in 0..<SH {
        let uy = MH - 1 - (y / S)
        for x in 0..<SW {
            let ux = x / S
            let i = y * SW + x
            let dWorldPx = dist[i] * Float(stepPx)
            let rByte = UInt8(max(0, min(255, Int(round((dWorldPx / 160.0) * 255.0)))))

            // Bridge shadow directly south (1 texel = 8px down) or east (1 texel right) of bridge deck
            var shVal = 0
            if bridgeSolid[i] { shVal = 200 }
            else if (y > 0 && bridgeSolid[(y - 1) * SW + x]) || (x > 0 && bridgeSolid[y * SW + (x - 1)]) { shVal = 255 }
            else if (y > 0 && x > 0 && bridgeSolid[(y - 1) * SW + (x - 1)]) { shVal = 170 }

            let di = i * 4
            waterTex.data[di]   = rByte
            waterTex.data[di+1] = UInt8(shVal)
            waterTex.data[di+2] = (elev[idx(ux, uy)] >= 1) ? 255 : 0
            waterTex.data[di+3] = 255
        }
    }
    let waterTexPath = "\(dstDir)/TEX_Layer1_WaterData_1792x1280.png"
    waterTex.savePNG(waterTexPath)
    print("UNITY EXPORT: Wrote \(waterTexPath) (\(SW)x\(SH))")
}

func buildShowcase2x2(title: String, panels: [(String, PixelBuf)]) -> PixelBuf {
    let pw = panels[0].1.w, ph = panels[0].1.h
    let pad = 20, topH = 60, lblH = 34
    let W = pad * 3 + pw * 2, H = topH + pad * 3 + (ph + lblH) * 2
    let sheet = PixelBuf(w: W, h: H, fillR: 16, fillG: 22, fillB: 32, fillA: 255)
    sheet.fillRect(x: 0, y: 0, rw: W, rh: topH, r: 20, g: 28, b: 42)
    drawText(sheet, title, x: 24, y: 20, scale: 3, r: 235, g: 245, b: 255)
    for (idxP, p) in panels.enumerated() {
        let col = idxP % 2, row = idxP / 2
        let ox = pad + col * (pw + pad), oy = topH + pad + row * (ph + lblH + pad)
        sheet.fillRect(x: ox, y: oy, rw: pw, rh: lblH, r: 24, g: 38, b: 56)
        drawText(sheet, p.0, x: ox + 12, y: oy + 10, scale: 2, r: 255, g: 232, b: 120)
        sheet.blitFull(src: p.1, dx: ox, dy: oy + lblH)
        sheet.drawBox(x: ox - 1, y: oy - 1, rw: pw + 2, rh: ph + lblH + 2, thickness: 2, r: 70, g: 95, b: 125)
    }
    return sheet
}

// =============================================================================
// MAIN
// =============================================================================
let fm = FileManager.default
try? fm.removeItem(atPath: "\(outDir)/01_Closeups_1to1")
try? fm.createDirectory(atPath: "\(outDir)/01_Closeups_1to1", withIntermediateDirectories: true)

loadAssets()
buildWorldLayout()
compileWaterLayer()
compileGroundAndDualGridGrass()
placeProps()

let waterTiles = elev.filter { $0 == 0 }.count
let landTiles = elev.count - waterTiles
let roadTiles = surf.filter { $0 == 4 || $0 == 9 }.count
let flowerTiles = layers[L06_FLOWERS0].filter { $0 != 0 }.count
print(String(format: "STATS: Land=%d (%.1f%%) | Water=%d (%.1f%%) | Road/Farm=%d | FlowerTiles=%d | Props=%d | Bridges=%d",
             landTiles, Double(landTiles)*100.0/Double(MW*MH),
             waterTiles, Double(waterTiles)*100.0/Double(MW*MH),
             roadTiles, flowerTiles, props.count, bridges.count))

saveLayer1State("\(outDir)/Layer1_448x320_State.bin")
exportUnityLayer1Bundle(toDir: "/Users/minhdak/RenderMap/Assets/_Project/Data/Overworld_448x320_Layer1")

if CommandLine.arguments.contains("--unity-only") {
    print("DONE (--unity-only)! Unity Layer-1 data exported.")
    exit(0)
}

// 8 well-framed 1:1 close-ups (36 x 24 tiles = 1152 x 768 px each!), last Bool = labelBelow on annotated map
let closeups: [(String, Int, Int, Int, Int, Bool)] = [
    ("STARTER FARM + CHI THAM",     112, 155, 36, 24, false),
    ("CENTRAL ISLAND + ARCH",       182, 154, 36, 24, false),
    ("EAST ISLAND + PLANK",         244, 154, 36, 24, true),
    ("FARM SOUTH VERT BRIDGE",      128, 118, 36, 24, true),
    ("NORTH RAPIDS + ARCH",         184, 234, 36, 24, false),
    ("WEST LAKE + ISLETS",          74,  138, 36, 24, true),
    ("EAST STRAIT VERT BRIDGE",     284, 127, 36, 24, true),
    ("SOUTH RAPIDS + ARCH",         208, 39,  36, 24, false)
]

print("6. Rendering Full 448x320 Overviews (clean + annotated)...")
let ovClean = renderFullMapOverview(scale: 6, annotated: false, crops: closeups)
ovClean.savePNG("\(outDir)/LAYER1_00_FullMap_448x320_Overview.png")

let ovAnnot = renderFullMapOverview(scale: 6, annotated: true, crops: closeups)
ovAnnot.savePNG("\(outDir)/LAYER1_00B_FullMap_448x320_AnnotatedZones.png")

print("7. Rendering 8 pixel-exact 1:1 close-up verification shots...")
var renderedPanels: [(String, PixelBuf)] = []
for (k, c) in closeups.enumerated() {
    let img = renderCrop1to1(x0: c.1, y0: c.2, cw: c.3, ch: c.4)
    let fn = String(format: "%@/01_Closeups_1to1/C%02d_%@.png", outDir, k + 1, c.0.replacingOccurrences(of: " ", with: "_").replacingOccurrences(of: "+", with: "_"))
    img.savePNG(fn)
    renderedPanels.append(("C\(k+1). \(c.0) [x:\(c.1)..\(c.1+c.3), y:\(c.2)..\(c.2+c.4)]", img))
}

let shA = buildShowcase2x2(
    title: "LAYER-1 BASE V1.3 AUDIT A (1:1 PIXEL THAT) - V1 EARTH + W-B WATER + ORIGINAL GRASS",
    panels: Array(renderedPanels[0..<4])
)
shA.savePNG("\(outDir)/LAYER1_SHOWCASE_A_CoreAndBridges_1to1.png")

let shB = buildShowcase2x2(
    title: "LAYER-1 BASE V1.3 AUDIT B (1:1 PIXEL THAT) - RAPIDS, LAKE ISLETS, CROSSINGS & MEADOWS",
    panels: Array(renderedPanels[4..<8])
)
shB.savePNG("\(outDir)/LAYER1_SHOWCASE_B_RiversIsletsAndMeadows_1to1.png")

print("DONE V1.3! Outputs written to: \(outDir)")
