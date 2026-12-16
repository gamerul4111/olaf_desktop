import Foundation

// Applies coat-specific markings (Tabby stripes / M-forehead / ringed tail,
// Tuxedo black jacket / white muzzle-bib-belly-socks, British Grey uniform plush coat)
// onto the base pixel-art grids while keeping Olaf (base) 100% untouched.
enum CatCoatModels {
    enum BodyKind {
        case quadruped // Stand, Walk0..2
        case sitting   // Sit0..1, Bat0..1, Groom0..1
        case loaf      // Loaf0..1
        case lounge    // Lounge0..1 (belly up)
        case sleep     // Sleep0..1 (combined curled body + head)
        case drag      // Drag0..1 (front dangling)
        case rear0     // Rear0 (combined bipedal body + head, y=5..17)
        case rear1     // Rear1 (combined bipedal hop + head, y=0..12)
    }

    private static let cP: UInt8 = UInt8(ascii: "p")
    private static let cDot: UInt8 = UInt8(ascii: ".")
    private static let cK: UInt8 = UInt8(ascii: "k")
    private static let cN: UInt8 = UInt8(ascii: "n")
    private static let cW: UInt8 = UInt8(ascii: "w")
    private static let cC: UInt8 = UInt8(ascii: "c")
    private static let cS: UInt8 = UInt8(ascii: "s")
    private static let cA: UInt8 = UInt8(ascii: "a")
    private static let cG: UInt8 = UInt8(ascii: "g")
    private static let cM: UInt8 = UInt8(ascii: "m")
    private static let cD: UInt8 = UInt8(ascii: "d")
    private static let cE: UInt8 = UInt8(ascii: "e")
    private static let cTBig: UInt8 = UInt8(ascii: "T")
    private static let cTSmall: UInt8 = UInt8(ascii: "t")
    private static let cV: UInt8 = UInt8(ascii: "v")
    private static let cU: UInt8 = UInt8(ascii: "u")

    private static func isFur(_ ch: UInt8) -> Bool {
        return ch == cW || ch == cC || ch == cS || ch == cA
            || ch == cG || ch == cM || ch == cD || ch == cE
            || ch == cTBig || ch == cTSmall || ch == cV || ch == cU
    }

    private static func isBodyFur(_ ch: UInt8) -> Bool {
        return ch == cW || ch == cC || ch == cS || ch == cA || ch == cG || ch == cM
    }

    private static func cloneGrid(_ rows: [String]) -> [[UInt8]] {
        return rows.map { Array($0.utf8) }
    }

    private static func toRows(_ g: [[UInt8]]) -> [String] {
        return g.map { String(bytes: $0, encoding: .ascii) ?? "" }
    }

    static func transformHead(_ rows: [String], coat: CatCoat) -> [String] {
        if coat == .olaf { return rows }
        var g = cloneGrid(rows)
        let h = g.count
        let w = h > 0 ? g[0].count : 0
        if coat == .tabby {
            paintTabbyHeadRegion(&g, x0: 0, y0: 0, x1: w, y1: h)
        } else if coat == .tuxedo {
            paintTuxedoHeadRegion(&g, x0: 0, y0: 0, x1: w, y1: h)
        } else if coat == .britishGrey {
            applyScottishFoldEars(&g, x0: 0, y0: 0, x1: w, y1: h)
        }
        return toRows(g)
    }

    static func transformIcon(_ rows: [String], coat: CatCoat) -> [String] {
        if coat == .olaf { return rows }
        var g = cloneGrid(rows)
        let h = g.count
        let w = h > 0 ? g[0].count : 0
        if coat == .tabby {
            paintTabbyHeadRegion(&g, x0: 0, y0: 0, x1: w, y1: h)
        } else if coat == .tuxedo {
            paintTuxedoHeadRegion(&g, x0: 0, y0: 0, x1: w, y1: h)
        } else if coat == .britishGrey {
            applyScottishFoldEars(&g, x0: 0, y0: 0, x1: w, y1: h)
        }
        return toRows(g)
    }

    static func transformBody(_ rows: [String], kind: BodyKind, coat: CatCoat) -> [String] {
        if coat == .olaf { return rows }
        if coat == .britishGrey {
            if kind != .sleep && kind != .rear0 && kind != .rear1 { return rows }
            var bg = cloneGrid(rows)
            if kind == .sleep {
                let earY = (bg[20][31] == cK) ? 20 : 21
                applyScottishFoldSleepEars(&bg, y0: earY)
            } else if kind == .rear0 {
                applyScottishFoldEars(&bg, x0: 13, y0: 5, x1: 31, y1: 11)
            } else if kind == .rear1 {
                applyScottishFoldEars(&bg, x0: 13, y0: 0, x1: 31, y1: 6)
            }
            return toRows(bg)
        }
        var g = cloneGrid(rows)
        if coat == .tabby {
            paintTabbyBody(&g, kind: kind)
        } else if coat == .tuxedo {
            paintTuxedoBody(&g, kind: kind)
        }
        return toRows(g)
    }

    // ============================================================
    // HEAD REGION PAINTERS
    // ============================================================
    private static func findNose(_ g: [[UInt8]], x0: Int, y0: Int, x1: Int, y1: Int) -> (Int, Int) {
        var sumX = 0
        var sumY = 0
        var cnt = 0
        for y in y0..<y1 {
            for x in x0..<x1 {
                if g[y][x] == cN {
                    sumX += x
                    sumY += y
                    cnt += 1
                }
            }
        }
        if cnt > 0 {
            let nx = Int((Double(sumX) / Double(cnt)).rounded())
            let ny = Int((Double(sumY) / Double(cnt)).rounded())
            return (nx, ny)
        }
        return ((x0 + x1) / 2, y0 + ((y1 - y0) * 2) / 3)
    }

    private static func paintTabbyHeadRegion(_ g: inout [[UInt8]], x0: Int, y0: Int, x1: Int, y1: Int) {
        let (noseX, noseY) = findNose(g, x0: x0, y0: y0, x1: x1, y1: y1)
        let regH = y1 - y0
        let regW = x1 - x0
        let cx = x0 + regW / 2

        // 1. Warm tabby base
        for y in y0..<y1 {
            for x in x0..<x1 {
                let ch = g[y][x]
                if ch == cW { g[y][x] = cC }
                else if ch == cM { g[y][x] = cG }
                else if ch == cA { g[y][x] = cC }
            }
        }

        // 2. Forehead iconic "M" tabby stripes
        let browY1 = max(y0 + 3, noseY - 5)
        let browY2 = browY1 + 1
        let mCenter = (regW <= 16) ? cx : ((noseX + cx) / 2)

        for dy in 0...1 {
            let y = browY1 + dy
            if y < y0 || y >= y1 { continue }
            let cols = (dy == 0)
                ? [mCenter - 2, mCenter, mCenter + 2]
                : [mCenter - 3, mCenter - 1, mCenter + 1, mCenter + 3]
            for (i, x) in cols.enumerated() {
                if x >= x0 && x < x1 && isBodyFur(g[y][x]) {
                    g[y][x] = (dy == 0 || i == 1 || i == 2) ? cTBig : cTSmall
                }
            }
        }
        let browY3 = browY2 + 1
        if browY3 >= y0 && browY3 < noseY - 2 && browY3 < y1 {
            if mCenter >= x0 && mCenter < x1 && isBodyFur(g[browY3][mCenter]) {
                g[browY3][mCenter] = cTBig
            }
        }

        // 3. Cheek tabby eyeliner / side stripes
        for y in [noseY - 1, noseY + 1] {
            if y < y0 || y >= y1 { continue }
            var leftX = -1
            var rightX = -1
            for x in x0..<x1 {
                if g[y][x] != cDot && g[y][x] != cK {
                    if leftX < 0 { leftX = x }
                    rightX = x
                }
            }
            if leftX >= 0 && rightX - leftX >= 8 {
                if isBodyFur(g[y][leftX]) { g[y][leftX] = cTBig }
                if leftX + 1 < rightX && isBodyFur(g[y][leftX + 1]) { g[y][leftX + 1] = cTSmall }
                if isBodyFur(g[y][rightX]) { g[y][rightX] = cTBig }
                if rightX - 1 > leftX && isBodyFur(g[y][rightX - 1]) { g[y][rightX - 1] = cTSmall }
            }
        }

        // 4. Crisp snowy-white whisker pads & chin below/beside the terracotta-brown nose
        //    while keeping the nose bridge warm earthy brown like Misu
        if noseY < y1 {
            for y in noseY..<y1 {
                let dy = y - noseY
                let halfW = (dy == 0) ? 2 : (dy == 1 ? 4 : 4)
                for x in x0..<x1 {
                    let ch = g[y][x]
                    if !isFur(ch) || ch == cTBig || ch == cTSmall { continue }
                    let dx = abs(x - noseX)
                    if dy == 0 && dx <= 1 { continue }
                    if dy >= 2 && y >= y1 - 2 {
                        g[y][x] = (ch == cS) ? cA : cV
                    } else if dx <= halfW {
                        g[y][x] = (dy == 0 && dx == 2) ? cA : cV
                    } else if dx == halfW + 1 && dy >= 1 {
                        g[y][x] = cA
                    }
                }
            }
        }

        // Subtle pale agouti ticking dots above eyes & ears like Misu
        if regH >= 12 && noseY - 3 >= y0 {
            let y = noseY - 3
            for x in x0..<x1 {
                if g[y][x] == cC && abs(x - mCenter) == 2 {
                    g[y][x] = cW
                }
            }
        }
    }

    private static func paintTuxedoHeadRegion(_ g: inout [[UInt8]], x0: Int, y0: Int, x1: Int, y1: Int) {
        let (noseX, noseY) = findNose(g, x0: x0, y0: y0, x1: x1, y1: y1)
        let cx = x0 + (x1 - x0) / 2

        // 1. Oreo's face is sleek jet black (including cheeks, forehead & chin!)
        for y in y0..<y1 {
            for x in x0..<x1 {
                let ch = g[y][x]
                if ch == cW { g[y][x] = cG }
                else if ch == cA || ch == cG || ch == cS { g[y][x] = cC }
                else if ch == cM { g[y][x] = cD }
            }
        }

        // 2. Oreo's signature asymmetric white spot: tiny white streak on the right edge of the
        //    nose bridge + cute round white cheek-pad spot ONLY on one side of the black nose!
        let side = (noseX < cx - 2) ? -1 : 1

        let tipY = noseY - 1
        let tipX = noseX + side
        if tipY >= y0 && tipY < y1 && tipX >= x0 && tipX < x1 && isFur(g[tipY][tipX]) {
            g[tipY][tipX] = cV
        }

        for dy in 0...2 {
            let y = noseY + dy
            if y < y0 || y >= y1 { continue }
            let minOff = 1
            let maxOff = (dy == 0) ? 2 : (dy == 1 ? 3 : 2)
            for off in minOff...maxOff {
                let x = noseX + side * off
                if x < x0 || x >= x1 { continue }
                let ch = g[y][x]
                if !isFur(ch) { continue }
                g[y][x] = (dy == 2 || (off == maxOff && dy == 0)) ? cU : cV
            }
        }
    }

    // ============================================================
    // PUPPY (SCOTTISH FOLD) FOLDED EARS SCULPTOR
    // ============================================================
    private static func applyScottishFoldEars(_ g: inout [[UInt8]], x0: Int, y0: Int, x1: Int, y1: Int) {
        let h = g.count
        let w = h > 0 ? g[0].count : 0
        let r0 = y0
        let r1 = y0 + 1
        let r2 = y0 + 2
        let r3 = y0 + 3
        let r4 = y0 + 4
        if r4 >= h || r4 >= y1 { return }

        var left = -1
        var right = -1
        for x in max(0, x0)..<min(w, x1) {
            if g[r3][x] == cK || g[r3][x] == cE || g[r3][x] == cD {
                if left < 0 { left = x }
                right = x
            }
        }
        if left < 0 || right - left < 10 { return }

        for y in r0...r1 {
            for x in max(0, x0)..<min(w, x1) {
                let ch = g[y][x]
                if ch == cK || ch == cE || ch == cD || ch == cP {
                    g[y][x] = cDot
                }
            }
        }

        for x in left...right {
            let ch = g[r2][x]
            if ch == cK || ch == cE || ch == cD {
                g[r2][x] = cDot
            }
        }

        let domeL = left + 3
        let domeR = right - 3
        for x in domeL...domeR {
            g[r2][x] = cK
        }

        g[r3][left] = cDot
        g[r3][left + 1] = cK
        g[r3][left + 2] = cK
        g[r3][left + 3] = cK
        if left + 4 <= right - 4 {
            for x in (left + 4)...(right - 4) {
                g[r3][x] = (x == left + 4 || x == right - 4) ? cW : cC
            }
        }
        g[r3][right - 3] = cK
        g[r3][right - 2] = cK
        g[r3][right - 1] = cK
        g[r3][right] = cDot

        g[r4][left] = cK
        g[r4][left + 1] = cD
        g[r4][left + 2] = cE
        g[r4][left + 3] = cK
        if left + 4 <= right - 4 {
            for x in (left + 4)...(right - 4) {
                let ch = g[r4][x]
                if ch == cP || ch == cD || ch == cK || ch == cDot {
                    g[r4][x] = cC
                }
            }
        }
        g[r4][right - 3] = cK
        g[r4][right - 2] = cE
        g[r4][right - 1] = cD
        g[r4][right] = cK

        let r5 = y0 + 5
        if r5 < h && r5 < y1 && left + 1 < right - 1 {
            if g[r5][left] == cDot { g[r5][left] = cK }
            if g[r5][left + 1] == cK || g[r5][left + 1] == cA { g[r5][left + 1] = cK }
            if g[r5][right] == cDot { g[r5][right] = cK }
            if g[r5][right - 1] == cK || g[r5][right - 1] == cA { g[r5][right - 1] = cK }
        }
    }

    private static func applyScottishFoldSleepEars(_ g: inout [[UInt8]], y0: Int) {
        let r0 = y0
        let r1 = y0 + 1
        let r2 = y0 + 2
        let r3 = y0 + 3
        if r3 >= g.count { return }

        var left = -1
        var right = -1
        for x in 29..<g[r2].count {
            if g[r2][x] == cK || g[r2][x] == cE || g[r2][x] == cD {
                if left < 0 { left = x }
                right = x
            }
        }
        if left < 0 || right - left < 8 { return }

        for x in left...right {
            if g[r0][x] == cK || g[r0][x] == cE || g[r0][x] == cD { g[r0][x] = cDot }
            if g[r1][x] == cK || g[r1][x] == cE || g[r1][x] == cD { g[r1][x] = cDot }
        }
        for x in (left + 2)...(right - 2) {
            g[r1][x] = cK
        }

        g[r2][left] = cK
        g[r2][left + 1] = cK
        g[r2][left + 2] = cK
        if left + 3 <= right - 3 {
            for x in (left + 3)...(right - 3) {
                g[r2][x] = (x == left + 3 || x == right - 3) ? cW : cC
            }
        }
        g[r2][right - 2] = cK
        g[r2][right - 1] = cK
        g[r2][right] = cK

        let r3Left = (g[r3][left] == cW) ? left + 1 : left
        let r3Right = r3Left + (right - left)
        if r3Right < g[r3].count {
            g[r3][r3Left] = cK
            g[r3][r3Left + 1] = cD
            g[r3][r3Left + 2] = cE
            g[r3][r3Left + 3] = cK
            if r3Left + 4 <= r3Right - 4 {
                for x in (r3Left + 4)...(r3Right - 4) {
                    if g[r3][x] == cP || g[r3][x] == cD || g[r3][x] == cK { g[r3][x] = cC }
                }
            }
            g[r3][r3Right - 3] = cK
            g[r3][r3Right - 2] = cE
            g[r3][r3Right - 1] = cD
            g[r3][r3Right] = cK
        }
    }

    // ============================================================
    // TABBY BODY PAINTER
    // ============================================================
    private static func paintTabbyBody(_ g: inout [[UInt8]], kind: BodyKind) {
        let h = g.count
        let w = g[0].count

        if kind == .sleep {
            paintTabbyBackStripes(&g, xStart: 7, xEnd: 29, yStart: 20, yEnd: 27, spacing: 4, topDown: true)
            for y in 26...31 {
                for x in 22...30 {
                    if g[y][x] == cD || g[y][x] == cM { g[y][x] = (y >= 29) ? cA : cG }
                }
            }
            paintTabbyHeadRegion(&g, x0: 30, y0: 19, x1: 44, y1: 31)
            return
        }

        if kind == .rear0 || kind == .rear1 {
            let headY0 = (kind == .rear0) ? 5 : 0
            let headY1 = (kind == .rear0) ? 18 : 13
            let bodyY0 = headY1

            paintTabbyHeadRegion(&g, x0: 13, y0: headY0, x1: 31, y1: headY1)

            for y in bodyY0..<h {
                for x in 0..<w {
                    let ch = g[y][x]
                    if ch == cW { g[y][x] = cV }
                    else if ch == cS { g[y][x] = cA }
                    else if ch == cM { g[y][x] = cG }
                    else if ch == cD || ch == cE {
                        if (y == 31 || y == 32) || (kind == .rear0 && (x <= 8 || x >= 35)) {
                            g[y][x] = cA
                        } else {
                            g[y][x] = cC
                        }
                    }
                }
            }
            if kind == .rear0 {
                for x in stride(from: 8, through: 16, by: 2) {
                    for y in 19...21 {
                        if g[y][x] == cC || g[y][x] == cG { g[y][x] = cTBig }
                    }
                }
                for x in stride(from: 28, through: 36, by: 2) {
                    for y in 19...21 {
                        if g[y][x] == cC || g[y][x] == cG { g[y][x] = cTBig }
                    }
                }
            } else {
                paintHorizontalBands(&g, x0: 7, x1: 13, y0: 9, y1: 13, step: 2)
                paintHorizontalBands(&g, x0: 31, x1: 37, y0: 9, y1: 13, step: 2)
            }
            paintHorizontalBands(&g, x0: 12, x1: 18, y0: bodyY0 + 3, y1: 30, step: 3)
            paintHorizontalBands(&g, x0: 26, x1: 32, y0: bodyY0 + 3, y1: 30, step: 3)
            return
        }

        if kind == .lounge {
            for y in 0..<h {
                for x in 0..<w {
                    let ch = g[y][x]
                    if ch == cW { g[y][x] = cV }
                    else if ch == cM { g[y][x] = cC }
                    else if ch == cD { g[y][x] = cA }
                }
            }
            paintRingedTail(&g, x0: 2, x1: 9, y0: 21, y1: 28)
            paintTabbyBackStripes(&g, xStart: 8, xEnd: 33, yStart: 27, yEnd: 31, spacing: 4, topDown: false)
            return
        }

        if kind == .drag {
            for y in 14..<h {
                for x in 0..<w {
                    let ch = g[y][x]
                    if ch == cW { g[y][x] = cV }
                    else if ch == cM { g[y][x] = cC }
                    else if ch == cE { g[y][x] = cA }
                    else if ch == cD { g[y][x] = (y == 21 || y == 29 || y == 30) ? cA : cG }
                }
            }
            for y in 16...24 {
                for x in 18...25 {
                    if g[y][x] == cC || g[y][x] == cS {
                        g[y][x] = (x == 18 || x == 25 || y == 24) ? cA : cV
                    }
                }
            }
            paintHorizontalBands(&g, x0: 10, x1: 17, y0: 17, y1: 29, step: 3)
            paintHorizontalBands(&g, x0: 26, x1: 34, y0: 17, y1: 29, step: 3)
            paintRingedTail(&g, x0: 20, x1: 26, y0: 26, y1: 31)
            return
        }

        // Quadruped, Sitting, Loaf
        for y in 0..<h {
            for x in 0..<w {
                let ch = g[y][x]
                if ch == cM { g[y][x] = cC }
                else if ch == cD { g[y][x] = (y >= 30) ? cA : cG }
                else if ch == cE { g[y][x] = cA }
            }
        }

        if kind == .quadruped {
            paintRingedTail(&g, x0: 0, x1: 8, y0: 10, y1: 18)
            paintTabbyBackStripes(&g, xStart: 8, xEnd: 32, yStart: 16, yEnd: 24, spacing: 4, topDown: true)
            for y in 20...25 {
                for x in 29...35 {
                    if g[y][x] == cC || g[y][x] == cW { g[y][x] = cA }
                }
            }
            paintHorizontalBands(&g, x0: 4, x1: 34, y0: 26, y1: 29, step: 2)
        } else if kind == .sitting {
            paintRingedTail(&g, x0: 3, x1: 10, y0: 19, y1: 29)
            paintSittingTabbyStripes(&g)
            for y in 19...25 {
                for x in 26...32 {
                    if g[y][x] == cC || g[y][x] == cW { g[y][x] = (x == 26) ? cA : cV }
                }
            }
            paintHorizontalBands(&g, x0: 22, x1: 41, y0: 20, y1: 29, step: 2)
        } else if kind == .loaf {
            paintTabbyBackStripes(&g, xStart: 6, xEnd: 28, yStart: 19, yEnd: 28, spacing: 4, topDown: true)
            for y in 24...28 {
                for x in 27...33 {
                    if g[y][x] == cC || g[y][x] == cG { g[y][x] = cA }
                }
            }
        }
    }

    private static func paintTabbyBackStripes(
        _ g: inout [[UInt8]], xStart: Int, xEnd: Int, yStart: Int, yEnd: Int, spacing: Int, topDown: Bool
    ) {
        let h = g.count
        let w = g[0].count
        for stripeX in stride(from: xStart + 2, through: xEnd - 1, by: spacing) {
            for y in max(0, yStart)...min(h - 1, yEnd) {
                let curve = topDown ? ((y - yStart) / 3) : 0
                let x = stripeX - curve
                if x < 0 || x >= w { continue }
                let ch = g[y][x]
                if ch == cC || ch == cW || ch == cG {
                    g[y][x] = cTBig
                    if x + 1 < w && (g[y][x + 1] == cC || g[y][x + 1] == cW) && ((y + stripeX) % 2 == 0) {
                        g[y][x + 1] = cTSmall
                    }
                }
            }
        }
    }

    private static func paintSittingTabbyStripes(_ g: inout [[UInt8]]) {
        for sy in [17, 21, 25] {
            for step in 0..<9 {
                let x = 11 + step
                let y = sy + (step / 3)
                if y < 0 || y >= g.count || x < 0 || x >= g[0].count { continue }
                let ch = g[y][x]
                if ch == cC || ch == cW || ch == cS {
                    g[y][x] = cTBig
                    if y + 1 < g.count && (g[y + 1][x] == cC || g[y + 1][x] == cW) && step < 6 {
                        g[y + 1][x] = cTSmall
                    }
                }
            }
        }
    }

    private static func paintRingedTail(_ g: inout [[UInt8]], x0: Int, x1: Int, y0: Int, y1: Int) {
        let h = g.count
        let w = g[0].count
        for y in max(0, y0)...min(h - 1, y1) {
            if y % 2 != 0 { continue }
            for x in max(0, x0)...min(w - 1, x1) {
                let ch = g[y][x]
                if ch == cC || ch == cG || ch == cM || ch == cA {
                    g[y][x] = cTBig
                }
            }
        }
    }

    private static func paintHorizontalBands(_ g: inout [[UInt8]], x0: Int, x1: Int, y0: Int, y1: Int, step: Int) {
        let h = g.count
        let w = g[0].count
        for y in stride(from: max(0, y0), through: min(h - 1, y1), by: step) {
            for x in max(0, x0)...min(w - 1, x1) {
                let ch = g[y][x]
                if ch == cC || ch == cG {
                    g[y][x] = cTBig
                }
            }
        }
    }

    // ============================================================
    // TUXEDO BODY PAINTER
    // ============================================================
    private static func paintTuxedoBody(_ g: inout [[UInt8]], kind: BodyKind) {
        let h = g.count
        let w = g[0].count

        if kind == .sleep {
            for y in 19..<h {
                for x in 0..<31 {
                    let ch = g[y][x]
                    if ch == cW { g[y][x] = cG }
                    else if ch == cD { g[y][x] = cV }
                    else if ch == cM && x >= 22 && y >= 27 { g[y][x] = cU }
                    else if ch == cA || ch == cG { g[y][x] = cC }
                }
            }
            paintTuxedoHeadRegion(&g, x0: 30, y0: 19, x1: 44, y1: 31)
            return
        }

        if kind == .rear0 || kind == .rear1 {
            let headY0 = (kind == .rear0) ? 5 : 0
            let headY1 = (kind == .rear0) ? 18 : 13
            paintTuxedoHeadRegion(&g, x0: 13, y0: headY0, x1: 31, y1: headY1)

            for y in headY1..<h {
                for x in 0..<w {
                    let ch = g[y][x]
                    if ch == cW { g[y][x] = cV }
                    else if ch == cS { g[y][x] = cU }
                    else if ch == cE { g[y][x] = cU }
                    else if ch == cD {
                        let isMittenOrSock = (y <= 22) || (y >= 30)
                        g[y][x] = isMittenOrSock ? cV : cC
                    }
                    else if ch == cA || ch == cG { g[y][x] = cC }
                    else if ch == cM { g[y][x] = cD }
                }
            }
            if kind == .rear1 {
                for y in 8...13 {
                    for x in 6..<w {
                        if x >= 13 && x <= 30 { continue }
                        let ch = g[y][x]
                        if ch == cD { g[y][x] = cV }
                        else if ch == cM { g[y][x] = cU }
                        else if ch == cG { g[y][x] = cC }
                    }
                }
            }
            return
        }

        if kind == .lounge {
            for y in 0..<h {
                for x in 0..<w {
                    let ch = g[y][x]
                    if ch == cW { g[y][x] = cV }
                    else if ch == cD { g[y][x] = cV }
                    else if ch == cA || ch == cG { g[y][x] = cC }
                    else if ch == cM { g[y][x] = cD }
                }
            }
            paintTuxedoWhiteTailTip(&g, x0: 3, x1: 7, y0: 22, y1: 23)
            return
        }

        // Quadruped, Sitting, Loaf, Drag
        for y in 0..<h {
            for x in 0..<w {
                let ch = g[y][x]
                if ch == cW { g[y][x] = cG }
                else if ch == cE { g[y][x] = cU }
                else if ch == cD {
                    let isSock: Bool
                    if kind == .quadruped {
                        isSock = (y >= 29)
                    } else if kind == .sitting {
                        isSock = (y >= 29) || (x >= 32)
                    } else if kind == .drag {
                        isSock = (y == 21 || y == 22 || y >= 29)
                    } else {
                        isSock = true
                    }
                    g[y][x] = isSock ? cV : cC
                }
                else if ch == cA || ch == cG { g[y][x] = cC }
                else if ch == cM { g[y][x] = cD }
            }
        }

        if kind == .quadruped {
            for y in 19...24 {
                for x in 28...35 {
                    if g[y][x] == cC || g[y][x] == cG || g[y][x] == cS {
                        g[y][x] = (x == 28) ? cU : cV
                    }
                }
            }
            for y in 24...26 {
                for x in 14...26 {
                    if g[y][x] == cS { g[y][x] = (y == 24) ? cU : cV }
                }
            }
            paintTuxedoWhiteTailTip(&g, x0: 0, x1: 7, y0: 10, y1: 12)
        } else if kind == .sitting {
            for y in 18...26 {
                let xMin = (y <= 20) ? 26 : 25
                for x in xMin...32 {
                    if g[y][x] == cC || g[y][x] == cG {
                        g[y][x] = (x == xMin) ? cU : cV
                    }
                }
            }
            paintTuxedoWhiteTailTip(&g, x0: 3, x1: 8, y0: 19, y1: 21)
            paintTuxedoWhiteTailTip(&g, x0: 4, x1: 7, y0: 26, y1: 27)
        } else if kind == .loaf {
            for y in 23...28 {
                for x in 25...33 {
                    if g[y][x] == cC || g[y][x] == cG {
                        g[y][x] = (x == 25 || y == 23) ? cU : cV
                    }
                }
            }
        } else if kind == .drag {
            for y in 15...25 {
                for x in 18...25 {
                    if g[y][x] == cC || g[y][x] == cG || g[y][x] == cS {
                        g[y][x] = (x == 18 || x == 25 || y == 25) ? cU : cV
                    }
                }
            }
            paintTuxedoWhiteTailTip(&g, x0: 20, x1: 26, y0: 29, y1: 30)
        }
    }

    private static func paintTuxedoWhiteTailTip(_ g: inout [[UInt8]], x0: Int, x1: Int, y0: Int, y1: Int) {
        let h = g.count
        let w = g[0].count
        for y in max(0, y0)...min(h - 1, y1) {
            for x in max(0, x0)...min(w - 1, x1) {
                if g[y][x] == cD { g[y][x] = cV }
            }
        }
    }
}
