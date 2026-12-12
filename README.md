# Olaf Desktop

Un desktop pet pixel-art nativ pentru Windows, ușor pe resurse (~22 MB RAM, ~0% CPU, executabil unic de ~73 KB fără dependențe externe), inspirat de Olaf.

## Rulare rapidă
Deschide direct `PisicaDesktop.exe` (nu necesită instalare sau runtime extern — folosește .NET Framework integrat în Windows).

## Funcționalități
- Se plimbă pe bara de jos (taskbar), întoarce capul, stă jos, se spală pe lăbuță, face poziția „pâinică” (loaf), se întinde pe spate și doarme cu animație `Zzz`.
- **Interacțiune cu mouse-ul**: urmărește cursorul cu privirea, se bucură cu inimioare când o mângâi cu cursorul sau cu click, dă cu lăbuța după mouse, poate fi ridicată prin drag & drop și sare în două labe (`\o/`) la dublu-click.
- **Meniu click-dreapta & System Tray**: acțiuni manuale, mărime (`2x`/`3x`/`4x`), viteză, poziție pe bară, click-through, pauză și pornire automată cu Windows.

## Compilare din surse
Rulează în PowerShell (Windows):
```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```
