#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
SRC_DIR="$SCRIPT_DIR/Sources"
BUILD_DIR="$SCRIPT_DIR/build"
APP_NAME="OlafDesktop"
APP_BUNDLE="$BUILD_DIR/$APP_NAME.app"
CONTENTS="$APP_BUNDLE/Contents"
MACOS_DIR="$CONTENTS/MacOS"
RES_DIR="$CONTENTS/Resources"

rm -rf "$BUILD_DIR"
mkdir -p "$MACOS_DIR" "$RES_DIR"

SWIFT_FILES=(
  "$SRC_DIR/Models.swift"
  "$SRC_DIR/AppSettings.swift"
  "$SRC_DIR/Sprites/SpritePalette.swift"
  "$SRC_DIR/Sprites/CatCoatModels.swift"
  "$SRC_DIR/Sprites/CatHeads.swift"
  "$SRC_DIR/Sprites/CatBodies.swift"
  "$SRC_DIR/Sprites/CatSprites.swift"
  "$SRC_DIR/CatRenderer.swift"
  "$SRC_DIR/CatBehavior.swift"
  "$SRC_DIR/StatusMenuController.swift"
  "$SRC_DIR/CatWindowController.swift"
  "$SRC_DIR/main.swift"
)

echo "Compilare arm64 (Apple Silicon)..."
swiftc -O -target arm64-apple-macos12.0 \
  -framework AppKit -framework CoreGraphics -framework Foundation \
  "${SWIFT_FILES[@]}" \
  -o "$BUILD_DIR/${APP_NAME}-arm64"

echo "Compilare x86_64 (Intel Mac)..."
swiftc -O -target x86_64-apple-macos12.0 \
  -framework AppKit -framework CoreGraphics -framework Foundation \
  "${SWIFT_FILES[@]}" \
  -o "$BUILD_DIR/${APP_NAME}-x86_64"

echo "Creare Universal Binary (Apple Silicon + Intel)..."
lipo -create "$BUILD_DIR/${APP_NAME}-arm64" "$BUILD_DIR/${APP_NAME}-x86_64" \
  -output "$MACOS_DIR/$APP_NAME"
chmod +x "$MACOS_DIR/$APP_NAME"
rm -f "$BUILD_DIR/${APP_NAME}-arm64" "$BUILD_DIR/${APP_NAME}-x86_64"

# Generate crisp pixel-art AppIcon.icns from SpritePalette.iconGrid
echo "Generare AppIcon.icns..."
ICONSET="$BUILD_DIR/AppIcon.iconset"
mkdir -p "$ICONSET"
swift - "$ICONSET" <<'SWIFT_EOF'
import AppKit
import CoreGraphics
import Foundation

let outDir = CommandLine.arguments[1]
let grid = [
    ".k............k.",
    "kek..........kek",
    "kedk........kdek",
    "kedekkkkkkkkedek",
    "kdpwwccccccwwpdk",
    "kaccccggggccccak",
    "kagmmdmmmmmmmgak",
    "kagmWKbmmWKbmgak",
    "kagmKKbmmKKbmgak",
    "kagmmddnnmdmmgak",
    "kaagmmmnnmmmgaak",
    ".kaaagmddmgaaak.",
    "..kaaaaccaaaak..",
    "...kksssssskk...",
    ".....kkkkkk.....",
    "................"
]

func color(_ ch: Character) -> (UInt8, UInt8, UInt8, UInt8) {
    switch ch {
    case "k": return (62, 55, 50, 255)
    case "K": return (22, 19, 20, 255)
    case "n": return (54, 48, 46, 255)
    case "e": return (84, 76, 70, 255)
    case "d": return (118, 110, 102, 255)
    case "m": return (154, 146, 136, 255)
    case "g": return (192, 184, 172, 255)
    case "a": return (212, 204, 190, 255)
    case "s": return (222, 214, 198, 255)
    case "c": return (238, 232, 218, 255)
    case "w": return (249, 246, 238, 255)
    case "p": return (162, 138, 130, 255)
    case "b": return (118, 138, 152, 255)
    case "W": return (255, 255, 255, 255)
    default:  return (0, 0, 0, 0)
    }
}

func writePng(size: Int, filename: String) {
    var px = [UInt8](repeating: 0, count: size * size * 4)
    let scale = max(1, size / 16)
    let pad = (size - scale * 16) / 2
    for (y, row) in grid.enumerated() {
        for (x, ch) in row.enumerated() {
            let (r, g, b, a) = color(ch)
            if a == 0 { continue }
            for sy in 0..<scale {
                let py = pad + y * scale + sy
                if py < 0 || py >= size { continue }
                for sx in 0..<scale {
                    let pxPos = pad + x * scale + sx
                    if pxPos < 0 || pxPos >= size { continue }
                    let idx = (py * size + pxPos) * 4
                    px[idx] = r; px[idx+1] = g; px[idx+2] = b; px[idx+3] = a
                }
            }
        }
    }
    let data = Data(px)
    let provider = CGDataProvider(data: data as CFData)!
    let cg = CGImage(
        width: size, height: size, bitsPerComponent: 8, bitsPerPixel: 32,
        bytesPerRow: size * 4, space: CGColorSpaceCreateDeviceRGB(),
        bitmapInfo: CGBitmapInfo(rawValue: CGImageAlphaInfo.premultipliedLast.rawValue),
        provider: provider, decode: nil, shouldInterpolate: false, intent: .defaultIntent
    )!
    let rep = NSBitmapImageRep(cgImage: cg)
    let png = rep.representation(using: .png, properties: [:])!
    try! png.write(to: URL(fileURLWithPath: "\(outDir)/\(filename)"))
}

let specs: [(Int, String)] = [
    (16, "icon_16x16.png"), (32, "icon_16x16@2x.png"),
    (32, "icon_32x32.png"), (64, "icon_32x32@2x.png"),
    (128, "icon_128x128.png"), (256, "icon_128x128@2x.png"),
    (256, "icon_256x256.png"), (512, "icon_256x256@2x.png"),
    (512, "icon_512x512.png"), (1024, "icon_512x512@2x.png")
]
for (sz, name) in specs { writePng(size: sz, filename: name) }
SWIFT_EOF

iconutil -c icns "$ICONSET" -o "$RES_DIR/AppIcon.icns"
rm -rf "$ICONSET"

cat > "$CONTENTS/Info.plist" <<'PLIST_EOF'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleName</key>
    <string>OlafDesktop</string>
    <key>CFBundleDisplayName</key>
    <string>Olaf Desktop</string>
    <key>CFBundleIdentifier</key>
    <string>com.gamerul4111.olafdesktop</string>
    <key>CFBundleVersion</key>
    <string>1.0</string>
    <key>CFBundleShortVersionString</key>
    <string>1.0</string>
    <key>CFBundleExecutable</key>
    <string>OlafDesktop</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>CFBundleIconFile</key>
    <string>AppIcon</string>
    <key>LSMinimumSystemVersion</key>
    <string>12.0</string>
    <key>LSUIElement</key>
    <true/>
    <key>NSHighResolutionCapable</key>
    <true/>
</dict>
</plist>
PLIST_EOF

echo "Semnare ad-hoc..."
codesign --force --deep --sign - "$APP_BUNDLE"

echo "Arhivare OlafDesktop-macOS.zip..."
(cd "$BUILD_DIR" && ditto -c -k --sequesterRsrc --keepParent "$APP_NAME.app" "$APP_NAME-macOS.zip")

ls -lh "$BUILD_DIR/$APP_NAME-macOS.zip"
echo "Succes! $APP_BUNDLE"
