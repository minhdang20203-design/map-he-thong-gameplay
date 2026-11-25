import Foundation
import CoreGraphics
import ImageIO
import CoreText

// ============================================================================
// RenderMap — 512x384 MASTER FARM & STARTER WORLD BLUEPRINT (32x32 px/tile)
// Exact 1:1 playable area of 512x384 tiles = 16,384 x 12,288 px (25.6 x 34 screens!)
// Clean 8 x 6 = 48 Unity Chunks (64 x 64 tiles each) + 1px/tile Master Data Mask PNG!
// Pure Farm & Starter Wilderness: NO Village, NO Boss Gate (clean Map Exit Trails),
// Organic Asymmetric H2/H3/H4 topography, Central World Tree Lake (NO river to Ocean),
// Independent woodland ponds & mountain creeks, Compact SE Ocean Bay & Beach corner!
// ============================================================================

struct RGBA { var r, g, b, a: UInt8 }

struct Img {
    let w, h: Int
    var px: [UInt8]
    init(w: Int, h: Int, fill: RGBA = RGBA(r: 16, g: 20, b: 30, a: 255)) {
        self.w = w; self.h = h
        self.px = [UInt8](repeating: 0, count: w * h * 4)
        for i in 0..<(w * h) {
            let k = i * 4
            px[k] = fill.r; px[k+1] = fill.g; px[k+2] = fill.b; px[k+3] = fill.a
        }
    }
    @inline(__always) mutating func set(_ x: Int, _ y: Int, _ c: RGBA) {
        if x < 0 || x >= w || y < 0 || y >= h { return }
        let i = (y * w + x) * 4
        px[i] = c.r; px[i+1] = c.g; px[i+2] = c.b; px[i+3] = c.a
    }
    @inline(__always) mutating func blend(_ x: Int, _ y: Int, _ c: RGBA) {
        if x < 0 || x >= w || y < 0 || y >= h || c.a == 0 { return }
        let i = (y * w + x) * 4
        let sa = Double(c.a) / 255.0
        px[i]   = UInt8(max(0, min(255, Int(round(Double(px[i])*(1-sa)   + Double(c.r)*sa)))))
        px[i+1] = UInt8(max(0, min(255, Int(round(Double(px[i+1])*(1-sa) + Double(c.g)*sa)))))
        px[i+2] = UInt8(max(0, min(255, Int(round(Double(px[i+2])*(1-sa) + Double(c.b)*sa)))))
        px[i+3] = 255
    }
    mutating func fillRect(_ x: Int, _ y: Int, _ rw: Int, _ rh: Int, _ c: RGBA) {
        for dy in 0..<rh { for dx in 0..<rw { blend(x + dx, y + dy, c) } }
    }
    mutating func strokeRect(_ x: Int, _ y: Int, _ rw: Int, _ rh: Int, _ c: RGBA, thick: Int = 1) {
        for t in 0..<thick {
            for dx in 0..<rw { blend(x + dx, y + t, c); blend(x + dx, y + rh - 1 - t, c) }
            for dy in 0..<rh { blend(x + t, y + dy, c); blend(x + rw - 1 - t, y + dy, c) }
        }
    }
}

func savePNG(_ img: Img, _ path: String) {
    let url = URL(fileURLWithPath: path)
    try? FileManager.default.createDirectory(at: url.deletingLastPathComponent(), withIntermediateDirectories: true)
    var data = img.px
    let cs = CGColorSpaceCreateDeviceRGB()
    let ctx = CGContext(data: &data, width: img.w, height: img.h, bitsPerComponent: 8, bytesPerRow: img.w * 4, space: cs, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
    let dest = CGImageDestinationCreateWithURL(url as CFURL, "public.png" as CFString, 1, nil)!
    CGImageDestinationAddImage(dest, ctx.makeImage()!, nil)
    CGImageDestinationFinalize(dest)
}

func drawText(_ img: inout Img, _ text: String, x: Int, y: Int, size: CGFloat, color: (CGFloat, CGFloat, CGFloat), bold: Bool = true, bgPill: RGBA? = nil) {
    let font = CTFontCreateWithName((bold ? "HelveticaNeue-Bold" : "HelveticaNeue") as CFString, size, nil)
    let cs = CGColorSpaceCreateDeviceRGB()
    let cgCol = CGColor(colorSpace: cs, components: [color.0, color.1, color.2, 1.0])!
    let attr = NSAttributedString(string: text, attributes: [
        NSAttributedString.Key(kCTFontAttributeName as String): font,
        NSAttributedString.Key(kCTForegroundColorAttributeName as String): cgCol
    ])
    let line = CTLineCreateWithAttributedString(attr)
    let bounds = CTLineGetBoundsWithOptions(line, [])
    if let pill = bgPill {
        img.fillRect(x - 6, y - 3, Int(ceil(bounds.width)) + 12, Int(ceil(size)) + 8, pill)
    }
    var data = img.px
    let ctx = CGContext(data: &data, width: img.w, height: img.h, bitsPerComponent: 8, bytesPerRow: img.w * 4, space: cs, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
    ctx.textMatrix = .identity
    let shCol = CGColor(colorSpace: cs, components: [0.04, 0.06, 0.11, 0.88])!
    let shAttr = NSAttributedString(string: text, attributes: [
        NSAttributedString.Key(kCTFontAttributeName as String): font,
        NSAttributedString.Key(kCTForegroundColorAttributeName as String): shCol
    ])
    ctx.textPosition = CGPoint(x: CGFloat(x + 1), y: CGFloat(img.h - y - Int(size) - 1))
    CTLineDraw(CTLineCreateWithAttributedString(shAttr), ctx)
    ctx.textPosition = CGPoint(x: CGFloat(x), y: CGFloat(img.h - y - Int(size)))
    CTLineDraw(line, ctx)
    img.px = data
}

// ============================================================================
// 1. EXACT 512 x 384 ORGANIC ASYMMETRIC TERRAIN GENERATOR
// ============================================================================
let MW = 512, MH = 384
var elev = [Int](repeating: 2, count: MW * MH)
var surf = [Int](repeating: 2, count: MW * MH)
// Surface codes:
//  0=DeepWater, 1=Creek/Shallow, 2=Plains(H2), 3=DirtTrail, 4=Cobble(Pier/Island),
//  5=StarterFarmSoil, 6=SandBeach, 7=ForestHill(H3), 8=AlpinePeak(NE H4),
//  9=Highland(H4), 10=BridgeWood, 11=Stairs, 12=Waterfall, 13=PlungePool

@inline(__always) func idx(_ x: Int, _ y: Int) -> Int { y * MW + x }
@inline(__always) func hash2(_ x: Int, _ y: Int, _ seed: Int) -> Double {
    var n = x &* 374761393 &+ y &* 668265263 &+ seed &* 1442695041
    n = (n ^ (n >> 13)) &* 1274126177
    return Double((n ^ (n >> 16)) & 0xFFFF) / 65535.0
}
func sNoise(_ x: Double, _ y: Double, _ seed: Int) -> Double {
    let xi = Int(floor(x)), yi = Int(floor(y))
    let fx = x - Double(xi), fy = y - Double(yi)
    let ux = fx*fx*(3-2*fx), uy = fy*fy*(3-2*fy)
    return (hash2(xi,yi,seed)*(1-ux) + hash2(xi+1,yi,seed)*ux)*(1-uy)
         + (hash2(xi,yi+1,seed)*(1-ux) + hash2(xi+1,yi+1,seed)*ux)*uy
}
func fbm(_ x: Double, _ y: Double, _ seed: Int) -> Double {
    sNoise(x*0.016, y*0.016, seed)*0.58 + sNoise(x*0.042, y*0.042, seed+17)*0.28 + sNoise(x*0.095, y*0.095, seed+37)*0.14
}

func evalCurve(_ pts: [(Double, Double)], at t: Double) -> Double {
    if t <= pts.first!.0 { return pts.first!.1 }
    if t >= pts.last!.0  { return pts.last!.1 }
    for i in 0..<(pts.count - 1) {
        if t >= pts[i].0 && t <= pts[i+1].0 {
            let u = (t - pts[i].0) / (pts[i+1].0 - pts[i].0)
            let sm = u * u * (3 - 2 * u)
            return pts[i].1 * (1 - sm) + pts[i+1].1 * sm
        }
    }
    return pts.last!.1
}

// --- STEP 1: ORGANIC ASYMMETRIC H3 FOREST-HILLS (2x FULL SCALE OF v3, RICHER MICRO-COVES!) ---
let westRidgeX: [(Double, Double)] = [
    (0, 176), (56, 154), (104, 166), (144, 148), (192, 144), (236, 132),
    (276, 112), (312, 124), (352, 102), (384, 92)
]
let northH3Y: [(Double, Double)] = [
    (0, 172), (100, 148), (144, 172), (172, 120), (192, 156), (220, 112), (260, 100),
    (296, 112), (336, 88), (380, 108), (412, 152), (448, 184), (484, 196), (512, 188)
]
let eastRidgeX: [(Double, Double)] = [
    (0, 356), (88, 372), (144, 388), (192, 412), (216, 448), (236, 480),
    (260, 452), (288, 428), (320, 456), (384, 488)
]

for y in 0..<MH {
    for x in 0..<MW {
        let nW = (fbm(Double(x), Double(y), 101) - 0.5) * 26.0
        let nN = (fbm(Double(x), Double(y), 202) - 0.5) * 26.0
        let nE = (fbm(Double(x), Double(y), 303) - 0.5) * 26.0
        let inW = Double(x) < evalCurve(westRidgeX, at: Double(y)) + nW
        let inN = Double(y) < evalCurve(northH3Y, at: Double(x)) + nN
        let inE = Double(x) > evalCurve(eastRidgeX, at: Double(y)) + nE && y < 292
        if inW || inN || inE {
            elev[idx(x, y)] = 3
            surf[idx(x, y)] = 7
        }
    }
}

// --- STEP 2: ORGANIC ASYMMETRIC H4 UPPER HIGHLANDS (NORTH, NW, FAR-SW SPUR & NE ALPINE PEAK) ---
let northH4Y: [(Double, Double)] = [
    (0, 108), (48, 76), (104, 68), (148, 84), (180, 64), (212, 88), (256, 76),
    (304, 68), (352, 60), (392, 52), (436, 72), (480, 84), (512, 76)
]
let swSpurX: [(Double, Double)] = [
    (256, 0), (296, 32), (336, 48), (384, 44)
]
for y in 0..<MH {
    for x in 0..<MW {
        let n4 = (fbm(Double(x), Double(y), 404) - 0.5) * 22.0
        let inNorthH4 = Double(y) < evalCurve(northH4Y, at: Double(x)) + n4
        let inSWSpur  = y > 264 && Double(x) < evalCurve(swSpurX, at: Double(y)) + n4 * 0.6
        if inNorthH4 || inSWSpur {
            elev[idx(x, y)] = 4
            surf[idx(x, y)] = 9
        }
    }
}
for y in 0..<76 {
    for x in 352..<MW {
        let boundY = 12.0 + Double(x - 352) * 0.36 + (fbm(Double(x), Double(y), 505) - 0.5) * 16.0
        if Double(y) < boundY && x > 368 {
            elev[idx(x, y)] = 4
            surf[idx(x, y)] = 8
        }
    }
}

func paintBlob(cx: Double, cy: Double, rx: Double, ry: Double, wobble: Double, seed: Int, setElev: Int? = nil, setSurf: Int? = nil) {
    let x0 = max(0, Int(floor(cx - rx - wobble - 2))), x1 = min(MW - 1, Int(ceil(cx + rx + wobble + 2)))
    let y0 = max(0, Int(floor(cy - ry - wobble - 2))), y1 = min(MH - 1, Int(ceil(cy + ry + wobble + 2)))
    for y in y0...y1 {
        for x in x0...x1 {
            let n = (fbm(Double(x), Double(y), seed) - 0.5) * 2.0 * wobble
            let d = hypot((Double(x) - cx) / rx, (Double(y) - cy) / ry)
            if d + n / min(rx, ry) <= 1.0 {
                if let e = setElev { elev[idx(x, y)] = e }
                if let s = setSurf { surf[idx(x, y)] = s }
            }
        }
    }
}

func paintWinding(_ pts: [(Double, Double)], radius: Double, sVal: Int, forceElev: Int? = nil, onlyOnLand: Bool = true) {
    for i in 0..<(pts.count - 1) {
        let (ax, ay) = pts[i], (bx, by) = pts[i + 1]
        let steps = Int(ceil(hypot(bx - ax, by - ay) * 2.0))
        for k in 0...max(1, steps) {
            let t = Double(k) / Double(max(1, steps))
            let px = ax + (bx - ax) * t, py = ay + (by - ay) * t
            let r = Int(ceil(radius))
            for dy in -r...r {
                for dx in -r...r {
                    let gx = Int(round(px)) + dx, gy = Int(round(py)) + dy
                    if gx < 0 || gx >= MW || gy < 0 || gy >= MH { continue }
                    if hypot(Double(dx), Double(dy)) <= radius {
                        if !onlyOnLand || elev[idx(gx, gy)] >= 1 {
                            surf[idx(gx, gy)] = sVal
                            if let fe = forceElev { elev[idx(gx, gy)] = fe }
                        }
                    }
                }
            }
        }
    }
}

// --- STEP 3: CENTRAL SACRED WORLD TREE LAKE (REALISTIC EPIC PROPORTION INSIDE 512x384!) ---
// Lake radius ~42x34 tiles (grand mirror lake without swallowing the map!), housing the 2-tier World Tree Island!
paintBlob(cx: 252, cy: 186, rx: 42, ry: 34, wobble: 5.5, seed: 601, setElev: 0, setSurf: 0)
paintBlob(cx: 252, cy: 184, rx: 24, ry: 19, wobble: 2.0, seed: 602, setElev: 1, setSurf: 2) // H1 lush outer ring
paintBlob(cx: 252, cy: 182, rx: 16, ry: 13, wobble: 1.2, seed: 603, setElev: 2, setSurf: 4) // H2 cobble sanctuary (holds 14x16 World Tree!)

// --- STEP 4: INDEPENDENT MOUNTAIN CREEKS & WOODLAND LAKES (ZERO CONNECTION TO SE OCEAN BAY!) ---
// 4A. Central-North Winding Mountain Creek feeding INTO World Tree Lake!
paintWinding([(232, 6), (236, 34), (248, 60), (264, 78), (252, 98), (268, 122), (256, 152)], radius: 2.8, sVal: 1, forceElev: 0, onlyOnLand: false)

// 4B. NW Highland Creek + Tributary flowing down to NW Foothill Lake (x=152, y=144)
paintWinding([(68, 6), (76, 36), (96, 62), (108, 92), (128, 118), (148, 140)], radius: 2.5, sVal: 1, forceElev: 0, onlyOnLand: false)
paintWinding([(24, 96), (56, 112), (88, 108), (112, 108)], radius: 2.0, sVal: 1, forceElev: 0, onlyOnLand: false)
paintBlob(cx: 152, cy: 144, rx: 11, ry: 9.5, wobble: 2.4, seed: 610, setElev: 0, setSurf: 0)

// 4C. SW Woodland Cliff-Cove Lake (x=108, y=304) fed by creek from far-West H3 forest spring!
paintBlob(cx: 16, cy: 248, rx: 11, ry: 8.5, wobble: 1.8, seed: 611, setElev: 0, setSurf: 0)
paintWinding([(24, 248), (52, 264), (76, 280), (100, 294)], radius: 2.3, sVal: 1, forceElev: 0, onlyOnLand: false)
paintBlob(cx: 108, cy: 304, rx: 18, ry: 22, wobble: 4.0, seed: 612, setElev: 0, setSurf: 0)

// 4D. East Mountain Stream winding down from NE Highlands -> East Meadow Lake (x=376, y=236)!
paintWinding([(476, 14), (468, 52), (484, 84), (468, 114), (448, 144), (468, 176), (462, 204), (428, 220), (390, 236)], radius: 2.5, sVal: 1, forceElev: 0, onlyOnLand: false)
paintWinding([(416, 84), (432, 112), (452, 136)], radius: 2.0, sVal: 1, forceElev: 0, onlyOnLand: false)
paintBlob(cx: 376, cy: 236, rx: 19, ry: 14.5, wobble: 4.5, seed: 613, setElev: 0, setSurf: 0)

// 4E. Small peaceful central-south Farm Pond (natural watering spot in the huge southern plains!)
paintBlob(cx: 214, cy: 312, rx: 10, ry: 7.5, wobble: 1.8, seed: 614, setElev: 0, setSurf: 0)

// --- STEP 5: SINGLE COMPACT OCEAN BAY IN SOUTH-EAST CORNER (ZERO RIVER FROM LAKE!) ---
paintBlob(cx: 468, cy: 368, rx: 102, ry: 68, wobble: 6.5, seed: 701, setElev: 1, setSurf: 6) // Sweeping curved golden beach!
paintBlob(cx: 476, cy: 376, rx: 84,  ry: 54, wobble: 5.0, seed: 702, setElev: 0, setSurf: 0) // Deep sapphire SE ocean cove!
// Compact 01A Cobble Harbor Pier on west rim of SE Bay + 1 offshore fishing islet!
for y in 328..<352 {
    for x in 364..<398 {
        elev[idx(x, y)] = 1
        surf[idx(x, y)] = (x >= 370 && y >= 332) ? 4 : 2
    }
}
paintBlob(cx: 464, cy: 360, rx: 15, ry: 10, wobble: 1.4, seed: 703, setElev: 1, setSurf: 2)

// --- STEP 6: STARTER HOMESTEAD & ORGANIC PIONEER TRAILS (REALISTIC 32x32 SCALE!) ---
// Compact Starter Crop Patch right beside Starter Farmhouse (8 players expand anywhere across 75,000+ plain tiles!)
for y in 248..<268 {
    for x in 188..<220 {
        if elev[idx(x, y)] == 2 { surf[idx(x, y)] = 5 }
    }
}

// Natural 5-tile wide main trails (smooth, organic, non-intrusive — keeping 94%+ land completely open & wild!)
paintWinding([(208, 240), (232, 236), (252, 232)], radius: 2.5, sVal: 3)                                           // Starter -> World Tree Bridge
paintWinding([(252, 232), (308, 252), (364, 270), (424, 256), (476, 244), (511, 240)], radius: 2.6, sVal: 3)       // Central -> East Village Map Exit
paintWinding([(308, 252), (344, 296), (380, 326)], radius: 2.4, sVal: 3)                                           // Central -> SE Beach & Harbor
paintWinding([(192, 240), (144, 216), (96, 192), (44, 184), (0, 180)], radius: 2.5, sVal: 3)                       // Starter -> West Forest -> West Map Exit
paintWinding([(308, 252), (320, 192), (328, 136), (352, 92), (392, 56), (408, 0)], radius: 2.5, sVal: 3)           // Central -> NE Highlands -> Boss Map Exit
paintWinding([(144, 216), (128, 172), (96, 132), (68, 84), (48, 48)], radius: 2.2, sVal: 3)                        // West -> NW Highlands

// Bridges (exact real-world 5-7 tile width!)
func drawBridge(_ x0: Int, _ y0: Int, _ w: Int, _ h: Int) {
    for y in y0..<(y0 + h) { for x in x0..<(x0 + w) { surf[idx(x, y)] = 10 } }
}
drawBridge(249, 202, 7, 22) // Grand South Wooden Bridge into World Tree Island
drawBridge(275, 182, 22, 6) // Scenic East Bridge into World Tree Island
drawBridge(396, 338, 18, 6) // SE Harbor Fishing Dock (01A Tribute!)
drawBridge(438, 348, 13, 5) // Footbridge to SE Offshore Fishing Islet
drawBridge(426, 215, 8,  8) // Creek Bridge on East stream
drawBridge(92,  82,  8,  7) // Creek Bridge in NW forest

// Curved S-Arc Stairs (5-7 tiles wide on H2<->H3 and H3<->H4 cliff passes!)
func drawStairs(_ x0: Int, _ y0: Int, _ w: Int, _ h: Int) {
    for y in y0..<(y0 + h) { for x in x0..<(x0 + w) { surf[idx(x, y)] = 11 } }
}
drawStairs(249, 196, 7, 5)  // World Tree Island terraced stairs
drawStairs(136, 206, 6, 7)  // West Plains H2 <-> West Forest H3
drawStairs(330, 96,  7, 6)  // North Plains H2 <-> North H3 Forest (NE Trail)
drawStairs(374, 58,  7, 6)  // NE H3 <-> H4 Highlands (Boss Map Exit)
drawStairs(78,  78,  6, 6)  // NW H3 <-> H4 Highlands
drawStairs(374, 318, 6, 6)  // SE Plains H2 <-> Harbor Pier H1

// Natural Waterfalls where highland creeks drop across cliffs!
func drawWaterfall(_ cx: Int, _ y0: Int, _ h: Int, poolR: Int) {
    for y in y0..<(y0 + h) { for x in (cx - 2)...(cx + 2) { surf[idx(x, y)] = 12 } }
    let py = y0 + h + poolR - 1
    for dy in -poolR...poolR {
        for dx in -poolR...poolR {
            if hypot(Double(dx), Double(dy)) <= Double(poolR) {
                let gx = cx + dx, gy = py + dy
                if gx >= 0 && gx < MW && gy >= 0 && gy < MH { surf[idx(gx, gy)] = 13 }
            }
        }
    }
}
drawWaterfall(256, 76,  6, poolR: 4) // North H4->H3 Creek Cascade
drawWaterfall(262, 110, 6, poolR: 5) // North H3->H2 Cascade into World Tree Lake!
drawWaterfall(102, 72,  6, poolR: 4) // NW Creek Cascade
drawWaterfall(462, 192, 6, poolR: 5) // East Creek Cascade toward East Lake!

// Stats
var totalLand = 0, plainsH2 = 0, forestH3 = 0, mountainH4 = 0, waterTiles = 0
for i in 0..<(MW * MH) {
    switch elev[i] {
    case 0: waterTiles += 1
    case 1, 2: totalLand += 1; plainsH2 += 1
    case 3: totalLand += 1; forestH3 += 1
    case 4: totalLand += 1; mountainH4 += 1
    default: break
    }
}
print("512x384 Stats — Land: \(totalLand) (\(totalLand*100/(MW*MH))%), H1+H2 Plains: \(plainsH2), H3 Forest-Hill: \(forestH3), H4 Highlands: \(mountainH4), Water: \(waterTiles)")

// ============================================================================
// 2. EXPORT 1px/tile MASTER DATA MASK PNG (512 x 384) FOR DIRECT UNITY CHUNK IMPORT!
//    R = Elevation (0..4) * 50, G = Surface Code * 16, B = Chunk Check
// ============================================================================
var dataMask = Img(w: MW, h: MH)
for ty in 0..<MH {
    for tx in 0..<MW {
        let e = elev[idx(tx, ty)], s = surf[idx(tx, ty)]
        dataMask.set(tx, ty, RGBA(r: UInt8(e * 50), g: UInt8(s * 16), b: UInt8(((tx/64) + (ty/64)*8) * 5), a: 255))
    }
}
let outDir = "/Users/minhdak/RenderMap/ArtSource/CleanSlate_V2/WorldMap_512x384"
let artifactDir = "/Users/minhdak/.gemini/antigravity/brain/1a817fea-9501-46ed-8378-a4f93db699d5"
savePNG(dataMask, "\(outDir)/WorldData_512x384_MasterMask.png")

// ============================================================================
// 3. RENDER HIGH-RES VISUAL BLUEPRINT AT 3 px/tile (1536 x 1152) + LEGEND
// ============================================================================
let S = 3 // 3 px per tile -> 512*3 = 1536, 384*3 = 1152!
let mapW = MW * S, mapH = MH * S
let padL = 46, padT = 56, padB = 34, legW = 434
let outW = padL + mapW + legW + 24
let outH = padT + mapH + padB

var img = Img(w: outW, h: outH, fill: RGBA(r: 16, g: 20, b: 30, a: 255))

let colDeepWater   = RGBA(r: 28,  g: 78,  b: 122, a: 255)
let colShalWater   = RGBA(r: 44,  g: 108, b: 152, a: 255)
let colPlungePool  = RGBA(r: 60,  g: 150, b: 160, a: 255)
let colWaterfall   = RGBA(r: 192, g: 236, b: 255, a: 255)
let colFoam        = RGBA(r: 224, g: 245, b: 255, a: 255)

let colH1Grass     = RGBA(r: 108, g: 156, b: 84,  a: 255)
let colH2Plains    = RGBA(r: 118, g: 170, b: 86,  a: 255)
let colH3Forest    = RGBA(r: 148, g: 176, b: 96,  a: 255)
let colH4Highland  = RGBA(r: 156, g: 138, b: 104, a: 255)
let colAlpinePeak  = RGBA(r: 196, g: 202, b: 208, a: 255)
let colRoad        = RGBA(r: 184, g: 168, b: 138, a: 255)
let colCobble      = RGBA(r: 164, g: 158, b: 148, a: 255)
let colFarmSoil    = RGBA(r: 130, g: 94,  b: 64,  a: 255)
let colSand        = RGBA(r: 224, g: 206, b: 148, a: 255)
let colBridge      = RGBA(r: 156, g: 116, b: 76,  a: 255)
let colStairs      = RGBA(r: 224, g: 214, b: 194, a: 255)

let colCliffFace   = RGBA(r: 72,  g: 68,  b: 84,  a: 255)
let colCliffRim    = RGBA(r: 198, g: 188, b: 170, a: 255)
let colCliffDark   = RGBA(r: 32,  g: 36,  b: 58,  a: 255)

for ty in 0..<MH {
    for tx in 0..<MW {
        let e = elev[idx(tx, ty)], s = surf[idx(tx, ty)]
        var c = colDeepWater
        if e == 0 {
            var nearLand = false
            for oy in -4...4 {
                for ox in -4...4 {
                    let nx = tx + ox, ny = ty + oy
                    if nx >= 0 && nx < MW && ny >= 0 && ny < MH && elev[idx(nx, ny)] > 0 { nearLand = true; break }
                }
                if nearLand { break }
            }
            c = (s == 1 || nearLand) ? colShalWater : colDeepWater
        } else {
            switch s {
            case 2: c = (e == 1) ? colH1Grass : colH2Plains
            case 3: c = colRoad
            case 4: c = colCobble
            case 5: c = colFarmSoil
            case 6: c = colSand
            case 7: c = colH3Forest
            case 8: c = colAlpinePeak
            case 9: c = colH4Highland
            default: c = colH2Plains
            }
        }
        if s == 10 { c = colBridge }
        else if s == 11 { c = colStairs }
        else if s == 12 { c = colWaterfall }
        else if s == 13 { c = colPlungePool }

        let px = padL + tx * S, py = padT + ty * S
        img.fillRect(px, py, S, S, c)
        if s == 5 && ty % 2 == 0 { img.fillRect(px, py + S - 1, S, 1, RGBA(r: 96, g: 68, b: 46, a: 255)) }
    }
}

// Render 3D Limestone Cliff Tiers (3 tiles tall drop = 9px visible ridge!)
for ty in 0..<MH {
    for tx in 0..<MW {
        let e = elev[idx(tx, ty)], s = surf[idx(tx, ty)]
        if s == 10 || s == 11 || s == 12 { continue }
        let px = padL + tx * S, py = padT + ty * S
        let eS = (ty + 1 < MH) ? elev[idx(tx, ty + 1)] : e
        let eN = (ty - 1 >= 0) ? elev[idx(tx, ty - 1)] : e
        let eW = (tx - 1 >= 0) ? elev[idx(tx - 1, ty)] : e
        let eE = (tx + 1 < MW) ? elev[idx(tx + 1, ty)] : e

        if e > eS && s != 6 {
            img.fillRect(px, py + S - 1, S, 1, colCliffRim)
            let dropTiles = (e >= 2 && e - eS >= 1) ? 3 : 2
            for d in 1...dropTiles {
                if ty + d < MH && surf[idx(tx, ty + d)] != 10 && surf[idx(tx, ty + d)] != 11 && surf[idx(tx, ty + d)] != 12 {
                    img.fillRect(px, py + d * S, S, S, (d == dropTiles) ? colCliffDark : colCliffFace)
                }
            }
            if eS == 0 { img.fillRect(px, py + (dropTiles + 1) * S, S, 2, colFoam) }
        }
        if e > eN && s != 6 { img.fillRect(px, py, S, 2, colCliffRim) }
        if e > eW && s != 6 { img.fillRect(px, py, 2, S, colCliffFace) }
        if e > eE && s != 6 { img.fillRect(px + S - 2, py, 2, S, colCliffDark) }
    }
}

// Scatter natural woodland clusters on H3 & H4 (preserving big open glades for hillside building!)
for ty in stride(from: 8, to: MH - 8, by: 9) {
    for tx in stride(from: 8, to: MW - 8, by: 9) {
        let e = elev[idx(tx, ty)], s = surf[idx(tx, ty)]
        if (s == 7 || s == 9) && hash2(tx, ty, 919) > 0.42 {
            if fbm(Double(tx)*1.2, Double(ty)*1.2, 712) > 0.57 { continue }
            let cx = padL + tx * S + 1, cy = padT + ty * S + 1
            let rad = (e == 4) ? 6 : 5
            for dy in -rad...rad { for dx in -rad...rad {
                let d = hypot(Double(dx), Double(dy))
                if d <= Double(rad) {
                    let col = (e == 4)
                        ? (d < 3.0 ? RGBA(r: 56, g: 88, b: 64, a: 205) : RGBA(r: 32, g: 56, b: 48, a: 205))
                        : (d < 2.8 ? RGBA(r: 58, g: 108, b: 62, a: 205) : RGBA(r: 34, g: 72, b: 46, a: 205))
                    img.blend(cx + dx, cy + dy, col)
                }
            }}
        }
    }
}

// --- DRAW EXACT-SCALE STARTER FARMHOUSE (8x7T) & SACRED WORLD TREE (14x16T) ---
func drawBuilding(_ tx: Int, _ ty: Int, _ tw: Int, _ th: Int, roof: RGBA, wall: RGBA) {
    let x = padL + tx * S, y = padT + ty * S, w = tw * S, h = th * S
    img.fillRect(x + 2, y + 2, w, h, RGBA(r: 14, g: 18, b: 28, a: 130))
    img.fillRect(x, y, w, h * 65 / 100, roof)
    img.fillRect(x, y + h * 65 / 100, w, h - h * 65 / 100, wall)
    img.strokeRect(x, y, w, h, RGBA(r: 28, g: 24, b: 36, a: 255), thick: 1)
}
// Starter Host House (8x7 tiles = 24x21 px!) + Shipping Bin (2x2 tiles) — LOOK AT THAT TRUE EPIC SCALE!!
drawBuilding(198, 234, 8, 7, roof: RGBA(r: 188, g: 82, b: 64, a: 255), wall: RGBA(r: 222, g: 208, b: 180, a: 255))
drawBuilding(208, 238, 2, 2, roof: RGBA(r: 202, g: 152, b: 68, a: 255), wall: RGBA(r: 222, g: 208, b: 180, a: 255))

// Sacred World Tree (exact 14x16 tiles = 42x48 px!) right on the Central Lake Island (252, 180)!
let wtX = padL + 252 * S, wtY = padT + 178 * S
for dy in -24...20 {
    for dx in -24...24 {
        let d = hypot(Double(dx) / 23.0, Double(dy + 3) / 21.0)
        if d <= 1.0 {
            let glow = d < 0.45 ? RGBA(r: 238, g: 140, b: 56, a: 255) : (d < 0.78 ? RGBA(r: 186, g: 72, b: 36, a: 255) : RGBA(r: 112, g: 34, b: 28, a: 255))
            img.blend(wtX + dx, wtY + dy, glow)
        }
    }
}
img.fillRect(wtX - 4, wtY + 11, 8, 6, RGBA(r: 255, g: 234, b: 142, a: 255))

// ============================================================================
// 4. TECHNICAL OVERLAYS: 8 x 6 = 48 CHUNK GRID (64x64 TILES EACH) + CAMERA BOX!
// ============================================================================
for gx in stride(from: 0, through: MW, by: 64) {
    let x = padL + gx * S
    let isMajor = (gx == 256)
    let col = isMajor ? RGBA(r: 110, g: 226, b: 255, a: 145) : RGBA(r: 255, g: 255, b: 255, a: 44)
    for y in stride(from: padT, to: padT + mapH, by: isMajor ? 8 : 6) {
        img.fillRect(x, y, 1, isMajor ? 5 : 3, col)
    }
    drawText(&img, "\(gx)", x: x - 10, y: padT - 16, size: 11, color: (0.72, 0.80, 0.92), bold: false)
}
for gy in stride(from: 0, through: MH, by: 64) {
    let y = padT + gy * S
    let isMajor = (gy == 192)
    let col = isMajor ? RGBA(r: 110, g: 226, b: 255, a: 145) : RGBA(r: 255, g: 255, b: 255, a: 44)
    for x in stride(from: padL, to: padL + mapW, by: isMajor ? 8 : 6) {
        img.fillRect(x, y, isMajor ? 5 : 3, 1, col)
    }
    drawText(&img, "\(gy)", x: 6, y: y - 6, size: 11, color: (0.72, 0.80, 0.92), bold: false)
}
img.strokeRect(padL, padT, mapW, mapH, RGBA(r: 130, g: 150, b: 185, a: 255), thick: 2)

// TRUE-SCALE 1 CAMERA SCREEN BOX (20 x 11.25 tiles = 60 x 34 px on this 512x384 map!!)
// Look how genuinely EPIC & VAST 512x384 feels compared to the yellow 1-screen box!
let camX = padL + 192 * S, camY = padT + 232 * S
img.strokeRect(camX, camY, 20 * S, 11 * S, RGBA(r: 255, g: 235, b: 96, a: 255), thick: 2)
drawText(&img, "1 MAN HINH CAMERA (20x11 o = 640x360)", x: camX - 24, y: camY - 17, size: 10, color: (1.0, 0.93, 0.42), bgPill: RGBA(r: 16, g: 20, b: 32, a: 225))

// ============================================================================
// 5. ZONE LABELS & MAP EXIT PORTALS
// ============================================================================
let pill = RGBA(r: 14, g: 18, b: 30, a: 215)
let exitPill = RGBA(r: 52, g: 34, b: 86, a: 235)

drawText(&img, "HO & DAO CAY THE GIOI (TAM MAP — KHONG NOI RA BIEN)", x: padL + 190*S, y: padT + 140*S, size: 13, color: (1.0, 0.88, 0.56), bgPill: pill)
drawText(&img, "DONG BANG TRUNG TAM H2 (~\(plainsH2) O!) — FARM & XAY NHA TU DO", x: padL + 150*S, y: padT + 286*S, size: 13, color: (1.0, 0.98, 0.72), bgPill: pill)
drawText(&img, "NHA KHOI DAU (8x7 o) + RUONG MAU", x: padL + 172*S, y: padT + 271*S, size: 11, color: (1.0, 0.94, 0.76), bgPill: pill)

drawText(&img, "CAO NGUYEN NUI TANG 2 (H4 — BAC & TAY BAC)", x: padL + 74*S, y: padT + 24*S, size: 13, color: (1.0, 0.90, 0.72), bgPill: pill)
drawText(&img, "DINH DA CAO (H4 NE)", x: padL + 422*S, y: padT + 20*S, size: 11, color: (0.94, 0.96, 1.0), bgPill: pill)
drawText(&img, "TANG RUNG DOI TAY (H3 — SIEU RONG)", x: padL + 14*S, y: padT + 146*S, size: 12, color: (0.86, 0.98, 0.76), bgPill: pill)
drawText(&img, "TANG RUNG DOI DONG (H3)", x: padL + 382*S, y: padT + 136*S, size: 12, color: (0.86, 0.98, 0.76), bgPill: pill)
drawText(&img, "HO RUNG TAY NAM", x: padL + 74*S, y: padT + 332*S, size: 11, color: (0.76, 0.94, 1.0), bgPill: pill)
drawText(&img, "HO RUNG DONG", x: padL + 346*S, y: padT + 214*S, size: 11, color: (0.76, 0.94, 1.0), bgPill: pill)
drawText(&img, "GOC BIEN & BAI CAT SE (TACH BIET HO)", x: padL + 354*S, y: padT + 358*S, size: 12, color: (0.74, 0.94, 1.0), bgPill: pill)

drawText(&img, "LOI RA -> MAP CONG BOSS ^", x: padL + 372*S, y: padT + 4*S, size: 11, color: (0.92, 0.80, 1.0), bgPill: exitPill)
drawText(&img, "LOI RA -> MAP LANG >", x: padL + 448*S, y: padT + 230*S, size: 11, color: (0.78, 0.94, 1.0), bgPill: exitPill)
drawText(&img, "< LOI RA MAP RUNG SAU", x: padL + 6*S, y: padT + 172*S, size: 11, color: (0.78, 0.98, 0.82), bgPill: exitPill)

// ============================================================================
// 6. TITLE HEADER & RIGHT-HAND LEGEND / TECHNICAL CHUNK PANEL
// ============================================================================
drawText(&img, "PHAC THAO CHUAN 512 x 384 O (32x32 px/o = 16,384 x 12,288 px) — MAP FARM & KHOI DAU CO-OP 8 NGUOI", x: padL, y: 14, size: 18, color: (0.98, 0.95, 0.80))

let lx = padL + mapW + 22
img.fillRect(lx, padT, legW - 10, mapH, RGBA(r: 22, g: 27, b: 40, a: 255))
img.strokeRect(lx, padT, legW - 10, mapH, RGBA(r: 68, g: 82, b: 112, a: 255), thick: 1)

var cy = padT + 18
drawText(&img, "CHU GIAI DIA HINH 512 x 384 O", x: lx + 16, y: cy, size: 15, color: (0.98, 0.94, 0.78)); cy += 30

let legendItems: [(RGBA, String)] = [
    (colDeepWater,  "H0 — Ho Cay TG + 4 Ho Rung + 1 Goc Bien SE"),
    (colShalWater,  "H0 — Suoi Nui Tu Nhien (KHONG noi Ho ra Bien)"),
    (colPlungePool, "H0 — 4 Cum Thac Nuoc Do Tu Nui Xuong Ho"),
    (colH2Plains,   "H2 — Dong Bang Farm Trung Tam (~\(plainsH2) o!)"),
    (colH3Forest,   "H3 — Rung Doi Tang 1 Bat Doi Xung (~\(forestH3) o)"),
    (colH4Highland, "H4 — Cao Nguyen Nui Tang 2 (~\(mountainH4) o)"),
    (colAlpinePeak, "H4 — Dinh Da Cao Dong Bac (Khai khoang/Canh)"),
    (colSand,       "H1 — Bai Cat Vang Cong Vong Cung (Goc SE)"),
    (colCobble,     "H1/H2 — Ben Cang 01A & San Dao Cay The Gioi"),
    (colFarmSoil,   "O Ruong Khoi Dau (Cuoc mo rong o MOI NOI!)"),
    (colRoad,       "Loi Mon Khoi Dau + 3 Loi Ra Map Khac"),
    (colBridge,     "Cau Go Noi Dao Cay TG & Cau Suoi Nho"),
    (colStairs,     "Cau Thang Da + Vach Cong 29 Manh 360° Spec02")
]
for (col, label) in legendItems {
    img.fillRect(lx + 16, cy, 20, 16, col)
    img.strokeRect(lx + 16, cy, 20, 16, RGBA(r: 200, g: 210, b: 230, a: 180))
    drawText(&img, label, x: lx + 44, y: cy + 1, size: 12, color: (0.88, 0.92, 0.98), bold: false)
    cy += 26
}

cy += 16
drawText(&img, "THONG SO QUY MO & CHUNK UNITY 6", x: lx + 16, y: cy, size: 14, color: (0.68, 0.92, 1.0)); cy += 28
let landPct = totalLand * 100 / (MW * MH)
let waterPct = waterTiles * 100 / (MW * MH)
let specs = [
    "• Kich thuoc: 512 x 384 o = 196,608 o (1:1 map cu!)",
    "• Do phan giai: 16,384 x 12,288 px (PPU 32)",
    "• Tam nhin: 25.6 x 34 man hinh (640x360/man)",
    "• Chay ngang map: ~1 phut 40 giay (~5 o/giay)",
    "• Dat choi & xay duoc: ~\(totalLand) o (~\(landPct)%!)",
    "  - Dong bang H1+H2: ~\(plainsH2) o",
    "  - Lop Rung Doi 1 (H3): ~\(forestH3) o",
    "  - Lop Nui Cao 2 (H4): ~\(mountainH4) o",
    "  - Mat nuoc (Ho + Suoi + Goc Bien): ~\(waterPct)%",
    "• Kien truc 48 Chunk (8x6 luoi 64x64 o):",
    "  - Unity chi render 2-4 Chunk quanh camera -> 60fps!",
    "  - Da xuat san file Data Mask 512x384 (1px = 1 o)",
    "    de Unity doc thang dung dung 100% map nay!",
    "• Lang & Cong Boss tach Map rieng (co 3 loi ra)."
]
for s in specs {
    drawText(&img, s, x: lx + 16, y: cy, size: 12, color: (0.86, 0.91, 0.96), bold: false)
    cy += 23
}

savePNG(img, "\(outDir)/PREVIEW_19_WorldMap_512x384_MasterBlueprint.png")
savePNG(img, "\(artifactDir)/PREVIEW_19_WorldMap_512x384_MasterBlueprint.png")
print("Saved PREVIEW_19_WorldMap_512x384_MasterBlueprint.png & WorldData_512x384_MasterMask.png")
