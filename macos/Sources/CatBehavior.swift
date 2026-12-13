import AppKit
import Foundation

// Olaf's behavior engine ported faithfully to macOS AppKit coordinates (Y grows UPWARD from screen bottom).
final class CatBehavior {
    private let settings: AppSettings
    private(set) var particles: [Particle] = Array(repeating: Particle(), count: 5)

    private var scale: Int = 3
    private var winW: Int = 132
    private var winH: Int = 132
    private var particleHeadroom: Int = 30
    private var workArea: NSRect = NSRect(x: 0, y: 0, width: 1440, height: 900)
    private var screenBounds: NSRect = NSRect(x: 0, y: 0, width: 1440, height: 900)

    private var velX: Double = 0
    private var velY: Double = 0
    private var stateEndTime: TimeInterval = 0
    private var manualPoseActive: Bool = false
    private var animTick: Int = 0
    private var walkSubStep: Int = 0
    private var standPhase: Int = 0
    private var rearLandWaveTicks: Int = 0
    private var sleepZCooldown: Int = 0

    // Cursor interaction tracking
    private var lastCursorPos: NSPoint = NSEvent.mouseLocation
    private var petRubScore: Double = 0
    private var petCooldownTicks: Int = 0
    private var chaseCooldownTicks: Int = 0
    private var startleCooldownTicks: Int = 0
    private var cursorLureTicks: Int = 0
    private var lastJumpLaunchTime: TimeInterval = 0

    private(set) var state: CatState = .walk
    private(set) var currentFrame: String = "walk_0"
    var posX: Double = 400
    var posY: Double = 60
    var facingLeft: Bool = true
    var paused: Bool = false
    var lockCurrentPose: Bool = false

    init(settings: AppSettings) {
        self.settings = settings
    }

    func syncDimensions(scale: Int, winW: Int, winH: Int, headroom: Int) {
        self.scale = scale
        self.winW = winW
        self.winH = winH
        self.particleHeadroom = headroom
    }

    func refreshScreenBounds() {
        let scr = NSScreen.main ?? NSScreen.screens.first
        if let s = scr {
            workArea = s.visibleFrame
            screenBounds = s.frame
        }
    }

    // AppKit Y grows UPWARD: row 32 (paws) sits flush on visibleFrame.minY (top of Dock),
    // row 33 (1-pixel soft shadow) rests gently on the Dock edge.
    func getGroundY() -> Double {
        let bottomTarget = settings.overDock ? (Double(screenBounds.minY) + 2.0) : Double(workArea.minY)
        return bottomTarget - Double(scale)
    }

    func placeInitialPosition() {
        refreshScreenBounds()
        posX = Double(workArea.minX) + max(40.0, (Double(workArea.width) - Double(winW)) * 0.72)
        posY = getGroundY()
        facingLeft = true
        enterState(.walk, fromMenu: false)
    }

    func clampPosX() {
        let minX = Double(workArea.minX) + 2.0
        let maxX = Double(workArea.maxX) - Double(winW) - 2.0
        if posX < minX { posX = minX }
        if posX > maxX { posX = maxX }
    }

    func snapToGroundIfIdle() {
        if state != .dragged && state != .falling && state != .startled && state != .jumpToCursor {
            posY = getGroundY()
        }
    }

    func hasActiveParticles() -> Bool {
        return particles.contains { $0.active }
    }

    func spawnParticle(_ kind: ParticleKind) {
        for i in 0..<particles.count {
            if particles[i].active { continue }
            particles[i].active = true
            particles[i].kind = kind
            let headOffsetX = facingLeft ? (Double(winW) * 0.28) : (Double(winW) * 0.56)
            switch kind {
            case .heart:
                particles[i].x = (Double(winW) * 0.44) + Double(Int.random(in: (-9 * scale)...(9 * scale)))
                particles[i].y = Double(particleHeadroom + 2 * scale)
                particles[i].vy = -0.85 * Double(scale)
                particles[i].maxLife = 15
            case .zzz:
                particles[i].x = headOffsetX + Double(Int.random(in: (-3 * scale)...(4 * scale)))
                particles[i].y = Double(particleHeadroom + 10 * scale)
                particles[i].vy = -0.45 * Double(scale)
                particles[i].maxLife = 20
            case .exclaim:
                particles[i].x = headOffsetX
                particles[i].y = Double(particleHeadroom - 1 * scale)
                particles[i].vy = -0.25 * Double(scale)
                particles[i].maxLife = 11
            }
            particles[i].phase = Double.random(in: 0..<(Double.pi * 2.0))
            particles[i].life = 0
            return
        }
    }

    func petCat() {
        if state == .dragged || state == .falling { return }
        paused = false
        posY = getGroundY()
        petCooldownTicks = 25
        enterState(.happy, fromMenu: false)
        spawnParticle(.heart)
        spawnParticle(.heart)
    }

    func startDragging() {
        enterState(.dragged, fromMenu: false)
    }

    func dropFromDrag() {
        if posY > getGroundY() + 2.0 {
            velY = 0
            enterState(.falling, fromMenu: false)
        } else {
            posY = getGroundY()
            enterState(.sit, fromMenu: false)
        }
    }

    func triggerJumpToPoint(_ targetCursor: NSPoint) {
        if paused || state == .dragged { return }
        if (lockCurrentPose || state == .sleep) &&
            abs(Double(targetCursor.x) - (posX + Double(winW) * 0.5)) > Double(winW) * 1.4 {
            return
        }
        let now = ProcessInfo.processInfo.systemUptime
        if now - lastJumpLaunchTime < 0.22 { return }
        lastJumpLaunchTime = now

        refreshScreenBounds()
        let groundY = getGroundY()
        let catCenterX = posX + Double(winW) * 0.5
        let dx = Double(targetCursor.x) - catCenterX
        let dyAbove = Double(targetCursor.y) - groundY

        let scaleF = Double(scale) / 3.0
        let desiredHop = max(42.0 * scaleF, min(82.0 * scaleF, 45.0 * scaleF + max(0.0, dyAbove) * 0.08))
        let gravity = 0.72 * scaleF
        velY = sqrt(2.0 * gravity * desiredHop) // positive = UPWARD in AppKit!

        let nudgeDist = max(-55.0 * scaleF, min(55.0 * scaleF, dx * 0.25))
        let airTicks = max(14.0, (2.0 * velY) / gravity)
        velX = nudgeDist / airTicks

        rearLandWaveTicks = 16
        let closeReward = (abs(dx) < Double(winW) * 1.4 && dyAbove > -40.0 && dyAbove < 280.0)
        facingLeft = false

        enterState(.jumpToCursor, fromMenu: false)
        spawnParticle(closeReward ? .heart : .exclaim)
    }

    func enterState(_ next: CatState, fromMenu: Bool) {
        state = next
        manualPoseActive = fromMenu
        animTick = 0
        walkSubStep = 0
        standPhase = 0

        let durationSec: Double
        switch next {
        case .walk:
            durationSec = fromMenu ? Double.random(in: 15...28) : Double.random(in: 5...14)
            currentFrame = "walk_0"
        case .chaseMouse:
            durationSec = 5.5
            currentFrame = "walk_0"
        case .jumpToCursor:
            durationSec = 5.0
            currentFrame = "rear_1"
            if velY <= 0.1 && abs(posY - getGroundY()) < 4.0 {
                let sf = Double(scale) / 3.0
                velY = sqrt(2.0 * (0.72 * sf) * (54.0 * sf))
                velX = 0
                rearLandWaveTicks = 16
                facingLeft = false
            }
        case .pawBat:
            durationSec = fromMenu ? 6.0 : 1.8
            currentFrame = "bat_0"
        case .stand:
            durationSec = fromMenu ? Double.random(in: 45...90) : Double.random(in: 6...14)
            currentFrame = "stand_right"
        case .sit:
            durationSec = fromMenu ? Double.random(in: 120...240) : Double.random(in: 20...55)
            currentFrame = Bool.random() ? "sit_0" : "sit_look_front"
        case .loaf:
            durationSec = fromMenu ? Double.random(in: 180...300) : Double.random(in: 35...90)
            currentFrame = "loaf_0"
        case .lounge:
            durationSec = fromMenu ? Double.random(in: 180...300) : Double.random(in: 30...75)
            currentFrame = "lounge_0"
        case .sleep:
            durationSec = fromMenu ? Double.random(in: 300...600) : Double.random(in: 60...180)
            currentFrame = "sleep_0"
            sleepZCooldown = 3
        case .groom:
            durationSec = fromMenu ? Double.random(in: 18...30) : Double.random(in: 6...14)
            currentFrame = "groom_0"
        case .happy:
            durationSec = 2.4
            currentFrame = "happy_0"
        case .startled:
            durationSec = 0.65
            currentFrame = "stand_surprised"
        case .dragged:
            durationSec = 3600
            currentFrame = "drag_0"
        case .falling:
            durationSec = 3600
            currentFrame = "drag_1"
        }

        stateEndTime = ProcessInfo.processInfo.systemUptime + durationSec
    }

    func desiredTimerIntervalSeconds() -> TimeInterval {
        let hasP = hasActiveParticles()
        switch state {
        case .jumpToCursor: return 0.028
        case .chaseMouse:   return 0.036
        case .walk:         return settings.speedMode == 0 ? 0.065 : (settings.speedMode == 2 ? 0.038 : 0.050)
        case .falling, .startled: return 0.033
        case .dragged:      return 0.140
        case .pawBat, .happy: return 0.150
        case .groom:        return 0.260
        case .sleep:        return hasP ? 0.170 : 0.550
        default:
            if hasP { return 0.140 }
            if settings.mouseInteractive || settings.chaseCursor { return 0.130 }
            return 0.420
        }
    }

    func tick() {
        if paused { return }
        animTick += 1
        updateParticles()
        processCursorInteraction()

        switch state {
        case .walk:         stepWalk()
        case .chaseMouse:   stepChaseMouse()
        case .jumpToCursor: stepJumpToCursor()
        case .pawBat:       stepPawBat()
        case .stand:        stepStand()
        case .sit:          stepSit()
        case .loaf:         stepLoaf()
        case .lounge:       stepLounge()
        case .sleep:        stepSleep()
        case .groom:        stepGroom()
        case .happy:        stepHappy()
        case .startled:     stepStartled()
        case .dragged:      currentFrame = (animTick % 2 == 0) ? "drag_0" : "drag_1"
        case .falling:      stepFalling()
        }
    }

    private func isStateExpired() -> Bool {
        if lockCurrentPose && (state == .sleep || state == .lounge || state == .loaf
            || state == .sit || state == .stand || state == .groom) {
            return false
        }
        return ProcessInfo.processInfo.systemUptime >= stateEndTime
    }

    private func updateParticles() {
        for i in 0..<particles.count {
            if !particles[i].active { continue }
            particles[i].life += 1
            particles[i].y += particles[i].vy
            if particles[i].kind != .exclaim {
                particles[i].x += sin(particles[i].phase + Double(particles[i].life) * 0.45) * (0.4 * Double(scale))
            }
            if particles[i].life >= particles[i].maxLife || particles[i].y < Double(-8 * scale) {
                particles[i].active = false
            }
        }
    }

    private func processCursorInteraction() {
        let mp = NSEvent.mouseLocation
        let moveDist = abs(Double(mp.x - lastCursorPos.x)) + abs(Double(mp.y - lastCursorPos.y))
        lastCursorPos = mp

        if !settings.mouseInteractive && !settings.chaseCursor { return }
        if state == .dragged || state == .falling || state == .jumpToCursor { return }

        if petCooldownTicks > 0 { petCooldownTicks -= 1 }
        if chaseCooldownTicks > 0 { chaseCooldownTicks -= 1 }
        if startleCooldownTicks > 0 { startleCooldownTicks -= 1 }

        let catLeft = posX + Double(scale * 4)
        let catRight = posX + Double(winW - scale * 4)
        let catBottom = posY
        let catTop = posY + Double(winH - particleHeadroom - scale * 4)
        let catCenterX = posX + Double(winW) * 0.5
        let catCenterY = posY + Double(winH - particleHeadroom) * 0.5

        let mx = Double(mp.x)
        let my = Double(mp.y)
        let cursorOverCat = (mx >= catLeft && mx <= catRight && my >= catBottom && my <= catTop)
        let dxToCat = mx - catCenterX
        let dyToCat = my - catCenterY // positive if cursor is ABOVE cat

        // 1. Hover-rubbing petting & fast-swipe startle
        if cursorOverCat && settings.mouseInteractive {
            if moveDist > 45.0 && startleCooldownTicks == 0
                && state != .happy && state != .sleep
                && !lockCurrentPose && !manualPoseActive {
                startleCooldownTicks = 45
                velY = 4.2 * (Double(scale) / 3.0) // upward pop!
                enterState(.startled, fromMenu: false)
                spawnParticle(.exclaim)
                return
            }
            if moveDist >= 3.0 && moveDist <= 42.0 && petCooldownTicks == 0
                && !lockCurrentPose && !(manualPoseActive && state == .sleep) {
                petRubScore += min(moveDist, 14.0)
                if petRubScore >= 26.0 {
                    petRubScore = 0
                    petCat()
                    return
                }
            }
        } else if petRubScore > 0 {
            petRubScore = max(0, petRubScore - 4.0)
        }

        // 2. Chase cursor OR playful lure near Dock
        let allowLure = !lockCurrentPose
            && !(manualPoseActive && (state == .sleep || state == .lounge || state == .loaf))
        let cursorNearBottom = (my >= Double(screenBounds.minY) && my <= Double(workArea.minY) + 200.0)

        if settings.chaseCursor && !lockCurrentPose {
            if abs(dxToCat) > Double(winW) * 0.55 && state != .chaseMouse && state != .happy {
                enterState(.chaseMouse, fromMenu: false)
                return
            }
        } else if settings.mouseInteractive && allowLure && cursorNearBottom && !cursorOverCat {
            let resting = (state == .sleep || state == .lounge || state == .loaf)
            if abs(dxToCat) > Double(winW) * 0.5 && abs(dxToCat) < 380.0 && moveDist >= 6.0 && chaseCooldownTicks == 0 {
                cursorLureTicks += 1
                if cursorLureTicks >= 4 && state != .chaseMouse && state != .happy && !resting {
                    cursorLureTicks = 0
                    chaseCooldownTicks = 80
                    facingLeft = (dxToCat < 0)
                    enterState(.chaseMouse, fromMenu: false)
                    spawnParticle(.exclaim)
                    return
                }
            } else if abs(dxToCat) <= Double(winW) * 0.65 && dyToCat > -10.0 && dyToCat < 90.0 && moveDist >= 5.0
                && state != .pawBat && state != .happy && !resting && chaseCooldownTicks == 0 {
                chaseCooldownTicks = 45
                facingLeft = (dxToCat < 0)
                enterState(.pawBat, fromMenu: false)
                return
            }
        } else {
            cursorLureTicks = 0
        }

        // 3. Gaze & head tracking when cursor is nearby
        if settings.mouseInteractive && moveDist > 2.0 && abs(dxToCat) < 280.0 && dyToCat > -30.0 && dyToCat < 260.0 {
            if state == .sit || state == .stand {
                if abs(dxToCat) > Double(winW) * 0.45 {
                    facingLeft = (dxToCat < 0)
                }
                if dyToCat > 35.0 && abs(dxToCat) < Double(winW) * 1.1 {
                    currentFrame = (state == .sit) ? "sit_look_up" : "stand_look_up"
                } else if abs(dxToCat) < Double(winW) * 0.7 {
                    currentFrame = (state == .sit) ? "sit_look_front" : "stand_look_front"
                } else {
                    currentFrame = (state == .sit) ? "sit_0" : "stand_turn_half"
                }
            } else if state == .loaf && abs(dxToCat) < 200.0 {
                currentFrame = "loaf_0"
            }
        }
    }

    private func isCursorNearAbove() -> Bool {
        let mp = NSEvent.mouseLocation
        let cx = posX + Double(winW) * 0.5
        let cy = posY + Double(winH - particleHeadroom) * 0.5
        let dy = Double(mp.y) - cy
        return abs(Double(mp.x) - cx) < Double(winW) * 1.8 && dy > 10.0 && dy < 240.0
    }

    private func pickNextBehavior() {
        let roll = Int.random(in: 0..<100)
        if state == .walk || state == .chaseMouse {
            if roll < 18 { enterState(.stand, fromMenu: false) }
            else if roll < 48 { enterState(.sit, fromMenu: false) }
            else if roll < 70 { enterState(.loaf, fromMenu: false) }
            else if roll < 82 { enterState(.lounge, fromMenu: false) }
            else if roll < 90 { enterState(.groom, fromMenu: false) }
            else { enterState(.sleep, fromMenu: false) }
        } else if state == .stand {
            if roll < 38 {
                if Int.random(in: 0..<100) < 40 { facingLeft.toggle() }
                enterState(.walk, fromMenu: false)
            } else if roll < 68 { enterState(.sit, fromMenu: false) }
            else if roll < 88 { enterState(.loaf, fromMenu: false) }
            else { enterState(.lounge, fromMenu: false) }
        } else {
            if roll < 40 {
                if Int.random(in: 0..<100) < 45 { facingLeft.toggle() }
                enterState(.walk, fromMenu: false)
            } else if roll < 52 { enterState(.stand, fromMenu: false) }
            else if roll < 68 { enterState(.sit, fromMenu: false) }
            else if roll < 82 { enterState(.loaf, fromMenu: false) }
            else if roll < 91 { enterState(.lounge, fromMenu: false) }
            else if roll < 96 { enterState(.groom, fromMenu: false) }
            else { enterState(.sleep, fromMenu: false) }
        }
    }

    private func stepWalk() {
        let baseSpeed = settings.speedMode == 0 ? 1.15 : (settings.speedMode == 2 ? 2.15 : 1.60)
        let pxPerTick = baseSpeed * (Double(scale) / 3.0)
        posX += facingLeft ? -pxPerTick : pxPerTick

        let minX = Double(workArea.minX) + 4.0
        let maxX = Double(workArea.maxX) - Double(winW) - 4.0
        if posX <= minX {
            posX = minX
            facingLeft = false
            if Int.random(in: 0..<100) < 45 { enterState(.stand, fromMenu: false); return }
        } else if posX >= maxX {
            posX = maxX
            facingLeft = true
            if Int.random(in: 0..<100) < 45 { enterState(.stand, fromMenu: false); return }
        }

        if animTick % 4 == 0 {
            walkSubStep = (walkSubStep + 1) % 4
            let remain = stateEndTime - ProcessInfo.processInfo.systemUptime
            let glance = (remain > 1.2 && remain < 2.8) || isCursorNearAbove()
            if glance && (walkSubStep == 0 || walkSubStep == 1) {
                currentFrame = (walkSubStep == 0) ? "walk_look_0" : "walk_look_1"
            } else {
                currentFrame = "walk_\(walkSubStep)"
            }
        }

        if isStateExpired() { pickNextBehavior() }
    }

    private func stepChaseMouse() {
        let mp = NSEvent.mouseLocation
        let dx = Double(mp.x) - (posX + Double(winW) * 0.5)

        if abs(dx) <= Double(winW) * 0.42 {
            facingLeft = (dx < 0)
            if Double(mp.y) <= Double(workArea.minY) + 220.0 {
                enterState(.pawBat, fromMenu: false)
            } else {
                enterState(.sit, fromMenu: false)
                currentFrame = "sit_look_up"
            }
            return
        }

        facingLeft = (dx < 0)
        posX += (facingLeft ? -2.6 : 2.6) * (Double(scale) / 3.0)
        clampPosX()

        if animTick % 3 == 0 {
            walkSubStep = (walkSubStep + 1) % 4
            currentFrame = "walk_\(walkSubStep)"
        }

        if isStateExpired() && !settings.chaseCursor {
            enterState(.sit, fromMenu: false)
        }
    }

    private func stepJumpToCursor() {
        let ground = getGroundY()
        let gravity = 0.72 * (Double(scale) / 3.0)

        if posY > ground || velY > 0 {
            posX += velX
            posY += velY
            velY -= gravity // gravity pulls DOWNWARD in AppKit!
            velX *= 0.96
            clampPosX()

            if posY <= ground && velY < 0 {
                posY = ground
                velX = 0
                velY = 0
            }

            currentFrame = (velY > -3.0) ? "rear_1" : "rear_0"
        } else {
            posY = ground
            currentFrame = ((animTick / 4) % 2 == 0) ? "rear_0" : "rear_1"
            rearLandWaveTicks -= 1
            if rearLandWaveTicks <= 0 {
                enterState(.sit, fromMenu: false)
                currentFrame = "sit_look_up"
            }
        }
    }

    private func stepPawBat() {
        currentFrame = (animTick % 2 == 0) ? "bat_0" : "bat_1"
        if isStateExpired() {
            enterState(.sit, fromMenu: false)
            currentFrame = "sit_look_up"
        }
    }

    private func stepStartled() {
        currentFrame = "stand_surprised"
        velY -= 0.65 * (Double(scale) / 3.0)
        posY += velY
        let ground = getGroundY()
        if posY <= ground {
            posY = ground
            velY = 0
        }
        if isStateExpired() {
            posY = ground
            enterState(.stand, fromMenu: false)
            currentFrame = "stand_look_front"
        }
    }

    private func stepStand() {
        if animTick % 4 != 0 { return }
        standPhase += 1
        if standPhase == 1 { currentFrame = "stand_turn_half" }
        else if standPhase == 2 { currentFrame = "stand_look_front" }
        else if standPhase % 5 == 0 { currentFrame = "stand_look_blink" }
        else if standPhase > 2 { currentFrame = isCursorNearAbove() ? "stand_look_up" : "stand_look_front" }

        if isStateExpired() { pickNextBehavior() }
    }

    private func stepSit() {
        if animTick % 4 != 0 { return }
        if isCursorNearAbove() && Int.random(in: 0..<100) < 40 {
            currentFrame = "sit_look_up"
        } else if animTick % 16 == 0 {
            let r = Int.random(in: 0..<100)
            if r < 20 { currentFrame = "sit_0" }
            else if r < 36 { currentFrame = "sit_1" }
            else if r < 62 { currentFrame = "sit_look_front" }
            else if r < 74 { currentFrame = "sit_blink" }
            else if r < 87 { currentFrame = "sit_squint" }
            else { currentFrame = "sit_look_back" }
        }
        if isStateExpired() { pickNextBehavior() }
    }

    private func stepLoaf() {
        if animTick % 5 != 0 { return }
        let cycle = (animTick / 5) % 10
        if cycle < 3 { currentFrame = "loaf_0" }
        else if cycle < 6 { currentFrame = "loaf_1" }
        else { currentFrame = "loaf_2" }
        if isStateExpired() { pickNextBehavior() }
    }

    private func stepLounge() {
        if animTick % 6 != 0 { return }
        currentFrame = ((animTick / 12) % 2 == 0) ? "lounge_0" : "lounge_1"
        if isStateExpired() { pickNextBehavior() }
    }

    private func stepSleep() {
        let hasP = hasActiveParticles()
        let breathPeriod = hasP ? 9 : 3
        currentFrame = ((animTick / breathPeriod) % 2 == 0) ? "sleep_0" : "sleep_1"

        sleepZCooldown -= 1
        if sleepZCooldown <= 0 {
            spawnParticle(.zzz)
            sleepZCooldown = hasP ? 20 : 6
        }

        if isStateExpired() { pickNextBehavior() }
    }

    private func stepGroom() {
        currentFrame = (animTick % 2 == 0) ? "groom_0" : "groom_1"
        if isStateExpired() { pickNextBehavior() }
    }

    private func stepHappy() {
        currentFrame = (animTick % 2 == 0) ? "happy_0" : "happy_1"
        if animTick == 5 { spawnParticle(.heart) }
        if isStateExpired() { enterState(.sit, fromMenu: false) }
    }

    private func stepFalling() {
        velY -= 1.6 * (Double(scale) / 3.0)
        if velY < -18.0 { velY = -18.0 }
        posY += velY
        let ground = getGroundY()
        if posY <= ground {
            posY = ground
            velY = 0
            enterState(.sit, fromMenu: false)
            currentFrame = "sit_look_front"
        }
    }
}
