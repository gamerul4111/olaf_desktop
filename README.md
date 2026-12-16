# Olaf Desktop

Un desktop pet pixel-art nativ pentru **Windows** și **macOS**, ușor pe resurse (~20 MB RAM, ~0% CPU, fără dependențe externe), inspirat de Olaf.

## Rulare rapidă

### Windows
Deschide direct `PisicaDesktop.exe` (nu necesită instalare sau runtime extern — folosește .NET Framework integrat în Windows).

### macOS (Apple Silicon M1–M4 & Intel)
1. Descarcă **`OlafDesktop-macOS.zip`** din secțiunea **Releases** (`macos-latest`) de pe GitHub.
2. Dezarhivează și mută `OlafDesktop.app` în `Applications` (sau oriunde vrei).
3. La prima deschidere (fiind semnată ad-hoc, fără certificat plătit Apple Developer): fă **Click dreapta (Control+Click) -> Open**, sau rulează o singură dată în Terminal:
   ```bash
   xattr -cr /Applications/OlafDesktop.app
   ```
4. *(Opțional)* Pentru ca Olaf să sară în două labe la dublu-click **oriunde** pe ecran (nu doar când dai click pe el), bifează `OlafDesktop` în **System Settings -> Privacy & Security -> Accessibility**.

## Funcționalități
- Se plimbă pe bara de jos (Taskbar pe Windows / Dock pe macOS), întoarce capul, stă jos, se spală pe lăbuță, face poziția „pâinică” (loaf), se întinde pe spate și doarme cu animație `Zzz`.
- **Interacțiune cu mouse-ul**: urmărește cursorul cu privirea, se bucură cu inimioare când o mângâi cu cursorul sau cu click, dă cu lăbuța după mouse, poate fi ridicată prin drag & drop și sare în două labe (`\o/`) la dublu-click.
- **Meniu click-dreapta & System Tray / Menu Bar**: selecție blană (`Olaf (de bază)`, `Misu (Tabby)`, `Oreo (Tuxedo)`, `Puppy (Scottish Fold)`), acțiuni manuale (cu durate lungi), blocare poziție curentă, mărime (`2x`/`3x`/`4x`), viteză, poziție pe bară/Dock, click-through, pauză.
- **Mod de sărbători**: între **1 decembrie (inclusiv)** și **1 ianuarie (exclusiv)**, pisica și iconița din tray poartă automat o căciuliță de Moș Crăciun (fără consum suplimentar de RAM sau CPU).

## Structura proiectului
```text
├── PisicaDesktop.exe        # Executabil Windows standalone (~77 KB)
├── build.ps1                # Script compilare Windows
├── src/                     # Cod sursă C# (Windows)
├── macos/
│   ├── build_macos.sh       # Script compilare Universal Binary macOS (.app + .zip)
│   └── Sources/             # Cod sursă nativ Swift + AppKit (macOS)
└── .github/workflows/
    └── build-macos.yml      # Build automat pe GitHub Actions (macos-latest -> Releases)
```

## Compilare din surse
- **Windows** (PowerShell):
  ```powershell
  powershell -ExecutionPolicy Bypass -File .\build.ps1
  ```
- **macOS** (Terminal, cu Xcode Command Line Tools):
  ```bash
  chmod +x ./macos/build_macos.sh
  ./macos/build_macos.sh
  ```
