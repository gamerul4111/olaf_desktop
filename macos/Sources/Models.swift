import Foundation

enum CatState {
    case walk
    case chaseMouse
    case jumpToCursor
    case pawBat
    case stand
    case sit
    case loaf
    case lounge
    case sleep
    case groom
    case happy
    case startled
    case dragged
    case falling
}

enum ParticleKind {
    case heart
    case zzz
    case exclaim
}

struct Particle {
    var active: Bool = false
    var kind: ParticleKind = .heart
    var x: Double = 0
    var y: Double = 0
    var vy: Double = 0
    var phase: Double = 0
    var life: Int = 0
    var maxLife: Int = 15
}
