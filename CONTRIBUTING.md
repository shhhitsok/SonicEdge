# Contributing to SonicEdge

Thanks for your interest! SonicEdge is a WPF (.NET 8) app that drives Equalizer APO.

## Getting set up

1. Install the **.NET 8 SDK** and (for testing audio) **Equalizer APO**.
2. Clone the repo and run:
   ```bash
   dotnet run --project SonicEdge.csproj -c Release
   ```
   The app runs elevated (it writes Equalizer APO's config under Program Files).

## Guidelines

- **Match the existing style.** The UI uses the design system in `App.xaml` (palette,
  toggles, cards); reuse those resources rather than hard-coding colors.
- **Keep audio DSP in `ConfigBuilder`.** It turns app state into Equalizer APO config text;
  keep it pure and covered by the kind of headless checks used during development.
- **Be non-destructive.** SonicEdge must never clobber a user's hand-written Equalizer APO
  config — write only to `sonicedge.txt` and the single managed `Include:` line.
- **Explain system changes.** Gamer Mode tweaks touch the registry, services and power
  settings; anything risky must be revertible and clearly labeled.

## Pull requests

- Keep PRs focused and describe the user-facing change.
- Make sure `dotnet build -c Release` is clean (no warnings) before opening the PR.

## Reporting issues

Open an issue with your Windows version, what you expected, what happened, and steps to
reproduce. For audio issues, mention your output/mic device and whether Equalizer APO is
enabled for it.
