<div align="center">

<img src="Assets/logo.png" width="112" alt="SonicEdge logo" />

# SonicEdge

**System-wide audio EQ, 3D spatial sound, mic FX and a voice changer — tuned for FPS.**

[![Release](https://img.shields.io/github/v/release/shhhitsok/SonicEdge?include_prereleases&sort=semver)](https://github.com/shhhitsok/SonicEdge/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/shhhitsok/SonicEdge/total)](https://github.com/shhhitsok/SonicEdge/releases)
[![License](https://img.shields.io/github/license/shhhitsok/SonicEdge)](LICENSE)
![Platform](https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-0078D6)
![Built with](https://img.shields.io/badge/.NET%208-WPF-512BD4)

[**Website**](https://shhhitsok.github.io/SonicEdge/) · [**Download**](https://github.com/shhhitsok/SonicEdge/releases/latest) · [Features](#-features) · [How it works](#-how-it-works)

</div>

---

SonicEdge is a clean, modern Windows audio app for gamers. It shapes your sound
**system-wide with near-zero latency** by driving [Equalizer APO](https://sourceforge.net/projects/equalizerapo/),
the open-source audio engine that lives inside the Windows audio pipeline — so it's fast
enough for competitive FPS, and it processes every app at once.

> **One installer does everything.** `SonicEdge-Setup.exe` installs the app *and* the audio
> engine — no separate downloads, no .NET to install. Your settings are remembered, and the
> app updates itself from GitHub.

## ✨ Features

Five tabs, one clean dark UI:

### 🎚 Equalizer
A 10-band graphic EQ (31 Hz – 16 kHz, ±12 dB) with a **live frequency-response curve**,
clip-safe auto-preamp, and gaming presets (FPS Competitive, Gunfire Tamer, Immersive 3D…).
Includes the **Gunfire Tamer** — normalizes the harsh 3–6 kHz crack of gunfire so loud
shots stop stabbing your ears — and a **Footstep Boost** for clearer positional cues.

### 🎧 3D Audio
A **spatial editor** with a draggable soundstage pad: set stereo **width** (mid/side) and
**crossfeed** for a natural, out-of-head sound on headphones. No DTS or extra hardware.

### 🎤 Microphone
Clean up your mic (scoped to the capture device so it never touches playback):
**recording boost**, a **voice-clarity filter** (rumble/pop high-pass, de-mud, presence,
de-harsh), and **background noise removal** via the free RNNoise VST2 plugin, which
SonicEdge downloads and wires in on first use.

### 🎭 Voice FX
A fun voice changer — one click applies a character effect to your mic: **Telephone,
Megaphone, Radio, Underwater, Villain, Squeaky.**

### 🎮 Gamer Mode
Built-in one-click Windows gaming tweaks (power plan, Game DVR, background apps, network
latency, telemetry and more) with a **live CPU/RAM monitor** and a **safe Revert** — a
restore point and settings backup are created before anything changes.

### 🌡 Fans &amp; Sensors
Live CPU, GPU and motherboard **temperatures and fan speeds** (via LibreHardwareMonitor),
color-coded by heat and updating in real time. Monitoring only — set fan curves in your BIOS
or vendor app.

Plus: **remembers your settings** between launches, **auto-updates** from GitHub, and a
non-destructive config that never clobbers your existing Equalizer APO setup.

## 📦 Install

1. Download **[`SonicEdge-Setup.exe`](https://github.com/shhhitsok/SonicEdge/releases/latest)**
   and run it.
2. The installer sets up SonicEdge **and** the Equalizer APO engine. Tick the output device
   (and mic) to enable, then **reboot once** to activate the engine.
3. Open SonicEdge — it detects the engine automatically. Pick a preset or dial your own.

*Windows 10/11, 64-bit. SonicEdge runs elevated (one UAC prompt) so it can write the engine
config. Settings live in `%AppData%\SonicEdge`.*

## 🔧 How it works

Real-time, system-wide audio EQ on Windows needs an **Audio Processing Object (APO)** inside
the audio pipeline — a normal app can't touch other apps' audio live. SonicEdge is a polished
front-end for **Equalizer APO**, which provides exactly that: it does the DSP with negligible
latency, and SonicEdge writes it a config describing the EQ, spatial, and mic processing.

- **Non-destructive:** SonicEdge only writes `config\sonicedge.txt` and adds one
  `Include:` line to `config.txt`. Delete those two things to fully remove it.
- **Mic noise removal & voice threshold** run through the RNNoise VST2 plugin; its
  fine-tuning lives in the plugin's own panel (Equalizer APO stores VST parameters opaquely).

## 🛠 Build from source

Requires the **.NET 8 SDK**.

```bash
# Run in development
dotnet run --project SonicEdge.csproj -c Release

# Publish a standalone single-file exe (bundles the runtime — needs nothing installed)
dotnet publish SonicEdge.csproj -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true -o dist
```

### Build the installer

Needs [Inno Setup 6](https://jrsoftware.org/isdl.php) and the Equalizer APO installer placed
at `installer/assets/EqualizerAPO-x64-1.4.2.exe`:

```bash
ISCC.exe installer\SonicEdge.iss   # -> installer\output\SonicEdge-Setup.exe
```

Pushing a `v*` git tag builds and publishes the installer automatically
([`.github/workflows/release.yml`](.github/workflows/release.yml)).

## 🧱 Project layout

```
SonicEdge/
  Models/            EqBand, EqState, MicState, Preset, VoiceEffectOption, SavedSettings
  Services/          audio-device enumeration, Equalizer APO config, engine & plugin
                     installers, response curve, settings store, GitHub updater
  ViewModels/        MainViewModel (audio) + Gaming/GamerModeViewModel (tweaks)
  Gaming/            integrated gaming-tweak engine (services + models)
  Views/             MainWindow (tabbed UI + live rendering)
  installer/         Inno Setup script -> one-click installer
  docs/              GitHub Pages landing page
```

## 🙏 Acknowledgements

- [**Equalizer APO**](https://sourceforge.net/projects/equalizerapo/) — the audio engine (GPL)
- [**Noise Suppression for Voice** (RNNoise)](https://github.com/werman/noise-suppression-for-voice) — mic noise removal (GPL)
- [**Inno Setup**](https://jrsoftware.org/isinfo.php) — the installer

These are separate programs SonicEdge installs or drives; they are not bundled into its source.

## 📄 License

[Apache-2.0](LICENSE).
