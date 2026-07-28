# Changelog

All notable changes to SonicEdge are documented here. This project follows
[Semantic Versioning](https://semver.org/).

## [1.0.1]

### Added
- **Fans & Sensors** tab — live CPU, GPU and motherboard temperatures and fan speeds
  (monitoring only) via LibreHardwareMonitor, color-coded by heat. Lazily initialized when
  the tab is first opened.

## [1.0.0] — Initial release

### Added
- **Equalizer** — 10-band graphic EQ (31 Hz – 16 kHz) with a live frequency-response curve,
  clip-safe auto-preamp, and gaming presets.
- **Gunfire Tamer** — frequency-targeted normalization of harsh gunfire, with an intensity
  slider, plus a Footstep Boost.
- **3D Audio** — spatial editor with a draggable soundstage pad (stereo width + crossfeed).
- **Microphone** — recording boost, voice-clarity EQ, and RNNoise background-noise removal
  via an auto-installed VST2 plugin.
- **Voice FX** — voice changer with Telephone, Megaphone, Radio, Underwater, Villain and
  Squeaky effects.
- **Gamer Mode** — integrated one-click Windows gaming tweaks with a live resource monitor
  and safe revert (restore point + settings backup).
- **Output/mic device selection**, applied live and scoped per device.
- **Settings persistence** to `%AppData%\SonicEdge`.
- **In-app engine + plugin installers** (Equalizer APO and RNNoise).
- **In-app updater** that checks GitHub Releases and installs updates.
- **One-click installer** (Inno Setup) bundling the app and the audio engine.
