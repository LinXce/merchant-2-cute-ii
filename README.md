# [STS2 mod] Merchant 2 Cute II

![godot](https://img.shields.io/badge/godot-4.5-478cbf?style=flat)
![dotnet](https://img.shields.io/badge/.NET-9.0-512bd4?style=flat)
![game](https://img.shields.io/badge/STS2-0.107.1%20~%200.115.0-8a1c1c?style=flat)
![version](https://img.shields.io/badge/version-2.1.2-red?style=flat)
![license](https://img.shields.io/badge/license-GPL--3.0-blue?style=flat)

[English](README.md) · [简体中文](README.zh-CN.md)

A texture-replacement mod for **Slay the Spire 2** that turns the merchant (and the reverse merchant) into a cute girl — new Spine art, mix-and-match body/hand sets, and custom shop voices. No gameplay changes.

Artwork was AI-generated and then edited by hand.

## Preview

**Shop merchant**

<img width="820" alt="shop merchant" src="README.assets/8d707eb1d584fb71e47a80c297b9c18d.png" />

<img width="820" alt="shop merchant" src="README.assets/8507226e653e177fe51e0caf408eef9a.png" />

**Reverse merchant / event & battle**

<img width="820" alt="reverse merchant" src="README.assets/e2f44f0a-9789-41a0-8275-2bbacbb8e855.png" />

<img width="820" alt="reverse merchant battle" src="README.assets/94c06d22-6e54-4b84-b5e2-214f7f9b769e.png" />

## Features

- **Player skin compatibility** — leaves every player's shop-pose animations to the game and their character skin mods. Delayed merchant-hand callbacks skip detached, replaced or deleted nodes.

- **Art and voices** preserve the original gold rewards, dialogue, fight transition and screen shake.
- **Body / hand sets can be mixed** — pick which art set the body uses and which the hands use, independently, for each merchant.
- **Hand variants** — `hand` / `barefoot` / `white stockings` / `black stockings`. Which variants are available follows the hand art you picked.
- **Shop leg texture** — an extra leg image in the normal shop UI. It only appears together with the `hand` variant and can be toggled on/off (default **on**). Blitz shops always hide it without changing the saved preference.
- **Shop voices** on game v0.115.0 and later include vanilla, Chinese, Japanese and US English. Both merchants share the High or Girl voice and a −12 to +12 dB slider. Combat audio stays unchanged.
- **Legacy config migration** — old `merchant2cute_config.json` is migrated automatically, and legacy key names are still written so downgrading stays safe.
- **Version tolerant** — no minimum game version is declared; version differences only select a code path (verified on 0.107.1 and 0.111.0).

## In-game settings

On game 0.113.1+, optional cooperation with **Skin Changer** preserves the original merchant config and console commands. A **Merchant appearance** button is also available on this mod's details page, including before selecting this skin. Deferred settings refreshes only affect the currently selected provider; older games retain their existing runtime path.

The settings service stays available after switching away from this merchant skin, including when Skin Changer removes the skin's runtime patches. Opening the mod details also loads the settings service without activating the skin.

**Blitz** has its own body art and uses the shop merchant's hand settings. On first upgrade, Skin Changer versions with a separate Blitz group inherit this skin from the regular shop if the Blitz choice is missing. Saved vanilla and third-party selections stay unchanged. If only Blitz shows the original merchant, select `Merchant2CuteII` in Skin Changer's Blitz merchant group.

`Settings → Game Settings → 「商人外观」 → 打开设置` opens a full settings page (not a popup), with the same layout as the vanilla settings screen. Changes apply immediately.

<img width="820" alt="settings page" src="README.assets/bbf57a88-c6ec-4193-9733-68d0ab72c55d.png" />

Choose **body art**, **hand art** and **hand variant** separately for each merchant. Under **Merchant voice**, set the language, style and volume. Choose Vanilla to turn replacements off. Everything is stored in `merchant2cute_config.json` under the user data directory, and can also be changed from the console.

## Installation

1. Download the archive from [Releases](https://github.com/LinXce/merchant-2-cute-ii/releases).
2. Extract it into `Slay the Spire 2/mods/` (create the folder if it does not exist).
3. Launch the game. If you prefer not to use the console, edit `merchant2cute_config.json` in the user data directory instead.

Targets Slay the Spire 2 **0.107.1 ~ 0.115.0**. No other mods are required. See the validation limits below.

## Console commands

Press `` ` `` to open the console.

```
merchant status                       # current settings for both merchants
merchant real|fake body  <own|other>   # body art set (reverse merchant is fixed to its own)
merchant real|fake hand-set <own|other>
merchant real|fake hand  <hand|foot|white|black|toggle>
merchant real|fake leg   <on|off|toggle>
merchant voice zh high                # Chinese, High
merchant voice jp girl                # Japanese, Girl
merchant voice en                     # English, keep current style
merchant voice tone high|girl          # change style only
merchant voice default|toggle|status
merchant voice db <value>
merchant tune                        # fine-tune the visual offset/scale, per merchant × art set
```

## Compatibility

| Game version | Result |
|---|---|
| 0.107.1 | tested ✔ |
| 0.111.0 | tested ✔ |
| 0.113.0 | v2 resource playback, settings persistence and patch signatures checked; final full game regression pending |
| 0.113.1 to 0.114.x | Legacy voices and optional Skin Changer integration |
| 0.115.0 | Tested 21 voice groups, persistence and optional Skin Changer 1.0.36 and 1.0.48 with the installed game assembly in headless MegaDot |
| 0.109.x | expected to work (between the two compatibility thresholds) |

The new voice routing starts at game v0.115.0. Older or unknown versions retain the legacy vanilla, Japanese and Chinese choices. Branch tests use version overrides on the current game assembly. Full game and two-machine multiplayer tests are pending.

## Changelog

**v2.1.2**

- Fixes an asset collision on iOS ports that cache the original merchant before loading mods. Both merchants can now use their custom body and hand art. Blitz keeps its own portrait and follows the shop merchant's hand settings.
- Desktop loading stays the same. Skin Changer still handles selection and resources when it manages this skin.
- Replace the DLL, PCK and JSON together. Keep your existing settings. Tested with simulated iOS load orders on desktop. Testing on an iOS device is still pending.

**v2.1.1**

- Blitz keeps its own art, six token slots, outline and end animation when the shop merchant borrows the reverse merchant's body.
- Restores the selected Blitz hand variant under Skin Changer. Live swaps release stale scene ownership and keep the current inventory and purchases.
- The merchant returns to idle after a foul potion. Borrowed reverse merchant art reacts with a brief tilt and tint, keeping the hitbox in place.
- Releases temporary Spine objects promptly and aligns the internal and external manifest versions. Art and recordings are unchanged from v2.1.0.

**v2.1.0**

- Adds 282 offline clips for regular shops, Blitz and the reverse merchant. The shop merchant retains the original Chinese High recordings. Japanese uses Base for High and Ono_Anna for Girl.
- Preserves language and volume. Older settings default to High. Rapid purchases share one response. Closing the shop or changing voice settings stops the current line.
- Keeps player poses and other skin callbacks in multiplayer. With Skin Changer, each merchant uses the new voices only when its skin is selected.

**v2.0.0**

- Connects the dedicated Blitz art while keeping its animations, outline skins and six token slots.
- Saves verified temporary config files before replacement, restores newer fallback configs and preserves explicit schema 2 settings.
- Prevents console startup and optional BaseLib initialization from overwriting the main config.
- Keeps hand/foot controls in the settings page and displays save status, config location and application timing.
- Loads skeletons on demand and prevents replacement after nodes enter the tree; settings entry copies exclude original signal connections.
- Engine and logic checks pass; complete game testing with other mods remains pending. The workspace validation record is at `../../dist/merchant-2-cute-ii/v2.0.0/CHECKS.txt`.

**v1.6.1**

- Settings page now follows the game language (English / Chinese).
- Settings UI reworked: real entry row inside the vanilla settings screen, opened as a full page.
- Silent-failure fixes: voice replacement now also hooks the real audio entry point (`NAudioManager`), so lines that were previously skipped are replaced too.
- Config file lookup is now multi-path with a bounded scan — fixes "cannot read config" on mobile ports; a default config is created on first run.
- Version compatibility: capability flags with the historical thresholds, positional Harmony binding, and no declared minimum game version.
- Leg texture now defaults to on and only applies with the `hand` variant.

**v1.6.0**

- Settings rework: body and hand art can be mixed across sets, per merchant.
- New settings page inside the vanilla settings screen, following the game's theme and wording.
- Voice replacement now covers both merchants and both audio entry points.
- Leg texture rule: only with the `hand` variant, toggleable, default on.
- Reverse merchant body art is locked to its own set.

## License

[GNU General Public License v3.0](LICENSE.txt)
