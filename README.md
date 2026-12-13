# Olaf Desktop

Un desktop pet pixel-art nativ pentru Windows, ușor pe resurse (~22 MB RAM, ~0% CPU, executabil unic de ~75 KB fără dependențe externe), inspirat de Olaf.

## Rulare rapidă
Deschide direct `PisicaDesktop.exe` (nu necesită instalare sau runtime extern — folosește .NET Framework integrat în Windows).

## Funcționalități
- Se plimbă pe bara de jos (taskbar), întoarce capul, stă jos, se spală pe lăbuță, face poziția „pâinică” (loaf), se întinde pe spate și doarme cu animație `Zzz`.
- **Interacțiune cu mouse-ul**: urmărește cursorul cu privirea, se bucură cu inimioare când o mângâi cu cursorul sau cu click, dă cu lăbuța după mouse, poate fi ridicată prin drag & drop și sare în două labe (`\o/`) la dublu-click.
- **Meniu click-dreapta & System Tray**: acțiuni manuale (cu durate lungi), blocare poziție curentă, mărime (`2x`/`3x`/`4x`), viteză, poziție pe bară, click-through, pauză și pornire automată cu Windows.

## Structura proiectului
```text
src/
├── Program.cs               # Entry point (Mutex single-instance, DPI, Application.Run)
├── Models.cs                # Enum-uri și structuri (CatState, Particle)
├── NativeMethods.cs         # Declarații Win32 P/Invoke (UpdateLayeredWindow, GDI, WH_MOUSE_LL)
├── AppSettings.cs           # Salvare/încărcare settings.ini + Startup Windows
├── GlobalMouseHook.cs       # Detector global de dublu-click (non-blocking)
├── CatRenderer.cs           # Cache HBITMAP + randare alpha premultiplicată per-pixel
├── CatBehavior.cs           # State machine, durate reale, fizică, particule și interacțiuni mouse
├── CatPetForm.cs            # Fereastra transparentă și orchestrare drag/click/timer
├── TrayMenuController.cs    # Iconița din System Tray și meniul click-dreapta
└── Sprites/
    ├── SpritePalette.cs     # Paletă culori, blitter BGRA, particule și iconiță tray
    ├── CatHeads.cs          # Toate variantele de cap (față, clipit, squint, profil, sus, spate)
    ├── CatBodies.cs         # Toate corpurile și cadrele de animație
    └── CatSprites.cs        # Compunerea cadrelor finale (BuildAllFrames)
```

## Compilare din surse
Rulează în PowerShell (Windows):
```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```
