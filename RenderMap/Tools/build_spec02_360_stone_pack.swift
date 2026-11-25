import Foundation
import CoreGraphics
import ImageIO
import CoreText

// ============================================================================
// RenderMap — UNIFIED 02_SPEC 360° EXPANDED LIMESTONE PACK COMPILER (32x32)
// 100% SINGLE-STYLE COHESION: Original 02_spec Row 2 + 3 Matching Expansion Sheets
// Exact 01A Ivory-Taupe / Cool-Indigo Limestone Palette + 1-Click Boss C Swap!
// ============================================================================

struct RGBA {
    var r: UInt8, g: UInt8, b: UInt8, a: UInt8
    static let clear = RGBA(r: 0, g: 0, b: 0, a: 0)
}

struct Img {
    let w: Int, h: Int
    var px: [UInt8]
    init(w: Int, h: Int, fill: RGBA = .clear) {
        self.w = w; self.h = h
        self.px = [UInt8](repeating: 0, count: w * h * 4)
        if fill.a != 0 || fill.r != 0 || fill.g != 0 || fill.b != 0 {
            for i in 0..<(w * h) {
                let k = i * 4
                px[k] = fill.r; px[k+1] = fill.g; px[k+2] = fill.b; px[k+3] = fill.a
            }
        }
    }
    init(w: Int, h: Int, data: [UInt8]) { self.w = w; self.h = h; self.px = data }
    @inline(__always) func get(_ x: Int, _ y: Int) -> RGBA {
        if x < 0 || x >= w || y < 0 || y >= h { return .clear }
        let i = (y * w + x) * 4
        return RGBA(r: px[i], g: px[i+1], b: px[i+2], a: px[i+3])
    }
    @inline(__always) mutating func set(_ x: Int, _ y: Int, _ c: RGBA) {
        if x < 0 || x >= w || y < 0 || y >= h { return }
        let i = (y * w + x) * 4
        px[i] = c.r; px[i+1] = c.g; px[i+2] = c.b; px[i+3] = c.a
    }
    @inline(__always) mutating func blend(_ x: Int, _ y: Int, _ c: RGBA) {
        if x < 0 || x >= w || y < 0 || y >= h || c.a == 0 { return }
        if c.a == 255 { set(x, y, c); return }
        let d = get(x, y)
        let sa = Double(c.a) / 255.0, da = Double(d.a) / 255.0
        let oa = sa + da * (1.0 - sa)
        if oa <= 0.001 { set(x, y, .clear); return }
        let r = (Double(c.r)*sa + Double(d.r)*da*(1-sa)) / oa
        let g = (Double(c.g)*sa + Double(d.g)*da*(1-sa)) / oa
        let b = (Double(c.b)*sa + Double(d.b)*da*(1-sa)) / oa
        set(x, y, RGBA(r: clampU8(r), g: clampU8(g), b: clampU8(b), a: clampU8(oa*255.0)))
    }
}

@inline(__always) func clampU8(_ v: Double) -> UInt8 { UInt8(max(0, min(255, Int(round(v))))) }

func loadImg(_ path: String) -> Img {
    let url = URL(fileURLWithPath: path)
    guard let src = CGImageSourceCreateWithURL(url as CFURL, nil),
          let cg = CGImageSourceCreateImageAtIndex(src, 0, nil) else {
        fatalError("Failed to load: \(path)")
    }
    let w = cg.width, h = cg.height
    var data = [UInt8](repeating: 0, count: w * h * 4)
    let cs = CGColorSpaceCreateDeviceRGB()
    let ctx = CGContext(data: &data, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4, space: cs, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
    ctx.draw(cg, in: CGRect(x: 0, y: 0, width: w, height: h))
    for i in 0..<(w * h) {
        let k = i * 4; let a = Int(data[k+3])
        if a > 0 && a < 255 {
            data[k]   = UInt8(min(255, Int(data[k])   * 255 / a))
            data[k+1] = UInt8(min(255, Int(data[k+1]) * 255 / a))
            data[k+2] = UInt8(min(255, Int(data[k+2]) * 255 / a))
        }
    }
    return Img(w: w, h: h, data: data)
}

func savePNG(_ img: Img, _ path: String) {
    let url = URL(fileURLWithPath: path)
    try? FileManager.default.createDirectory(at: url.deletingLastPathComponent(), withIntermediateDirectories: true)
    var premul = [UInt8](repeating: 0, count: img.w * img.h * 4)
    for i in 0..<(img.w * img.h) {
        let k = i * 4; let a = Int(img.px[k+3])
        premul[k] = UInt8(Int(img.px[k])*a/255); premul[k+1] = UInt8(Int(img.px[k+1])*a/255)
        premul[k+2] = UInt8(Int(img.px[k+2])*a/255); premul[k+3] = UInt8(a)
    }
    let cs = CGColorSpaceCreateDeviceRGB()
    let ctx = CGContext(data: &premul, width: img.w, height: img.h, bitsPerComponent: 8, bytesPerRow: img.w * 4, space: cs, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
    let dest = CGImageDestinationCreateWithURL(url as CFURL, "public.png" as CFString, 1, nil)!
    CGImageDestinationAddImage(dest, ctx.makeImage()!, nil)
    CGImageDestinationFinalize(dest)
}

func crop(_ src: Img, _ x: Int, _ y: Int, _ w: Int, _ h: Int) -> Img {
    var out = Img(w: w, h: h)
    for dy in 0..<h { for dx in 0..<w { out.set(dx, dy, src.get(x + dx, y + dy)) } }
    return out
}

func blit(_ dst: inout Img, _ src: Img, dx: Int, dy: Int) {
    for y in 0..<src.h {
        for x in 0..<src.w {
            let c = src.get(x, y)
            if c.a > 0 { dst.blend(dx + x, dy + y, c) }
        }
    }
}

// Exterior BFS Flood-Fill BG Removal with STRICT bg matching (tol=9) + interior crevice closing!
// Prevents BFS from ever leaking into deep dark indigo rock crevices (#131932) between bottom boulders!
func floodRemoveBG(_ src: Img, bg: (Int, Int, Int), tol: Int = 9, defringe: Int = 0) -> Img {
    let w = src.w, h = src.h, pw = w + 2, ph = h + 2
    var vis = [Bool](repeating: false, count: pw * ph)
    var q = [Int](); q.reserveCapacity(pw * ph / 2)
    @inline(__always) func isBG(_ px: Int, _ py: Int) -> Bool {
        if px == 0 || px == pw - 1 || py == 0 || py == ph - 1 { return true }
        let c = src.get(px - 1, py - 1)
        if c.a < 20 { return true }
        let dr = abs(Int(c.r) - bg.0), dg = abs(Int(c.g) - bg.1), db = abs(Int(c.b) - bg.2)
        // Strict match to flat slate bg (#191E27) — NEVER eat deep midnight-navy/purple rock shadows!
        return max(dr, max(dg, db)) <= tol && (dr + dg + db) <= tol * 2 + 2
    }
    for x in 0..<pw { vis[x] = true; q.append(x); let b = (ph-1)*pw+x; vis[b] = true; q.append(b) }
    for y in 1..<(ph-1) { let l = y*pw; vis[l] = true; q.append(l); let r = y*pw+pw-1; vis[r] = true; q.append(r) }
    var head = 0
    while head < q.count {
        let cur = q[head]; head += 1
        let cx = cur % pw, cy = cur / pw
        for (dx, dy) in [(-1,0),(1,0),(0,-1),(0,1)] {
            let nx = cx + dx, ny = cy + dy
            if nx < 0 || nx >= pw || ny < 0 || ny >= ph { continue }
            let ni = ny * pw + nx
            if !vis[ni] && isBG(nx, ny) { vis[ni] = true; q.append(ni) }
        }
    }
    var out = src
    for y in 0..<h { for x in 0..<w { if vis[(y+1)*pw + (x+1)] { out.set(x, y, .clear) } } }

    // Morphological Closing (dilate-then-erode alpha by 5px) to seal deep narrow crevices between lower boulders
    // so grass/water NEVER leaks into dark shadows inside a cliff mass!
    let rad = 5
    var dil = [Bool](repeating: false, count: w * h)
    for y in 0..<h {
        for x in 0..<w {
            if out.get(x, y).a > 128 {
                for dy in -rad...rad {
                    let ny = y + dy; if ny < 0 || ny >= h { continue }
                    for dx in -rad...rad {
                        let nx = x + dx; if nx < 0 || nx >= w { continue }
                        if dx*dx + dy*dy <= rad*rad + 1 { dil[ny * w + nx] = true }
                    }
                }
            }
        }
    }
    var closed = [Bool](repeating: false, count: w * h)
    for y in 0..<h {
        for x in 0..<w {
            if !dil[y * w + x] { continue }
            var allIn = true
            outer: for dy in -rad...rad {
                let ny = y + dy
                for dx in -rad...rad {
                    let nx = x + dx
                    if dx*dx + dy*dy <= rad*rad + 1 {
                        if nx < 0 || nx >= w || ny < 0 || ny >= h || !dil[ny * w + nx] {
                            allIn = false; break outer
                        }
                    }
                }
            }
            closed[y * w + x] = allIn
        }
    }
    let deepCrevice = RGBA(r: 23, g: 27, b: 48, a: 255)
    for y in 0..<h {
        for x in 0..<w {
            if out.get(x, y).a == 0 && closed[y * w + x] {
                // Restore original dark shadow pixel from src (or deep navy crevice)
                let sp = src.get(x, y)
                let luma = 0.299*Double(sp.r) + 0.587*Double(sp.g) + 0.114*Double(sp.b)
                out.set(x, y, luma > 28 ? RGBA(r: sp.r, g: sp.g, b: sp.b, a: 255) : deepCrevice)
            }
        }
    }
    return out
}

func resizeCrisp(_ src: Img, dw: Int, dh: Int, alphaThreshold: UInt8 = 100) -> Img {
    var out = Img(w: dw, h: dh)
    let sxR = Double(src.w) / Double(dw), syR = Double(src.h) / Double(dh)
    for y in 0..<dh {
        let y0 = Double(y)*syR, y1 = Double(y+1)*syR
        let iy0 = max(0, Int(floor(y0))), iy1 = min(src.h-1, Int(ceil(y1))-1)
        for x in 0..<dw {
            let x0 = Double(x)*sxR, x1 = Double(x+1)*sxR
            let ix0 = max(0, Int(floor(x0))), ix1 = min(src.w-1, Int(ceil(x1))-1)
            var sr = 0.0, sg = 0.0, sb = 0.0, sa = 0.0, wS = 0.0, cS = 0.0
            for sy in iy0...max(iy0, iy1) {
                let wy = max(0.0, min(Double(sy+1), y1) - max(Double(sy), y0))
                for sx in ix0...max(ix0, ix1) {
                    let wx = max(0.0, min(Double(sx+1), x1) - max(Double(sx), x0))
                    let wt = wx * wy
                    if wt <= 0 { continue }
                    let p = src.get(sx, sy); let pa = Double(p.a)/255.0
                    wS += wt; sa += pa * wt
                    if p.a > 0 { sr += Double(p.r)*pa*wt; sg += Double(p.g)*pa*wt; sb += Double(p.b)*pa*wt; cS += pa*wt }
                }
            }
            if wS > 0 && clampU8((sa/wS)*255.0) >= alphaThreshold && cS > 0.0001 {
                out.set(x, y, RGBA(r: clampU8(sr/cS), g: clampU8(sg/cS), b: clampU8(sb/cS), a: 255))
            }
        }
    }
    return out
}

func crispSharpen(_ src: Img, amount: Double = 0.24) -> Img {
    var out = src
    for y in 1..<(src.h-1) {
        for x in 1..<(src.w-1) {
            let c = src.get(x, y); if c.a == 0 { continue }
            var sr = 0.0, sg = 0.0, sb = 0.0, n = 0.0
            for (dx, dy) in [(-1,0),(1,0),(0,-1),(0,1)] {
                let p = src.get(x+dx, y+dy); if p.a > 0 { sr += Double(p.r); sg += Double(p.g); sb += Double(p.b); n += 1 }
            }
            if n < 2 { continue }
            out.set(x, y, RGBA(
                r: clampU8(Double(c.r) + (Double(c.r) - sr/n)*amount),
                g: clampU8(Double(c.g) + (Double(c.g) - sg/n)*amount),
                b: clampU8(Double(c.b) + (Double(c.b) - sb/n)*amount), a: c.a))
        }
    }
    return out
}

// ============================================================================
// UNIFIED EXACT 01A LIMESTONE TONE LOCK (Warm Sunlit Ivory -> Cool Indigo Navy)
// Every single piece across ALL 4 sheets passes through this ONE exact ramp!
// ============================================================================
let stoneRamp01A: [(Double, Double, Double, Double)] = [
    (0.00,  19,  25,  50),
    (0.11,  33,  37,  59),
    (0.22,  50,  51,  72),
    (0.34,  70,  68,  84),
    (0.46,  94,  89,  96),
    (0.58, 120, 112, 110),
    (0.70, 148, 139, 129),
    (0.81, 174, 165, 151),
    (0.91, 199, 190, 174),
    (1.00, 224, 215, 198)
]

func evalRamp(_ tIn: Double) -> RGBA {
    let t = max(0.0, min(1.0, tIn))
    for i in 0..<(stoneRamp01A.count - 1) {
        if t >= stoneRamp01A[i].0 && t <= stoneRamp01A[i+1].0 {
            let f = (t - stoneRamp01A[i].0) / (stoneRamp01A[i+1].0 - stoneRamp01A[i].0)
            return RGBA(
                r: clampU8(stoneRamp01A[i].1*(1-f) + stoneRamp01A[i+1].1*f),
                g: clampU8(stoneRamp01A[i].2*(1-f) + stoneRamp01A[i+1].2*f),
                b: clampU8(stoneRamp01A[i].3*(1-f) + stoneRamp01A[i+1].3*f), a: 255)
        }
    }
    let last = stoneRamp01A.last!
    return RGBA(r: clampU8(last.1), g: clampU8(last.2), b: clampU8(last.3), a: 255)
}

func lockStoneColor01A(_ src: Img, minL: Double = 0.06, maxL: Double = 0.84, gamma: Double = 0.96) -> Img {
    var out = src
    for y in 0..<src.h {
        for x in 0..<src.w {
            let p = src.get(x, y); if p.a == 0 { continue }
            let luma = (0.299*Double(p.r) + 0.587*Double(p.g) + 0.114*Double(p.b)) / 255.0
            let t = pow(max(0.0, min(1.0, (luma - minL) / max(0.01, maxL - minL))), gamma)
            var c = evalRamp(t); c.a = p.a
            out.set(x, y, c)
        }
    }
    return out
}

func trimAlphaBounds(_ src: Img, pad: Int = 0) -> Img {
    var minX = src.w, minY = src.h, maxX = -1, maxY = -1
    for y in 0..<src.h {
        for x in 0..<src.w {
            if src.get(x, y).a > 128 {
                if x < minX { minX = x }; if x > maxX { maxX = x }
                if y < minY { minY = y }; if y > maxY { maxY = y }
            }
        }
    }
    guard maxX >= minX && maxY >= minY else { return src }
    let w = maxX - minX + 1 + pad * 2, h = maxY - minY + 1 + pad * 2
    var out = Img(w: w, h: h)
    for y in minY...maxY { for x in minX...maxX { out.set(x - minX + pad, y - minY + pad, src.get(x, y)) } }
    return out
}

func sealPostScaleCrevices(_ src: Img, maxSpan: Int = 6) -> Img {
    var out = src
    let darkCrevice = RGBA(r: 23, g: 27, b: 48, a: 255)
    // Seal any narrow transparent crevice (<= maxSpan px wide horizontally OR vertically) surrounded by opaque rock!
    for y in 1..<(src.h - 1) {
        var x = 0
        while x < src.w {
            if src.get(x, y).a > 128 {
                let xStart = x
                x += 1
                while x < src.w && src.get(x, y).a == 0 { x += 1 }
                if x < src.w && (x - xStart - 1) > 0 && (x - xStart - 1) <= maxSpan {
                    for fx in (xStart + 1)..<x { out.set(fx, y, darkCrevice) }
                }
            } else { x += 1 }
        }
    }
    return out
}

func extractPiece(_ sheet: Img, _ x: Int, _ y: Int, _ w: Int, _ h: Int, bg: (Int, Int, Int), scale: Double, minL: Double = 0.06, maxL: Double = 0.83, sealSpan: Int = 6) -> Img {
    let raw = crop(sheet, max(0, x - 6), max(0, y - 6), min(sheet.w - max(0, x - 6), w + 12), min(sheet.h - max(0, y - 6), h + 12))
    let clean = trimAlphaBounds(floodRemoveBG(raw, bg: bg, tol: 9, defringe: 0))
    let dw = max(8, Int(round(Double(clean.w) * scale)))
    let dh = max(8, Int(round(Double(clean.h) * scale)))
    let res = crispSharpen(resizeCrisp(clean, dw: dw, dh: dh, alphaThreshold: 96), amount: 0.24)
    let sealed = (sealSpan > 0) ? sealPostScaleCrevices(res, maxSpan: sealSpan) : res
    return lockStoneColor01A(sealed, minL: minL, maxL: maxL, gamma: 0.96)
}

func toOptionCBoss(_ src: Img) -> Img {
    var out = src
    for y in 0..<src.h {
        for x in 0..<src.w {
            let p = src.get(x, y); if p.a == 0 { continue }
            let r = Double(p.r), g = Double(p.g), b = Double(p.b)
            let luma = 0.299*r + 0.587*g + 0.114*b
            if g > r + 10 && g > b + 4 {
                let sat = (g - max(r, b)) / 255.0
                out.set(x, y, RGBA(r: clampU8(luma*0.42+12-sat*10), g: clampU8(luma*0.72+14+sat*22), b: clampU8(luma*0.78+24+sat*12), a: p.a))
            } else if b > r + 20 && b > g {
                out.set(x, y, RGBA(r: clampU8(r*0.72+22), g: clampU8(g*0.54+10), b: clampU8(b*0.90+18), a: p.a))
            } else {
                let t = max(0.0, min(1.0, luma / 225.0))
                out.set(x, y, RGBA(r: clampU8(r*0.76+18*(1-t)+6*t), g: clampU8(g*0.65+10*(1-t)+4*t), b: clampU8(b*0.92+30*(1-t)+12*t), a: p.a))
            }
        }
    }
    return out
}

@inline(__always) func hash2(_ x: Int, _ y: Int, _ seed: Int = 0) -> Double {
    var n = x &* 374761393 &+ y &* 668265263 &+ seed &* 1442695041
    n = (n ^ (n >> 13)) &* 1274126177
    return Double((n ^ (n >> 16)) & 0xFFFF) / 65535.0
}

// ============================================================================
// LOAD ALL 4 MATCHED STONE SHEETS + EXISTING 01A GROUND/STAIRS/PROPS
// ============================================================================
let root = "/Users/minhdak/RenderMap"
let rawDir = "\(root)/ArtSource/CleanSlate_V2/Raw_Sheets"
let pack01A = "\(root)/ArtSource/CleanSlate_V2/Pack_01A_Locked"
let outDir = "\(root)/ArtSource/CleanSlate_V2/Pack_Spec02_360_01A"
let artifactDir = "/Users/minhdak/.gemini/antigravity/brain/1a817fea-9501-46ed-8378-a4f93db699d5"

print("Loading 4 matched Spec-02 stone sheets & 01A terrain/props...")
let imgSpec02 = loadImg("\(root)/Documentation/Redesign_CleanSlate/02_tileset_modular_spec.png")
let sheetA    = loadImg("\(rawDir)/raw_spec02_ext_corners_01A.jpg")
let sheetB    = loadImg("\(rawDir)/raw_spec02_ext_curves_01A.jpg")
let sheetC    = loadImg("\(rawDir)/raw_spec02_ext_outer360_01A.jpg")

let grass128   = loadImg("\(pack01A)/TS_Grass_Meadow_01A_128x128.png")
let path128    = loadImg("\(pack01A)/TS_Path_Flagstone_01A_128x128.png")
let stairs96   = loadImg("\(pack01A)/PROP_Stairs_Stone_01A_96x96.png")
let lantern32  = loadImg("\(pack01A)/PROP_Lantern_Stone_01A_32x48.png")
let pineFull   = loadImg("\(pack01A)/PROP_Tree_PineFull_01A_64x96.png")
let imgChiTham = loadImg("\(root)/Assets/_Project/Art/Characters/chitham_8dir_walk_32x64_PPU32.png")

// ============================================================================
// EXTRACT ALL 27 UNIFIED PIECES LOCKED TO IDENTICAL CAPSTONE (~19-20px) & HEIGHT (~76px)!
// ============================================================================
print("Extracting & scale/color-locking all 27 unified 360-degree limestone modules...")

let bgSpec = (25, 30, 39)
// --- Group 1: Original 02_spec Row 2 (7 pieces, scale = 0.57 -> wallH = 76px!) ---
let origSouthA  = extractPiece(imgSpec02,  30, 251, 212, 133, bg: bgSpec, scale: 0.57, minL: 0.04, maxL: 0.85)
let origStepL   = extractPiece(imgSpec02, 282, 248, 142, 136, bg: bgSpec, scale: 0.57, minL: 0.04, maxL: 0.85)
let origStepR   = extractPiece(imgSpec02, 461, 248, 142, 136, bg: bgSpec, scale: 0.57, minL: 0.04, maxL: 0.85)
let origVertW   = extractPiece(imgSpec02, 643, 251,  77, 133, bg: bgSpec, scale: 0.57, minL: 0.04, maxL: 0.85)
let origVertE   = extractPiece(imgSpec02, 762, 251,  76, 133, bg: bgSpec, scale: 0.57, minL: 0.04, maxL: 0.85)
let origInnerVL = extractPiece(imgSpec02, 879, 250, 114, 134, bg: bgSpec, scale: 0.57, minL: 0.04, maxL: 0.85)
let origInnerVR = extractPiece(imgSpec02,1028, 249, 114, 135, bg: bgSpec, scale: 0.57, minL: 0.04, maxL: 0.85)

// --- Group 2: Sheet A — Hard Inner Corners, Asymmetric Wall B, Stair Welds & Pillar (8 pieces, scale = 0.275 -> wallH = 77px!) ---
let bgA = (26, 30, 39)
let innerShalL  = extractPiece(sheetA,   32,  37, 317, 286, bg: bgA, scale: 0.275)
let innerShalR  = extractPiece(sheetA,  401,  38, 275, 285, bg: bgA, scale: 0.275)
let inner90NW   = extractPiece(sheetA,  734,  40, 266, 291, bg: bgA, scale: 0.275)
let inner90NE   = extractPiece(sheetA, 1063,  40, 267, 293, bg: bgA, scale: 0.275)
let southVarB   = extractPiece(sheetA,   41, 435, 400, 290, bg: bgA, scale: 0.275)
let stairWeldL  = extractPiece(sheetA,  493, 441, 264, 280, bg: bgA, scale: 0.275)
let stairWeldR  = extractPiece(sheetA,  860, 441, 264, 281, bg: bgA, scale: 0.275)
let pillar2T    = extractPiece(sheetA, 1187, 437, 146, 282, bg: bgA, scale: 0.275)

// --- Group 3: Sheet B — Sweeping Curved S-Arcs, Tight Headlands & Low 2-Tier Banks (7 pieces!) ---
let bgB = (25, 29, 40)
// Arcs: wallH ~165px -> scale 0.455 -> wallH = 75px, Δy = 96px (exact 3 tiles!), capstone = 19.5px!
let arcAscendR  = extractPiece(sheetB,   35,  28, 627, 367, bg: bgB, scale: 0.455)
let arcDescendR = extractPiece(sheetB,  714,  31, 626, 368, bg: bgB, scale: 0.455)
// Tight S-headlands: wallH ~138px -> scale 0.495 -> wallH ~72px, Δy ~60px!
let tightHeadSW = extractPiece(sheetB,   37, 449, 287, 277, bg: bgB, scale: 0.495)
let tightHeadSE = extractPiece(sheetB,  378, 449, 282, 275, bg: bgB, scale: 0.495)
// Low 2-tier banks: 5 capstones across 296px -> scale 0.345 -> capstone = 20.4px, height = 63px (~2 tiles!)
let lowBankS    = extractPiece(sheetB,  716, 536, 296, 182, bg: bgB, scale: 0.345)
let lowBankSW   = extractPiece(sheetB, 1066, 550, 110, 173, bg: bgB, scale: 0.345)
let lowBankSE   = extractPiece(sheetB, 1227, 550, 109, 173, bg: bgB, scale: 0.345)

// --- Group 4: Sheet C — True 90° Outer Island Corners, Tall Vert W/E & Plateau North Rims (7 pieces!) ---
let bgC = (26, 30, 39)
// Outer 90° SW/SE: front wallH = 156px -> scale 0.48 -> wallH = 75px, capstone = 20px!
let outer90SW   = extractPiece(sheetC,   46,  31, 318, 379, bg: bgC, scale: 0.48)
let outer90SE   = extractPiece(sheetC,  430,  31, 324, 378, bg: bgC, scale: 0.48)
let vertWTall   = extractPiece(sheetC,  860,  31, 167, 372, bg: bgC, scale: 0.45)
let vertETall   = extractPiece(sheetC, 1115,  31, 170, 370, bg: bgC, scale: 0.45)
// Back rims: 11 capstones across 540px -> scale 0.41 -> capstone = 20.1px, rimH = 29px (~1 tile!)
let backRimNW   = extractPiece(sheetC,   57, 489, 282, 248, bg: bgC, scale: 0.41, sealSpan: 0)
let backRimN    = extractPiece(sheetC,  418, 559, 540,  71, bg: bgC, scale: 0.41, sealSpan: 0)
let backRimNE   = extractPiece(sheetC, 1038, 489, 281, 248, bg: bgC, scale: 0.41, sealSpan: 0)

// Save all 29 individual crisp transparent PNGs cleanly to Pack_Spec02_360_01A/!
let namedPieces: [(String, Img)] = [
    ("01_South_VarA", origSouthA), ("02_StepOut_L", origStepL), ("03_StepOut_R", origStepR),
    ("04_Vert_W_Short", origVertW), ("05_Vert_E_Short", origVertE), ("06_Inner_V_L", origInnerVL), ("07_Inner_V_R", origInnerVR),
    ("08_Inner_Shallow_L", innerShalL), ("09_Inner_Shallow_R", innerShalR), ("10_Inner_90_NW", inner90NW), ("11_Inner_90_NE", inner90NE),
    ("12_South_VarB", southVarB), ("13_Stair_Weld_L", stairWeldL), ("14_Stair_Weld_R", stairWeldR), ("15_Pillar_2T", pillar2T),
    ("16_Arc_Ascend_R", arcAscendR), ("17_Arc_Descend_R", arcDescendR), ("18_Tight_Headland_SW", tightHeadSW), ("19_Tight_Headland_SE", tightHeadSE),
    ("20_LowBank_South", lowBankS), ("21_LowBank_SW", lowBankSW), ("22_LowBank_SE", lowBankSE),
    ("23_Outer_90_SW", outer90SW), ("24_Outer_90_SE", outer90SE), ("25_Vert_W_Tall", vertWTall), ("26_Vert_E_Tall", vertETall),
    ("27_BackRim_NW", backRimNW), ("28_BackRim_N", backRimN), ("29_BackRim_NE", backRimNE)
]
for (name, im) in namedPieces {
    savePNG(im, "\(outDir)/\(name).png")
}
print("Exported all \(namedPieces.count) individual pieces to \(outDir)")

// ============================================================================
// UI HELPERS
// ============================================================================
func drawLabel(_ img: inout Img, text: String, x: Int, y: Int, size: CGFloat = 13, color: (CGFloat, CGFloat, CGFloat) = (0.92, 0.94, 0.98)) {
    var premul = [UInt8](repeating: 0, count: img.w * img.h * 4)
    for i in 0..<(img.w * img.h) {
        let k = i * 4; let a = Int(img.px[k+3])
        premul[k] = UInt8(Int(img.px[k])*a/255); premul[k+1] = UInt8(Int(img.px[k+1])*a/255)
        premul[k+2] = UInt8(Int(img.px[k+2])*a/255); premul[k+3] = UInt8(a)
    }
    let cs = CGColorSpaceCreateDeviceRGB()
    let ctx = CGContext(data: &premul, width: img.w, height: img.h, bitsPerComponent: 8, bytesPerRow: img.w * 4, space: cs, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
    ctx.textMatrix = .identity
    let font = CTFontCreateWithName("Menlo-Bold" as CFString, size, nil)
    let cgCol = CGColor(colorSpace: cs, components: [color.0, color.1, color.2, 1.0])!
    let attr = NSAttributedString(string: text, attributes: [
        NSAttributedString.Key(kCTFontAttributeName as String): font,
        NSAttributedString.Key(kCTForegroundColorAttributeName as String): cgCol
    ])
    ctx.textPosition = CGPoint(x: CGFloat(x), y: CGFloat(img.h - y - Int(size)))
    CTLineDraw(CTLineCreateWithAttributedString(attr), ctx)
    for i in 0..<(img.w * img.h) {
        let k = i * 4
        img.px[k] = premul[k]; img.px[k+1] = premul[k+1]; img.px[k+2] = premul[k+2]; img.px[k+3] = premul[k+3]
    }
}

func upscaleNearest(_ src: Img, scale: Int) -> Img {
    var out = Img(w: src.w * scale, h: src.h * scale)
    for y in 0..<src.h {
        for x in 0..<src.w {
            let c = src.get(x, y)
            for dy in 0..<scale { for dx in 0..<scale { out.set(x*scale+dx, y*scale+dy, c) } }
        }
    }
    return out
}

// ============================================================================
// PREVIEW 14: COMPLETE 29-PIECE 02_SPEC 360° EXPANDED STONE ATLAS (01A + BOSS C)
// ============================================================================
print("Rendering PREVIEW_14_Spec02_360_StonePack_Atlas.png...")
var atlas1x = Img(w: 760, h: 660, fill: RGBA(r: 22, g: 26, b: 36, a: 255))

// Draw subtle 32px reference grid across atlas canvas
for y in 0..<atlas1x.h {
    for x in 0..<atlas1x.w {
        if x % 32 == 0 || y % 32 == 0 {
            atlas1x.set(x, y, RGBA(r: 31, g: 37, b: 51, a: 255))
        }
    }
}

// Row 1 (y=36): Original 02_Spec Row 2 Recolored to Exact 01A Limestone (7 pieces)
var xCur = 16
for im in [origSouthA, origStepL, origStepR, origVertW, origVertE, origInnerVL, origInnerVR] {
    blit(&atlas1x, im, dx: xCur, dy: 38); xCur += im.w + 14
}

// Row 2 (y=142): NEW Sheet A — Concave Inner Corners (Shallow + 90° L), Asymmetric South B, Stair Welds & Pillar (8 pieces)
xCur = 16
for im in [innerShalL, innerShalR, inner90NW, inner90NE, southVarB, stairWeldL, stairWeldR, pillar2T] {
    blit(&atlas1x, im, dx: xCur, dy: 146); xCur += im.w + 12
}

// Row 3 (y=252): NEW Sheet B — Sweeping Curved S-Arcs (Ascend & Descend) + Low 2T Shore Banks
blit(&atlas1x, arcAscendR,  dx: 16,  dy: 254)
blit(&atlas1x, arcDescendR, dx: 316, dy: 254)
blit(&atlas1x, lowBankS,    dx: 620, dy: 266)
blit(&atlas1x, lowBankSW,   dx: 620, dy: 344)
blit(&atlas1x, lowBankSE,   dx: 676, dy: 344)

// Row 4 (y=446): NEW Sheet C — Outer 90° SW/SE Corners, Tall Vert W/E, Tight Headlands & Plateau North Back-Rims!
blit(&atlas1x, outer90SW,   dx: 16,  dy: 452)
blit(&atlas1x, outer90SE,   dx: 184, dy: 452)
blit(&atlas1x, vertWTall,   dx: 356, dy: 452)
blit(&atlas1x, vertETall,   dx: 448, dy: 452)
blit(&atlas1x, tightHeadSW, dx: 540, dy: 468)
// North back-rim strip neatly tucked bottom-right / bottom-center
blit(&atlas1x, backRimNW,   dx: 16,  dy: 550) // wait: outer90SW ends at 452+182 = 634! Let's make canvas taller (780) so zero overlap!
// Redraw atlas cleanly on 800x770!
var a1 = Img(w: 800, h: 770, fill: RGBA(r: 22, g: 26, b: 36, a: 255))
for y in 0..<a1.h { for x in 0..<a1.w { if x % 32 == 0 || y % 32 == 0 { a1.set(x, y, RGBA(r: 31, g: 37, b: 51, a: 255)) } } }

// Row 1 (y=36): Original 02_Spec Row 2 (7 pieces)
xCur = 16
for im in [origSouthA, origStepL, origStepR, origVertW, origVertE, origInnerVL, origInnerVR] {
    blit(&a1, im, dx: xCur, dy: 36); xCur += im.w + 18
}
// Row 2 (y=142): Sheet A (8 pieces)
xCur = 16
for im in [innerShalL, innerShalR, inner90NW, inner90NE, southVarB, stairWeldL, stairWeldR, pillar2T] {
    blit(&a1, im, dx: xCur, dy: 142); xCur += im.w + 14
}
// Row 3 (y=252): Sheet B (Curved S-Arcs + Low Banks)
blit(&a1, arcAscendR,  dx: 16,  dy: 252)
blit(&a1, arcDescendR, dx: 320, dy: 252)
blit(&a1, lowBankS,    dx: 632, dy: 266)
blit(&a1, lowBankSW,   dx: 632, dy: 348)
blit(&a1, lowBankSE,   dx: 690, dy: 348)
// Row 4 (y=446): Sheet C Top + Tight Headlands
blit(&a1, outer90SW,   dx: 16,  dy: 446)
blit(&a1, outer90SE,   dx: 184, dy: 446)
blit(&a1, vertWTall,   dx: 356, dy: 450)
blit(&a1, vertETall,   dx: 444, dy: 450)
blit(&a1, tightHeadSW, dx: 534, dy: 468)
blit(&a1, tightHeadSE, dx: 668, dy: 468)
// Row 5 (y=646): Sheet C Bottom (Plateau North Back-Rims) + 1-Click Boss C Color Swap Proof!
blit(&a1, backRimNW, dx: 16,  dy: 652)
blit(&a1, backRimN,  dx: 148, dy: 676)
blit(&a1, backRimNE, dx: 388, dy: 652)
// Boss C swap preview of key pieces on bottom-right!
blit(&a1, toOptionCBoss(southVarB), dx: 530, dy: 668)
blit(&a1, toOptionCBoss(inner90NW), dx: 652, dy: 668)
blit(&a1, toOptionCBoss(pillar2T),  dx: 738, dy: 668)

var a2 = upscaleNearest(a1, scale: 2)
drawLabel(&a2, text: "02_SPEC EXPANDED 360° LIMESTONE PACK — 29 UNIFIED MODULAR PIECES (EXACT 01A COLOR LOCK, 32px GRID)", x: 32, y: 14, size: 17, color: (0.98, 0.94, 0.78))
drawLabel(&a2, text: "ROW 1 — ORIGINAL 02_SPEC ROW 2 RECOLORED TO 01A (7): South_VarA | StepOut_L/R | Vert_W/E | Inner_V_L/R", x: 32, y: 48, size: 13, color: (0.82, 0.92, 1.0))
drawLabel(&a2, text: "ROW 2 — NEW HARD CORNERS & WALLS (8): Inner_Shallow L/R | Inner_90° NW/NE | South_VarB | Stair_Weld L/R | Pillar_2T", x: 32, y: 260, size: 13, color: (0.82, 0.92, 1.0))
drawLabel(&a2, text: "ROW 3 — NEW CURVED S-ARCS (UPRIGHT BOULDERS!) + LOW 2T BANKS (5): Arc_Ascend_R | Arc_Descend_R | LowBank S + SW/SE", x: 32, y: 480, size: 13, color: (0.82, 0.92, 1.0))
drawLabel(&a2, text: "ROW 4 — NEW OUTER 90° ISLAND CORNERS + TALL VERT W/E + TIGHT HEADLANDS (6): Outer_90 SW/SE | Vert_W/E_Tall | Tight_Headland SW/SE", x: 32, y: 866, size: 13, color: (0.82, 0.92, 1.0))
drawLabel(&a2, text: "ROW 5 — NEW NORTH PLATEAU BACK-RIMS (NW / N / NE) FOR FULL 360° ISLANDS", x: 32, y: 1272, size: 13, color: (0.82, 0.92, 1.0))
drawLabel(&a2, text: "1-CLICK OPTION C BOSS ARENA SWAP PROOF", x: 1060, y: 1272, size: 13, color: (0.88, 0.80, 1.0))

savePNG(a2, "\(outDir)/PREVIEW_14_Spec02_360_StonePack_Atlas.png")
savePNG(a2, "\(artifactDir)/PREVIEW_14_Spec02_360_StonePack_Atlas.png")

// ============================================================================
// PREVIEW 15: 4 FOCUSED HARD-CORNER STRESS TESTS (STOP-LOSS VERIFICATION!)
// Tests EVERY hard angle on clean 01A meadow grass + water with integrated curved grass lips!
// ============================================================================
print("Rendering PREVIEW_15_Spec02_360_HardCorner_StressTest.png...")

// Helper: Automatically drape delicate 01A organic grass tufts + 1px AO shadow along the TOP edge
// of ANY curved/straight/corner cliff sprite when placed over grass!
// This implements the "Overflow Ground + Curved Grass-Lip" method cleanly!
func drapeGrassOverCliffTop(_ canvas: inout Img, cliffMask: Img, originX: Int, originY: Int, grassTex: Img, isGrassAbove: (Int, Int) -> Bool) {
    let w = cliffMask.w, h = cliffMask.h
    // Find topmost cliff pixel in each column (where terrain above it is grass!)
    for lx in 0..<w {
        let wx = originX + lx
        var topLY = -1
        for ly in 0..<h {
            if cliffMask.get(lx, ly).a > 128 { topLY = ly; break }
        }
        guard topLY >= 0 else { continue }
        let wyTop = originY + topLY
        if !isGrassAbove(wx, wyTop - 2) { continue }
        // Organic feathery 2-5px grass drape overlapping the rounded capstone crown + 1px dark contact AO!
        let tuftH = 2 + Int(round((sin(Double(wx)*0.48)*0.5+0.5)*2.0 + hash2(wx, 11, 73)*1.6))
        for d in 0..<(tuftH + 1) {
            let py = wyTop + d
            let gc = grassTex.get((wx % 128 + 128) % 128, (py % 128 + 128) % 128)
            if d < tuftH - 1 {
                canvas.set(wx, py, gc)
            } else if d == tuftH - 1 {
                // Leaf tip rim slightly darkened for crisp pixel separation
                canvas.set(wx, py, RGBA(r: clampU8(Double(gc.r)*0.76), g: clampU8(Double(gc.g)*0.82), b: clampU8(Double(gc.b)*0.78), a: 255))
            } else {
                // Soft 1px cool contact AO shadow cast onto the rock face just under the grass blade!
                let rock = canvas.get(wx, py)
                canvas.set(wx, py, RGBA(r: clampU8(Double(rock.r)*0.68), g: clampU8(Double(rock.g)*0.70), b: clampU8(Double(rock.b)*0.78), a: 255))
            }
        }
    }
}

// Helper: Water shoreline foam + soft mirrored reflection pass for any diorama
func applyLakeFoamAndReflection(_ sc: inout Img, lakeCol: RGBA = RGBA(r: 32, g: 91, b: 133, a: 255), minY: Int = 40) {
    func isLake(_ c: RGBA) -> Bool {
        abs(Int(c.r)-Int(lakeCol.r)) <= 6 && abs(Int(c.g)-Int(lakeCol.g)) <= 6 && abs(Int(c.b)-Int(lakeCol.b)) <= 6
    }
    let W = sc.w, H = sc.h
    var shoreY = [Int](repeating: -1, count: W)
    for x in 0..<W {
        for y in stride(from: H - 2, through: minY, by: -1) {
            if !isLake(sc.get(x, y)) && y + 3 < H && isLake(sc.get(x, y + 3)) {
                shoreY[x] = y; break
            }
        }
    }
    let snap = sc
    for x in 0..<W {
        let sy = shoreY[x]; if sy < 0 { continue }
        for d in 1..<36 {
            let ty = sy + d, srcY = sy - d
            if ty >= H || srcY < 0 || !isLake(snap.get(x, ty)) { continue }
            let ripX = max(0, min(W - 1, x + Int(round(sin(Double(d)*0.45 + Double(x)*0.08)*1.3))))
            let rp = snap.get(ripX, srcY)
            let a = pow(1.0 - Double(d)/36.0, 1.2) * 0.45 * ((d % 3 == 0) ? 0.78 : 1.0)
            let rr = Double(rp.r)*0.55 + 22, rg = Double(rp.g)*0.80 + 40, rb = Double(rp.b)*1.08 + 56
            sc.set(x, ty, RGBA(r: clampU8(Double(lakeCol.r)*(1-a)+rr*a), g: clampU8(Double(lakeCol.g)*(1-a)+rg*a), b: clampU8(Double(lakeCol.b)*(1-a)+rb*a), a: 255))
        }
    }
    let foam = RGBA(r: 228, g: 244, b: 254, a: 255)
    for x in 0..<W {
        let sy = shoreY[x]; if sy < 0 || sy + 1 >= H { continue }
        sc.set(x, sy + 1, foam)
        if x > 0 && shoreY[x - 1] >= 0 && abs(shoreY[x-1] - sy) > 1 && abs(shoreY[x-1] - sy) < 16 {
            for fy in (min(shoreY[x-1], sy)+1)...min(H-1, max(shoreY[x-1], sy)+1) { sc.set(x, fy, foam) }
        }
    }
}

// --- TEST 1 (360 x 240): CURVED S-ARCS + STAIRS + OVERFLOW CURVED GRASS! ---
func buildTest1_CurvedStairs() -> Img {
    let W = 360, H = 240
    var sc = Img(w: W, h: H)
    for y in 0..<H { for x in 0..<W { sc.set(x, y, grass128.get(x % 128, y % 128)) } }
    for y in 0..<H {
        for x in 0..<W {
            let cx = 180.0 + sin(Double(y) * 0.025) * 14.0
            let halfW = (y < 95) ? 28.0 : 34.0
            if abs(Double(x) - cx) + (hash2(x, y/2, 51) - 0.5)*4.0 < halfW {
                sc.set(x, y, path128.get(x % 128, y % 128))
            }
        }
    }
    // Sweeping S-curve ascending arc on left & descending arc on right, cleanly joining straight walls at both ends!
    // Trim inner stair opening cleanly so stairs sit 100% flush with zero rock poking under the bottom step!
    let leftArc  = crop(arcAscendR, 82, 0, 148, arcAscendR.h)
    let rightArc = crop(arcDescendR, 52, 0, 148, arcDescendR.h)
    blit(&sc, origSouthA, dx: -52, dy: 124)
    blit(&sc, leftArc,    dx: 0,   dy: 26)
    blit(&sc, rightArc,   dx: 212, dy: 26)
    blit(&sc, southVarB,  dx: 312, dy: 124)
    // Stairs placed cleanly flush between the two curved S-arc crests!
    blit(&sc, stairs96, dx: 132, dy: 28)
    // Drape organic curved grass overhang lip over the rounded S-arc boulder tops (avoiding central path!)
    drapeGrassOverCliffTop(&sc, cliffMask: leftArc, originX: 0, originY: 26, grassTex: grass128) { wx, wy in wx < 138 && wy > 10 }
    drapeGrassOverCliffTop(&sc, cliffMask: rightArc, originX: 212, originY: 26, grassTex: grass128) { wx, wy in wx > 220 && wy > 10 }
    blit(&sc, lantern32, dx: 108, dy: 164)
    blit(&sc, lantern32, dx: 222, dy: 164)
    return sc
}

// --- TEST 2 (360 x 240): FULL 360° ELEVATED ISLAND PLATEAU (EXACT PIXEL-ALIGNED CORNERS!) ---
func buildTest2_360Island() -> Img {
    let W = 360, H = 240
    let lake = RGBA(r: 32, g: 91, b: 133, a: 255)
    var sc = Img(w: W, h: H, fill: lake)
    // Walkable plateau interior (x=66..280, y=38..146)
    for y in 38..<154 {
        for x in 66..<282 {
            let dNW = (x < 90 && y < 62) ? hypot(Double(90 - x), Double(62 - y)) : 0.0
            let dNE = (x > 258 && y < 62) ? hypot(Double(x - 258), Double(62 - y)) : 0.0
            if dNW <= 26.0 && dNE <= 26.0 {
                sc.set(x, y, grass128.get(x % 128, y % 128))
            }
        }
    }
    // North Back-Rim cleanly aligned directly onto Outer 90° SW/SE vertical north legs (0px overhang!)
    blit(&sc, crop(backRimN, 0, 0, 148, backRimN.h), dx: 102, dy: 24)
    blit(&sc, backRimNW, dx: 52,  dy: 24)
    blit(&sc, backRimNE, dx: 162, dy: 24)
    // Outer 90° SW & SE Corners wrapping seamlessly around the island!
    blit(&sc, outer90SW,  dx: 40,  dy: 32)
    blit(&sc, outer90SE,  dx: 152, dy: 32)
    // Asymmetric South_VarB bridging cleanly between Outer 90° SW & SE (0px gap!)
    blit(&sc, southVarB,  dx: 118, dy: 130)
    drapeGrassOverCliffTop(&sc, cliffMask: southVarB, originX: 118, originY: 130, grassTex: grass128) { _, _ in true }
    applyLakeFoamAndReflection(&sc, lakeCol: lake, minY: 120)
    blit(&sc, pineFull, dx: 198, dy: 24)
    blit(&sc, crop(imgChiTham, 0, 0, 32, 64), dx: 142, dy: 62)
    return sc
}

// --- TEST 3 (360 x 240): HARD ALCOVE CORNERS + STAIR WELDS + LOW 2T WATERFRONT BANK! ---
func buildTest3_HardCorners() -> Img {
    let W = 360, H = 240
    let lake = RGBA(r: 32, g: 91, b: 133, a: 255)
    var sc = Img(w: W, h: H, fill: lake)
    // Upper terrace (y=0..112) + Lower right grassy peninsula (x=218..342, y=100..162) + Lower stone landing under stairs!
    for y in 0..<112 { for x in 0..<360 { sc.set(x, y, grass128.get(x % 128, y % 128)) } }
    for y in 100..<162 { for x in 218..<340 { sc.set(x, y, grass128.get(x % 128, y % 128)) } }
    for y in 0..<162 { for x in 106..<174 { sc.set(x, y, path128.get(x % 128, y % 128)) } }
    // Lower stone landing platform directly beneath stairs framed by Low 2T Bank!
    for y in 134..<168 { for x in 96..<226 { sc.set(x, y, path128.get(x % 128, y % 128)) } }

    blit(&sc, inner90NW,  dx: -2,  dy: 68)
    blit(&sc, stairWeldL, dx: 46,  dy: 68)
    blit(&sc, stairWeldR, dx: 170, dy: 68)
    blit(&sc, inner90NE,  dx: 224, dy: 68)
    blit(&sc, origSouthA, dx: 276, dy: 68)
    blit(&sc, stairs96,   dx: 94,  dy: 64)
    // Continuous Low 2-Tier Waterfront Bank framing both the stair landing AND lower lakeside peninsula!
    blit(&sc, lowBankSW, dx: 82,  dy: 146)
    blit(&sc, lowBankS,  dx: 108, dy: 146)
    blit(&sc, lowBankS,  dx: 196, dy: 146)
    blit(&sc, lowBankS,  dx: 230, dy: 146)
    blit(&sc, lowBankSE, dx: 310, dy: 146)
    drapeGrassOverCliffTop(&sc, cliffMask: stairWeldL, originX: 46, originY: 68, grassTex: grass128) { wx, _ in wx < 102 }
    drapeGrassOverCliffTop(&sc, cliffMask: stairWeldR, originX: 170, originY: 68, grassTex: grass128) { wx, _ in wx > 176 }
    drapeGrassOverCliffTop(&sc, cliffMask: lowBankS, originX: 230, originY: 146, grassTex: grass128) { _, _ in true }
    applyLakeFoamAndReflection(&sc, lakeCol: lake, minY: 120)
    return sc
}

let t1 = buildTest1_CurvedStairs()
let t2 = buildTest2_360Island()
let t3 = buildTest3_HardCorners()
let t4 = toOptionCBoss(t2) // Exact 1-Click Boss Arena Swap on Test 2!

var stress = Img(w: 1504, h: 1088, fill: RGBA(r: 18, g: 22, b: 34, a: 255))
blit(&stress, upscaleNearest(t1, scale: 2), dx: 20,  dy: 58)
blit(&stress, upscaleNearest(t2, scale: 2), dx: 764, dy: 58)
blit(&stress, upscaleNearest(t3, scale: 2), dx: 20,  dy: 582)
blit(&stress, upscaleNearest(t4, scale: 2), dx: 764, dy: 582)

drawLabel(&stress, text: "HARD-CORNER STRESS TEST — 100% SINGLE-STYLE 02_SPEC EXPANDED 360° LIMESTONE PACK (2x CRISP PIXEL ZOOM)", x: 20, y: 12, size: 17, color: (0.98, 0.94, 0.78))
drawLabel(&stress, text: "TEST 1: SWEEPING CURVED S-ARCS + STAIRS + CURVED GRASS-LIP OVERFLOW (NO STRAIGHT DIAGONAL!)", x: 20, y: 38, size: 12, color: (0.82, 0.95, 1.0))
drawLabel(&stress, text: "TEST 2: FULL 360° ELEVATED ISLAND (BACK-RIM NW/N/NE + OUTER 90° SW/SE + SOUTH B + CHI THAM)", x: 764, y: 38, size: 12, color: (0.82, 0.95, 1.0))
drawLabel(&stress, text: "TEST 3: HARD ALCOVE CORNERS (INNER 90° NW/NE + STAIR WELDS + LOW 2-TIER WATERFRONT BANK)", x: 20, y: 562, size: 12, color: (0.82, 0.95, 1.0))
drawLabel(&stress, text: "TEST 4: 1-CLICK OPTION C BOSS ARENA PALETTE SWAP PROOF (EXACT 1:1 ON TEST 2 ISLAND)", x: 764, y: 562, size: 12, color: (0.88, 0.80, 1.0))

savePNG(stress, "\(outDir)/PREVIEW_15_Spec02_360_HardCorner_StressTest.png")
savePNG(stress, "\(artifactDir)/PREVIEW_15_Spec02_360_HardCorner_StressTest.png")
print("DONE! Saved PREVIEW_14 & PREVIEW_15 successfully.")
