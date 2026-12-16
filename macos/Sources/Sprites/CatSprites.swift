import CoreGraphics
import Foundation

enum CatSprites {
    static let gridW = 44
    static let gridH = 34

    static func renderFrame(_ rows: [String], scale: Int, flipX: Bool, topPadPixels: Int, coat: CatCoat = .olaf) -> CGImage? {
        let w = gridW * scale
        let h = gridH * scale + topPadPixels
        var pixels = [UInt8](repeating: 0, count: w * h * 4)
        SpritePalette.drawGridIntoBuffer(
            dest: &pixels, destW: w, destH: h,
            rows: rows, gridW: gridW, gridH: gridH,
            offsetX: 0, offsetY: topPadPixels, scale: scale, flipX: flipX,
            coat: coat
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

    static func buildAllFrames(coat: CatCoat = .olaf) -> [String: [String]] {
        let headFront          = CatCoatModels.transformHead(CatHeads.front, coat: coat)
        let headFrontBlink     = CatCoatModels.transformHead(CatHeads.frontBlink, coat: coat)
        let headFrontSquint    = CatCoatModels.transformHead(CatHeads.frontSquint, coat: coat)
        let headFrontHappy     = CatCoatModels.transformHead(CatHeads.frontHappy, coat: coat)
        let headFrontUp        = CatCoatModels.transformHead(CatHeads.frontUp, coat: coat)
        let headFrontSurprised = CatCoatModels.transformHead(CatHeads.frontSurprised, coat: coat)
        let headRight          = CatCoatModels.transformHead(CatHeads.right, coat: coat)
        let headRightBlink     = CatCoatModels.transformHead(CatHeads.rightBlink, coat: coat)
        let headTurnHalf       = CatCoatModels.transformHead(CatHeads.turnHalf, coat: coat)
        let headLookBack       = CatCoatModels.transformHead(CatHeads.lookBack, coat: coat)

        let bodyStand   = CatCoatModels.transformBody(CatBodies.stand,   kind: .quadruped, coat: coat)
        let bodyWalk0   = CatCoatModels.transformBody(CatBodies.walk0,   kind: .quadruped, coat: coat)
        let bodyWalk1   = CatCoatModels.transformBody(CatBodies.walk1,   kind: .quadruped, coat: coat)
        let bodyWalk2   = CatCoatModels.transformBody(CatBodies.walk2,   kind: .quadruped, coat: coat)
        let bodyWalk3   = bodyStand
        let bodySit0    = CatCoatModels.transformBody(CatBodies.sit0,    kind: .sitting, coat: coat)
        let bodySit1    = CatCoatModels.transformBody(CatBodies.sit1,    kind: .sitting, coat: coat)
        let bodyBat0    = CatCoatModels.transformBody(CatBodies.bat0,    kind: .sitting, coat: coat)
        let bodyBat1    = CatCoatModels.transformBody(CatBodies.bat1,    kind: .sitting, coat: coat)
        let bodyLoaf0   = CatCoatModels.transformBody(CatBodies.loaf0,   kind: .loaf, coat: coat)
        let bodyLoaf1   = CatCoatModels.transformBody(CatBodies.loaf1,   kind: .loaf, coat: coat)
        let bodyLounge0 = CatCoatModels.transformBody(CatBodies.lounge0, kind: .lounge, coat: coat)
        let bodyLounge1 = CatCoatModels.transformBody(CatBodies.lounge1, kind: .lounge, coat: coat)
        let bodySleep0  = CatCoatModels.transformBody(CatBodies.sleep0,  kind: .sleep, coat: coat)
        let bodySleep1  = CatCoatModels.transformBody(CatBodies.sleep1,  kind: .sleep, coat: coat)
        let bodyGroom0  = CatCoatModels.transformBody(CatBodies.groom0,  kind: .sitting, coat: coat)
        let bodyGroom1  = CatCoatModels.transformBody(CatBodies.groom1,  kind: .sitting, coat: coat)
        let bodyDrag0   = CatCoatModels.transformBody(CatBodies.drag0,   kind: .drag, coat: coat)
        let bodyDrag1   = CatCoatModels.transformBody(CatBodies.drag1,   kind: .drag, coat: coat)
        let bodyRear0   = CatCoatModels.transformBody(CatBodies.rear0,   kind: .rear0, coat: coat)
        let bodyRear1   = CatCoatModels.transformBody(CatBodies.rear1,   kind: .rear1, coat: coat)

        var frames: [String: [String]] = [:]

        // Walking
        frames["walk_0"] = compose(bodyWalk0, headRight, ox: 23, oy: 7)
        frames["walk_1"] = compose(bodyWalk1, headRight, ox: 23, oy: 6)
        frames["walk_2"] = compose(bodyWalk2, headRight, ox: 23, oy: 7)
        frames["walk_3"] = compose(bodyWalk3, headRight, ox: 23, oy: 7)

        // Walking while looking at user
        frames["walk_look_0"] = compose(bodyWalk0, headFront, ox: 23, oy: 7)
        frames["walk_look_1"] = compose(bodyWalk1, headFront, ox: 23, oy: 6)

        // Standing + head turns
        frames["stand_right"]       = compose(bodyStand, headRight, ox: 23, oy: 7)
        frames["stand_right_blink"] = compose(bodyStand, headRightBlink, ox: 23, oy: 7)
        frames["stand_turn_half"]   = compose(bodyStand, headTurnHalf, ox: 23, oy: 7)
        frames["stand_look_front"]  = compose(bodyStand, headFront, ox: 23, oy: 7)
        frames["stand_look_blink"]  = compose(bodyStand, headFrontBlink, ox: 23, oy: 7)
        frames["stand_look_up"]     = compose(bodyStand, headFrontUp, ox: 23, oy: 6)
        frames["stand_surprised"]   = compose(bodyStand, headFrontSurprised, ox: 23, oy: 6)

        // Sitting + tail sway + head turns
        frames["sit_0"]          = compose(bodySit0, headRight, ox: 14, oy: 5)
        frames["sit_1"]          = compose(bodySit1, headRight, ox: 14, oy: 5)
        frames["sit_look_front"] = compose(bodySit0, headFront, ox: 13, oy: 5)
        frames["sit_blink"]      = compose(bodySit0, headFrontBlink, ox: 13, oy: 5)
        frames["sit_squint"]     = compose(bodySit1, headFrontSquint, ox: 13, oy: 5)
        frames["sit_look_up"]    = compose(bodySit0, headFrontUp, ox: 13, oy: 4)
        frames["sit_look_back"]  = compose(bodySit0, headLookBack, ox: 12, oy: 5)

        // Playful paw-bat
        frames["bat_0"] = compose(bodyBat0, headRight, ox: 14, oy: 5)
        frames["bat_1"] = compose(bodyBat1, headTurnHalf, ox: 14, oy: 5)

        // Loaf & Lounge
        frames["loaf_0"]   = compose(bodyLoaf0, headFront, ox: 21, oy: 11)
        frames["loaf_1"]   = compose(bodyLoaf0, headFrontSquint, ox: 21, oy: 11)
        frames["loaf_2"]   = compose(bodyLoaf1, headFrontBlink, ox: 21, oy: 12)
        frames["lounge_0"] = compose(bodyLounge0, headFrontSquint, ox: 23, oy: 14)
        frames["lounge_1"] = compose(bodyLounge1, headFrontBlink, ox: 23, oy: 14)

        // Sleep, Groom, Happy, Drag & Bipedal Hop
        frames["sleep_0"] = bodySleep0
        frames["sleep_1"] = bodySleep1
        frames["groom_0"] = compose(bodyGroom0, headRight, ox: 14, oy: 5)
        frames["groom_1"] = compose(bodyGroom1, headRightBlink, ox: 15, oy: 7)
        frames["happy_0"] = compose(bodySit0, headFrontHappy, ox: 13, oy: 5)
        frames["happy_1"] = compose(bodySit1, headFrontHappy, ox: 13, oy: 4)
        frames["drag_0"]  = compose(bodyDrag0, headFrontSurprised, ox: 12, oy: 2)
        frames["drag_1"]  = compose(bodyDrag1, headFrontSurprised, ox: 12, oy: 2)
        frames["rear_0"]  = bodyRear0
        frames["rear_1"]  = bodyRear1

        return frames
    }
}
