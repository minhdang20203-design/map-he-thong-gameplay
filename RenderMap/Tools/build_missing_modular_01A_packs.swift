import Foundation
import CoreGraphics
import ImageIO
import CoreText

struct RGBA: Equatable {
    var r: UInt8, g: UInt8, b: UInt8, a: UInt8
    static let clear = RGBA(r: 0, g: 0, b: 0, a: 0)
    init(r: UInt8, g: UInt8, b: UInt8, a: UInt8 = 255) { self.r = r; self.g = g; self.b = b; self.a = a }
    init(_ hex: UInt32, a: UInt8 = 255) {
        self.r = UInt8((hex >> 16) & 0xFF)
        self.g = UInt8((hex >> 8) & 0xFF)
        self.b = UInt8(hex & 0xFF)
        self.a = a
    }
}

final class PixImg {
    let w: Int, h: Int
    var px: [UInt8] // RGBA non-premultiplied
    init(w: Int, h: Int, fill: RGBA = .clear) {
        self.w = w; self.h = h
        self.px = [UInt8](repeating: 0, count: w * h * 4)
        if fill.a != 0 {
            for i in 0..<(w * h) {
                let k = i * 4
                px[k] = fill.r; px[k+1] = fill.g; px[k+2] = fill.b; px[k+3] = fill.a
            }
        }
    }
    static func load(_ path: String) -> PixImg? {
        guard let src = CGImageSourceCreateWithURL(URL(fileURLWithPath: path) as CFURL, nil),
              let cg = CGImageSourceCreateImageAtIndex(src, 0, nil) else { return nil }
        let w = cg.width, h = cg.height
        let img = PixImg(w: w, h: h)
        let cs = CGColorSpaceCreateDeviceRGB()
        let info = CGImageAlphaInfo.premultipliedLast.rawValue | CGBitmapInfo.byteOrder32Big.rawValue
        guard let ctx = CGContext(data: &img.px, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4, space: cs, bitmapInfo: info) else { return nil }
        ctx.draw(cg, in: CGRect(x: 0, y: 0, width: w, height: h))
        // Un-premultiply if needed & snap alpha cleanly for pixel art
        for i in stride(from: 0, to: img.px.count, by: 4) {
            let a = img.px[i+3]
            if a > 0 && a < 255 {
                let f = 255.0 / Double(a)
                img.px[i]   = UInt8(min(255, Int(round(Double(img.px[i]) * f))))
                img.px[i+1] = UInt8(min(255, Int(round(Double(img.px[i+1]) * f))))
                img.px[i+2] = UInt8(min(255, Int(round(Double(img.px[i+2]) * f))))
            }
        }
        return img
    }
    func get(_ x: Int, _ y: Int) -> RGBA {
        if x < 0 || x >= w || y < 0 || y >= h { return .clear }
        let k = (y * w + x) * 4
        return RGBA(r: px[k], g: px[k+1], b: px[k+2], a: px[k+3])
    }
    func set(_ x: Int, _ y: Int, _ c: RGBA) {
        if x < 0 || x >= w || y < 0 || y >= h { return }
        let k = (y * w + x) * 4
        px[k] = c.r; px[k+1] = c.g; px[k+2] = c.b; px[k+3] = c.a
    }
    func over(_ x: Int, _ y: Int, _ c: RGBA) {
        if x < 0 || x >= w || y < 0 || y >= h || c.a == 0 { return }
        if c.a == 255 { set(x, y, c); return }
        let d = get(x, y)
        let sa = Double(c.a) / 255.0
        let da = Double(d.a) / 255.0
        let oa = sa + da * (1.0 - sa)
        if oa <= 0 { set(x, y, .clear); return }
        let r = (Double(c.r) * sa + Double(d.r) * da * (1.0 - sa)) / oa
        let g = (Double(c.g) * sa + Double(d.g) * da * (1.0 - sa)) / oa
        let b = (Double(c.b) * sa + Double(d.b) * da * (1.0 - sa)) / oa
        set(x, y, RGBA(r: UInt8(min(255, max(0, Int(round(r))))),
                       g: UInt8(min(255, max(0, Int(round(g))))),
                       b: UInt8(min(255, max(0, Int(round(b))))),
                       a: UInt8(min(255, max(0, Int(round(oa * 255.0)))))))
    }
    func blit(_ src: PixImg, sx: Int, sy: Int, sw: Int, sh: Int, dx: Int, dy: Int, flipX: Bool = false) {
        for j in 0..<sh {
            for i in 0..<sw {
                let sc = src.get(sx + (flipX ? (sw - 1 - i) : i), sy + j)
                if sc.a > 0 { over(dx + i, dy + j, sc) }
            }
        }
    }
    func blitFull(_ src: PixImg, dx: Int, dy: Int) {
        blit(src, sx: 0, sy: 0, sw: src.w, sh: src.h, dx: dx, dy: dy)
    }
    func fillRect(_ x: Int, _ y: Int, _ rw: Int, _ rh: Int, _ c: RGBA) {
        for j in 0..<rh { for i in 0..<rw { set(x + i, y + j, c) } }
    }
    func strokeRect(_ x: Int, _ y: Int, _ rw: Int, _ rh: Int, _ c: RGBA) {
        for i in 0..<rw { set(x + i, y, c); set(x + i, y + rh - 1, c) }
        for j in 0..<rh { set(x, y + j, c); set(x + rw - 1, y + j, c) }
    }
    func upscale(_ s: Int) -> PixImg {
        let out = PixImg(w: w * s, h: h * s)
        for y in 0..<h {
            for x in 0..<w {
                let c = get(x, y)
                if c.a == 0 { continue }
                for dy in 0..<s { for dx in 0..<s { out.set(x * s + dx, y * s + dy, c) } }
            }
        }
        return out
    }
    func makeCG() -> CGImage? {
        var premul = [UInt8](repeating: 0, count: px.count)
        for i in stride(from: 0, to: px.count, by: 4) {
            let a = Int(px[i+3])
            premul[i]   = UInt8((Int(px[i]) * a + 127) / 255)
            premul[i+1] = UInt8((Int(px[i+1]) * a + 127) / 255)
            premul[i+2] = UInt8((Int(px[i+2]) * a + 127) / 255)
            premul[i+3] = UInt8(a)
        }
        let cs = CGColorSpaceCreateDeviceRGB()
        let info = CGImageAlphaInfo.premultipliedLast.rawValue | CGBitmapInfo.byteOrder32Big.rawValue
        guard let prov = CGDataProvider(data: Data(premul) as CFData) else { return nil }
        return CGImage(width: w, height: h, bitsPerComponent: 8, bitsPerPixel: 32, bytesPerRow: w * 4,
                       space: cs, bitmapInfo: CGBitmapInfo(rawValue: info), provider: prov,
                       decode: nil, shouldInterpolate: false, intent: .defaultIntent)
    }
    func save(_ path: String) {
        guard let cg = makeCG() else { fatalError("Failed CGImage for \(path)") }
        let url = URL(fileURLWithPath: path) as CFURL
        guard let dest = CGImageDestinationCreateWithURL(url, "public.png" as CFString, 1, nil) else { fatalError("Failed dest \(path)") }
        CGImageDestinationAddImage(dest, cg, nil)
        CGImageDestinationFinalize(dest)
    }
}

func hashInt(_ x: Int, _ y: Int, _ seed: Int) -> Int {
    var n = x &* 374761393 &+ y &* 668265263 &+ seed &* 1442695041
    n = (n ^ (n >> 13)) &* 1274126177
    return abs(n ^ (n >> 16))
}

// ============================================================================
// PACK A: STARDEW-VALLEY STYLE SEAMLESS FARM TILLED SOIL (DRY & WET — 16-TILE)
// 128 x 128 px (4x4 grid of 32x32 tiles)
// Tile index = mask = (N?1:0) | (E?2:0) | (S?4:0) | (W?8:0)
// Grid position: col = mask % 4, row = mask / 4 (top-down!)
// Connected edges go 100% flush to pixel 0/31 -> ZERO GAPS between adjacent farm tiles!
// ============================================================================
func buildFarmSoil16Tile(wet: Bool) -> PixImg {
    let sheet = PixImg(w: 128, h: 128, fill: .clear)

    // Exact 01A harmonious earthy loam palette (NO pure black #000000!)
    let cOutline  = wet ? RGBA(0x1E151B) : RGBA(0x3B251E)
    let cDeep     = wet ? RGBA(0x2F1E20) : RGBA(0x5A3928)
    let cFurrow   = wet ? RGBA(0x412926) : RGBA(0x744B32)
    let cMid      = wet ? RGBA(0x59392E) : RGBA(0x946542)
    let cLight    = wet ? RGBA(0x704B3A) : RGBA(0xAE7C52)
    let cHi       = wet ? RGBA(0x885F47) : RGBA(0xC69666)
    let cPebble   = wet ? RGBA(0x634843) : RGBA(0xBBA48A) // tiny sunlit loam fleck

    for mask in 0..<16 {
        let hasN = (mask & 1) != 0
        let hasE = (mask & 2) != 0
        let hasS = (mask & 4) != 0
        let hasW = (mask & 8) != 0

        let ox = (mask % 4) * 32
        let oy = (mask / 4) * 32

        // First compute organic soil occupancy mask for this 32x32 tile
        // Connected sides reach flush to 0..31! Exposed sides inset by 3px with subtle pixel-wobble + rounded outer corners!
        var inside = Array(repeating: Array(repeating: false, count: 32), count: 32)
        for y in 0..<32 {
            for x in 0..<32 {
                // Organic edge wobble on exposed edges (deterministic & symmetric across edges!)
                let wN = hasN ? 0 : (2 + ((hashInt(x / 3, 11, 7) % 3 == 0) ? 1 : 0))
                let wS = hasS ? 0 : (2 + ((hashInt(x / 3, 29, 13) % 3 == 0) ? 1 : 0))
                let wW = hasW ? 0 : (2 + ((hashInt(17, y / 3, 19) % 3 == 0) ? 1 : 0))
                let wE = hasE ? 0 : (2 + ((hashInt(23, y / 3, 29) % 3 == 0) ? 1 : 0))

                var ok = (y >= wN && y <= 31 - wS && x >= wW && x <= 31 - wE)

                // Round outer convex corners cleanly (Stardew-style soft soil patch corners!)
                if ok && !hasN && !hasW {
                    let dx = 5 - x, dy = 5 - y
                    if dx > 0 && dy > 0 && (dx + dy > 4) { ok = false }
                }
                if ok && !hasN && !hasE {
                    let dx = x - 26, dy = 5 - y
                    if dx > 0 && dy > 0 && (dx + dy > 4) { ok = false }
                }
                if ok && !hasS && !hasW {
                    let dx = 5 - x, dy = y - 26
                    if dx > 0 && dy > 0 && (dx + dy > 4) { ok = false }
                }
                if ok && !hasS && !hasE {
                    let dx = x - 26, dy = y - 26
                    if dx > 0 && dy > 0 && (dx + dy > 4) { ok = false }
                }
                inside[y][x] = ok
            }
        }

        // Helper checking inside with neighbor continuation across connected boundaries
        func isSoil(_ x: Int, _ y: Int) -> Bool {
            if y < 0 { return hasN }
            if y >= 32 { return hasS }
            if x < 0 { return hasW }
            if x >= 32 { return hasE }
            return inside[y][x]
        }

        for y in 0..<32 {
            for x in 0..<32 {
                if !inside[y][x] { continue }

                // Distance to exposed edges (in pixels)
                let edgeN = !isSoil(x, y - 1)
                let edgeS = !isSoil(x, y + 1)
                let edgeW = !isSoil(x - 1, y)
                let edgeE = !isSoil(x + 1, y)
                let edgeN2 = !isSoil(x, y - 2)
                let edgeS2 = !isSoil(x, y + 2)
                let edgeW2 = !isSoil(x - 2, y)
                let edgeE2 = !isSoil(x + 2, y)

                // Crisp dark earthy outer outline (ONLY on exposed perimeter — 0px on connected sides!)
                if edgeN || edgeS || edgeW || edgeE {
                    // South & East outer rim slightly darker for top-left sun depth
                    let c = (edgeS || edgeE) ? cOutline : cDeep
                    sheet.set(ox + x, oy + y, c)
                    continue
                }

                // Inner raised soil lip right inside exposed perimeter (Stardew-style beveled bed border)
                if edgeN2 || edgeW2 {
                    sheet.set(ox + x, oy + y, (hashInt(x, y, 41) % 3 == 0) ? cHi : cLight)
                    continue
                }
                if edgeS2 || edgeE2 {
                    sheet.set(ox + x, oy + y, (hashInt(x, y, 53) % 3 == 0) ? cDeep : cFurrow)
                    continue
                }

                // Interior continuous Stardew-style horizontal plowed furrows (8px repeating pitch -> 4 furrows per 32px tile!)
                // Wraps seamlessly across ALL N/E/S/W tile edges!
                let wave = (hashInt(x / 4, y / 8, 71) % 3) - 1 // subtle hand-hoed organic clod shift (-1..+1)
                let rowInFurrow = (y + (wave > 0 && x % 4 < 2 ? 1 : 0)) & 7

                var col: RGBA
                switch rowInFurrow {
                case 0: // Deep furrow shadow groove
                    col = (hashInt(x, y, 101) % 5 == 0) ? cDeep : cFurrow
                case 1: // Furrow lower slope
                    col = (hashInt(x, y, 103) % 4 == 0) ? cFurrow : cMid
                case 2: // Sunlit ridge crest (top-left light!)
                    let h = hashInt(x, y, 107) % 10
                    col = (h < 3) ? cHi : ((h < 8) ? cLight : cMid)
                case 3: // Sunlit ridge body
                    let h = hashInt(x, y, 109) % 10
                    col = (h == 0) ? cHi : ((h < 6) ? cLight : cMid)
                case 4: // Mid ridge
                    let h = hashInt(x, y, 113) % 10
                    col = (h < 2) ? cLight : ((h < 8) ? cMid : cFurrow)
                case 5: // Ridge lower shoulder
                    col = (hashInt(x, y, 127) % 3 == 0) ? cFurrow : cMid
                case 6: // Shaded trough upper
                    col = (hashInt(x, y, 131) % 3 == 0) ? cDeep : cFurrow
                default: // Trough bottom
                    col = (hashInt(x, y, 137) % 2 == 0) ? cDeep : cFurrow
                }

                // Subtle organic tilled clod speckles & rare tiny loam flecks (never noisy!)
                let clod = hashInt(x / 2, y / 2, 211) % 37
                if clod == 0 && (rowInFurrow == 2 || rowInFurrow == 3) {
                    col = cPebble
                } else if clod == 1 && (rowInFurrow == 6 || rowInFurrow == 7) {
                    col = cDeep
                }

                sheet.set(ox + x, oy + y, col)
            }
        }
    }
    return sheet
}

// ============================================================================
// PACK B: MULTI-DIRECTIONAL 01A MODULAR STONE STAIRS (EAST & WEST — 3T & 4T)
// Built directly from the EXACT 01A limestone colors & grain of MODULAR_Stairs_01A_Standard3T_96x88!
// Side-facing stairs (climbs Left->Right for East, Right->Left for West) with authentic
// top-left 01A sunlight, stepped stone slabs, risers, dark navy crevices & mossy rock borders!
// ============================================================================
func buildSideStairs01A(srcStairs: PixImg, climbsRight: Bool, steps: Int, widthTiles: Int) -> PixImg {
    let W = widthTiles * 32
    let H = 96 // 3 tiles tall (1 tile = 32px N cheek wall/margin, 1.5 tiles = 48px wide walkable staircase, S cheek wall)
    let out = PixImg(w: W, h: H, fill: .clear)

    // Exact 01A Limestone & Shadow Ramp (identical hexes to Pack_Overworld_01A_32px!)
    let cCrevice = RGBA(0x131932)
    let cShadow3 = RGBA(0x23263C)
    let cShadow2 = RGBA(0x37374A)
    let cShadow1 = RGBA(0x524D58)
    let cMidDark = RGBA(0x726A6A)
    let cMid     = RGBA(0x948B81)
    let cStone   = RGBA(0xAFA594)
    let cLight   = RGBA(0xC9BFAE)
    let cSunHi   = RGBA(0xDFD6C5)

    // Sample authentic limestone stone texture patch from original N-S stairs top landing (x=10..84, y=2..14)
    func sampleLimestone(_ sx: Int, _ sy: Int) -> RGBA {
        let tx = 10 + (abs(sx) % 72)
        let ty = 2 + (abs(sy) % 12)
        let c = srcStairs.get(tx, ty)
        return c.a > 0 ? c : cStone
    }

    // Stair geometry:
    // Organic ascending side-view staircase! As step s climbs 0..(steps-1), the whole staircase
    // gently rises upward by ~2px per step so the eye INSTANTLY reads upward elevation climb!
    // Walkable corridor height = 50px (~1.56 tiles — plenty wide for Chí Tham!), framed by chunky
    // organic 01A limestone cheek boulders on North & South edges (matching original N-S stairs!).
    let marginL = 6
    let marginR = 6
    let spanW = W - marginL - marginR
    let stepW = spanW / steps
    let maxRise = steps * 2 // e.g. 5 steps -> 10px gentle ascent, 7 steps -> 14px ascent

    func mapX(_ lx: Int) -> Int { climbsRight ? lx : (W - 1 - lx) }
    func stepRise(_ s: Int) -> Int { Int(round(Double(s) * Double(maxRise) / Double(max(1, steps - 1)))) }

    // 1. Draw stepped ascending staircase (risers + organic sunlit limestone treads)
    let baseTreadTop = 26 // y at lowest step (climbs UP to baseTreadTop - maxRise at top step!)
    let treadH = 48

    // Draw low landing (left, lx=0..<marginL) & high landing (right, lx=W-marginR..<W)
    for lx in 0..<marginL {
        let x = mapX(lx)
        let y0 = baseTreadTop, y1 = baseTreadTop + treadH
        for y in y0...y1 {
            let fade = (lx == 0 && (hashInt(lx, y / 3, 11) % 3 == 0))
            if fade { continue }
            var c = sampleLimestone(x, y)
            if y <= y0 + 2 { c = cLight }
            if y >= y1 - 1 { c = cMid }
            out.set(x, y, c)
        }
    }
    for lx in (W - marginR)..<W {
        let x = mapX(lx)
        let y0 = baseTreadTop - maxRise, y1 = y0 + treadH
        for y in y0...y1 {
            let fade = (lx == W - 1 && (hashInt(lx, y / 3, 17) % 3 == 0))
            if fade { continue }
            var c = sampleLimestone(x + 19, y + 7)
            if y <= y0 + 1 { c = cSunHi }
            if y >= y1 - 1 { c = cMid }
            out.set(x, y, c)
        }
    }

    // Draw each ascending limestone step + chunky 3D cheek boulders along North & South!
    for s in 0..<steps {
        let x0 = marginL + s * stepW
        let x1 = (s == steps - 1) ? (W - marginR) : (marginL + (s + 1) * stepW)
        let wStep = x1 - x0
        let rise = stepRise(s)
        let yTop = baseTreadTop - rise
        let yBot = yTop + treadH

        // A. North rocky retaining stones (irregular organic boulder tops, 7..10px tall)
        for lx in x0..<x1 {
            let x = mapX(lx)
            let localX = lx - x0
            let stoneBump = (hashInt(s * 7 + localX / 6, 3, 41) % 3) // 0..2px organic boulder height
            let wallTop = max(2, yTop - 7 - stoneBump)
            let joint = (localX == 0 || localX == wStep / 2)
            for y in wallTop..<yTop {
                let d = y - wallTop
                var col: RGBA
                if d == 0 { col = cShadow3 }
                else if joint && d > 0 { col = (d <= 2) ? cShadow1 : cShadow2 }
                else if d == 1 { col = cSunHi }
                else if d == 2 { col = cLight }
                else if d <= 4 { col = cStone }
                else if d <= 6 { col = cMidDark }
                else { col = cShadow2 }
                out.set(x, y, col)
            }
        }

        // B. Walkable limestone tread + crisp chipped vertical riser
        for y in yTop...yBot {
            let chip = (hashInt(s * 17, y / 4, 89) % 3) - 1
            let riserW = 5
            let dySlab = y - yTop
            let mortarY = (dySlab == 16 || dySlab == 33)
            let mortarCrack = mortarY && ((hashInt(s * 5 + y, y, 59) % 4) != 0)

            for lx in x0..<x1 {
                let x = mapX(lx)
                let dxFromLow = lx - x0
                let effDx = dxFromLow + chip

                var col: RGBA
                if effDx < 0 {
                    col = cShadow2
                } else if effDx == 0 {
                    col = cCrevice
                } else if effDx < riserW {
                    if climbsRight {
                        if effDx == 1 { col = cShadow2 }
                        else if effDx == 2 { col = (hashInt(x, y / 2, 17) % 3 == 0) ? cShadow1 : cMidDark }
                        else if effDx == 3 { col = cMidDark }
                        else { col = cMid }
                    } else {
                        if effDx == 1 { col = cShadow3 }
                        else if effDx == 2 { col = cShadow2 }
                        else if effDx == 3 { col = (hashInt(x, y / 2, 19) % 3 == 0) ? cShadow2 : cShadow1 }
                        else { col = cMidDark }
                    }
                } else if effDx == riserW {
                    col = (hashInt(x, y, 23) % 4 == 0) ? cLight : cSunHi
                } else if effDx == riserW + 1 {
                    col = cLight
                } else {
                    col = sampleLimestone(x + s * 13, y + s * 9)
                    if dySlab <= 1 { col = cShadow1 }
                    else if dySlab == 2 { col = cMid }
                    else if (yBot - y) == 0 { col = cMidDark }
                    else if dxFromLow >= wStep - 2 { col = cMid }
                }

                if mortarCrack && effDx > riserW {
                    col = (effDx == riserW + 1) ? cMid : cShadow1
                }
                out.set(x, y, col)
            }
        }

        // C. South 3D rocky stepped skirt / cliff cheek face (chunky boulders dropping down!)
        for lx in x0..<x1 {
            let x = mapX(lx)
            let localX = lx - x0
            let footDrop = 13 + (hashInt(s * 11 + localX / 5, 9, 67) % 4) // 13..16px organic boulder base
            let wallBot = min(H - 2, yBot + footDrop)
            let joint = (localX == 0 || localX == wStep / 2 || (localX == wStep - 1))
            for y in (yBot + 1)...wallBot {
                let d = y - (yBot + 1)
                var col: RGBA
                if y == wallBot { col = cCrevice }
                else if d == 0 { col = cSunHi }
                else if d == 1 { col = joint ? cMid : cLight }
                else if d == 2 { col = joint ? cShadow1 : cStone }
                else if d <= 5 { col = joint ? cShadow2 : ((hashInt(x / 2, y / 2, 73) % 3 == 0) ? cMid : cMidDark) }
                else if d <= 9 { col = joint ? cShadow3 : ((hashInt(x / 2, y / 2, 79) % 3 == 0) ? cShadow1 : cShadow2) }
                else if d <= 12 { col = (hashInt(x / 2, y / 2, 83) % 2 == 0) ? cShadow2 : cShadow3 }
                else { col = cShadow3 }
                out.set(x, y, col)
            }
        }
    }

    return out
}

// ============================================================================
// PACK C: MODULAR EXPANDABLE WOODEN ARCH BRIDGE (HORIZONTAL & VERTICAL)
// Derived 100% PIXEL-EXACT from wildernessObjectsBridgeWoodenArchHorizontalBase/Above
// and wildernessObjectsBridgeWoodenArchVerticalBase!
// ============================================================================
func buildModularArchBridge(packRoot: String) {
    let bDir = "\(packRoot)/03_Bridges"
    guard let horBase  = PixImg.load("\(bDir)/wildernessObjectsBridgeWoodenArchHorizontalBase.png"),
          let horAbove = PixImg.load("\(bDir)/wildernessObjectsBridgeWoodenArchHorizontalAbove.png"),
          let vertBase = PixImg.load("\(bDir)/wildernessObjectsBridgeWoodenArchVerticalBase.png") else {
        fatalError("Could not load original ArchBridge textures!")
    }

    // HORIZONTAL ARCH BRIDGE (orig 128x96 Base, 128x64 Above):
    // Columns x = 48..79 (32px wide) are the exact level crest of the wooden arch!
    // Check W (x=0..63, 64x96), Mid (32x96 seamlessly derived from x=48..79), E (x=64..127, 64x96)!
    // Wait: to guarantee ZERO seam between W (ends at x=63) -> Mid (starts matching x=64, ends matching x=63) -> E (starts at x=64):
    // In Mid (32px wide, i = 0..31):
    //   Left half  i = 0..15  <- source x = 64..79 (exact continuation of W's right edge x=63!)
    //   Right half i = 16..31 <- source x = 48..63 (exact lead-in to E's left edge x=64!)
    // Wait: let's check continuity at the internal seam i=15 (src x=79) -> i=16 (src x=48)!
    // Even cleaner: because the arch crest is symmetric around x=64, check pixel heights at x=48 vs x=64 vs x=79!
    // At x=54..73 (20px), the curve is completely flat (within 0..1px!).
    // So if we take source columns x = 56..71 (16px dead-flat peak, 1 full baluster bay!) repeated TWICE (16px + 16px = 32px)
    // with W = x=0..55 (56px) padded? No, keep 32px tile alignment:
    //   W = x=0..63 (64px = 2 tiles, ends at EXACT flat peak x=63!)
    //   Mid = [x=64..71 (8px)] + [x=56..71 (16px)] + [x=56..63 (8px)] = 32px!
    //   Check ALL 3 seams:
    //     W right edge (x=63) -> Mid left edge (x=64): EXACT ORIGINAL ADJACENT PIXELS (0px error!)
    //     Mid internal seam 1 (x=71) -> (x=56): BOTH are at exact flat peak height & exact 16px baluster spacing!
    //     Mid right edge (x=63) -> E left edge (x=64): EXACT ORIGINAL ADJACENT PIXELS (0px error!)
    //     Mid right edge (x=63) -> Next Mid left edge (x=64): EXACT ORIGINAL ADJACENT PIXELS (0px error!)
    // GENIUS!! ZERO SEAM ANYWHERE — W+E = ORIGINAL 128px BRIDGE, W+Mid*N+E = ANY WIDTH!!

    func sliceHor(_ src: PixImg, isPillar: Bool = false) -> (PixImg, PixImg, PixImg) {
        let wImg = PixImg(w: 64, h: src.h)
        wImg.blit(src, sx: 0, sy: 0, sw: 64, sh: src.h, dx: 0, dy: 0)

        let eImg = PixImg(w: 64, h: src.h)
        eImg.blit(src, sx: 64, sy: 0, sw: 64, sh: src.h, dx: 0, dy: 0)

        let mImg = PixImg(w: 32, h: src.h)
        // [0..7] from src[64..71], [8..23] from src[56..71], [24..31] from src[56..63]
        mImg.blit(src, sx: 64, sy: 0, sw: 8,  sh: src.h, dx: 0,  dy: 0)
        mImg.blit(src, sx: 56, sy: 0, sw: 16, sh: src.h, dx: 8,  dy: 0)
        mImg.blit(src, sx: 56, sy: 0, sw: 8,  sh: src.h, dx: 24, dy: 0)

        // Optional oak support piling extending down into water on long spans
        if isPillar && src.h == 96 {
            let cDark = RGBA(0x2B1714)
            let cMid  = RGBA(0x4D2A1E)
            let cWood = RGBA(0x78452A)
            let cLit  = RGBA(0xA6683C)
            let cFoam = RGBA(0x6BC4D6)
            let cFoamHi = RGBA(0xE6F7FF)
            // Sturdy wooden pier post centered at x = 11..20 from underside beam y=75 down to y=93
            for y in 74...93 {
                for x in 12...19 {
                    if mImg.get(x, y).a > 0 && y < 78 { continue }
                    var c: RGBA
                    if x == 12 || x == 19 || y == 93 { c = cDark }
                    else if x == 13 { c = cLit }
                    else if x <= 16 { c = (y % 5 == 0) ? cMid : cWood }
                    else { c = cMid }
                    mImg.set(x, y, c)
                }
            }
            // Crisp sapphire water ripple collar around piling base (y = 92..94)
            for x in 10...21 {
                if x >= 11 && x <= 20 { mImg.set(x, 93, cFoam) }
                if x == 12 || x == 13 || x == 17 || x == 18 { mImg.set(x, 92, cFoamHi) }
                if x == 10 || x == 21 { mImg.set(x, 94, cFoam) }
            }
        }
        return (wImg, mImg, eImg)
    }

    let (hbW, hbMid, hbE) = sliceHor(horBase, isPillar: false)
    let (_, hbMidPillar, _) = sliceHor(horBase, isPillar: true)
    let (haW, haMid, haE) = sliceHor(horAbove, isPillar: false)

    hbW.save("\(bDir)/MODULAR_ArchBridge_01A_Hor_W_Base.png")
    hbMid.save("\(bDir)/MODULAR_ArchBridge_01A_Hor_Mid_Base.png")
    hbMidPillar.save("\(bDir)/MODULAR_ArchBridge_01A_Hor_MidPillar_Base.png")
    hbE.save("\(bDir)/MODULAR_ArchBridge_01A_Hor_E_Base.png")
    haW.save("\(bDir)/MODULAR_ArchBridge_01A_Hor_W_Above.png")
    haMid.save("\(bDir)/MODULAR_ArchBridge_01A_Hor_Mid_Above.png")
    haE.save("\(bDir)/MODULAR_ArchBridge_01A_Hor_E_Above.png")

    // VERTICAL ARCH BRIDGE (orig 128x128):
    // Top = y=0..63 (64px = 2 tiles), Mid = y=48..79 (32px = 1 tile straight planks+railings), Bot = y=64..127 (64px = 2 tiles)
    let vbTop = PixImg(w: 128, h: 64)
    vbTop.blit(vertBase, sx: 0, sy: 0, sw: 128, sh: 64, dx: 0, dy: 0)
    let vbMid = PixImg(w: 128, h: 32)
    vbMid.blit(vertBase, sx: 0, sy: 48, sw: 128, sh: 32, dx: 0, dy: 0)
    let vbBot = PixImg(w: 128, h: 64)
    vbBot.blit(vertBase, sx: 0, sy: 64, sw: 128, sh: 64, dx: 0, dy: 0)

    vbTop.save("\(bDir)/MODULAR_ArchBridge_01A_Vert_Top_Base.png")
    vbMid.save("\(bDir)/MODULAR_ArchBridge_01A_Vert_Mid_Base.png")
    vbBot.save("\(bDir)/MODULAR_ArchBridge_01A_Vert_Bot_Base.png")
}

// ============================================================================
// RUN ALL GENERATORS + RENDER PREVIEW_30 (2x PIXEL ZOOM AUDIT SHEET)
// ============================================================================
let packRoot = "/Users/minhdak/RenderMap/map-he-thong-gameplay/RenderMap/ArtSource/CleanSlate_V2/Pack_Overworld_01A_32px"
let tilesDir = "\(packRoot)/01_Tiles"
let bridgesDir = "\(packRoot)/03_Bridges"
let chiThamPath = "/Users/minhdak/RenderMap/Assets/_Project/Art/Characters/chitham_8dir_walk_32x64_PPU32.png"

// 1. Build Stardew-Valley Style Farm Soil 16-tile (Dry & Wet)
let soilDry = buildFarmSoil16Tile(wet: false)
let soilWet = buildFarmSoil16Tile(wet: true)
soilDry.save("\(tilesDir)/FARM_Soil_01A_Dry_16tile.png")
soilWet.save("\(tilesDir)/FARM_Soil_01A_Wet_16tile.png")
print("Saved FARM_Soil_01A_Dry_16tile.png & Wet_16tile.png (128x128)")

// 2. Build Multi-Directional 01A Modular Stone Stairs (East & West, 3T & 4T)
guard let srcStairs = PixImg.load("\(tilesDir)/MODULAR_Stairs_01A_Standard3T_96x88.png") else {
    fatalError("Missing MODULAR_Stairs_01A_Standard3T_96x88.png")
}
let stEast3 = buildSideStairs01A(srcStairs: srcStairs, climbsRight: true,  steps: 5, widthTiles: 4)
let stWest3 = buildSideStairs01A(srcStairs: srcStairs, climbsRight: false, steps: 5, widthTiles: 4)
let stEast4 = buildSideStairs01A(srcStairs: srcStairs, climbsRight: true,  steps: 7, widthTiles: 5)
let stWest4 = buildSideStairs01A(srcStairs: srcStairs, climbsRight: false, steps: 7, widthTiles: 5)
stEast3.save("\(tilesDir)/MODULAR_Stairs_01A_East_3T_128x96.png")
stWest3.save("\(tilesDir)/MODULAR_Stairs_01A_West_3T_128x96.png")
stEast4.save("\(tilesDir)/MODULAR_Stairs_01A_East_4T_160x96.png")
stWest4.save("\(tilesDir)/MODULAR_Stairs_01A_West_4T_160x96.png")
print("Saved East/West 3T & 4T Modular 01A Stone Stairs!")

// 3. Build Expandable Modular Wooden Arch Bridge Pack
buildModularArchBridge(packRoot: packRoot)
print("Saved Modular Expandable Wooden Arch Bridge Pack (Hor W/Mid/MidPillar/E Base+Above + Vert Top/Mid/Bot)!")

// 4. Render PREVIEW_30_NewModularPacks_01A_2x.png IN ACTION!
guard let grass = PixImg.load("\(tilesDir)/wildernessTilesGrass.png"),
      let water = PixImg.load("\(tilesDir)/wildernessTilesCliffsWater.png"),
      let cliffsG = PixImg.load("\(tilesDir)/wildernessTilesCliffsGrass.png"),
      let chiTham = PixImg.load(chiThamPath),
      let hbW = PixImg.load("\(bridgesDir)/MODULAR_ArchBridge_01A_Hor_W_Base.png"),
      let hbM = PixImg.load("\(bridgesDir)/MODULAR_ArchBridge_01A_Hor_Mid_Base.png"),
      let hbP = PixImg.load("\(bridgesDir)/MODULAR_ArchBridge_01A_Hor_MidPillar_Base.png"),
      let hbE = PixImg.load("\(bridgesDir)/MODULAR_ArchBridge_01A_Hor_E_Base.png"),
      let haW = PixImg.load("\(bridgesDir)/MODULAR_ArchBridge_01A_Hor_W_Above.png"),
      let haM = PixImg.load("\(bridgesDir)/MODULAR_ArchBridge_01A_Hor_Mid_Above.png"),
      let haE = PixImg.load("\(bridgesDir)/MODULAR_ArchBridge_01A_Hor_E_Above.png") else {
    fatalError("Missing preview source images")
}

// Scene 1: Seamless Stardew-style Farm Soil (Dry + Wet + isolated 1x1 + L-shape + 5x3 plot) on 01A Grass! (14x7 tiles = 448x224)
let sFarm = PixImg(w: 14 * 32, h: 7 * 32)
for r in 0..<7 {
    for c in 0..<14 {
        sFarm.blit(grass, sx: (1 + (c + r) % 2) * 32, sy: (1 + (c * 3 + r) % 2) * 32, sw: 32, sh: 32, dx: c * 32, dy: r * 32)
    }
}
// Build soil layout: Dry 5x3 (c=1..5, r=1..3), Wet 4x3 (c=7..10, r=1..3), Isolated 1x1 (c=12, r=1), L-shape (c=1..3, r=5; c=3, r=4)
var farmMap = Array(repeating: Array(repeating: 0, count: 14), count: 7) // 0=none, 1=dry, 2=wet
for r in 1...3 { for c in 1...5 { farmMap[r][c] = 1 } }
for r in 1...3 { for c in 7...10 { farmMap[r][c] = 2 } }
farmMap[1][12] = 1
farmMap[3][12] = 2
farmMap[5][1] = 1; farmMap[5][2] = 1; farmMap[5][3] = 1; farmMap[5][4] = 2; farmMap[5][5] = 2
farmMap[5][7] = 1; farmMap[5][8] = 1; farmMap[5][9] = 1; farmMap[5][10] = 1

for r in 0..<7 {
    for c in 0..<14 {
        let v = farmMap[r][c]
        if v == 0 { continue }
        var mask = 0
        if r > 0 && farmMap[r-1][c] > 0 { mask |= 1 }
        if c < 13 && farmMap[r][c+1] > 0 { mask |= 2 }
        if r < 6 && farmMap[r+1][c] > 0 { mask |= 4 }
        if c > 0 && farmMap[r][c-1] > 0 { mask |= 8 }
        let sh = (v == 1) ? soilDry : soilWet
        sFarm.blit(sh, sx: (mask % 4) * 32, sy: (mask / 4) * 32, sw: 32, sh: 32, dx: c * 32, dy: r * 32)
    }
}
sFarm.blit(chiTham, sx: 0, sy: 0, sw: 32, sh: 64, dx: 6 * 32, dy: 2 * 32 - 12)

// Scene 2: Expanded 12-tile Modular Arch Bridge spanning wide Sapphire River + Chí Tham crossing! (14x7 tiles = 448x224)
let sBridge = PixImg(w: 14 * 32, h: 7 * 32)
for r in 0..<7 {
    for c in 0..<14 {
        if c <= 1 || c >= 12 {
            sBridge.blit(grass, sx: (1 + (c + r) % 2) * 32, sy: (1 + (c * 3 + r) % 2) * 32, sw: 32, sh: 32, dx: c * 32, dy: r * 32)
        } else if c == 2 {
            sBridge.blit(water, sx: 1 * 32, sy: 2 * 32, sw: 32, sh: 32, dx: c * 32, dy: r * 32)
        } else if c == 11 {
            sBridge.blit(water, sx: 4 * 32, sy: 2 * 32, sw: 32, sh: 32, dx: c * 32, dy: r * 32)
        } else {
            sBridge.blit(water, sx: 2 * 32, sy: 2 * 32, sw: 32, sh: 32, dx: c * 32, dy: r * 32)
        }
    }
}
// Place 12-tile expanded Arch Bridge (x=1..12, y=2..4): W(2t) + 8 Mid tiles (with pillars!) + E(2t)
let bx = 1 * 32, by = 2 * 32 - 8
sBridge.blitFull(hbW, dx: bx, dy: by)
for i in 0..<8 {
    let seg = (i == 2 || i == 5) ? hbP : hbM
    sBridge.blitFull(seg, dx: bx + 64 + i * 32, dy: by)
}
sBridge.blitFull(hbE, dx: bx + 64 + 8 * 32, dy: by)
// Put Chí Tham walking ON the bridge (behind Above front railing!)
sBridge.blit(chiTham, sx: 0, sy: 0, sw: 32, sh: 64, dx: 6 * 32 + 12, dy: by + 4)
// Draw Above front railing ON TOP of Chí Tham's legs (EXACT +32px alignment!)
sBridge.blitFull(haW, dx: bx, dy: by + 32)
for i in 0..<8 { sBridge.blitFull(haM, dx: bx + 64 + i * 32, dy: by + 32) }
sBridge.blitFull(haE, dx: bx + 64 + 8 * 32, dy: by + 32)

// Scene 3: Multi-Directional 01A Stone Stairs (East 3T + South 3T + West 3T) on grass/cliffs! (14x7 tiles = 448x224)
let sStairs = PixImg(w: 14 * 32, h: 7 * 32)
for r in 0..<7 {
    for c in 0..<14 {
        sStairs.blit(grass, sx: (1 + (c + r) % 2) * 32, sy: (1 + (c * 3 + r) % 2) * 32, sw: 32, sh: 32, dx: c * 32, dy: r * 32)
    }
}
// Left: East-climbing 3T stairs (4x3) | Middle: Original N-S 3T stairs (3x2.75) | Right: West-climbing 3T stairs (4x3)
sStairs.blitFull(stEast3, dx: 16, dy: 56)
sStairs.blitFull(srcStairs, dx: 176, dy: 60)
sStairs.blitFull(stWest3, dx: 304, dy: 56)
sStairs.blit(chiTham, sx: 0, sy: 0, sw: 32, sh: 64, dx: 52, dy: 64)
sStairs.blit(chiTham, sx: 0, sy: 0, sw: 32, sh: 64, dx: 208, dy: 64)

// Compose 2x Zoom Verification Board!
let f2 = sFarm.upscale(2)    // 896 x 448
let b2 = sBridge.upscale(2)  // 896 x 448
let t2 = sStairs.upscale(2)  // 896 x 448
let soilDry2 = soilDry.upscale(2) // 256x256
let soilWet2 = soilWet.upscale(2) // 256x256

let board = PixImg(w: 1848, h: 980, fill: RGBA(0x0E121E))
board.blitFull(f2, dx: 20, dy: 44)
board.strokeRect(20, 44, f2.w, f2.h, RGBA(0x76E8AE))

board.blitFull(b2, dx: 932, dy: 44)
board.strokeRect(932, 44, b2.w, b2.h, RGBA(0x6BC4D6))

board.blitFull(t2, dx: 20, dy: 512)
board.strokeRect(20, 512, t2.w, t2.h, RGBA(0xF0C86E))

// Bottom-right: raw 16-tile Dry & Wet Farm Soil Atlas (2x)
board.fillRect(932, 512, 896, 448, RGBA(0x161C2C))
board.strokeRect(932, 512, 896, 448, RGBA(0x465878))
board.blitFull(soilDry2, dx: 1020, dy: 608)
board.strokeRect(1020, 608, 256, 256, RGBA(0xC69666))
board.blitFull(soilWet2, dx: 1460, dy: 608)
board.strokeRect(1460, 608, 256, 256, RGBA(0x6BC4D6))

let prevPath = "\(packRoot)/PREVIEW_30_NewModularPacks_01A_2x.png"
board.save(prevPath)
print("Saved \(prevPath)")
