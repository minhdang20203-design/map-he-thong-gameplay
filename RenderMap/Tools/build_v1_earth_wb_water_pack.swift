import Foundation
import CoreGraphics
import ImageIO
import UniformTypeIdentifiers

// =============================================================================
// APPROVED PACK BUILDER: V1 SUNLIT VALLEY EARTH (#C28E44) + W-B TURQUOISE WATER
// + USER'S ORIGINAL GRASS PACK (UNTOUCHED!) + TRANSPARENT VALLEY EARTH DETAILS
// Output: /Users/minhdak/RenderMap/ArtSource/Approved_V1_SunlitEarth_WB_Water/01_Tiles/
// =============================================================================

let srcRoot = "/Users/minhdak/RenderMap/map-he-thong-gameplay/RenderMap/ForgeOfTheFae_Complete_Handoff/03_Textures_Approved_ValleyV2_GraniteGrey/01_Tiles"
let dstRoot = "/Users/minhdak/RenderMap/ArtSource/Approved_V1_SunlitEarth_WB_Water/01_Tiles"

struct RGB {
    let r: UInt8; let g: UInt8; let b: UInt8
    init(_ hex: UInt32) {
        r = UInt8((hex >> 16) & 0xFF)
        g = UInt8((hex >> 8) & 0xFF)
        b = UInt8(hex & 0xFF)
    }
    init(_ r: Int, _ g: Int, _ b: Int) {
        self.r = UInt8(max(0, min(255, r)))
        self.g = UInt8(max(0, min(255, g)))
        self.b = UInt8(max(0, min(255, b)))
    }
    func lerp(_ o: RGB, _ t: Double) -> RGB {
        let c = max(0.0, min(1.0, t))
        return RGB(Int(round(Double(r) + (Double(o.r) - Double(r)) * c)),
                   Int(round(Double(g) + (Double(o.g) - Double(g)) * c)),
                   Int(round(Double(b) + (Double(o.b) - Double(b)) * c)))
    }
}

final class Surface {
    let w: Int; let h: Int
    var px: [UInt8] // straight RGBA8888

    init(w: Int, h: Int) {
        self.w = w; self.h = h
        self.px = [UInt8](repeating: 0, count: w * h * 4)
    }

    static func load(_ path: String) -> Surface? {
        guard let src = CGImageSourceCreateWithURL(URL(fileURLWithPath: path) as CFURL, nil),
              let cg = CGImageSourceCreateImageAtIndex(src, 0, nil) else { return nil }
        let s = Surface(w: cg.width, h: cg.height)
        let cs = CGColorSpaceCreateDeviceRGB()
        let info = CGBitmapInfo.byteOrder32Big.rawValue | CGImageAlphaInfo.premultipliedLast.rawValue
        s.px.withUnsafeMutableBytes { raw in
            if let ctx = CGContext(data: raw.baseAddress, width: cg.width, height: cg.height,
                                   bitsPerComponent: 8, bytesPerRow: cg.width * 4, space: cs, bitmapInfo: info) {
                ctx.interpolationQuality = .none
                ctx.draw(cg, in: CGRect(x: 0, y: 0, width: cg.width, height: cg.height))
            }
        }
        // Un-premultiply alpha cleanly
        for i in stride(from: 0, to: s.px.count, by: 4) {
            let a = Int(s.px[i+3])
            if a > 0 && a < 255 {
                s.px[i]   = UInt8(min(255, (Int(s.px[i])   * 255 + a / 2) / a))
                s.px[i+1] = UInt8(min(255, (Int(s.px[i+1]) * 255 + a / 2) / a))
                s.px[i+2] = UInt8(min(255, (Int(s.px[i+2]) * 255 + a / 2) / a))
            }
        }
        return s
    }

    func setPx(_ x: Int, _ y: Int, _ c: RGB, _ a: UInt8 = 255) {
        if x < 0 || x >= w || y < 0 || y >= h { return }
        let i = (y * w + x) * 4
        px[i] = c.r; px[i+1] = c.g; px[i+2] = c.b; px[i+3] = a
    }

    func savePNG(_ path: String) {
        var premul = [UInt8](repeating: 0, count: px.count)
        for i in stride(from: 0, to: px.count, by: 4) {
            let a = Int(px[i+3])
            premul[i]   = UInt8((Int(px[i])   * a + 127) / 255)
            premul[i+1] = UInt8((Int(px[i+1]) * a + 127) / 255)
            premul[i+2] = UInt8((Int(px[i+2]) * a + 127) / 255)
            premul[i+3] = px[i+3]
        }
        let cs = CGColorSpaceCreateDeviceRGB()
        let info = CGBitmapInfo.byteOrder32Big.rawValue | CGImageAlphaInfo.premultipliedLast.rawValue
        guard let prov = CGDataProvider(data: Data(premul) as CFData),
              let cg = CGImage(width: w, height: h, bitsPerComponent: 8, bitsPerPixel: 32,
                               bytesPerRow: w * 4, space: cs, bitmapInfo: CGBitmapInfo(rawValue: info),
                               provider: prov, decode: nil, shouldInterpolate: false, intent: .defaultIntent),
              let dst = CGImageDestinationCreateWithURL(URL(fileURLWithPath: path) as CFURL,
                                                        UTType.png.identifier as CFString, 1, nil) else {
            print("ERROR saving \(path)")
            return
        }
        CGImageDestinationAddImage(dst, cg, nil)
        CGImageDestinationFinalize(dst)
    }
}

@inline(__always)
func hash2(_ x: Int, _ y: Int, _ seed: Int) -> Int {
    var h = UInt64(bitPattern: Int64(x)) &* 374761393
    h = h &+ (UInt64(bitPattern: Int64(y)) &* 668265263)
    h = h &+ (UInt64(bitPattern: Int64(seed)) &* 1442695041)
    h = (h ^ (h >> 13)) &* 1274126177
    h = h ^ (h >> 16)
    return Int(h & 0x7FFF_FFFF)
}

// Periodic smooth noise (exact wrap on period px, py -> 100% seamless tile edges!)
func pNoise(_ x: Double, _ y: Double, _ px: Int, _ py: Int, _ seed: Int) -> Double {
    let x0 = Int(floor(x)), y0 = Int(floor(y))
    let fx = x - Double(x0), fy = y - Double(y0)
    let ux = fx * fx * (3.0 - 2.0 * fx)
    let uy = fy * fy * (3.0 - 2.0 * fy)
    let ix0 = ((x0 % px) + px) % px, ix1 = (ix0 + 1) % px
    let iy0 = ((y0 % py) + py) % py, iy1 = (iy0 + 1) % py
    let h00 = Double(hash2(ix0, iy0, seed) & 0xFFFF) / 65535.0
    let h10 = Double(hash2(ix1, iy0, seed) & 0xFFFF) / 65535.0
    let h01 = Double(hash2(ix0, iy1, seed) & 0xFFFF) / 65535.0
    let h11 = Double(hash2(ix1, iy1, seed) & 0xFFFF) / 65535.0
    return (h00 * (1 - ux) + h10 * ux) * (1 - uy) + (h01 * (1 - ux) + h11 * ux) * uy
}

// =============================================================================
// LOCKED V1 SUNLIT VALLEY EARTH PALETTE (#C28E44)
// =============================================================================
let v1Base      = RGB(0xC28E44) // Main Sunlit Valley Earth
let v1Light     = RGB(0xCA974C) // Soft light cluster (+3.5% L)
let v1Warm      = RGB(0xB8843C) // Soft warm cluster (-3.5% L)
let v1RockAO    = RGB(0x986728) // Grounded 1px rock-contact AO shadow
let v1PitDark   = RGB(0x946121) // Crisp top-inner wall of circular pit
let v1PitMid    = RGB(0xB17C34) // Shaded pit interior
let v1PitRimLit = RGB(0xD2A055) // Warm bottom-inner sunlit rim of pit
let v1PebHi     = RGB(0xE6DAC0) // Cream-beige pebble highlight
let v1PebMid    = RGB(0xC8B692) // Cream-beige pebble body
let v1PebShad   = RGB(0x8E5E24) // Pebble cast shadow
let v1GravLit   = RGB(0x949377) // Grey-olive gravel lit
let v1GravMid   = RGB(0x696E55) // Grey-olive gravel mid
let v1GravDark  = RGB(0x4E533E) // Grey-olive gravel shadow

// =============================================================================
// LOCKED W-B TURQUOISE WATER PALETTE
// =============================================================================
let wbFoamWhite = RGB(0xECFCFF)
let wbFoamAqua  = RGB(0x7EE6EC)
let wbShallow   = RGB(0x36BCC2)
let wbBody      = RGB(0x20A2AA)
let wbDeep      = RGB(0x188C98)
let wbRippleLit = RGB(0x9CF0F4)
let wbReflDark  = RGB(0x136D79)
let wbReflMid   = RGB(0x2095A0)
let wbRapidHi   = RGB(0xECFCFF)
let wbRapidMid  = RGB(0x78E4EA)

// Exact Valley V2 dirt keys to replace cleanly
let oldDirtKeys: Set<UInt32> = [
    0x8D5411, 0x905611, 0x955B12, 0x9B6013, 0x9E6313, 0xA3681C, 0xA96921,
    0xA96E21, 0xAB7022, 0xB17519, 0xB27028, 0xB67A23, 0xB67A29, 0xBA791E,
    0xBE811D, 0xC0842A, 0xC58A30, 0xC6892B, 0xCB8724, 0xD49836, 0xDCA03E
]
let flatWaterKeys: Set<UInt32> = [0x216291, 0x216190, 0x205F8E, 0x216392, 0x226492, 0x226593]
let waterShadowKeys: Set<UInt32> = [
    0x285073, 0x2A5275, 0x285173, 0x2A5376, 0x2C5679, 0x2C5678, 0x2A5476,
    0x214569, 0x295174, 0x22466A, 0x23486C, 0x254B6F, 0x2D577A, 0x22476B,
    0x2C5779, 0x244A6E, 0x2E597B, 0x2D5779, 0x1D5583, 0x325F80, 0x325F81,
    0x2B5577, 0x3A6C8C, 0x3C6E8E
]
let rapidAccentKeys: Set<UInt32> = [0x368FB0, 0x5EBDD2, 0x2B77A6, 0x3D94B0, 0x58B0C6, 0x3186A6, 0x2E80A2, 0x338AA8]

// Build ultra-clean seamless 64x64 V1 3-tone Valley Earth with subtle micro-clusters (ZERO obvious repeating dark blobs!)
func buildSeamlessV1Dirt64() -> [RGB] {
    var tex = [RGB](repeating: v1Base, count: 64 * 64)
    for y in 0..<64 {
        for x in 0..<64 {
            let bx = Double((x / 2) * 2)
            let by = Double((y / 2) * 2)
            let n = pNoise(bx * 0.125, by * 0.125, 8, 8, 251) * 0.56
                  + pNoise(bx * 0.250, by * 0.250, 16, 16, 263) * 0.28
                  + pNoise(Double(x) * 0.25, Double(y) * 0.25, 16, 16, 277) * 0.16
            // Gentle 3-tone weave (~70% base, ~15% light, ~15% warm) so 2x2 tiling in Unity stays silky & non-repetitive!
            let col: RGB = (n > 0.615) ? v1Light : ((n < 0.385) ? v1Warm : v1Base)
            tex[y * 64 + x] = col
        }
    }
    return tex
}

let dirt64 = buildSeamlessV1Dirt64()

// Chamfer distance inside a region
func chamferDist(_ obs: [Bool], w: Int, h: Int, dyScale: Float) -> [Float] {
    let INF: Float = 9999.0
    var dist = [Float](repeating: INF, count: w * h)
    for i in 0..<(w * h) { if obs[i] { dist[i] = 0 } }
    let diag = sqrt(1.0 + dyScale * dyScale)
    for y in 0..<h {
        for x in 0..<w {
            let i = y * w + x; var d = dist[i]
            if x > 0 { d = min(d, dist[i - 1] + 1.0) }
            if y > 0 { d = min(d, dist[i - w] + dyScale) }
            if x > 0 && y > 0 { d = min(d, dist[i - w - 1] + diag) }
            if x < w - 1 && y > 0 { d = min(d, dist[i - w + 1] + diag) }
            dist[i] = d
        }
    }
    for y in stride(from: h - 1, through: 0, by: -1) {
        for x in stride(from: w - 1, through: 0, by: -1) {
            let i = y * w + x; var d = dist[i]
            if x < w - 1 { d = min(d, dist[i + 1] + 1.0) }
            if y < h - 1 { d = min(d, dist[i + w] + dyScale) }
            if x < w - 1 && y < h - 1 { d = min(d, dist[i + w + 1] + diag) }
            if x > 0 && y < h - 1 { d = min(d, dist[i + w - 1] + diag) }
            dist[i] = d
        }
    }
    return dist
}

// =============================================================================
// 1. Remap wildernessTilesCliffs.png & wildernessTilesCliffsGrass.png (Dirt -> V1)
// =============================================================================
func remapDirtSheet(srcPath: String, dstPath: String) {
    guard let s = Surface.load(srcPath) else { print("MISSING \(srcPath)"); return }
    let w = s.w, h = s.h
    var isDirt = [Bool](repeating: false, count: w * h)
    var isOpaque = [Bool](repeating: false, count: w * h)
    for y in 0..<h {
        for x in 0..<w {
            let i = y * w + x; let o = i * 4
            if s.px[o+3] < 20 { continue }
            isOpaque[i] = true
            let k = (UInt32(s.px[o]) << 16) | (UInt32(s.px[o+1]) << 8) | UInt32(s.px[o+2])
            if oldDirtKeys.contains(k) { isDirt[i] = true }
        }
    }
    var replaced = 0
    for y in 0..<h {
        for x in 0..<w {
            let i = y * w + x
            if !isDirt[i] { continue }
            var c = dirt64[(y & 63) * 64 + (x & 63)]
            // Subtle 1px warm rock-contact shadow inside same 32x32 tile
            let tx0 = (x / 32) * 32, ty0 = (y / 32) * 32
            var adjRock = false
            for dy in -1...1 where !adjRock {
                for dx in -1...1 {
                    let nx = x + dx, ny = y + dy
                    if nx >= tx0 && nx < tx0 + 32 && ny >= ty0 && ny < ty0 + 32 {
                        let ni = ny * w + nx
                        if isOpaque[ni] && !isDirt[ni] { adjRock = true; break }
                    }
                }
            }
            if adjRock { c = c.lerp(v1RockAO, 0.45) }
            let o = i * 4
            s.px[o] = c.r; s.px[o+1] = c.g; s.px[o+2] = c.b
            replaced += 1
        }
    }
    s.savePNG(dstPath)
    print("Built \(URL(fileURLWithPath: dstPath).lastPathComponent): \(w)x\(h), dirtPx=\(replaced)")
}

// =============================================================================
// 2. Remap wildernessTilesCliffsWater.png (4 Frames: V1 Earth + W-B Water!)
// =============================================================================
func remapWaterSheet(srcPath: String, dstPath: String) {
    guard let s = Surface.load(srcPath) else { print("MISSING \(srcPath)"); return }
    let w = s.w, h = s.h // 1344 x 576 = 2x2 animation quadrants (672 x 288 each!)
    let qw = w / 2, qh = h / 2

    var isDirt = [Bool](repeating: false, count: w * h)
    var isFlatWater = [Bool](repeating: false, count: w * h)
    var isWaterShad = [Bool](repeating: false, count: w * h)
    var isRapid = [Bool](repeating: false, count: w * h)
    var isOpaque = [Bool](repeating: false, count: w * h)
    var isShoreObs = [Bool](repeating: false, count: w * h)

    for y in 0..<h {
        for x in 0..<w {
            let i = y * w + x; let o = i * 4
            if s.px[o+3] < 20 { continue }
            isOpaque[i] = true
            let k = (UInt32(s.px[o]) << 16) | (UInt32(s.px[o+1]) << 8) | UInt32(s.px[o+2])
            if oldDirtKeys.contains(k) {
                isDirt[i] = true; isShoreObs[i] = true
            } else if flatWaterKeys.contains(k) {
                isFlatWater[i] = true
            } else if waterShadowKeys.contains(k) {
                isWaterShad[i] = true; isShoreObs[i] = true
            } else if rapidAccentKeys.contains(k) || k == 0xE6F7FF {
                isRapid[i] = true
            } else {
                isShoreObs[i] = true
            }
        }
    }

    // Compute per-sub-block shore distance inside each of the 4 quadrants so adjacent sub-blocks
    // (e.g. Diamond c=14 next to BigIslet c=15, or Square c=5 next to Diamond c=6) NEVER bleed foam lines!
    var shoreDist = [Float](repeating: 9999.0, count: w * h)
    let subBlocks: [(Int, Int, Int, Int)] = [
        (0,  0,  6,  6), // Square shore (c=0..5, r=0..5)
        (6,  0,  9,  6), // Diagonal diamond shore (c=6..14, r=0..5)
        (15, 0,  6,  5), // Large 6x5 islet (c=15..20, r=0..4)
        (15, 5,  6,  4), // Small 4x4 islet (c=15..20, r=5..8)
        (0,  6,  10, 3)  // Waterfall & rapids (c=0..9, r=6..8)
    ]
    for qy in 0..<2 {
        for qx in 0..<2 {
            let ox = qx * qw, oy = qy * qh
            for blk in subBlocks {
                let bx = blk.0 * 32, by = blk.1 * 32
                let bw = min(qw - bx, blk.2 * 32), bh = min(qh - by, blk.3 * 32)
                if bw <= 0 || bh <= 0 { continue }
                var bObs = [Bool](repeating: false, count: bw * bh)
                for ly in 0..<bh {
                    for lx in 0..<bw {
                        bObs[ly * bw + lx] = isShoreObs[(oy + by + ly) * w + (ox + bx + lx)]
                    }
                }
                let bd = chamferDist(bObs, w: bw, h: bh, dyScale: 1.25)
                for ly in 0..<bh {
                    for lx in 0..<bw {
                        shoreDist[(oy + by + ly) * w + (ox + bx + lx)] = bd[ly * bw + lx]
                    }
                }
            }
        }
    }

    for y in 0..<h {
        for x in 0..<w {
            let i = y * w + x; let o = i * 4
            if !isOpaque[i] { continue }

            // A) Dirt -> seamless V1 Valley Earth + 1px rock-contact AO!
            if isDirt[i] {
                var c = dirt64[(y & 63) * 64 + (x & 63)]
                let tx0 = (x / 32) * 32, ty0 = (y / 32) * 32
                var adjRock = false
                for dy in -1...1 where !adjRock {
                    for dx in -1...1 {
                        let nx = x + dx, ny = y + dy
                        if nx >= tx0 && nx < tx0 + 32 && ny >= ty0 && ny < ty0 + 32 {
                            let ni = ny * w + nx
                            if isOpaque[ni] && !isDirt[ni] && !isFlatWater[ni] { adjRock = true; break }
                        }
                    }
                }
                if adjRock { c = c.lerp(v1RockAO, 0.45) }
                s.px[o] = c.r; s.px[o+1] = c.g; s.px[o+2] = c.b
                continue
            }

            // B) Shoreline reflection dark blues -> harmonized cool teal!
            if isWaterShad[i] {
                let lum = (Double(s.px[o]) * 0.299 + Double(s.px[o+1]) * 0.587 + Double(s.px[o+2]) * 0.114) / 255.0
                let c = wbReflDark.lerp(wbReflMid, max(0, min(1, (lum - 0.18) / 0.25)))
                s.px[o] = c.r; s.px[o+1] = c.g; s.px[o+2] = c.b
                continue
            }

            // C) Waterfall & rapid splash blues -> sparkling bright turquoise/white!
            if isRapid[i] {
                let k = (UInt32(s.px[o]) << 16) | (UInt32(s.px[o+1]) << 8) | UInt32(s.px[o+2])
                if k == 0xE6F7FF {
                    s.px[o] = wbFoamWhite.r; s.px[o+1] = wbFoamWhite.g; s.px[o+2] = wbFoamWhite.b
                } else {
                    let lum = (Double(s.px[o]) * 0.299 + Double(s.px[o+1]) * 0.587 + Double(s.px[o+2]) * 0.114) / 255.0
                    let c = (lum > 0.52) ? wbRapidHi : wbRapidMid
                    s.px[o] = c.r; s.px[o+1] = c.g; s.px[o+2] = c.b
                }
                continue
            }

            // D) Flat water pixels -> W-B Turquoise + 4-frame animated waves + crisp shoreline foam!
            if isFlatWater[i] {
                let frameIdx = (y / qh) * 2 + (x / qw) // 0..3
                let lx = x % qw, ly = y % qh
                let dRaw = Double(shoreDist[i])
                let wobble = (pNoise(Double(lx) * 0.125, Double(ly) * 0.125, 84, 36, 601 + frameIdx * 7) - 0.5) * 2.2
                let d = max(0.0, dRaw + wobble)

                var col = (d < 22.0) ? wbShallow.lerp(wbBody, d / 22.0) : wbBody

                // Shoreline crisp white foam & aqua fringe (hug banks & islets!)
                let fw = (pNoise(Double(lx) * 0.25, Double(ly) * 0.25, 168, 72, 719 + frameIdx * 11) - 0.5) * 1.4
                let df = dRaw + fw
                if df >= 0.8 && df <= 2.6 {
                    col = wbFoamWhite
                } else if df > 2.6 && df <= 4.1 {
                    col = wbFoamAqua
                } else if df >= 7.0 && df <= 8.2 {
                    if pNoise(Double(lx) * 0.1875, Double(ly) * 0.1875, 126, 54, 727 + frameIdx * 5) > 0.52 {
                        col = wbFoamAqua
                    }
                }

                // 64px-periodic 4-frame animated horizontal sunlit shimmer waves (staggered organically across 2x2 tiles!)
                let animShift = frameIdx * 16
                let tx = (lx + animShift) % 64
                let ty = ly % 64
                let rowG = ty / 3
                let wv = pNoise(Double(tx) * 0.0625 + Double(rowG % 3) * 0.7, Double(rowG) * 0.45, 4, 9, 739)
                if wv > 0.71 && (ty % 3 == 0) && dRaw > 6.5 {
                    col = col.lerp(wbRippleLit, 0.58)
                }
                if wv > 0.83 && (ty % 3 == 0) && dRaw > 8.0 {
                    col = wbFoamWhite
                }

                s.px[o] = col.r; s.px[o+1] = col.g; s.px[o+2] = col.b
            }
        }
    }
    s.savePNG(dstPath)
    print("Built \(URL(fileURLWithPath: dstPath).lastPathComponent): \(w)x\(h) (4 animated frames!)")
}

// =============================================================================
// 2B. Build Grass-Covered Shore & Cliff Sheets (User's OWN Grass Pack covering
//     90%+ right up to rock edge, leaving only tiny organic 2-5px Valley dirt peeks!)
// =============================================================================
func buildGrassCoveredVariant(srcAlreadyRemappedPath: String, origGrassSheetPath: String, dstPath: String, isWater4Frame: Bool) {
    guard let s = Surface.load(srcAlreadyRemappedPath),
          let gSheet = Surface.load(origGrassSheetPath) else {
        print("MISSING source for grass variant \(dstPath)")
        return
    }
    let w = s.w, h = s.h
    let qw = isWater4Frame ? (w / 2) : w
    let qh = isWater4Frame ? (h / 2) : h

    // Extract user's exact 64x64 interior grass patch (cols 1..2, rows 1..2 -> px 32..95, 32..95)
    var grass64 = [RGB](repeating: RGB(0x5E9448), count: 64 * 64)
    for gy in 0..<64 {
        for gx in 0..<64 {
            let si = ((32 + gy) * gSheet.w + (32 + gx)) * 4
            grass64[gy * 64 + gx] = RGB(Int(gSheet.px[si]), Int(gSheet.px[si+1]), Int(gSheet.px[si+2]))
        }
    }

    // Exact dark-green edge & ground-shadow tones from user's OWN wildernessTilesGrass.png + V1 earth!
    let gEdgeMid  = RGB(0x4B7D42)
    let gEdgeDark = RGB(0x3C6B3F)
    let gEdgeDeep = RGB(0x315A3E)
    let gSunTip   = RGB(0x88BA56)
    let dirtAO    = RGB(0x986728)

    // Detect V1 dirt pixels (including rock-contact AO blends!) on the already-remapped V1 sheet
    var isDirt = [Bool](repeating: false, count: w * h)
    var isNonDirtOpaque = [Bool](repeating: false, count: w * h)
    for y in 0..<h {
        for x in 0..<w {
            let i = y * w + x; let o = i * 4
            if s.px[o+3] < 20 { continue }
            let r = Int(s.px[o]), g = Int(s.px[o+1]), b = Int(s.px[o+2])
            // V1 dirt & rock-AO are warm ochre (r > b + 45, r > g + 25, g > b + 20)
            if r >= 140 && r <= 212 && g >= 95 && g <= 165 && b >= 35 && b <= 90 && (r - b) >= 65 && (r - g) >= 28 {
                isDirt[i] = true
            } else {
                isNonDirtOpaque[i] = true
            }
        }
    }

    // Compute per-block distance from dirt pixels to nearest rock/water/cliff obstacle!
    // Separating contiguous tile blocks & tracking regionId prevents waterfall tiles (r=6..8)
    // from bleeding EITHER dirt peeks OR 1px dark-green overhang lines onto South-bank row r=5!
    var distRock = [Float](repeating: 9999.0, count: w * h)
    var regionId = [Int](repeating: -1, count: w * h)
    var nextRegion = 0
    let qRows = isWater4Frame ? 2 : 1
    let qCols = isWater4Frame ? 2 : 1

    func solveRegion(x0: Int, y0: Int, rw: Int, rh: Int) {
        let rid = nextRegion; nextRegion += 1
        var rObs = [Bool](repeating: false, count: rw * rh)
        for ry in 0..<rh {
            for rx in 0..<rw {
                let gi = (y0 + ry) * w + (x0 + rx)
                regionId[gi] = rid
                if isNonDirtOpaque[gi] { rObs[ry * rw + rx] = true }
            }
        }
        let rd = chamferDist(rObs, w: rw, h: rh, dyScale: 1.0)
        for ry in 0..<rh {
            for rx in 0..<rw {
                distRock[(y0 + ry) * w + (x0 + rx)] = rd[ry * rw + rx]
            }
        }
    }

    for qy in 0..<qRows {
        for qx in 0..<qCols {
            let bx = qx * qw, by = qy * qh
            if isWater4Frame {
                // 5 independent water-sheet sub-blocks per 21x9 quadrant (672x288):
                // 1) Square shore ring (cols 0..5, rows 0..5 -> 192x192)
                solveRegion(x0: bx + 0*32,  y0: by + 0*32, rw: 6*32, rh: 6*32)
                // 2) Diagonal diamond shore (cols 6..14, rows 0..5 -> 288x192)
                solveRegion(x0: bx + 6*32,  y0: by + 0*32, rw: 9*32, rh: 6*32)
                // 3) Large 6x5 islet (cols 15..20, rows 0..4 -> 192x160)
                solveRegion(x0: bx + 15*32, y0: by + 0*32, rw: 6*32, rh: 5*32)
                // 4) Small 4x4 islet (cols 15..20, rows 5..8 -> 192x128)
                solveRegion(x0: bx + 15*32, y0: by + 5*32, rw: 6*32, rh: 4*32)
                // 5) Waterfall & rapids strip (cols 0..5, rows 6..8 -> 192x96)
                solveRegion(x0: bx + 0*32,  y0: by + 6*32, rw: 6*32, rh: 3*32)
            } else {
                solveRegion(x0: bx, y0: by, rw: qw, rh: qh)
            }
        }
    }

    // Decide which dirt pixels get covered by USER'S OWN GRASS:
    // Goal (matching user's Valley water-edge reference!):
    //   - Almost ALL dirt behind rocks & on top of islets/cliffs is covered by grass!
    //   - Only tiny organic 2-5px "nhúm đất bé tí" peek out intermittently right along rock edges (~25-35% of rim)!
    //   - Tile outer boundaries (away from rocks) are 100% grass so they connect SEAMLESSLY with L03_GRASS_LIGHT0!
    var coveredByGrass = [Bool](repeating: false, count: w * h)
    for y in 0..<h {
        for x in 0..<w {
            let i = y * w + x
            if !isDirt[i] { continue }
            let lx = x % qw, ly = y % qh
            let d = Double(distRock[i])
            // Organic pocket wave: most of the rim has threshold ~0.5..1.5px (grass reaches all the way to rocks!),
            // while occasional tiny spots lift to ~3.5..5.5px so a cute tiny dirt peek ("1 nhúm bé tí") shows!
            let pocket = pNoise(Double(lx) * 0.08, Double(ly) * 0.08, max(2, qw / 12), max(2, qh / 12), 911)
            let tuft   = pNoise(Double(lx) * 0.35, Double(ly) * 0.35, max(4, qw / 3),  max(4, qh / 3),  929)
            let dirtPeekWidth: Double
            if pocket > 0.64 {
                // Occasional tiny dirt peek right against rock edge (2.5 .. 5.2 px)
                dirtPeekWidth = 2.2 + (pocket - 0.64) * 8.5 + (tuft - 0.5) * 1.8
            } else {
                // Grass grows RIGHT UP to the granite rocks (0.5 .. 1.6 px)
                dirtPeekWidth = 0.6 + tuft * 1.1
            }
            if d > dirtPeekWidth {
                coveredByGrass[i] = true
            }
        }
    }

    // Clean 1px stray holes/specks in grass mask for crisp pixel-art grass tufts
    var cleaned = coveredByGrass
    for y in 1..<(h - 1) {
        for x in 1..<(w - 1) {
            let i = y * w + x
            if !isDirt[i] { continue }
            let n4 = (coveredByGrass[i-1] ? 1:0) + (coveredByGrass[i+1] ? 1:0) + (coveredByGrass[i-w] ? 1:0) + (coveredByGrass[i+w] ? 1:0)
            if coveredByGrass[i] && n4 <= 1 { cleaned[i] = false }
            else if !coveredByGrass[i] && n4 >= 3 { cleaned[i] = true }
        }
    }
    coveredByGrass = cleaned

    // Paint user's exact original grass + subtle overhang tip shading + 1px warm shadow onto tiny remaining dirt peeks!
    for y in 0..<h {
        for x in 0..<w {
            let i = y * w + x
            if !isDirt[i] { continue }
            let o = i * 4
            let lx = x % qw, ly = y % qh

            if coveredByGrass[i] {
                var gc = grass64[(ly & 63) * 64 + (lx & 63)]
                let rid = regionId[i]
                // Check if this grass pixel is right at an overhanging edge touching exposed dirt or rock WITHIN THE SAME SUB-BLOCK!
                let belowIsExposed = (y + 1 < h) && regionId[i + w] == rid && !coveredByGrass[i + w] && (isDirt[i + w] || isNonDirtOpaque[i + w])
                let below2Exposed  = (y + 2 < h) && regionId[i + w * 2] == rid && !coveredByGrass[i + w * 2] && (isDirt[i + w * 2] || isNonDirtOpaque[i + w * 2])
                let aboveIsExposed = (y > 0) && regionId[i - w] == rid && !coveredByGrass[i - w] && (isDirt[i - w] || isNonDirtOpaque[i - w])
                let sideIsExposed  = (x > 0 && regionId[i - 1] == rid && !coveredByGrass[i - 1] && (isDirt[i - 1] || isNonDirtOpaque[i - 1]))
                                  || (x + 1 < w && regionId[i + 1] == rid && !coveredByGrass[i + 1] && (isDirt[i + 1] || isNonDirtOpaque[i + 1]))

                if belowIsExposed {
                    // South-hanging grass blades overhanging rocks/dirt -> crisp dark-green underside like user's CliffsGrass!
                    gc = (((lx + ly) & 1) == 0) ? gEdgeDark : gEdgeDeep
                } else if below2Exposed {
                    gc = (hash2(lx, ly, 947) % 3 == 0) ? gEdgeDark : gEdgeMid
                } else if aboveIsExposed {
                    // Sunlit north lip catching light
                    gc = (hash2(lx, ly, 953) % 3 == 0) ? gSunTip : gc
                } else if sideIsExposed {
                    gc = (hash2(lx, ly, 967) % 2 == 0) ? gEdgeMid : gEdgeDark
                }
                s.px[o] = gc.r; s.px[o+1] = gc.g; s.px[o+2] = gc.b
            } else {
                // Tiny exposed dirt peek ("1 nhúm bé tí") -> add 1px grounded warm shadow right below grass edge!
                let grassAbove = (y > 0) && coveredByGrass[i - w]
                let grassSide  = (x > 0 && coveredByGrass[i - 1]) || (x + 1 < w && coveredByGrass[i + 1])
                if grassAbove {
                    let cur = RGB(Int(s.px[o]), Int(s.px[o+1]), Int(s.px[o+2])).lerp(dirtAO, 0.52)
                    s.px[o] = cur.r; s.px[o+1] = cur.g; s.px[o+2] = cur.b
                } else if grassSide {
                    let cur = RGB(Int(s.px[o]), Int(s.px[o+1]), Int(s.px[o+2])).lerp(dirtAO, 0.28)
                    s.px[o] = cur.r; s.px[o+1] = cur.g; s.px[o+2] = cur.b
                }
            }
        }
    }

    s.savePNG(dstPath)
    print("Built \(URL(fileURLWithPath: dstPath).lastPathComponent): \(w)x\(h) (Grass-covered shore/cliff with tiny Valley dirt peeks!)")
}

// =============================================================================
// 3. Build valleyEarthDetails_Transparent.png (8x2 = 16 Transparent 32x32 Tiles!)
// Row 0 (0..7): Crisp Valley circular recessed pits (large + 3-pit clusters + doubles)
// Row 1 (0..3): Clustered Cream-Beige pebbles with cast shadow
// Row 1 (4..7): Clustered Grey-Olive gravel chips
// =============================================================================
func buildValleyDetailSheet(dstPath: String) {
    let s = Surface(w: 256, h: 64)

    func drawPit(ox: Int, oy: Int, cx: Int, cy: Int, rad: Int) {
        for dy in -(rad + 1)...(rad + 1) {
            for dx in -(rad + 1)...(rad + 1) {
                let px = ox + cx + dx, py = oy + cy + dy
                if px < ox + 1 || px >= ox + 31 || py < oy + 1 || py >= oy + 31 { continue }
                let d = hypot(Double(dx), Double(dy) * 1.12)
                let rf = Double(rad)
                if d <= rf {
                    if dy < 0 && d >= rf - 1.55 {
                        s.setPx(px, py, v1PitDark, 255)
                    } else if dy == 0 && abs(dx) >= rad - 1 {
                        s.setPx(px, py, v1PitDark.lerp(v1PitMid, 0.4), 255)
                    } else if dy > 0 && d >= rf - 1.45 {
                        s.setPx(px, py, v1PitRimLit, 255)
                    } else if dy < 0 {
                        s.setPx(px, py, v1PitMid, 255)
                    } else {
                        s.setPx(px, py, v1Warm, 220)
                    }
                } else if d <= rf + 1.05 && dy > 0 {
                    s.setPx(px, py, v1Warm, 150)
                }
            }
        }
    }

    func drawCreamPebble(ox: Int, oy: Int, px: Int, py: Int, sz: Int) {
        let pts: [(Int, Int, RGB)]
        if sz == 2 {
            pts = [(1,0,v1PebHi),(2,0,v1PebHi),(0,1,v1PebHi),(1,1,v1PebMid),(2,1,v1PebMid),(3,1,v1PebShad),(1,2,v1PebShad),(2,2,v1PebShad)]
        } else if sz == 1 {
            pts = [(0,0,v1PebHi),(1,0,v1PebMid),(2,0,v1PebShad),(0,1,v1PebShad),(1,1,v1PebShad)]
        } else {
            pts = [(0,0,v1PebHi),(1,0,v1PebMid),(0,1,v1PebShad),(1,1,v1PebShad)]
        }
        for p in pts { s.setPx(ox + px + p.0, oy + py + p.1, p.2, 255) }
    }

    func drawGravel(ox: Int, oy: Int, cx: Int, cy: Int, seed: Int) {
        let offsets: [(Int, Int, Bool)] = [(-5,-3,true),(2,-5,false),(5,-1,true),(-3,2,false),(1,4,true),(-6,5,false)]
        for (idx, o) in offsets.enumerated() {
            let jx = o.0 + ((hash2(seed, idx, 401) % 3) - 1)
            let jy = o.1 + ((hash2(seed, idx, 409) % 3) - 1)
            let px = ox + cx + jx, py = oy + cy + jy
            if o.2 {
                s.setPx(px, py, v1GravLit); s.setPx(px+1, py, v1GravMid)
                s.setPx(px, py+1, v1GravMid); s.setPx(px+1, py+1, v1GravDark)
            } else {
                s.setPx(px, py, v1GravMid); s.setPx(px+1, py, v1GravDark); s.setPx(px, py+1, v1GravDark)
            }
        }
    }

    // Row 0: 8 Valley recessed pit variants
    // Col 0..2: Iconic single large pit + tiny companion dimple
    drawPit(ox: 0*32, oy: 0, cx: 15, cy: 16, rad: 5)
    s.setPx(0*32 + 23, 11, v1PitDark); s.setPx(0*32 + 23, 12, v1PitRimLit)
    drawPit(ox: 1*32, oy: 0, cx: 17, cy: 14, rad: 4)
    s.setPx(1*32 + 10, 20, v1PitDark); s.setPx(1*32 + 10, 21, v1PitRimLit)
    drawPit(ox: 2*32, oy: 0, cx: 14, cy: 17, rad: 5)
    // Col 3..5: Clusters of 3 tiny Valley pits
    drawPit(ox: 3*32, oy: 0, cx: 11, cy: 12, rad: 2); drawPit(ox: 3*32, oy: 0, cx: 19, cy: 18, rad: 3); drawPit(ox: 3*32, oy: 0, cx: 10, cy: 21, rad: 2)
    drawPit(ox: 4*32, oy: 0, cx: 18, cy: 11, rad: 2); drawPit(ox: 4*32, oy: 0, cx: 11, cy: 18, rad: 3); drawPit(ox: 4*32, oy: 0, cx: 20, cy: 21, rad: 2)
    drawPit(ox: 5*32, oy: 0, cx: 14, cy: 11, rad: 3); drawPit(ox: 5*32, oy: 0, cx: 21, cy: 17, rad: 2); drawPit(ox: 5*32, oy: 0, cx: 12, cy: 22, rad: 2)
    // Col 6..7: Medium double pits
    drawPit(ox: 6*32, oy: 0, cx: 12, cy: 14, rad: 3); drawPit(ox: 6*32, oy: 0, cx: 21, cy: 19, rad: 2)
    drawPit(ox: 7*32, oy: 0, cx: 19, cy: 13, rad: 3); drawPit(ox: 7*32, oy: 0, cx: 11, cy: 20, rad: 2)

    // Row 1 Col 0..3: Clustered Cream-Beige pebbles
    drawCreamPebble(ox: 0*32, oy: 32, px: 10, py: 13, sz: 2); drawCreamPebble(ox: 0*32, oy: 32, px: 20, py: 18, sz: 1); drawCreamPebble(ox: 0*32, oy: 32, px: 16, py: 9, sz: 0)
    drawCreamPebble(ox: 1*32, oy: 32, px: 16, py: 12, sz: 2); drawCreamPebble(ox: 1*32, oy: 32, px: 9,  py: 19, sz: 1)
    drawCreamPebble(ox: 2*32, oy: 32, px: 12, py: 16, sz: 2); drawCreamPebble(ox: 2*32, oy: 32, px: 21, py: 12, sz: 0); drawCreamPebble(ox: 2*32, oy: 32, px: 19, py: 21, sz: 0)
    drawCreamPebble(ox: 3*32, oy: 32, px: 11, py: 11, sz: 1); drawCreamPebble(ox: 3*32, oy: 32, px: 18, py: 17, sz: 2)

    // Row 1 Col 4..7: Clustered Grey-Olive gravel
    drawGravel(ox: 4*32, oy: 32, cx: 15, cy: 16, seed: 101)
    drawGravel(ox: 5*32, oy: 32, cx: 16, cy: 15, seed: 202)
    drawGravel(ox: 6*32, oy: 32, cx: 15, cy: 15, seed: 303)
    drawGravel(ox: 7*32, oy: 32, cx: 16, cy: 16, seed: 404)

    s.savePNG(dstPath)
    print("Built \(URL(fileURLWithPath: dstPath).lastPathComponent): 256x64 (16 transparent detail tiles!)")
}

// =============================================================================
// 4. Unity Companion Sheets:
//    - wildernessTilesCliffsWater_NoDirt.png (Rocks + Water + Foam ONLY -> masks bridge-abutment grass bevels!)
//    - wildernessTilesGrass_EdgeShadow.png (1-2px warm #8A5C20 edge shadow strictly outside grass pixels!)
//    - 04_Rocks_And_Cliffs/wildernessRockWater*.png (Harmonized W-B teal reflection + crisp white/aqua foam halo!)
// =============================================================================
func buildWaterNoDirtCutout(origSrcPath: String, remappedWaterPath: String, dstPath: String) {
    guard let orig = Surface.load(origSrcPath),
          let rem = Surface.load(remappedWaterPath),
          orig.w == rem.w && orig.h == rem.h else {
        print("MISSING source for NoDirt cutout \(dstPath)")
        return
    }
    let w = rem.w, h = rem.h
    var cleared = 0
    for i in 0..<(w * h) {
        let o = i * 4
        if orig.px[o+3] < 20 { continue }
        let k = (UInt32(orig.px[o]) << 16) | (UInt32(orig.px[o+1]) << 8) | UInt32(orig.px[o+2])
        if oldDirtKeys.contains(k) {
            rem.px[o] = 0; rem.px[o+1] = 0; rem.px[o+2] = 0; rem.px[o+3] = 0
            cleared += 1
        }
    }
    rem.savePNG(dstPath)
    print("Built \(URL(fileURLWithPath: dstPath).lastPathComponent): \(w)x\(h), clearedDirtPx=\(cleared)")
}

func buildGrassEdgeShadowSheet(origGrassPath: String, dstPath: String) {
    guard let g = Surface.load(origGrassPath) else {
        print("MISSING source for grass edge shadow \(dstPath)")
        return
    }
    let w = g.w, h = g.h
    let out = Surface(w: w, h: h)
    let shad = RGB(0x8A5C20)
    let cols = w / 32, rows = h / 32
    var shadowPx = 0
    for tr in 0..<rows {
        let y0 = tr * 32
        for tc in 0..<cols {
            let x0 = tc * 32
            for ry in 0..<32 {
                let y = y0 + ry
                for rx in 0..<32 {
                    let x = x0 + rx
                    if g.px[(y * w + x) * 4 + 3] >= 128 { continue }
                    let n1 = (ry >= 1) && g.px[((y - 1) * w + x) * 4 + 3] >= 128
                    let n2 = (ry >= 2) && g.px[((y - 2) * w + x) * 4 + 3] >= 128
                    let side = (rx >= 1 && g.px[(y * w + (x - 1)) * 4 + 3] >= 128)
                            || (rx < 31 && g.px[(y * w + (x + 1)) * 4 + 3] >= 128)
                    if n1 || n2 || side {
                        let a: UInt8 = n1 ? 92 : 52
                        out.setPx(x, y, shad, a)
                        shadowPx += 1
                    }
                }
            }
        }
    }
    out.savePNG(dstPath)
    print("Built \(URL(fileURLWithPath: dstPath).lastPathComponent): \(w)x\(h), shadowPx=\(shadowPx)")
}

func buildHarmonizedWaterRocks() {
    let rocksSrcDir = "/Users/minhdak/RenderMap/map-he-thong-gameplay/RenderMap/ForgeOfTheFae_Complete_Handoff/03_Textures_Approved_ValleyV2_GraniteGrey/04_Rocks_And_Cliffs"
    let rocksDstDir = "/Users/minhdak/RenderMap/ArtSource/Approved_V1_SunlitEarth_WB_Water/04_Rocks_And_Cliffs"
    try? FileManager.default.createDirectory(atPath: rocksDstDir, withIntermediateDirectories: true)

    let ids = ["03", "04", "05", "11"]
    let frames = ["a", "b", "c", "d"]
    var count = 0
    for id in ids {
        for (fIdx, fr) in frames.enumerated() {
            let fn = "wildernessRockWater\(id)\(fr).png"
            guard let s = Surface.load("\(rocksSrcDir)/\(fn)") else { continue }
            let w = s.w, h = s.h
            var isSolid = [Bool](repeating: false, count: w * h)
            for y in 0..<h {
                for x in 0..<w {
                    let i = y * w + x; let o = i * 4
                    if s.px[o+3] >= 128 {
                        isSolid[i] = true
                        let r = Int(s.px[o]), g = Int(s.px[o+1]), b = Int(s.px[o+2])
                        // Harmonize dark navy reflection pixels at water base to cool W-B teal
                        if b > r + 18 && b > g + 6 {
                            let lum = (Double(r) * 0.299 + Double(g) * 0.587 + Double(b) * 0.114) / 255.0
                            let c = wbReflDark.lerp(wbReflMid, max(0, min(1, (lum - 0.16) / 0.28)))
                            s.px[o] = c.r; s.px[o+1] = c.g; s.px[o+2] = c.b
                        }
                    }
                }
            }
            // Add crisp W-B white foam + aqua fringe hugging the submerged waterline base of the boulder!
            var minSolidY = h, maxSolidY = 0
            for y in 0..<h {
                for x in 0..<w where isSolid[y * w + x] {
                    if y < minSolidY { minSolidY = y }
                    if y > maxSolidY { maxSolidY = y }
                }
            }
            let waterLineY = minSolidY + Int(Double(maxSolidY - minSolidY) * 0.48)
            var isSubmerged = [Bool](repeating: false, count: w * h)
            for y in waterLineY..<h {
                for x in 0..<w where isSolid[y * w + x] { isSubmerged[y * w + x] = true }
            }
            let dist = chamferDist(isSubmerged, w: w, h: h, dyScale: 1.25)
            for y in 0..<h {
                for x in 0..<w {
                    let i = y * w + x
                    if isSolid[i] { continue }
                    let dRaw = Double(dist[i])
                    if dRaw > 5.0 { continue }
                    let fw = (pNoise(Double(x) * 0.25, Double(y) * 0.25, 32, 32, 719 + fIdx * 13) - 0.5) * 1.4
                    let df = dRaw + fw
                    if df >= 0.8 && df <= 2.4 {
                        s.setPx(x, y, wbFoamWhite, 235)
                    } else if df > 2.4 && df <= 3.8 {
                        s.setPx(x, y, wbFoamAqua, 175)
                    }
                }
            }
            s.savePNG("\(rocksDstDir)/\(fn)")
            count += 1
        }
    }
    print("Built \(count) harmonized W-B animated WaterRock sprites in \(rocksDstDir)")
}

// =============================================================================
// MAIN
// =============================================================================
let fm = FileManager.default
try? fm.createDirectory(atPath: dstRoot, withIntermediateDirectories: true)

remapDirtSheet(srcPath: "\(srcRoot)/wildernessTilesCliffs.png",      dstPath: "\(dstRoot)/wildernessTilesCliffs.png")
remapDirtSheet(srcPath: "\(srcRoot)/wildernessTilesCliffsGrass.png", dstPath: "\(dstRoot)/wildernessTilesCliffsGrass.png")
remapWaterSheet(srcPath: "\(srcRoot)/wildernessTilesCliffsWater.png", dstPath: "\(dstRoot)/wildernessTilesCliffsWater.png")
buildWaterNoDirtCutout(origSrcPath: "\(srcRoot)/wildernessTilesCliffsWater.png",
                       remappedWaterPath: "\(dstRoot)/wildernessTilesCliffsWater.png",
                       dstPath: "\(dstRoot)/wildernessTilesCliffsWater_NoDirt.png")
buildGrassCoveredVariant(srcAlreadyRemappedPath: "\(dstRoot)/wildernessTilesCliffsWater.png",
                         origGrassSheetPath: "\(srcRoot)/wildernessTilesGrass.png",
                         dstPath: "\(dstRoot)/wildernessTilesCliffsWaterGrass.png",
                         isWater4Frame: true)
buildGrassCoveredVariant(srcAlreadyRemappedPath: "\(dstRoot)/wildernessTilesCliffs.png",
                         origGrassSheetPath: "\(srcRoot)/wildernessTilesGrass.png",
                         dstPath: "\(dstRoot)/wildernessTilesCliffsGrass_ValleyLip.png",
                         isWater4Frame: false)
buildGrassEdgeShadowSheet(origGrassPath: "\(srcRoot)/wildernessTilesGrass.png",
                          dstPath: "\(dstRoot)/wildernessTilesGrass_EdgeShadow.png")
buildValleyDetailSheet(dstPath: "\(dstRoot)/valleyEarthDetails_Transparent.png")
buildHarmonizedWaterRocks()

// Copy USER'S ORIGINAL Grass, Tufts, Flowers, Bridge sheets 100% UNTOUCHED!
let keepUntouched = [
    "wildernessTilesGrass.png",
    "wildernessTilesGrass_Tufts01A.png",
    "wildernessTilesFlowers.png",
    "wildernessTilesBridge.png"
]
for f in keepUntouched {
    let sp = "\(srcRoot)/\(f)", dp = "\(dstRoot)/\(f)"
    try? fm.removeItem(atPath: dp)
    try? fm.copyItem(atPath: sp, toPath: dp)
    print("Copied original untouched: \(f)")
}
print("DONE! Pack ready at \(dstRoot)")
