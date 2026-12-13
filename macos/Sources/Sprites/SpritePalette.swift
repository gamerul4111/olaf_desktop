import AppKit
import CoreGraphics
import Foundation

struct RGBA {
    let r: UInt8
    let g: UInt8
    let b: UInt8
    let a: UInt8
}

enum SpritePalette {
    static func color(for ch: UInt8) -> RGBA {
        switch ch {
        case UInt8(ascii: "S"): return RGBA(r: 20,  g: 18,  b: 22,  a: 62)
        case UInt8(ascii: "k"): return RGBA(r: 62,  g: 55,  b: 50,  a: 255)
        case UInt8(ascii: "K"): return RGBA(r: 22,  g: 19,  b: 20,  a: 255)
        case UInt8(ascii: "n"): return RGBA(r: 54,  g: 48,  b: 46,  a: 255)
        case UInt8(ascii: "e"): return RGBA(r: 84,  g: 76,  b: 70,  a: 255)
        case UInt8(ascii: "d"): return RGBA(r: 118, g: 110, b: 102, a: 255)
        case UInt8(ascii: "m"): return RGBA(r: 154, g: 146, b: 136, a: 255)
        case UInt8(ascii: "g"): return RGBA(r: 192, g: 184, b: 172, a: 255)
        case UInt8(ascii: "a"): return RGBA(r: 212, g: 204, b: 190, a: 255)
        case UInt8(ascii: "s"): return RGBA(r: 222, g: 214, b: 198, a: 255)
        case UInt8(ascii: "c"): return RGBA(r: 238, g: 232, b: 218, a: 255)
        case UInt8(ascii: "w"): return RGBA(r: 249, g: 246, b: 238, a: 255)
        case UInt8(ascii: "p"): return RGBA(r: 162, g: 138, b: 130, a: 255)
        case UInt8(ascii: "b"): return RGBA(r: 118, g: 138, b: 152, a: 255)
        case UInt8(ascii: "W"): return RGBA(r: 255, g: 255, b: 255, a: 255)
        case UInt8(ascii: "h"): return RGBA(r: 244, g: 118, b: 144, a: 255)
        case UInt8(ascii: "H"): return RGBA(r: 255, g: 202, b: 216, a: 255)
        case UInt8(ascii: "z"): return RGBA(r: 132, g: 178, b: 226, a: 255)
        case UInt8(ascii: "Z"): return RGBA(r: 222, g: 238, b: 255, a: 255)
        case UInt8(ascii: "y"): return RGBA(r: 248, g: 206, b: 92,  a: 255)
        default:                return RGBA(r: 0,   g: 0,   b: 0,   a: 0)
        }
    }

    static func drawGridIntoBuffer(
        dest: inout [UInt8], destW: Int, destH: Int,
        rows: [String], gridW: Int, gridH: Int,
        offsetX: Int, offsetY: Int, scale: Int, flipX: Bool
    ) {
        let stride = destW * 4
        let rowCount = min(rows.count, gridH)

        for y in 0..<rowCount {
            let bytes = Array(rows[y].utf8)
            let colCount = min(bytes.count, gridW)
            for x in 0..<colCount {
                let ch = bytes[x]
                if ch == UInt8(ascii: ".") || ch == UInt8(ascii: " ") { continue }
                let col = color(for: ch)
                if col.a == 0 { continue }

                let sa = Int(col.a)
                let sr = UInt8((Int(col.r) * sa) / 255)
                let sg = UInt8((Int(col.g) * sa) / 255)
                let sb = UInt8((Int(col.b) * sa) / 255)

                let drawX = flipX ? (gridW - 1 - x) : x
                let pxStart = offsetX + drawX * scale
                let pyStart = offsetY + y * scale

                for sy in 0..<scale {
                    let py = pyStart + sy
                    if py < 0 || py >= destH { continue }
                    let rowOffset = py * stride
                    for sx in 0..<scale {
                        let px = pxStart + sx
                        if px < 0 || px >= destW { continue }
                        let idx = rowOffset + px * 4
                        if sa == 255 {
                            dest[idx + 0] = sr
                            dest[idx + 1] = sg
                            dest[idx + 2] = sb
                            dest[idx + 3] = 255
                        } else {
                            let invA = 255 - sa
                            dest[idx + 0] = UInt8(Int(sr) + (Int(dest[idx + 0]) * invA) / 255)
                            dest[idx + 1] = UInt8(Int(sg) + (Int(dest[idx + 1]) * invA) / 255)
                            dest[idx + 2] = UInt8(Int(sb) + (Int(dest[idx + 2]) * invA) / 255)
                            dest[idx + 3] = UInt8(sa + (Int(dest[idx + 3]) * invA) / 255)
                        }
                    }
                }
            }
        }
    }

    static func makeCGImage(from pixels: [UInt8], width: Int, height: Int) -> CGImage? {
        let data = Data(pixels)
        guard let provider = CGDataProvider(data: data as CFData) else { return nil }
        let colorSpace = CGColorSpaceCreateDeviceRGB()
        let bitmapInfo = CGBitmapInfo(rawValue: CGImageAlphaInfo.premultipliedLast.rawValue)
        return CGImage(
            width: width,
            height: height,
            bitsPerComponent: 8,
            bitsPerPixel: 32,
            bytesPerRow: width * 4,
            space: colorSpace,
            bitmapInfo: bitmapInfo,
            provider: provider,
            decode: nil,
            shouldInterpolate: false,
            intent: .defaultIntent
        )
    }

    static let heartSmall: [String] = [
        ".......",
        ".hk.kh.",
        "hHhhhkh",
        "hhhhhhk",
        ".hhhhk.",
        "..hhk..",
        "...k..."
    ]

    static let zzzSprite: [String] = [
        ".......",
        ".ZZZZZ.",
        ".zkkZz.",
        "...Zz..",
        "..Zz...",
        ".ZZZZZ.",
        ".zzzzz."
    ]

    static let exclaimSprite: [String] = [
        "..kkk..",
        "..kyk..",
        "..kyk..",
        "..kyk..",
        "..kkk..",
        "..kyk..",
        "..kkk.."
    ]

    static let iconGrid: [String] = [
        ".k............k.",
        "kek..........kek",
        "kedk........kdek",
        "kedekkkkkkkkedek",
        "kdpwwccccccwwpdk",
        "kaccccggggccccak",
        "kagmmdmmmmmmmgak",
        "kagmWKbmmWKbmgak",
        "kagmKKbmmKKbmgak",
        "kagmmddnnmdmmgak",
        "kaagmmmnnmmmgaak",
        ".kaaagmddmgaaak.",
        "..kaaaaccaaaak..",
        "...kksssssskk...",
        ".....kkkkkk.....",
        "................"
    ]

    static func createStatusBarIcon() -> NSImage {
        let scale = 2
        let sizePx = 16 * scale
        var px = [UInt8](repeating: 0, count: sizePx * sizePx * 4)
        drawGridIntoBuffer(
            dest: &px, destW: sizePx, destH: sizePx,
            rows: iconGrid, gridW: 16, gridH: 16,
            offsetX: 0, offsetY: 0, scale: scale, flipX: false
        )
        if let cg = makeCGImage(from: px, width: sizePx, height: sizePx) {
            let img = NSImage(cgImage: cg, size: NSSize(width: 18, height: 18))
            img.isTemplate = false
            return img
        }
        return NSImage(size: NSSize(width: 18, height: 18))
    }
}
