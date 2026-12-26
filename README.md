# [STS2 mod] Merchant 2 Cute II

![godot](https://img.shields.io/badge/godot-4.5-478cbf?style=flat)
![dotnet](https://img.shields.io/badge/.NET-9.0-512bd4?style=flat)
![game](https://img.shields.io/badge/STS2-0.107.1%20~%200.115.0-8a1c1c?style=flat)
![version](https://img.shields.io/badge/version-2.3.3-red?style=flat)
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
- **Art selection** is independent for each merchant. The regular merchant can borrow the reverse merchant's body. The reverse and Blitz merchants keep their own bodies.
- **Hand styles** follow the selected hand art. Shop art supports the hand, three classic foot styles, three revised styles and two stirrup styles. An optional anklet is available for all eight foot styles and defaults to off. Reverse art keeps its hand and original foot with the anklet included.
- **Extra leg art** defaults to on. Only the regular shop shows it, with the merchant's own body and hand art and the hand style selected. Blitz and reverse shops keep it hidden.
- **Shop voices** on game v0.115.0 and later include vanilla, Chinese, Japanese and US English. All three languages offer High and Girl. Chinese and Japanese each have a Classic option. Both merchants share the voice settings and a −12 to +12 dB slider. Combat audio stays unchanged.
- **Saved choices** are tracked separately for each merchant and hand art set. The mod reads existing settings and writes the nearest classic style to the legacy fields.

## In-game settings

Optional **Skin Changer** support is available on Steam's default **0.111.1** release and on **0.113.1 and later**. If you use Skin Changer, load it before this mod and restart the game after changing the order. The mod also works on its own. Version 0.111.1 uses the regular and fake shops, keeps the legacy voices and leaves Blitz selections untouched.

Open **Merchant appearance** on this mod's details page to save settings even while the skin is inactive. Refreshes affect only merchants using this skin. Skin Changer 1.0.48 allows independent choices. If only the fake merchant looks unchanged, check whether it follows a monster category priority and select `Merchant2CuteII` manually for that group. Skin Changer 1.0.36 links the two merchants.

**Blitz** has its own body art and uses the shop merchant's hand settings. On first upgrade, Skin Changer versions with a separate Blitz group inherit this skin from the regular shop if the Blitz choice is missing. Saved vanilla and third-party selections stay unchanged. If only Blitz shows the original merchant, select `Merchant2CuteII` in Skin Changer's Blitz merchant group.

Open `Settings → Game Settings → Merchant appearance → Open settings`. Pick a merchant on the left. The preview on the right follows your changes. You can also switch preview tabs without saving a choice or activating the skin.

<img width="920" alt="Merchant settings on the left and the selected artwork on the right" src="README.assets/settings/en.png" />

Body and hand art sets take effect on the next shop visit. Styles, anklets and voices update immediately. Both merchants share the voice settings. Choose a custom voice language and select **Listen** to hear the current merchant's greeting. Choose **Vanilla** to turn voice replacement off. Game version 0.111.1 offers the original Chinese and Japanese options.

Changes save automatically to `user://merchant2cute_config.json` by default. Hover over the save status in the left panel or run `merchant config` to see the active file path.

## Installation

1. Download the archive from [Releases](https://github.com/LinXce/merchant-2-cute-ii/releases).
2. Extract it into `Slay the Spire 2/mods/` (create the folder if it does not exist).
3. Launch the game. If you prefer not to use the console, edit `merchant2cute_config.json` in the user data directory instead.

Targets Slay the Spire 2 **0.107.1 ~ 0.115.0**. No other mods are required. See the validation limits below.

## Console commands

Press `` ` `` to open the console.

```
merchant status                       # current settings for both merchants
merchant config                       # active path and save status
merchant real body <own|other>        # regular merchant only
merchant real|fake hand-set <own|other>
merchant real|fake hand <hand|foot|white|black|foot_new|white_new|black_new|white_stirrup|black_stirrup|toggle>
merchant real|fake anklet <on|off|toggle>
merchant real leg <on|off|toggle>     # extra decoration in the regular shop
merchant voice zh high                # Chinese, High
merchant voice zh classic             # Classic Chinese voice
merchant voice jp girl                # Japanese, Girl
merchant voice jp classic             # Classic Japanese voice
merchant voice en                     # English, reuse the last High or Girl selection
merchant voice tone high|girl|classic  # change style only, classic works in Chinese and Japanese
merchant voice default|toggle|status
merchant voice db <value>
merchant tune                        # fine-tune the visual offset/scale, per merchant × art set
```

## Compatibility

| Game version | Result |
|---|---|
| 0.107.1 and 0.111.0 | Verified Spine calls, potion reactions and idle recovery with version overrides on the installed runtime |
| 0.111.1 (Steam default) | Tested regular and fake shops in the game client. Checked skin changes, inventory and saved settings with Skin Changer 1.0.36 and 1.0.48 |
| 0.113.0 | Regular, Blitz and reverse shops tested with archived game assemblies and scenes |
| 0.113.1 to 0.114.x | Legacy voices and optional Skin Changer integration |
| 0.115.0 (Steam public-beta) | Tested regular, Blitz and fake shops in the game client. Checked 21 voice groups, persistence and Skin Changer 1.0.36 and 1.0.48 in MegaDot |

Older and unknown game versions retain the vanilla, Japanese and Chinese voice choices. Desktop simulations cover iOS loading order and two-player visuals. Physical iOS devices and two-machine network sessions remain untested.

## Changelog

**v2.3.3**

- On game v0.115.0 and later, choose **Japanese → Classic (Japanese)** and press **Listen** to hear the original greeting. Both merchants share it as they did in earlier versions.
- The original Japanese MP3s for the greeting, purchase thanks and low-gold response play first in their rotations. Another 43 lines cover the regular shop, Blitz and the reverse merchant. Combat sounds stay unchanged.
- The mod remembers the Classic choice separately for Chinese and Japanese. Existing language, style and volume settings carry over. On game v0.111.1, selecting Japanese still plays the original recordings.

**v2.3.2**

- On game v0.115.0 and later, choose **Chinese → Classic (Chinese)** to hear the original two greetings, purchase thanks and low-gold response. Each plays first in its rotation.
- Added 43 short, understated lines for regular shops, Blitz and the reverse merchant.
- Existing voice and volume settings carry over. The mod remembers Classic separately when you switch to Japanese or English. Game v0.111.1 keeps its original Chinese voice support.
- Older game versions now play the original sound if a recording is missing or empty. Merchant voices stay silent in noninteractive mode.

**v2.3.1**

- Verified Foul Potion rewards on 0.111.1 and 0.115.0, both standalone and with Skin Changer. Gameplay, artwork and voices are unchanged from 2.3.0.
- Throwing the potion at the real merchant awards the thrower 100 gold before relic effects. Bowler Hat raises the reward to 125 and Ectoplasm blocks it. Throwing it at the reverse merchant triggers combat.

**v2.3.0**

- From December 23 through 31 each year, the regular, Blitz and reverse merchants wear Santa hats. The hats follow their movements and hover outlines and disappear at local midnight on January 1. With Skin Changer, only merchants using this mod's skin get a hat.
- Fixed incorrect art, hand styles and voice ownership after changing or reactivating skins on 0.111.1. Temporary animation objects now release immediately on that version.
- The regular merchant now has separate normal and foul idle animations. Both keep the hover outline.
- Added five foot styles and an optional anklet. Fixed lost choices when switching hand art, drifting body positions and misplaced decorations when reopening the shop quickly.
- Each shop in a shared scene container now gets its own art. An interrupted Skin Changer ownership check leaves the current skin in place.
- Appearance changes keep speech playing. Volume adjustments apply to the current line. The newest valid settings take priority even when two files were updated within a second.
- Replace the DLL, PCK and JSON together. Existing settings can stay in place.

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
