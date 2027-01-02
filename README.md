# Technomancer Tower Defense

**[⬇ Download the latest APK](https://github.com/Rakiir/technomancer-tower-defense/releases/latest)** (Android, from the latest GitHub release)

A minimalist, single-player, portrait tower defense game for Android, built in Unity 2D.
Neon "technomancy" visuals (glowing geometry, summoning circles, sacred-geometry emblems),
procedurally generated roads, six towers with branching upgrades, and endless waves.

![App icon](Assets/Art/AppIcon.png)

## Screenshots

<table>
  <tr>
    <td align="center"><a href="docs/screenshots/late-battle.png"><img src="docs/screenshots/late-battle.png" alt="Wave 13 on a tall arch, with towers of every type between its legs" width="240"></a><br>Late battle</td>
    <td align="center"><a href="docs/screenshots/early-battle.png"><img src="docs/screenshots/early-battle.png" alt="Wave 9 on a road with four loop-de-loops, with a Laser firing across it" width="240"></a><br>Laser firing</td>
    <td align="center"><a href="docs/screenshots/build.png"><img src="docs/screenshots/build.png" alt="The build bar with all six towers before wave 1" width="240"></a><br>Build bar</td>
  </tr>
  <tr>
    <td align="center"><a href="docs/screenshots/place-tower.png"><img src="docs/screenshots/place-tower.png" alt="Placing a Sniper, with its range ring and the no-build zone around the road" width="240"></a><br>Placing a tower</td>
    <td align="center"><a href="docs/screenshots/upgrade.png"><img src="docs/screenshots/upgrade.png" alt="A selected level 2 Railgun with its two specializations" width="240"></a><br>Choosing an upgrade</td>
    <td align="center"><a href="docs/screenshots/pause.png"><img src="docs/screenshots/pause.png" alt="Pause menu" width="240"></a><br>Pause menu</td>
  </tr>
  <tr>
    <td align="center"><a href="docs/screenshots/main-menu.png"><img src="docs/screenshots/main-menu.png" alt="Main menu" width="240"></a><br>Main menu</td>
    <td align="center"><a href="docs/screenshots/confirm.png"><img src="docs/screenshots/confirm.png" alt="Restart confirmation dialog" width="240"></a><br>Restart confirmation</td>
    <td align="center"><a href="docs/screenshots/game-over.png"><img src="docs/screenshots/game-over.png" alt="Game over summary" width="240"></a><br>Game over</td>
  </tr>
  <tr>
    <td align="center"><a href="docs/screenshots/high-scores.png"><img src="docs/screenshots/high-scores.png" alt="Local top 10" width="240"></a><br>High scores</td>
    <td align="center"><a href="docs/screenshots/statistics.png"><img src="docs/screenshots/statistics.png" alt="Lifetime statistics" width="240"></a><br>Statistics</td>
    <td align="center"><a href="docs/screenshots/settings.png"><img src="docs/screenshots/settings.png" alt="Settings" width="240"></a><br>Settings</td>
  </tr>
</table>

These images come from the game's own code running with a stand-in renderer outside Unity, so small details such as
text edges and particles may differ on a device.

## Player promise

Technomancer Tower Defense is free and open source, and it will stay that way:

- No advertisements, no microtransactions, no premium currencies
- No accounts, no online services, no analytics or tracking
- No energy systems or playtime limits
- Works fully offline. The Android build does not request the internet permission.
- Your progress (high scores, statistics, settings) is a local file you own

## How to play

Enemies enter through the summoning portal and follow the road to the exit core. On most maps the road
turns 6 to 12 times, always by the same angle. Others are special shapes, such as loop-de-loops, hearts and hourglasses. Where a
road crosses itself, enemies always go straight on. Each one that escapes costs a life. You start with 20 lives, and the run ends when they run out. Waves are endless. Survive as long as you can
and chase a place on your local top 10.

- **Build:** drag a tower from the bottom tray and drop it anywhere that isn't on the road, a portal or
  another tower. The tower floats above your finger and shows its range, and turns red where you can't build.
  Drop it back on the tray to cancel. You can also tap a tower, tap a spot, then tap the ghost or press BUILD.
- **Inspect / upgrade / sell:** tap a tower. Level 2 makes it stronger, and level 3 asks you to choose one of two
  specializations. That choice is permanent for the tower. Tap an upgrade to preview it before you buy.
  Selling refunds 70% of everything invested.
- **Attacks grow with level:** the Burst fires one more missile at each level, which share the volley's damage. The
  Autocannon and Laser draw one more line of bullets or beam (one attack's damage in total), except that the Amplifier
  fires one large beam. Railgun and Sniper shots get bigger.
- **Effects on enemies:** an enemy slowed by a Thumper turns blue, or brown in an Earthquake. A Tesla Tower zaps enemies
  with lightning, and Plasma Rounds set them on fire.
- **Paced bullets:** an Autocannon bullet takes one shot interval to reach its target, so you see each of its 4 (or 5)
  shots per second land as the next one leaves.
- **Homing missiles:** Burst missiles swing outwards, then lock onto their target and hit nothing on the way. If the
  target is destroyed first, they pick the enemy closest to them.
- **Targeting:** cycle a tower between First, Last, Strongest, Weakest and Closest.
- **Waves:** start the next wave early for bonus credits and score. Use 1×/2×/3× speed and pause any time.
- **Back button:** cancels placement, deselects, pauses, or backs out of menus.

| | Tower | Role | Level 3 specializations |
|---|---|---|---|
| <img src="docs/screenshots/tower-railgun-base.png" alt="Railgun" width="72"> | Railgun (yellow-orange) | Precise shots | <img src="docs/screenshots/tower-railgun-a.png" alt="Railgun Armor Piercing Rounds" width="72"> <img src="docs/screenshots/tower-railgun-b.png" alt="Railgun Plasma Rounds" width="72"><br>Armor Piercing Rounds (ignores armor, hits 3 enemies) / Plasma Rounds (burns that stack) |
| <img src="docs/screenshots/tower-autocannon-base.png" alt="Autocannon" width="72"> | Autocannon (lime) | Rapid sustained fire | <img src="docs/screenshots/tower-autocannon-a.png" alt="Autocannon Accelerator" width="72"> <img src="docs/screenshots/tower-autocannon-b.png" alt="Autocannon Overcharger" width="72"><br>Accelerator (fires faster) / Overcharger (hits harder) |
| <img src="docs/screenshots/tower-burst-base.png" alt="Burst" width="72"> | Burst (cobalt) | Heavy missiles with a slow reload | <img src="docs/screenshots/tower-burst-a.png" alt="Burst Clusterbomb" width="72"> <img src="docs/screenshots/tower-burst-b.png" alt="Burst Tactical Strike" width="72"><br>Clusterbomb (wide blasts) / Tactical Strike (one target, no splash) |
| <img src="docs/screenshots/tower-thumper-base.png" alt="Thumper" width="72"> | Thumper (teal) | Slows all enemies in range, without damage | <img src="docs/screenshots/tower-thumper-a.png" alt="Thumper Earthquake" width="72"> <img src="docs/screenshots/tower-thumper-b.png" alt="Thumper Tesla Tower" width="72"><br>Earthquake (adds damage) / Tesla Tower (much stronger slow) |
| <img src="docs/screenshots/tower-laser-base.png" alt="Laser" width="72"> | Laser (electric blue) | Long piercing beam with a recharge | <img src="docs/screenshots/tower-laser-a.png" alt="Laser Refraction" width="72"> <img src="docs/screenshots/tower-laser-b.png" alt="Laser Amplifier" width="72"><br>Refraction (the beam bounces twice) / Amplifier (triple damage and cooldown) |
| <img src="docs/screenshots/tower-sniper-base.png" alt="Sniper" width="72"> | Sniper (violet) | Long-range magazines of heavy shots | <img src="docs/screenshots/tower-sniper-a.png" alt="Sniper Extended Mag" width="72"> <img src="docs/screenshots/tower-sniper-b.png" alt="Sniper Sharpshooter" width="72"><br>Extended Mag (12 shots instead of 8) / Sharpshooter (harder, slower shots) |

| | Enemy | Traits | First wave |
|---|---|---|---|
| <img src="docs/screenshots/enemy-standard.png" alt="Standard" width="72"> | Standard (yellow) | Balanced speed and health | 1 |
| <img src="docs/screenshots/enemy-scout.png" alt="Scout" width="72"> | Scout (pink) | Fast, low health | 1 |
| <img src="docs/screenshots/enemy-tank.png" alt="Tank" width="72"> | Tank (crimson) | Slow, huge health | 4 |
| <img src="docs/screenshots/enemy-armored.png" alt="Armored" width="72"> | Armored (orange) | Resists small hits | 8 |

## Stats

Distances are in world units. The battlefield is 10 units wide and 15 tall, and a tower is about 0.84 wide.

### Towers

| Tower | Level | Cost (total) | Damage | Attack rate | Range | DPS | Armor pierce | Special |
|---|---|---|---|---|---|---|---|---|
| **Railgun** | 1 | 70 | 30 | 1 every 2 s | 4 | 15 | 2 | – |
| | 2 | 60 (130) | 37.5 | 1 every 2 s | 4 | 18.8 | 2 | – |
| | 3: Armor Piercing Rounds | 110 (240) | 37.5 | 1 every 2 s | 4 | 18.8 | All | Hits 3 enemies for 100%, 70% and 50% damage |
| | 3: Plasma Rounds | 120 (250) | 37.5 | 1 every 2 s | 4 | 48.8 | 2 | Each hit burns for 6 per second over 10 s, and burns stack |
| **Autocannon** | 1 | 45 | 4 | 4 per second | 2.5 | 16 | – | – |
| | 2 | 45 (90) | 8 | 4 per second | 2.5 | 32 | – | – |
| | 3: Accelerator | 85 (175) | 8 | 5 per second | 2.5 | 40 | – | – |
| | 3: Overcharger | 90 (180) | 10 | 4 per second | 2.5 | 40 | – | – |
| **Burst** | 1 | 55 | 75 + 6 splash | 1 volley every 4 s | 3 | 20.3 | – | Blast radius 0.5 |
| | 2 | 50 (105) | 2 × 75 + 2 × 6 splash | 1 volley every 4 s | 3 | 40.5 | – | Blast radius 0.5 |
| | 3: Clusterbomb | 95 (200) | 3 × 18.67 splash | 1 volley every 4 s | 3 | 14 | – | Blast radius 1.75 |
| | 3: Tactical Strike | 100 (205) | 3 × 66.67 | 1 volley every 4 s | 3 | 50 | – | – |
| **Thumper** | 1 | 60 | – | 1.5 per second | 1.5 | – | – | Slows by 5% |
| | 2 | 55 (115) | – | 1.5 per second | 1.5 | – | – | Slows by 10% |
| | 3: Earthquake | 100 (215) | 30 to all in range | 1.5 per second | 3 | 45 | – | Slows by 25% |
| | 3: Tesla Tower | 100 (215) | – | 1.5 per second | 2 | – | – | Slows by 50% |
| **Laser** | 1 | 85 | 20 per second | 3.5 s beam, 5 s recharge | 4 | 8.2 | 1 | Hits everything in the beam |
| | 2 | 70 (155) | 40 per second | 3.5 s beam, 5 s recharge | 4 | 16.5 | 1 | Hits everything in the beam |
| | 3: Refraction | 125 (280) | 40 per second | 3.5 s beam, 5 s recharge | 4 | 16.5 | 1 | Hits everything in the beam, bounces twice |
| | 3: Amplifier | 130 (285) | 120 per second | 3.5 s beam, 15 s recharge | 4 | 22.7 | 1 | Hits everything in the beam |
| **Sniper** | 1 | 95 | 8 × 20 | 8 shots, 0.5 s apart, 3.5 s reload | 8 | 22.9 | 2 | – |
| | 2 | 75 (170) | 8 × 40 | 8 shots, 0.5 s apart, 3.5 s reload | 8 | 45.7 | 2 | – |
| | 3: Extended Mag | 140 (310) | 12 × 40 | 12 shots, 0.5 s apart, 3.5 s reload | 8 | 53.3 | 2 | – |
| | 3: Sharpshooter | 135 (305) | 8 × 70 | 8 shots, 0.75 s apart, 3.5 s reload | 8 | 64 | 2 | – |

- **Cost** is the price of that level, with the total spent on the tower so far in brackets.
- **DPS** is the average against one unarmored enemy that stays in range, including reloads. Attacks that hit several
  enemies deal that much to each of them, except for the Railgun's weaker 2nd and 3rd hits and the Burst's splash.
  The figure for Plasma Rounds is with burns fully stacked.
- **Armor pierce** is how much of the target's armor the attack ignores.
- Slows from several Thumpers don't add up. Only the strongest one counts.

### Enemies

| Enemy | Base health | Health at wave 10 | Health at wave 20 | Health at wave 30 | Speed | Armor | Resistance | Credits | Score |
|---|---|---|---|---|---|---|---|---|---|
| **Standard** | 40 | 173 | 549 | 1,165 | 1.25 | 0 | 0% | 3 | 20 |
| **Scout** | 19.5 | 84 | 268 | 568 | 2.3 | 0 | 0% | 2 | 10 |
| **Tank** | 125 | 541 | 1,716 | 3,641 | 0.7 | 1 (+0.5 every 10 waves) | 10% | 9 | 100 |
| **Armored** | 46 | 199 | 632 | 1,340 | 1.05 | 4 (+1 every 10 waves) | 20% | 8 | 50 |

- **Health** grows every wave. At wave *n* it is the base health × (1 + 0.1 × (*n* − 1) + 0.03 × (*n* − 1)²).
- **Speed** is in units per second. It rises by 0.6% of the base speed per wave, up to 35%.
- **Resistance** removes a percentage of each hit, then **armor** subtracts a flat amount (per second for the Laser).
  A hit always deals at least 12% of its damage after resistance. Burns ignore armor.
- **Credits** are the base reward. It shrinks each wave, to about 65% at wave 10, but is never less than 1.

These are the built-in defaults from `Assets/Scripts/Core/Config/DefaultGameConfig.cs` and `Settings.cs`.

## Building the game

Requirements: **Unity 2022.3 LTS** with the **Android Build Support** module (OpenJDK, SDK and NDK).

1. Clone the repository and open the folder in Unity Hub (`Add project from disk`).
2. On first open the project configures itself (`Assets/Scripts/Editor/ProjectSetup.cs`). It creates
   `Assets/Scenes/Main.unity`, generates the ScriptableObject config assets in `Assets/Resources/Config`, and
   applies the Android player settings (name, package id, portrait lock, IL2CPP ARMv7+ARM64, icon, splash,
   analytics and crash reporting off). You can re-run it from **Technomancer → Apply Project Settings**.
3. Press Play in the editor to play with the mouse, or switch the platform to Android and use
   **Technomancer → Build Android APK** (or **Build Android App Bundle**).

Command-line build:

```sh
Unity -batchmode -quit -projectPath . \
  -executeMethod Technomancer.EditorTools.BuildScript.BuildAndroid
```

| Variable | Purpose |
|---|---|
| `TTD_BUILD_AAB=1` | Build an `.aab` instead of an `.apk` |
| `TTD_BUILD_OUTPUT` | Output path (default `Builds/Android/TechnomancerTD-<version>.apk`) |
| `TTD_VERSION`, `TTD_VERSION_CODE` | Override version name and integer version code |
| `TTD_KEYSTORE_PATH`, `TTD_KEYSTORE_PASS`, `TTD_KEYALIAS_NAME`, `TTD_KEYALIAS_PASS` | Release signing. Without these, the build uses the debug key. |

## Testing

The gameplay simulation is an engine-independent C# library (`Assets/Scripts/Core`), so its tests run with
plain .NET as well as inside Unity's Test Runner (EditMode).

```sh
dotnet test Tests/Technomancer.Core.Tests          # 179 NUnit tests (maps, combat, upgrades, waves, saves, flow, audio)
dotnet build Tests/UnityCompileCheck               # compiles the Unity layer against Unity reference assemblies
dotnet run --project tools/SimLab -- maps 2000     # generates and validates 2,000 procedural maps
dotnet run --project tools/SimLab -- sim 6 mixed   # headless bot plays full runs for balance checks
dotnet run --project tools/SimLab -- sim 80 casual # the same with a bot that places towers carelessly
dotnet run --project tools/SimLab -- svg out 1 2 3 # SVG previews of the maps for seeds 1, 2 and 3
```

In Unity: **Window → General → Test Runner → EditMode → Run All**.

### Continuous integration

`.github/workflows/ci.yml` runs the .NET tests, the Unity compile check and map validation on every push and pull request.
After they pass, it builds the Android APK with [GameCI](https://game.ci) and uploads it as the
`TechnomancerTD-Android-apk` artifact of the run. The APK is built for pushes to `main`, pull requests from this
repository, manual runs (**Actions → CI → Run workflow**) and version tags.

Pushing a tag such as `v1.0.0` also publishes a GitHub release named after it, with the APK attached
and the version name taken from the tag (the version code is the CI run number).

Repository secrets (**Settings → Secrets and variables → Actions**):

| Secret | Purpose |
|---|---|
| `UNITY_EMAIL`, `UNITY_PASSWORD` | Required for the APK build: the login of the Unity account CI uses. Without them the build is skipped with a warning (and a tag build fails). |
| `ANDROID_KEYSTORE_BASE64` | Optional release keystore, base64-encoded (`base64 -w0 release.keystore`). Without it the APK is signed with the debug key. |
| `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS` | Passwords and alias for that keystore. |

#### Setting up a free Unity Personal license

No license file is needed. On every build, GameCI signs in with `UNITY_EMAIL` and `UNITY_PASSWORD`,
activates a Unity Personal seat through Unity's licensing client, and returns the seat when the build ends.
Nothing has to be renewed. (Newer Unity Hub versions no longer write a `Unity_lic.ulf` file, and Unity has
removed manual license activation for Personal seats, so don't set `UNITY_LICENSE`: GameCI would try that
file first.)

1. Use a Unity account that signs in with an email and password. An account that signs in with Google, Apple
   or Facebook has no password; set one at [id.unity.com](https://id.unity.com), or create a separate account for CI.
2. Turn off two-factor authentication for that account. A build can't answer a verification code, so a
   dedicated CI-only Unity account is the safest choice.
3. Make sure the account has accepted the Unity Personal license once, for example by signing in to Unity Hub
   and choosing **Preferences → Licenses → Add → Get a free personal license**. Then sign out of Unity Hub
   so that machine doesn't hold the seat.
4. Add the repository secrets `UNITY_EMAIL` and `UNITY_PASSWORD`.
5. Start **Actions → CI → Run workflow** on `main` and check that the `TechnomancerTD-Android-apk` artifact appears.

If activation fails, the build log says why: wrong password, a two-factor or new-device check (Unity may email
a confirmation the first time it sees a GitHub runner), or no free seat. A seat leaked by a killed job can be
released at [id.unity.com](https://id.unity.com).

## Tuning

Every gameplay number is data, not code:

- In Unity, edit the assets in `Assets/Resources/Config` (one per tower and enemy, plus `Waves` and `Balance`).
  Use **Technomancer → Validate Config Assets** to check them. Invalid or missing assets fall back to the
  built-in defaults with a console error, so a bad edit can never break the game.
- `minTurns` and `maxTurns` in the `Balance` asset's map settings set how many turns a road has (6 to 12).
- `roadWidth`, `towerRadius` and `minSectionSeparation` in the same settings belong together. Keep the separation above
  the road width plus two tower radiuses, so a tower fits between parallel roads.
- The built-in defaults live in `Assets/Scripts/Core/Config/DefaultGameConfig.cs` and `Settings.cs`.
  Regenerate the assets from them with **Technomancer → Generate Default Config Assets**. Do this after pulling
  a change to the defaults, because existing assets keep their old values.

## Project layout

```
Assets/Scripts/Core      Engine-independent simulation (no UnityEngine references)
  Map/                   Hybrid procedural road generation, validation, placement rules
  Combat/                Enemies, towers, projectiles, targeting, damage
  Economy/ Waves/        Credits, upgrades, endless budget-based wave generation
  Scoring/ Save/         Score, local top 10, statistics, checksummed save file
  Session/ State/        Run simulation, game flow, state machine
  Audio/ Visual/         Procedural music & SFX synthesis, palette, vector shapes
Assets/Scripts/Game      Unity presentation: rendering, effects, audio playback, input, UI screens
Assets/Scripts/Editor    Project setup, config asset generation, build script
Assets/Tests/EditMode    NUnit tests (also run by Tests/Technomancer.Core.Tests)
Assets/Resources         Shaders, fonts
tools/SimLab             Map validation, map previews and balance bot
docs/                    Architecture notes, phase reports, screenshots
```

See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) for the design and [docs/PHASE_REPORTS.md](docs/PHASE_REPORTS.md)
for the development reports and known issues.

## Versioning

[Semantic versioning](https://semver.org). The version name lives in `ProjectSetup.Version` (or `TTD_VERSION`),
and the Android version code must increase with each release. Changes are listed in [CHANGELOG.md](CHANGELOG.md).

## License

Code and art: [Personal Use, Non-Commercial License](LICENSE).
Fonts: [Orbitron](Assets/Resources/Fonts/OFL-Orbitron.txt) and [Rajdhani](Assets/Resources/Fonts/OFL-Rajdhani.txt),
both under the SIL Open Font License 1.1. Music and sound effects are synthesized at runtime by the game's own code, except three
recordings, trimmed and with their volume adjusted: the tower upgrade ("UI Sci-Fi Sound" by freesound_community), the lost
core ("Power Down" by freesound_community) and the Armored death ("Metal Whoosh Hit 9" by floraphonic).
