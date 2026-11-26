import Foundation
import CoreGraphics
import ImageIO

struct RGBA { var r: UInt8, g: UInt8, b: UInt8, a: UInt8 }

func loadImg(_ path: String) -> (w: Int, h: Int, px: [UInt8]) {
    guard let src = CGImageSourceCreateWithURL(URL(fileURLWithPath: path) as CFURL, nil),
          let cg = CGImageSourceCreateImageAtIndex(src, 0, nil) else { fatalError("Failed load \(path)") }
    let w = cg.width, h = cg.height
    var buf = [UInt8](repeating: 0, count: w * h * 4)
    let cs = CGColorSpaceCreateDeviceRGB()
    let info = CGImageAlphaInfo.premultipliedLast.rawValue | CGBitmapInfo.byteOrder32Big.rawValue
    guard let ctx = CGContext(data: &buf, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4, space: cs, bitmapInfo: info) else { fatalError() }
    ctx.draw(cg, in: CGRect(x: 0, y: 0, width: w, height: h))
    return (w, h, buf)
}

func saveImg(_ w: Int, _ h: Int, _ px: [UInt8], _ path: String) {
    let cs = CGColorSpaceCreateDeviceRGB()
    let info = CGImageAlphaInfo.premultipliedLast.rawValue | CGBitmapInfo.byteOrder32Big.rawValue
    guard let prov = CGDataProvider(data: Data(px) as CFData),
          let cg = CGImage(width: w, height: h, bitsPerComponent: 8, bitsPerPixel: 32, bytesPerRow: w * 4,
                           space: cs, bitmapInfo: CGBitmapInfo(rawValue: info), provider: prov,
                           decode: nil, shouldInterpolate: false, intent: .defaultIntent),
          let dest = CGImageDestinationCreateWithURL(URL(fileURLWithPath: path) as CFURL, "public.png" as CFString, 1, nil) else { fatalError() }
    CGImageDestinationAddImage(dest, cg, nil)
    CGImageDestinationFinalize(dest)
}

let packTiles = "/Users/minhdak/RenderMap/map-he-thong-gameplay/RenderMap/ArtSource/CleanSlate_V2/Pack_Overworld_01A_32px/01_Tiles"
let unityTiles = "/Users/minhdak/RenderMap/Assets/_Project/Art/Tilesets/Overworld_01A_32px/01_Tiles"

// 1. Build wildernessTilesGrass_MidTone01A.png: exact 1-to-1 indexed palette shift of Light Meadow -> Mid-Lush 01A Green!
//    Bridges Sunlit Meadow (#88BA56/#6FA64E) and Deep Forest (#3C6B3F/#264A3B) smoothly like Reference Image 3!
var grass = loadImg("\(packTiles)/wildernessTilesGrass.png")
let midLut: [UInt32: UInt32] = [
    0xC0DC78: 0x8AC05A,
    0xA4CE64: 0x72AE4F,
    0x88BA56: 0x5E9848,
    0x6FA64E: 0x4E8543,
    0x5E9448: 0x41743E,
    0x4B7D42: 0x35643A,
    0x3C6B3F: 0x2B5536,
    0x315A3E: 0x234733,
    0x264A3B: 0x1B3B2E,
    0x1E3D34: 0x152F28,
    0x142928: 0x102221
]

for i in stride(from: 0, to: grass.px.count, by: 4) {
    if grass.px[i + 3] == 0 { continue }
    let key = (UInt32(grass.px[i]) << 16) | (UInt32(grass.px[i+1]) << 8) | UInt32(grass.px[i+2])
    if let mapped = midLut[key] {
        grass.px[i]   = UInt8((mapped >> 16) & 0xFF)
        grass.px[i+1] = UInt8((mapped >> 8) & 0xFF)
        grass.px[i+2] = UInt8(mapped & 0xFF)
    } else {
        // Gentle fallback darken toward cool-lush mid green while preserving exact saturation
        grass.px[i]   = UInt8(max(16, Int(Double(grass.px[i]) * 0.78)))
        grass.px[i+1] = UInt8(max(30, Int(Double(grass.px[i+1]) * 0.85)))
        grass.px[i+2] = UInt8(max(24, Int(Double(grass.px[i+2]) * 0.88)))
    }
}
saveImg(grass.w, grass.h, grass.px, "\(packTiles)/wildernessTilesGrass_MidTone01A.png")
saveImg(grass.w, grass.h, grass.px, "\(unityTiles)/wildernessTilesGrass_MidTone01A.png")
print("Saved wildernessTilesGrass_MidTone01A.png")

// 2. Build wildernessTilesGrass_Tufts01A.png (256 x 64 = 8 x 2 grid of 32x32 micro ground details!)
//    Row 0 (c=0..7): Crisp little dark-lush & sunlit grass blade tufts (like Reference Image 3!)
//    Row 1 (c=0..7): Tiny white/cream meadow blossoms, tiny 01A limestone pebbles & clover sprigs!
let tw = 256, th = 64
var tpx = [UInt8](repeating: 0, count: tw * th * 4)

func setP(_ x: Int, _ y: Int, _ hex: UInt32) {
    if x < 0 || x >= tw || y < 0 || y >= th { return }
    let k = (y * tw + x) * 4
    tpx[k]   = UInt8((hex >> 16) & 0xFF)
    tpx[k+1] = UInt8((hex >> 8) & 0xFF)
    tpx[k+2] = UInt8(hex & 0xFF)
    tpx[k+3] = 255
}

func drawBlade(_ ox: Int, _ oy: Int, _ bx: Int, _ by: Int, _ h: Int, _ lean: Int, _ cBase: UInt32, _ cMid: UInt32, _ cTip: UInt32) {
    for step in 0..<h {
        let dx = (lean * step) / max(1, h - 1)
        let col = (step == 0) ? cBase : ((step == h - 1) ? cTip : cMid)
        setP(ox + bx + dx, oy + by - step, col)
    }
}

func drawTuft(_ tileC: Int, _ tileR: Int, _ cx: Int, _ cy: Int, _ dark: Bool, _ variant: Int) {
    let ox = tileC * 32, oy = tileR * 32
    let cShad: UInt32 = dark ? 0x1E3D34 : 0x264A3B
    let cBase: UInt32 = dark ? 0x2B5536 : 0x3C6B3F
    let cMid:  UInt32 = dark ? 0x41743E : 0x5E9448
    let cTip:  UInt32 = dark ? 0x6FA64E : 0xA4CE64

    // Soft pixel ground shadow at tuft root
    for dx in -3...3 { if abs(dx) <= 2 || variant % 2 == 0 { setP(ox + cx + dx, oy + cy + 1, cShad) } }
    drawBlade(ox, oy, cx - 3, cy, 4 + (variant % 2), -2, cBase, cMid, cTip)
    drawBlade(ox, oy, cx - 1, cy, 6 + (variant % 2), -1, cBase, cMid, cTip)
    drawBlade(ox, oy, cx + 1, cy, 5 + ((variant + 1) % 2), 1, cBase, cMid, cTip)
    drawBlade(ox, oy, cx + 3, cy, 4, 2, cBase, cMid, cTip)
    if variant % 2 == 1 {
        drawBlade(ox, oy, cx, cy, 7, 0, cShad, cMid, cTip)
    }
}

// Row 0: 8 varied grass tuft clusters (4 medium-dark for sunlit grass, 4 lush-deep for mid/dark grass!)
for c in 0..<8 {
    let dark = (c >= 4)
    drawTuft(c, 0, 15 + (c % 3) - 1, 18, dark, c)
    if c % 2 == 1 {
        drawTuft(c, 0, 8 + (c % 2), 23, dark, c + 1)
    }
    if c % 3 == 0 {
        drawTuft(c, 0, 22, 13, dark, c + 2)
    }
}

// Row 1: Tiny delicate white/yellow wildflowers (c=0..3) & tiny 01A limestone pebbles (c=4..7)
for c in 0..<4 {
    let ox = c * 32, oy = 32
    let positions = [(10, 14), (20, 19), (14, 24)]
    for (idx, (px, py)) in positions.enumerated() {
        if c == 0 && idx == 2 { continue }
        // tiny green stem + leaves
        setP(ox + px, oy + py + 2, 0x2B5536)
        setP(ox + px - 1, oy + py + 2, 0x41743E)
        setP(ox + px + 1, oy + py + 2, 0x41743E)
        setP(ox + px, oy + py + 1, 0x5E9448)
        // tiny crisp 2x2 blossom (white/cream or warm buttercup like Image 2 & 3!)
        let petal: UInt32 = (c >= 2 && idx % 2 == 0) ? 0xF5D260 : 0xF4F2E4
        let center: UInt32 = (c >= 2 && idx % 2 == 0) ? 0xDE8828 : 0xE6C85A
        setP(ox + px - 1, oy + py, petal)
        setP(ox + px + 1, oy + py, petal)
        setP(ox + px, oy + py - 1, petal)
        setP(ox + px, oy + py, center)
    }
}

for c in 4..<8 {
    let ox = c * 32, oy = 32
    let pebbles = [(12, 16, 4), (20, 21, 3), (15, 24, 2)]
    for (idx, (px, py, sz)) in pebbles.enumerated() {
        if c == 4 && idx > 0 { continue }
        for dy in 0..<sz {
            for dx in 0..<(sz + 1) {
                if (dx == 0 && dy == 0) || (dx == sz && dy == sz - 1) { continue }
                let col: UInt32 = (dy == 0) ? 0xDFD6C5 : ((dy == sz - 1) ? 0x524D58 : 0xAFA594)
                setP(ox + px + dx, oy + py + dy, col)
            }
        }
        for dx in 0..<sz { setP(ox + px + dx + 1, oy + py + sz, 0x37374A) }
    }
}

saveImg(tw, th, tpx, "\(packTiles)/wildernessTilesGrass_Tufts01A.png")
saveImg(tw, th, tpx, "\(unityTiles)/wildernessTilesGrass_Tufts01A.png")
print("Saved wildernessTilesGrass_Tufts01A.png")
