import CoreGraphics
import Foundation

enum CatSprites {
    static let gridW = 44
    static let gridH = 34

    static func renderFrame(_ rows: [String], scale: Int, flipX: Bool, topPadPixels: Int) -> CGImage? {
        let w = gridW * scale
        let h = gridH * scale + topPadPixels
        var pixels = [UInt8](repeating: 0, count: w * h * 4)
        SpritePalette.drawGridIntoBuffer(
            dest: &pixels, destW: w, destH: h,
            rows: rows, gridW: gridW, gridH: gridH,
            offsetX: 0, offsetY: topPadPixels, scale: scale, flipX: flipX
        )
        return SpritePalette.makeCGImage(from: pixels, width: w, height: h)
    }

    private static func compose(_ baseLayer: [String], _ overlay: [String], ox: Int, oy: Int) -> [String] {
        var buf = [[UInt8]](repeating: [UInt8](repeating: UInt8(ascii: "."), count: gridW), count: gridH)

        for y in 0..<min(baseLayer.count, gridH) {
            let row = Array(baseLayer[y].utf8)
            for x in 0..<min(row.count, gridW) {
                buf[y][x] = row[x]
            }
        }

        for y in 0..<overlay.count {
            let ty = y + oy
            if ty < 0 || ty >= gridH { continue }
            let row = Array(overlay[y].utf8)
            for x in 0..<row.count {
                let tx = x + ox
                if tx < 0 || tx >= gridW { continue }
                let ch = row[x]
                if ch != UInt8(ascii: ".") {
                    buf[ty][tx] = ch
                }
            }
        }

        return buf.map { String(bytes: $0, encoding: .ascii) ?? "" }
    }

    static func buildAllFrames() -> [String: [String]] {
        var frames: [String: [String]] = [:]

        // Walking
        frames["walk_0"] = compose(CatBodies.walk0, CatHeads.right, ox: 23, oy: 7)
        frames["walk_1"] = compose(CatBodies.walk1, CatHeads.right, ox: 23, oy: 6)
        frames["walk_2"] = compose(CatBodies.walk2, CatHeads.right, ox: 23, oy: 7)
        frames["walk_3"] = compose(CatBodies.walk3, CatHeads.right, ox: 23, oy: 7)

        // Walking while looking at user
        frames["walk_look_0"] = compose(CatBodies.walk0, CatHeads.front, ox: 23, oy: 7)
        frames["walk_look_1"] = compose(CatBodies.walk1, CatHeads.front, ox: 23, oy: 6)

        // Standing + head turns
        frames["stand_right"]       = compose(CatBodies.stand, CatHeads.right, ox: 23, oy: 7)
        frames["stand_right_blink"] = compose(CatBodies.stand, CatHeads.rightBlink, ox: 23, oy: 7)
        frames["stand_turn_half"]   = compose(CatBodies.stand, CatHeads.turnHalf, ox: 23, oy: 7)
        frames["stand_look_front"]  = compose(CatBodies.stand, CatHeads.front, ox: 23, oy: 7)
        frames["stand_look_blink"]  = compose(CatBodies.stand, CatHeads.frontBlink, ox: 23, oy: 7)
        frames["stand_look_up"]     = compose(CatBodies.stand, CatHeads.frontUp, ox: 23, oy: 6)
        frames["stand_surprised"]   = compose(CatBodies.stand, CatHeads.frontSurprised, ox: 23, oy: 6)

        // Sitting + tail sway + head turns
        frames["sit_0"]          = compose(CatBodies.sit0, CatHeads.right, ox: 14, oy: 5)
        frames["sit_1"]          = compose(CatBodies.sit1, CatHeads.right, ox: 14, oy: 5)
        frames["sit_look_front"] = compose(CatBodies.sit0, CatHeads.front, ox: 13, oy: 5)
        frames["sit_blink"]      = compose(CatBodies.sit0, CatHeads.frontBlink, ox: 13, oy: 5)
        frames["sit_squint"]     = compose(CatBodies.sit1, CatHeads.frontSquint, ox: 13, oy: 5)
        frames["sit_look_up"]    = compose(CatBodies.sit0, CatHeads.frontUp, ox: 13, oy: 4)
        frames["sit_look_back"]  = compose(CatBodies.sit0, CatHeads.lookBack, ox: 12, oy: 5)

        // Playful paw-bat
        frames["bat_0"] = compose(CatBodies.bat0, CatHeads.right, ox: 14, oy: 5)
        frames["bat_1"] = compose(CatBodies.bat1, CatHeads.turnHalf, ox: 14, oy: 5)

        // Loaf & Lounge
        frames["loaf_0"]   = compose(CatBodies.loaf0, CatHeads.front, ox: 21, oy: 11)
        frames["loaf_1"]   = compose(CatBodies.loaf0, CatHeads.frontSquint, ox: 21, oy: 11)
        frames["loaf_2"]   = compose(CatBodies.loaf1, CatHeads.frontBlink, ox: 21, oy: 12)
        frames["lounge_0"] = compose(CatBodies.lounge0, CatHeads.frontSquint, ox: 23, oy: 14)
        frames["lounge_1"] = compose(CatBodies.lounge1, CatHeads.frontBlink, ox: 23, oy: 14)

        // Sleep, Groom, Happy, Drag & Bipedal Hop
        frames["sleep_0"] = CatBodies.sleep0
        frames["sleep_1"] = CatBodies.sleep1
        frames["groom_0"] = compose(CatBodies.groom0, CatHeads.right, ox: 14, oy: 5)
        frames["groom_1"] = compose(CatBodies.groom1, CatHeads.rightBlink, ox: 15, oy: 7)
        frames["happy_0"] = compose(CatBodies.sit0, CatHeads.frontHappy, ox: 13, oy: 5)
        frames["happy_1"] = compose(CatBodies.sit1, CatHeads.frontHappy, ox: 13, oy: 4)
        frames["drag_0"]  = compose(CatBodies.drag0, CatHeads.frontSurprised, ox: 12, oy: 2)
        frames["drag_1"]  = compose(CatBodies.drag1, CatHeads.frontSurprised, ox: 12, oy: 2)
        frames["rear_0"]  = CatBodies.rear0
        frames["rear_1"]  = CatBodies.rear1

        return frames
    }
}
