import AppKit
import CoreGraphics
import Foundation

// Custom nearest-neighbor pixel-art NSView with crisp zero-blur rendering and mouse forwarding.
final class CatCanvasView: NSView {
    var currentImage: CGImage? {
        didSet { needsDisplay = true }
    }

    weak var controller: CatWindowController?

    override var isOpaque: Bool { return false }

    override func draw(_ dirtyRect: NSRect) {
        guard let ctx = NSGraphicsContext.current?.cgContext else { return }
        ctx.clear(bounds)
        guard let cg = currentImage else { return }
        ctx.interpolationQuality = .none
        ctx.draw(cg, in: bounds)
    }

    override func mouseDown(with event: NSEvent) {
        controller?.handleMouseDown(event)
    }

    override func mouseDragged(with event: NSEvent) {
        controller?.handleMouseDragged(event)
    }

    override func mouseUp(with event: NSEvent) {
        controller?.handleMouseUp(event)
    }

    override func rightMouseDown(with event: NSEvent) {
        controller?.showContextMenu(event, in: self)
    }
}

// Borderless transparent floating NSWindow sitting right on top of the macOS Dock.
final class CatWindowController: NSObject {
    private let settings: AppSettings
    private let renderer: CatRenderer
    private let behavior: CatBehavior
    private let window: NSWindow
    private let canvas: CatCanvasView
    private var statusMenu: StatusMenuController!
    private var timer: Timer?
    private var currentTimerInterval: TimeInterval = 0
    private var globalMouseMonitor: Any?

    private var isDragging = false
    private var movedDuringDrag = false
    private var dragStartMouse = NSPoint.zero
    private var dragStartPos = NSPoint.zero
    private var screenRefreshCounter = 0

    var isPaused: Bool { return behavior.paused }
    var isPoseLocked: Bool { return behavior.lockCurrentPose }

    override init() {
        settings = AppSettings.load()
        let holidayHat = CatSprites.isSantaHatSeason()
        renderer = CatRenderer(initialScale: settings.scale, initialCoat: settings.coat, initialSantaHat: holidayHat)
        behavior = CatBehavior(settings: settings)
        behavior.syncDimensions(
            scale: renderer.scale,
            winW: renderer.windowWidth,
            winH: renderer.windowHeight,
            headroom: renderer.particleHeadroom
        )
        behavior.placeInitialPosition()

        let rect = NSRect(
            x: behavior.posX,
            y: behavior.posY,
            width: Double(renderer.windowWidth),
            height: Double(renderer.windowHeight)
        )
        window = NSWindow(contentRect: rect, styleMask: [.borderless], backing: .buffered, defer: false)
        canvas = CatCanvasView(frame: NSRect(x: 0, y: 0, width: renderer.windowWidth, height: renderer.windowHeight))

        super.init()

        canvas.controller = self
        window.contentView = canvas
        window.isOpaque = false
        window.backgroundColor = .clear
        window.hasShadow = false
        window.collectionBehavior = [.canJoinAllSpaces, .stationary, .ignoresCycle]
        window.ignoresMouseEvents = settings.clickThrough
        applyWindowLevel()
        window.orderFrontRegardless()

        statusMenu = StatusMenuController(host: self, settings: settings, wearSantaHat: holidayHat)
        installGlobalDoubleClickMonitor()

        NotificationCenter.default.addObserver(
            self,
            selector: #selector(onScreenChanged),
            name: NSApplication.didChangeScreenParametersNotification,
            object: nil
        )

        render(force: true)
        rescheduleTimer(interval: behavior.desiredTimerIntervalSeconds())
    }

    private func applyWindowLevel() {
        window.level = settings.overDock ? .statusBar : .floating
    }

    private func installGlobalDoubleClickMonitor() {
        globalMouseMonitor = NSEvent.addGlobalMonitorForEvents(matching: .leftMouseDown) { [weak self] event in
            guard let self = self else { return }
            if event.clickCount == 2 && self.settings.jumpOnDoubleClick && !self.behavior.paused && !self.isDragging {
                let pt = NSEvent.mouseLocation
                DispatchQueue.main.async {
                    self.behavior.triggerJumpToPoint(pt)
                    self.syncTimerAndRender(force: true)
                }
            }
        }
    }

    // ============================================================
    // MENU ACTIONS
    // ============================================================
    func petFromMenu() {
        behavior.petCat()
        syncTimerAndRender(force: true)
    }

    func comeToMouseFromMenu() {
        behavior.paused = false
        behavior.posY = behavior.getGroundY()
        behavior.enterState(.chaseMouse, fromMenu: false)
        behavior.spawnParticle(.exclaim)
        syncTimerAndRender(force: true)
    }

    func startChasingCursor() {
        behavior.enterState(.chaseMouse, fromMenu: false)
        syncTimerAndRender(force: true)
    }

    func forceActionFromMenu(_ targetState: CatState) {
        behavior.paused = false
        behavior.posY = behavior.getGroundY()
        behavior.enterState(targetState, fromMenu: true)
        syncTimerAndRender(force: true)
    }

    func changeScale(_ newScale: Int) {
        if renderer.scale == newScale { return }
        settings.scale = newScale
        settings.save()
        renderer.rebuildCache(scale: newScale, coat: settings.coat, wearSantaHat: CatSprites.isSantaHatSeason())
        behavior.syncDimensions(
            scale: renderer.scale,
            winW: renderer.windowWidth,
            winH: renderer.windowHeight,
            headroom: renderer.particleHeadroom
        )
        behavior.posY = behavior.getGroundY()
        behavior.clampPosX()
        let newSize = NSSize(width: renderer.windowWidth, height: renderer.windowHeight)
        window.setContentSize(newSize)
        canvas.frame = NSRect(origin: .zero, size: newSize)
        render(force: true)
    }

    func changeCoat(_ newCoat: CatCoat) {
        if renderer.coat == newCoat { return }
        settings.coat = newCoat
        settings.save()
        let holidayHat = CatSprites.isSantaHatSeason()
        renderer.rebuildCache(scale: settings.scale, coat: newCoat, wearSantaHat: holidayHat)
        statusMenu.updateIcon(wearSantaHat: holidayHat)
        render(force: true)
    }

    func changeOverDock(_ over: Bool) {
        settings.overDock = over
        settings.save()
        applyWindowLevel()
        behavior.snapToGroundIfIdle()
        render(force: true)
    }

    func toggleClickThrough() {
        settings.clickThrough.toggle()
        settings.save()
        window.ignoresMouseEvents = settings.clickThrough
    }

    func togglePause() {
        behavior.paused.toggle()
    }

    func toggleLockPose() {
        behavior.lockCurrentPose.toggle()
    }

    // ============================================================
    // MOUSE INTERACTION ON CAT WINDOW
    // ============================================================
    func showContextMenu(_ event: NSEvent, in view: NSView) {
        statusMenu.updateChecks()
        NSMenu.popUpContextMenu(statusMenu.menu, with: event, for: view)
    }

    func handleMouseDown(_ event: NSEvent) {
        isDragging = true
        movedDuringDrag = false
        dragStartMouse = NSEvent.mouseLocation
        dragStartPos = NSPoint(x: behavior.posX, y: behavior.posY)
    }

    func handleMouseDragged(_ event: NSEvent) {
        guard isDragging else { return }
        let cur = NSEvent.mouseLocation
        let dx = Double(cur.x - dragStartMouse.x)
        let dy = Double(cur.y - dragStartMouse.y)
        if !movedDuringDrag && (abs(dx) > 5.0 || abs(dy) > 5.0) {
            movedDuringDrag = true
            behavior.startDragging()
        }
        if movedDuringDrag {
            behavior.posX = Double(dragStartPos.x) + dx
            behavior.posY = Double(dragStartPos.y) + dy
            behavior.clampPosX()
            let ground = behavior.getGroundY()
            if behavior.posY < ground { behavior.posY = ground }
            render(force: false)
        }
    }

    func handleMouseUp(_ event: NSEvent) {
        guard isDragging else { return }
        isDragging = false

        if movedDuringDrag {
            behavior.dropFromDrag()
            syncTimerAndRender(force: false)
            return
        }

        if event.clickCount >= 2 {
            if settings.jumpOnDoubleClick {
                behavior.triggerJumpToPoint(NSEvent.mouseLocation)
            } else {
                behavior.posY = behavior.getGroundY()
                behavior.enterState(behavior.state == .lounge ? .loaf : .lounge, fromMenu: true)
                behavior.spawnParticle(.heart)
            }
        } else {
            behavior.petCat()
        }
        syncTimerAndRender(force: true)
    }

    // ============================================================
    // TIMER & RENDERING
    // ============================================================
    @objc private func onScreenChanged() {
        behavior.refreshScreenBounds()
        behavior.snapToGroundIfIdle()
        behavior.clampPosX()
        render(force: true)
    }

    private func rescheduleTimer(interval: TimeInterval) {
        if abs(currentTimerInterval - interval) < 0.005 { return }
        timer?.invalidate()
        currentTimerInterval = interval
        let t = Timer(timeInterval: interval, target: self, selector: #selector(onTick), userInfo: nil, repeats: true)
        t.tolerance = interval * 0.15
        RunLoop.main.add(t, forMode: .common)
        timer = t
    }

    @objc private func onTick() {
        if behavior.paused { return }

        screenRefreshCounter += 1
        if screenRefreshCounter >= 45 {
            screenRefreshCounter = 0
            behavior.refreshScreenBounds()
            behavior.snapToGroundIfIdle()

            // Lightweight date check (~once every 5-15s) to toggle Santa hat automatically across Dec 1 / Jan 1
            let shouldWearHat = CatSprites.isSantaHatSeason()
            if shouldWearHat != renderer.wearSantaHat {
                renderer.rebuildCache(scale: settings.scale, coat: settings.coat, wearSantaHat: shouldWearHat)
                statusMenu.updateIcon(wearSantaHat: shouldWearHat)
            }
        }

        behavior.tick()
        syncTimerAndRender(force: false)
    }

    private func syncTimerAndRender(force: Bool) {
        rescheduleTimer(interval: behavior.desiredTimerIntervalSeconds())
        render(force: force)
    }

    private func render(force: Bool) {
        let origin = NSPoint(x: round(behavior.posX), y: round(behavior.posY))
        if window.frame.origin != origin {
            window.setFrameOrigin(origin)
        }

        if let cg = renderer.renderImageIfNeeded(
            frameName: behavior.currentFrame,
            facingLeft: behavior.facingLeft,
            particles: behavior.particles,
            hasParticles: behavior.hasActiveParticles(),
            force: force
        ) {
            canvas.currentImage = cg
        }
    }

    func shutdown() {
        timer?.invalidate()
        timer = nil
        if let mon = globalMouseMonitor {
            NSEvent.removeMonitor(mon)
            globalMouseMonitor = nil
        }
        NotificationCenter.default.removeObserver(self)
    }
}
