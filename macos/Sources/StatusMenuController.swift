import AppKit
import Foundation

// Manages the macOS Menu Bar icon (NSStatusItem) and Romanian right-click/status menu.
final class StatusMenuController: NSObject, NSMenuDelegate {
    private let settings: AppSettings
    private weak var host: CatWindowController?
    private let statusItem: NSStatusItem
    let menu: NSMenu

    private var miCoatOlaf: NSMenuItem!
    private var miCoatTabby: NSMenuItem!
    private var miCoatTuxedo: NSMenuItem!
    private var miCoatBritish: NSMenuItem!
    private var miScale2: NSMenuItem!
    private var miScale3: NSMenuItem!
    private var miScale4: NSMenuItem!
    private var miSpeed0: NSMenuItem!
    private var miSpeed1: NSMenuItem!
    private var miSpeed2: NSMenuItem!
    private var miPosAbove: NSMenuItem!
    private var miPosOver: NSMenuItem!
    private var miMouseInter: NSMenuItem!
    private var miChaseCursor: NSMenuItem!
    private var miJumpDblClick: NSMenuItem!
    private var miLockPose: NSMenuItem!
    private var miClickThrough: NSMenuItem!
    private var miPause: NSMenuItem!

    init(host: CatWindowController, settings: AppSettings, wearSantaHat: Bool) {
        self.host = host
        self.settings = settings
        self.statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.squareLength)
        self.menu = NSMenu()
        super.init()

        buildMenu()
        menu.delegate = self
        statusItem.button?.image = SpritePalette.createStatusBarIcon(coat: settings.coat, wearSantaHat: wearSantaHat)
        statusItem.button?.toolTip = "Olaf Desktop (click pt opțiuni)"
        statusItem.menu = menu
        updateChecks()
    }

    func updateIcon(wearSantaHat: Bool) {
        statusItem.button?.image = SpritePalette.createStatusBarIcon(coat: settings.coat, wearSantaHat: wearSantaHat)
    }

    private func addItem(_ targetMenu: NSMenu, title: String, action: Selector, tag: Int = 0) -> NSMenuItem {
        let item = NSMenuItem(title: title, action: action, keyEquivalent: "")
        item.target = self
        item.tag = tag
        targetMenu.addItem(item)
        return item
    }

    private func buildMenu() {
        _ = addItem(menu, title: "Mângâie pisica", action: #selector(onPet))
        _ = addItem(menu, title: "Vino la mouse!", action: #selector(onComeToMouse))

        let actionRoot = NSMenuItem(title: "Acțiune acum", action: nil, keyEquivalent: "")
        let actionSub = NSMenu()
        _ = addItem(actionSub, title: "Plimbare", action: #selector(onForceAction(_:)), tag: 0)
        _ = addItem(actionSub, title: "Stă jos & privește", action: #selector(onForceAction(_:)), tag: 1)
        _ = addItem(actionSub, title: "Sare în două labe", action: #selector(onForceAction(_:)), tag: 2)
        _ = addItem(actionSub, title: "Joacă-te cu lăbuța", action: #selector(onForceAction(_:)), tag: 3)
        _ = addItem(actionSub, title: "Poziția „pâinică” (Loaf)", action: #selector(onForceAction(_:)), tag: 4)
        _ = addItem(actionSub, title: "Pe spate (Relaxare)", action: #selector(onForceAction(_:)), tag: 5)
        _ = addItem(actionSub, title: "Se spală pe lăbuță", action: #selector(onForceAction(_:)), tag: 6)
        _ = addItem(actionSub, title: "Somn ușor", action: #selector(onForceAction(_:)), tag: 7)
        actionRoot.submenu = actionSub
        menu.addItem(actionRoot)

        menu.addItem(NSMenuItem.separator())

        miMouseInter = addItem(menu, title: "Interacțiune cu mouse-ul", action: #selector(onToggleMouseInter))
        miChaseCursor = addItem(menu, title: "Urmărește mereu cursorul", action: #selector(onToggleChase))
        miJumpDblClick = addItem(menu, title: "Sare în două labe la dublu-click", action: #selector(onToggleJumpDbl))
        miLockPose = addItem(menu, title: "Rămâne în poziția curentă (nu pleacă)", action: #selector(onToggleLockPose))

        menu.addItem(NSMenuItem.separator())

        let coatRoot = NSMenuItem(title: "Blană", action: nil, keyEquivalent: "")
        let coatSub = NSMenu()
        miCoatOlaf    = addItem(coatSub, title: "Olaf (de bază)", action: #selector(onCoat(_:)), tag: CatCoat.olaf.rawValue)
        miCoatTabby   = addItem(coatSub, title: "Misu (Tabby)", action: #selector(onCoat(_:)), tag: CatCoat.tabby.rawValue)
        miCoatTuxedo  = addItem(coatSub, title: "Oreo (Tuxedo)", action: #selector(onCoat(_:)), tag: CatCoat.tuxedo.rawValue)
        miCoatBritish = addItem(coatSub, title: "Puppy (Scottish Fold)", action: #selector(onCoat(_:)), tag: CatCoat.britishGrey.rawValue)
        coatRoot.submenu = coatSub
        menu.addItem(coatRoot)

        let sizeRoot = NSMenuItem(title: "Mărime", action: nil, keyEquivalent: "")
        let sizeSub = NSMenu()
        miScale2 = addItem(sizeSub, title: "Mică (2x)", action: #selector(onScale(_:)), tag: 2)
        miScale3 = addItem(sizeSub, title: "Normală (3x)", action: #selector(onScale(_:)), tag: 3)
        miScale4 = addItem(sizeSub, title: "Mare (4x)", action: #selector(onScale(_:)), tag: 4)
        sizeRoot.submenu = sizeSub
        menu.addItem(sizeRoot)

        let speedRoot = NSMenuItem(title: "Viteză", action: nil, keyEquivalent: "")
        let speedSub = NSMenu()
        miSpeed0 = addItem(speedSub, title: "Liniștită", action: #selector(onSpeed(_:)), tag: 0)
        miSpeed1 = addItem(speedSub, title: "Normală", action: #selector(onSpeed(_:)), tag: 1)
        miSpeed2 = addItem(speedSub, title: "Energică", action: #selector(onSpeed(_:)), tag: 2)
        speedRoot.submenu = speedSub
        menu.addItem(speedRoot)

        let posRoot = NSMenuItem(title: "Poziție pe Dock", action: nil, keyEquivalent: "")
        let posSub = NSMenu()
        miPosAbove = addItem(posSub, title: "Deasupra Dock-ului", action: #selector(onOverDock(_:)), tag: 0)
        miPosOver = addItem(posSub, title: "Peste Dock (jos)", action: #selector(onOverDock(_:)), tag: 1)
        posRoot.submenu = posSub
        menu.addItem(posRoot)

        miClickThrough = addItem(menu, title: "Click-through (nu bloca click-urile)", action: #selector(onToggleClickThrough))
        miPause = addItem(menu, title: "Pauză", action: #selector(onTogglePause))

        menu.addItem(NSMenuItem.separator())
        _ = addItem(menu, title: "Ieșire", action: #selector(onQuit))
    }

    func menuWillOpen(_ menu: NSMenu) {
        updateChecks()
    }

    func updateChecks() {
        miCoatOlaf.state = (settings.coat == .olaf) ? .on : .off
        miCoatTabby.state = (settings.coat == .tabby) ? .on : .off
        miCoatTuxedo.state = (settings.coat == .tuxedo) ? .on : .off
        miCoatBritish.state = (settings.coat == .britishGrey) ? .on : .off
        miScale2.state = (settings.scale == 2) ? .on : .off
        miScale3.state = (settings.scale == 3) ? .on : .off
        miScale4.state = (settings.scale == 4) ? .on : .off
        miSpeed0.state = (settings.speedMode == 0) ? .on : .off
        miSpeed1.state = (settings.speedMode == 1) ? .on : .off
        miSpeed2.state = (settings.speedMode == 2) ? .on : .off
        miPosAbove.state = !settings.overDock ? .on : .off
        miPosOver.state = settings.overDock ? .on : .off
        miMouseInter.state = settings.mouseInteractive ? .on : .off
        miChaseCursor.state = settings.chaseCursor ? .on : .off
        miJumpDblClick.state = settings.jumpOnDoubleClick ? .on : .off
        miLockPose.state = (host?.isPoseLocked == true) ? .on : .off
        miClickThrough.state = settings.clickThrough ? .on : .off
        miPause.state = (host?.isPaused == true) ? .on : .off
    }

    @objc private func onPet() { host?.petFromMenu() }
    @objc private func onComeToMouse() { host?.comeToMouseFromMenu() }

    @objc private func onForceAction(_ sender: NSMenuItem) {
        let map: [Int: CatState] = [
            0: .walk, 1: .sit, 2: .jumpToCursor, 3: .pawBat,
            4: .loaf, 5: .lounge, 6: .groom, 7: .sleep
        ]
        if let st = map[sender.tag] {
            host?.forceActionFromMenu(st)
            updateChecks()
        }
    }

    @objc private func onToggleMouseInter() {
        settings.mouseInteractive.toggle()
        settings.save()
        updateChecks()
    }

    @objc private func onToggleChase() {
        settings.chaseCursor.toggle()
        settings.save()
        if settings.chaseCursor { host?.startChasingCursor() }
        updateChecks()
    }

    @objc private func onToggleJumpDbl() {
        settings.jumpOnDoubleClick.toggle()
        settings.save()
        updateChecks()
    }

    @objc private func onToggleLockPose() {
        host?.toggleLockPose()
        updateChecks()
    }

    @objc private func onCoat(_ sender: NSMenuItem) {
        if let coat = CatCoat(rawValue: sender.tag) {
            host?.changeCoat(coat)
            updateChecks()
        }
    }

    @objc private func onScale(_ sender: NSMenuItem) {
        host?.changeScale(sender.tag)
        updateChecks()
    }

    @objc private func onSpeed(_ sender: NSMenuItem) {
        settings.speedMode = sender.tag
        settings.save()
        updateChecks()
    }

    @objc private func onOverDock(_ sender: NSMenuItem) {
        host?.changeOverDock(sender.tag == 1)
        updateChecks()
    }

    @objc private func onToggleClickThrough() {
        host?.toggleClickThrough()
        updateChecks()
    }

    @objc private func onTogglePause() {
        host?.togglePause()
        updateChecks()
    }

    @objc private func onQuit() {
        NSApp.terminate(nil)
    }
}
