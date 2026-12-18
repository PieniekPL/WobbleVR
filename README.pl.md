<p align="center">
  <a href="https://buymeacoffee.com/pieniek"><img src="https://img.shields.io/badge/Postaw%20mi%20kaw%C4%99-wesprzyj%20moda-FFDD00?style=for-the-badge&logo=buymeacoffee&logoColor=black" alt="Buy me a coffee"></a>
  <br><b>Podoba Ci się mod? Wesprzyj go: <a href="https://buymeacoffee.com/pieniek">buymeacoffee.com/pieniek</a> ☕</b>
</p>

# WobbleVR: Wobbledogs w VR

Nieoficjalny mod VR do [Wobbledogs](https://store.steampowered.com/app/1424330/Wobbledogs/) (Steam). Grasz jako olbrzymi
„bóg psów”: chodzisz po zagrodach, łapiesz psy ręką, rzucasz nimi, głaszczesz je i klikasz menu laserem.

🇬🇧 [English version](README.md)

> **Status:** przetestowane na **Linuksie** (CachyOS, Steam + Proton, Meta Quest 3 przez WiVRn). **Na Windowsie jeszcze
> nie testowane**, ale mod używa standardowego SteamVR/OpenVR, więc powinien działać. Zgłoszenia mile widziane w
> [Issues](../../issues).

## Szybka instalacja (5 minut)

1. **Pobierz** [`WobbleVR-v0.1.0.zip`](../../releases/latest) z zakładki Releases.
2. **Otwórz folder gry:** w Steam prawy przycisk na **Wobbledogs** → **Zarządzaj** → **Przeglądaj pliki lokalne**.
3. **Rozpakuj wszystko** z zipa do tego folderu (obok `WobbleDogs.exe`). Gdy zapyta o scalenie folderów, wybierz *tak*.
4. **Ustaw opcje uruchamiania:** prawy przycisk na Wobbledogs → **Właściwości** → **Ogólne** → **Opcje uruchamiania** i wklej linijkę dla siebie:

   | Twój sprzęt | Wklej to |
   |---|---|
   | **Windows** (SteamVR, Quest Link, Air Link, Virtual Desktop) | `-vrmode OpenVR` |
   | **Linux + WiVRn** (Quest / Pico) | `WINEDLLOVERRIDES="winhttp=n,b" PRESSURE_VESSEL_FILESYSTEMS_RW=$XDG_RUNTIME_DIR/wivrn/comp_ipc %command% -vrmode OpenVR` |
   | **Linux + SteamVR / ALVR** | `WINEDLLOVERRIDES="winhttp=n,b" %command% -vrmode OpenVR` |

5. **Załóż gogle i najpierw włącz VR** (SteamVR na Windowsie, WiVRn albo SteamVR na Linuksie), **potem kliknij Graj** w Steam.

Gotowe. Jeśli coś nie działa, zobacz dokładne kroki dla [Windowsa](#windows) albo [Linuksa](#linux-każda-dystrybucja)
i sekcję [Problemy](#problemy) niżej.

## Wymagania

| | Minimum | Zalecane |
|---|---|---|
| Procesor | Intel Core i5-4590 / AMD Ryzen 5 1500X | Intel Core i5-9600K / AMD Ryzen 5 3600 lub lepszy |
| Karta graficzna | NVIDIA GTX 1060 6 GB / AMD RX 580 8 GB | NVIDIA RTX 2070 / AMD RX 6700 XT lub lepsza |
| RAM | 8 GB | 16 GB |
| Dysk | ok. 2 GB (gra) + 30 MB (mod) | SSD |
| Gogle | dowolne zgodne z OpenVR/SteamVR, z dwoma kontrolerami | Meta Quest 2/3/3S/Pro, Valve Index, Pico 4 |
| Sieć (gogle bezprzewodowe) | router Wi-Fi 5 GHz, PC na kablu | router Wi-Fi 6/6E, PC na kablu |

Sama gra na monitorze potrzebuje tylko Intel HD 4600 i 8 GB RAM. Wyższe wymagania wynikają z VR: obraz jest renderowany
dwa razy, w rozdzielczości gogli, przy 72–120 FPS.

## Instalacja (każdy system)

1. Pobierz **`WobbleVR-vX.Y.Z.zip`** z zakładki [Releases](../../releases).
2. W Steam: prawy przycisk na **Wobbledogs** → **Zarządzaj** → **Przeglądaj pliki lokalne**. Otworzy się folder z
   `WobbleDogs.exe`.
3. Rozpakuj **całą zawartość** zipa do tego folderu. Obok `WobbleDogs.exe` mają się znaleźć `winhttp.dll`,
   `doorstop_config.ini`, ukryty plik `.doorstop_version` i folder `BepInEx`.
4. Ustaw opcje uruchamiania dla swojego systemu (niżej): Wobbledogs → **Właściwości** → **Ogólne** → **Opcje uruchamiania**.
5. Najpierw włącz runtime VR i połącz gogle, potem uruchom grę ze Steama.

## Windows

1. Zainstaluj **SteamVR** (Steam → Biblioteka → Narzędzia → SteamVR).
2. Podłącz gogle do SteamVR:
   - **Index / Vive / WMR / Pico**: normalnie.
   - **Meta Quest**: **Quest Link / Air Link** (aplikacja Meta Quest Link), **Virtual Desktop** (runtime: SteamVR)
     albo **Steam Link**. SteamVR musi być uruchomiony.
3. Opcje uruchamiania:
   ```
   -vrmode OpenVR
   ```

## Linux (każda dystrybucja)

Gra działa przez **Protona**: Właściwości → **Zgodność** → wymuś **Proton Experimental** albo nowy **GE-Proton**.
Mod ładuje się przez `winhttp.dll`, dlatego potrzebne jest `WINEDLLOVERRIDES="winhttp=n,b"`.

### A: WiVRn (Quest, Pico, bezprzewodowo). Polecane.

1. Zainstaluj **WiVRn** na PC:
   - **każda dystrybucja (Flatpak):** `flatpak install flathub io.github.wivrn.wivrn`
   - **Arch / CachyOS / Manjaro:** z AUR, np. `paru -S wivrn-server wivrn-dashboard`
   - **Fedora, openSUSE, NixOS, Ubuntu/Debian:** paczki wymienione na [GitHubie WiVRn](https://github.com/WiVRn/WiVRn)
2. Zainstaluj aplikację **WiVRn na goglach** i sparuj ją z PC.
3. W panelu WiVRn **włącz zgodność z OpenVR** (xrizer albo OpenComposite). Bez tego gra nie widzi gogli.
4. Opcje uruchamiania:
   ```
   WINEDLLOVERRIDES="winhttp=n,b" PRESSURE_VESSEL_FILESYSTEMS_RW=$XDG_RUNTIME_DIR/wivrn/comp_ipc %command% -vrmode OpenVR
   ```
5. Połącz gogle w WiVRn, potem uruchom grę.

**Steam z Flatpaka** potrzebuje dostępu do gniazd WiVRn:
```
flatpak override --user --filesystem=xdg-run/wivrn:ro --filesystem=xdg-config/openxr:ro --filesystem=xdg-config/openvr:ro com.valvesoftware.Steam
```
Jeśli WiVRn też jest z Flatpaka, dodaj `--filesystem=/var/lib/flatpak/app/io.github.wivrn.wivrn:ro`. To samo można
ustawić w aplikacji [Flatseal](https://flathub.org/apps/com.github.tchx84.Flatseal).

### B: SteamVR (Index, Vive, ALVR…)

1. Zainstaluj SteamVR i sprawdź, czy widzi gogle. Quest bez WiVRn: [ALVR](https://github.com/alvr-org/ALVR).
2. Opcje uruchamiania:
   ```
   WINEDLLOVERRIDES="winhttp=n,b" %command% -vrmode OpenVR
   ```

## Sterowanie

| Kontroler | Akcja |
|---|---|
| Prawy spust | laser = mysz gry: łapanie (trzymaj), klikanie menu, tabletu i przycisków |
| Puszczenie spustu w ruchu | **rzut** z prędkością ręki |
| Prawa gałka ↑/↓ (gdy coś trzymasz) | odsuń / przyciągnij |
| Prawy grip (gdy coś trzymasz) | przyciągnij do ręki |
| Prawy grip przy psie | **głaskanie ręką** |
| A | przełącz głaskanie / łapanie laserem |
| B | prawy klik (anuluj, upuść przedmiot, zamknij okno) |
| Prawa gałka ←/→ | obrót o 45° |
| Prawa gałka ↑/↓ | lot w górę / w dół |
| Lewa gałka | chodzenie (z lewym spustem szybciej) |
| Kliknięcie lewej gałki | wycentrowanie widoku |
| X | tryb olbrzyma (widok z góry) |
| Y | tablet: na ręce → ekran przed Tobą → ukryty |
| Menu | pauza |

Ustawienia: `BepInEx/config/pl.wobblevr.cfg` w folderze gry (opis w [README.md](README.md#settings)).

## Problemy

| Problem | Rozwiązanie |
|---|---|
| Gra startuje płasko | Brak `-vrmode OpenVR` albo runtime VR włączony po grze. Na Linuksie: włącz zgodność z OpenVR w WiVRn. |
| Moda w ogóle nie ma | Linux: brak `WINEDLLOVERRIDES="winhttp=n,b"`. Każdy system: pliki z zipa nie leżą obok `WobbleDogs.exe`. |
| Czarny obraz w goglach (Linux + WiVRn) | Brak `PRESSURE_VESSEL_FILESYSTEMS_RW=...` albo uprawnień Flatpaka |
| Jesteś za mały / za duży / w podłodze | Kliknij lewą gałkę. Zmień `PlayerHeight` / `WorldScale`. |
| Gra się tnie | Zmniejsz `RenderScale`. Wi-Fi 5 GHz, PC na kablu. |

Zgłaszając błąd, dołącz `BepInEx/LogOutput.log` z folderu gry.

## Odinstalowanie

Usuń `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version` i folder `BepInEx`. Wyczyść opcje uruchamiania. Potem
w Steam: Właściwości → **Zainstalowane pliki** → **Sprawdź spójność plików gry**.

---

Wobbledogs © Animal Uprising / Secret Mode. To fanowski mod, niezwiązany z twórcami gry. Paczka nie zawiera plików
gry, więc potrzebujesz własnej kopii ze Steama.

Jeśli mod Ci się podoba, możesz [postawić mi kawę](https://buymeacoffee.com/pieniek) ☕
