import Foundation

final class AppSettings {
    private let defaults = UserDefaults.standard

    var scale: Int = 3                 // 2 = Mică, 3 = Normală, 4 = Mare
    var speedMode: Int = 1             // 0 = Liniștită, 1 = Normală, 2 = Energică
    var coat: CatCoat = .olaf          // 0 = Olaf, 1 = Tabby, 2 = Tuxedo, 3 = British Grey
    var overDock: Bool = false         // false = deasupra Dock-ului, true = jos peste Dock
    var clickThrough: Bool = false
    var mouseInteractive: Bool = true
    var chaseCursor: Bool = false
    var jumpOnDoubleClick: Bool = true

    static func load() -> AppSettings {
        let s = AppSettings()
        let d = UserDefaults.standard
        if d.object(forKey: "scale") != nil {
            let v = d.integer(forKey: "scale")
            if v == 2 || v == 3 || v == 4 { s.scale = v }
        }
        if d.object(forKey: "speedMode") != nil {
            let v = d.integer(forKey: "speedMode")
            if v >= 0 && v <= 2 { s.speedMode = v }
        }
        if d.object(forKey: "coat") != nil {
            if let c = CatCoat(rawValue: d.integer(forKey: "coat")) {
                s.coat = c
            }
        }
        if d.object(forKey: "overDock") != nil { s.overDock = d.bool(forKey: "overDock") }
        if d.object(forKey: "clickThrough") != nil { s.clickThrough = d.bool(forKey: "clickThrough") }
        if d.object(forKey: "mouseInteractive") != nil { s.mouseInteractive = d.bool(forKey: "mouseInteractive") }
        if d.object(forKey: "chaseCursor") != nil { s.chaseCursor = d.bool(forKey: "chaseCursor") }
        if d.object(forKey: "jumpOnDoubleClick") != nil { s.jumpOnDoubleClick = d.bool(forKey: "jumpOnDoubleClick") }
        return s
    }

    func save() {
        defaults.set(scale, forKey: "scale")
        defaults.set(speedMode, forKey: "speedMode")
        defaults.set(coat.rawValue, forKey: "coat")
        defaults.set(overDock, forKey: "overDock")
        defaults.set(clickThrough, forKey: "clickThrough")
        defaults.set(mouseInteractive, forKey: "mouseInteractive")
        defaults.set(chaseCursor, forKey: "chaseCursor")
        defaults.set(jumpOnDoubleClick, forKey: "jumpOnDoubleClick")
    }
}
