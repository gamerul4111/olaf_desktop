import CoreGraphics
import Foundation

enum CatSprites {
    static let gridW = 44
    static let gridH = 34

    // Holiday window: Dec 1 (inclusive) through Jan 1 (exclusive) => month == 12
    static func isSantaHatSeason() -> Bool {
        return Calendar.current.component(.month, from: Date()) == 12
    }

    private static let santaHatRight: [String] = [
        "...kkkkkk....",
        "..kRRRRRRkkk.",
        ".kRRRRRrRkffk",
        ".kRRRRrRRkFFk",
        "kkfffffffkkk.",
        ".kFFFFFFFk..."
    ]

    private static let santaHatLeft: [String] = [
        "....kkkkkk...",
        ".kkkRRRRRRk..",
        "kffkRrRRRRRk.",
        "kFFkRRrRRRRk.",
        ".kkkfffffffkk",
        "...kFFFFFFFk."
    ]

    private static let santaHatCompact: [String] = [
        "..kkkkkk...",
        ".kRRRRRRkk.",
        "kRRRRrRkffk",
        "kffffffkFFk"
    ]

    private static let santaHatSleep: [String] = [
        "..kkkkk....",
        ".kRRRRRkkk.",
        "kRRRRrRkffk",
        "kffffffkFFk",
        ".kFFFFFk..."
    ]

    static func overlayIconSantaHat(_ icon16: [String]) -> [String] {
        return overlayFixed(icon16, santaHatCompact, ox: 3, oy: 0, w: 16, h: 16)
    }

    private static func overlayFixed(_ baseLayer: [String], _ overlay: [String], ox: Int, oy: Int, w: Int, h: Int) -> [String] {
        var buf = [[UInt8]](repeating: [UInt8](repeating: UInt8(ascii: "."), count: w), count: h)

        for y in 0..<min(baseLayer.count, h) {
            let row = Array(baseLayer[y].utf8)
            for x in 0..<min(row.count, w) {
                buf[y][x] = row[x]
            }
        }

        for y in 0..<overlay.count {
            let ty = y + oy
            if ty < 0 || ty >= h { continue }
            let row = Array(overlay[y].utf8)
            for x in 0..<row.count {
                let tx = x + ox
                if tx < 0 || tx >= w { continue }
                let ch = row[x]
                if ch != UInt8(ascii: ".") {
                    buf[ty][tx] = ch
                }
            }
        }

        return buf.map { String(bytes: $0, encoding: .ascii) ?? "" }
    }

    private static func composeFrame(
        _ body: [String], _ head: [String], ox: Int, oy: Int,
        wearSantaHat: Bool, hatOffsetX: Int, leanLeft: Bool
    ) -> [String] {
        let frame = compose(body, head, ox: ox, oy: oy)
        if !wearSantaHat { return frame }
        let hat = leanLeft ? santaHatLeft : santaHatRight
        return compose(frame, hat, ox: ox + hatOffsetX, oy: oy - 2)
    }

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

    static func buildAllFrames(coat: CatCoat = .olaf, wearSantaHat: Bool = false) -> [String: [String]] {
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
        frames["walk_0"] = composeFrame(bodyWalk0, headRight, ox: 23, oy: 7, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["walk_1"] = composeFrame(bodyWalk1, headRight, ox: 23, oy: 6, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["walk_2"] = composeFrame(bodyWalk2, headRight, ox: 23, oy: 7, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["walk_3"] = composeFrame(bodyWalk3, headRight, ox: 23, oy: 7, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)

        // Walking while looking at user
        frames["walk_look_0"] = composeFrame(bodyWalk0, headFront, ox: 23, oy: 7, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["walk_look_1"] = composeFrame(bodyWalk1, headFront, ox: 23, oy: 6, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)

        // Standing + head turns
        frames["stand_right"]       = composeFrame(bodyStand, headRight, ox: 23, oy: 7, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["stand_right_blink"] = composeFrame(bodyStand, headRightBlink, ox: 23, oy: 7, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["stand_turn_half"]   = composeFrame(bodyStand, headTurnHalf, ox: 23, oy: 7, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["stand_look_front"]  = composeFrame(bodyStand, headFront, ox: 23, oy: 7, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["stand_look_blink"]  = composeFrame(bodyStand, headFrontBlink, ox: 23, oy: 7, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["stand_look_up"]     = composeFrame(bodyStand, headFrontUp, ox: 23, oy: 6, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["stand_surprised"]   = composeFrame(bodyStand, headFrontSurprised, ox: 23, oy: 6, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)

        // Sitting + tail sway + head turns
        frames["sit_0"]          = composeFrame(bodySit0, headRight, ox: 14, oy: 5, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["sit_1"]          = composeFrame(bodySit1, headRight, ox: 14, oy: 5, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["sit_look_front"] = composeFrame(bodySit0, headFront, ox: 13, oy: 5, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["sit_blink"]      = composeFrame(bodySit0, headFrontBlink, ox: 13, oy: 5, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["sit_squint"]     = composeFrame(bodySit1, headFrontSquint, ox: 13, oy: 5, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["sit_look_up"]    = composeFrame(bodySit0, headFrontUp, ox: 13, oy: 4, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["sit_look_back"]  = composeFrame(bodySit0, headLookBack, ox: 12, oy: 5, wearSantaHat: wearSantaHat, hatOffsetX: 3, leanLeft: true)

        // Playful paw-bat
        frames["bat_0"] = composeFrame(bodyBat0, headRight, ox: 14, oy: 5, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["bat_1"] = composeFrame(bodyBat1, headTurnHalf, ox: 14, oy: 5, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)

        // Loaf & Lounge
        frames["loaf_0"]   = composeFrame(bodyLoaf0, headFront, ox: 21, oy: 11, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["loaf_1"]   = composeFrame(bodyLoaf0, headFrontSquint, ox: 21, oy: 11, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["loaf_2"]   = composeFrame(bodyLoaf1, headFrontBlink, ox: 21, oy: 12, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["lounge_0"] = composeFrame(bodyLounge0, headFrontSquint, ox: 23, oy: 14, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["lounge_1"] = composeFrame(bodyLounge1, headFrontBlink, ox: 23, oy: 14, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)

        // Sleep, Groom, Happy, Drag & Bipedal Hop
        frames["sleep_0"] = wearSantaHat ? compose(bodySleep0, santaHatSleep, ox: 32, oy: 18) : bodySleep0
        frames["sleep_1"] = wearSantaHat ? compose(bodySleep1, santaHatSleep, ox: 32, oy: 19) : bodySleep1
        frames["groom_0"] = composeFrame(bodyGroom0, headRight, ox: 14, oy: 5, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["groom_1"] = composeFrame(bodyGroom1, headRightBlink, ox: 15, oy: 7, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["happy_0"] = composeFrame(bodySit0, headFrontHappy, ox: 13, oy: 5, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["happy_1"] = composeFrame(bodySit1, headFrontHappy, ox: 13, oy: 4, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["drag_0"]  = composeFrame(bodyDrag0, headFrontSurprised, ox: 12, oy: 2, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["drag_1"]  = composeFrame(bodyDrag1, headFrontSurprised, ox: 12, oy: 2, wearSantaHat: wearSantaHat, hatOffsetX: 4, leanLeft: false)
        frames["rear_0"]  = wearSantaHat ? compose(bodyRear0, santaHatRight, ox: 16, oy: 3) : bodyRear0
        frames["rear_1"]  = wearSantaHat ? compose(bodyRear1, santaHatCompact, ox: 17, oy: 0) : bodyRear1

        return frames
    }
}
