import AppKit
import CoreGraphics
import Foundation

// Pre-caches scaled CGImages for zero-allocation normal rendering, and uses a single
// reusable premultiplied RGBA buffer when floating particles (hearts / Zzz / !) are active.
final class CatRenderer {
    private let rawFrames: [String: [String]]
    private var cacheRight: [String: CGImage] = [:]
    private var cacheLeft: [String: CGImage] = [:]
    private var compositeBytes: [UInt8] = []

    private var renderedFrame: String?
    private var renderedFlip: Bool = false
    private var renderedHadParticles: Bool = false

    private(set) var scale: Int = 3
    private(set) var windowWidth: Int = 0
    private(set) var windowHeight: Int = 0
    private(set) var particleHeadroom: Int = 0

    init(rawFrames: [String: [String]], initialScale: Int) {
        self.rawFrames = rawFrames
        rebuildCache(scale: initialScale)
    }

    func rebuildCache(scale newScale: Int) {
        cacheRight.removeAll(keepingCapacity: true)
        cacheLeft.removeAll(keepingCapacity: true)

        scale = newScale
        particleHeadroom = 10 * newScale
        windowWidth = CatSprites.gridW * newScale
        windowHeight = CatSprites.gridH * newScale + particleHeadroom

        for (key, rows) in rawFrames {
            if let imgR = CatSprites.renderFrame(rows, scale: newScale, flipX: false, topPadPixels: particleHeadroom) {
                cacheRight[key] = imgR
            }
            if let imgL = CatSprites.renderFrame(rows, scale: newScale, flipX: true, topPadPixels: particleHeadroom) {
                cacheLeft[key] = imgL
            }
        }

        compositeBytes = [UInt8](repeating: 0, count: windowWidth * windowHeight * 4)
        invalidate()
    }

    func invalidate() {
        renderedFrame = nil
    }

    func renderImageIfNeeded(
        frameName: String,
        facingLeft: Bool,
        particles: [Particle],
        hasParticles: Bool,
        force: Bool
    ) -> CGImage? {
        if !force
            && !hasParticles
            && !renderedHadParticles
            && renderedFrame == frameName
            && renderedFlip == facingLeft
        {
            return nil
        }

        renderedFrame = frameName
        renderedFlip = facingLeft
        renderedHadParticles = hasParticles

        if !hasParticles {
            let cache = facingLeft ? cacheLeft : cacheRight
            return cache[frameName] ?? cache["stand_look_front"]
        }

        // Pure RGBA buffer compositing (top-down coordinates inside sprite bitmap)
        compositeBytes.withUnsafeMutableBytes { buf in
            if let base = buf.baseAddress {
                memset(base, 0, buf.count)
            }
        }

        let rows = rawFrames[frameName] ?? rawFrames["stand_look_front"] ?? []
        SpritePalette.drawGridIntoBuffer(
            dest: &compositeBytes, destW: windowWidth, destH: windowHeight,
            rows: rows, gridW: CatSprites.gridW, gridH: CatSprites.gridH,
            offsetX: 0, offsetY: particleHeadroom, scale: scale, flipX: facingLeft
        )

        let pScale = max(1, scale - 1)
        for p in particles where p.active {
            let grid: [String]
            switch p.kind {
            case .heart:   grid = SpritePalette.heartSmall
            case .zzz:     grid = SpritePalette.zzzSprite
            case .exclaim: grid = SpritePalette.exclaimSprite
            }
            SpritePalette.drawGridIntoBuffer(
                dest: &compositeBytes, destW: windowWidth, destH: windowHeight,
                rows: grid, gridW: 7, gridH: 7,
                offsetX: Int(p.x), offsetY: Int(p.y), scale: pScale, flipX: false
            )
        }

        return SpritePalette.makeCGImage(from: compositeBytes, width: windowWidth, height: windowHeight)
    }
}
