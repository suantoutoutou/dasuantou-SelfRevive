# dasuantou Self-Revive for Fika

[简体中文](README_CN.md) · [Build](BUILD.md) · [Dependencies](DEPENDENCIES.md) · [Player guide](Docs/SelfRevive-README.txt) · [License](LICENSE.md) · [Third-party notices](THIRD_PARTY_NOTICES.md)

**1.0.2 · SPT 5.0.0 · Fika 3.0.0 · Windows x64**

Playing solo or cut off from your squad? Once the downed prompt appears, release **F10** and hold it for **15 seconds**. Each player gets **one self-revive per map raid** by default. Teammate rescues have their own counter. Fika handles recovery and the plugin consumes no medical item.

This mod is for standalone SPT and private Fika raids where everyone agrees to these rules. It requires Fika even for solo play. Keep it out of the official online client.

## Install

Use [Project Fika 3.0.0](https://sp-mod.com/mod/2326/project-fika) and [Project Fika Server 3.0.0](https://sp-mod.com/mod/2357/project-fika-server). Download **dasuantou-SelfRevive-1.0.2.zip** from Releases. The automatic source archives are for developers.

| Who | What to do with the game closed |
| --- | --- |
| Every human player | Back up any old `Suantou.SelfRevive` folder outside SPT. Merge `BepInEx` beside `EscapeFromTarkov.exe`. Install the same build on all human clients. |
| Server operator, including solo | Stop SPT Server. Put `SelfRevive-Host.exe` beside `SPT_Runtime`, run it, check the path and changes, then enter **Y** to apply. Start the server before the clients. |
| Joining another server | Install the client only. The server operator manages the timer. |
| Dedicated headless process | Skip the client plugin. The separate setup tool runs on the server machine. |

### What the host tool changes

The optional .NET 10 utility enables downing for the entire server and sets the bleedout timer to **180 seconds**. This replaces any other timer, including zero or a longer custom timer. Extracting the ZIP alone leaves settings unchanged. Upgrading from 1.0.1? Run the new utility to change 60 seconds to 180. If your clients previously reported 1.0.0, update their DLLs too.

For manual setup, edit only these two keys under `client.reviveConfig` in `SPT_Runtime/user/mods/fika-server/assets/configs/fika.jsonc`.

| Key | Preset | Meaning |
| --- | --- | --- |
| `enabled` | `true` | Enable Fika downing |
| `bleedoutTime` | `180` | Seconds until bleedout |

The tool backs up an existing file before replacing it. A first run can create a minimal file, with remaining defaults supplied by Fika. It leaves instant-kill rules, looting, teammate limits, rescue time and network settings alone. It runs once and works offline. Manual timers must exceed the hold by more than two seconds.

## During a raid

1. Start holding early. You need more than 15.25 seconds left to start the default hold. The HUD displays both counters, hold progress and the give-up key.
2. Releasing the key, losing focus or having a teammate begin a rescue resets the hold. If that rescue stops, release the key and start again.
3. An attempt is spent when recovery starts. If recovery fails partway through, the plugin disables further attempts for that raid.

### Troubleshooting

| Symptom | Check |
| --- | --- |
| Only F8 and spectator controls | Fika must allow a downed state. Native instant kills still apply. A dead player cannot recover. Check the server setting and the client's `[ReviveConfig] Enabled: True` entry. |
| Only 60 seconds | Run the current utility on the actual server. Restart the server and clients. Check for `[ReviveConfig] BleedoutTime: 180`. |
| F10 does nothing | Look for `SelfRevive: 8/8 targets installed`, `raid heartbeat verified` and `key valid=True` in `BepInEx/LogOutput.log`. Check your remaining attempts, timer and binding. |

## Configuration

After first launch, close the client and edit `BepInEx/config/com.suantou.selfrevive.cfg`. Existing settings survive upgrades. Restart after editing.

| Section | Key | Default | Effect |
| --- | --- | --- | --- |
| General | Enabled | true | Enable plugin hooks |
| General | AllowSolo | true | Allow a single human player |
| General | AllowCoop | true | Allow multiple human players |
| General | SelfReviveKey | F10 | Must differ from Fika give-up and extract keys |
| General | DelaySeconds | 15 | Continuous hold, 5–60 seconds |
| General | MaxSelfRevives | 1 | 0–10 per player per map raid, 0 disables self-recovery |
| General | FollowGameLanguage | true | Chinese for Chinese clients, English for all others |
| General | Language | Chinese | Chinese or English when automatic selection is off or the locale is unavailable |
| HUD | RaiseOffset | 180 | Raise the prompt by 80–400 layout units |

## Known limits and troubleshooting

- Spectators and detected reconnects are excluded. Changing maps may create a new raid and reset the counter. A player who has run out of time or attempts cannot self-revive.
- A teammate might briefly see a rescue prompt after the native teammate allowance runs out. The plugin rejects that rescue on the downed player's client. Please report persistent prompts or different states on each screen.
- Other plugins changing downed, rescue or death logic can conflict. Check for `Existing patch on` or `initialization failed`. Test first with only the documented prerequisites.
- If the key does nothing, check `raid heartbeat verified` and `key valid=True`, the server countdown, the remaining time and the key binding. Release the key before starting.
- Simultaneous recovery, squad wipes and human players on a headless host need further testing. Please include both players' observations and redacted SelfRevive log lines when reporting an issue.

## Networking and credits

The plugin uses the current Fika session to synchronize downed or recovered status. The host and connected peers receive Fika's player-state messages, including a player network ID and downed state. A rejected rescue can cause a repeat downed-state message. There is no separate upload service, update check or analytics endpoint in this plugin. To opt out of its behavior, disable it and restart before joining a raid.

By **dasuantou** on The Forge ([@suantoutoutou](https://github.com/suantoutoutou)). Thanks to the Project Fika and SPT teams and the players testing both sides of a rescue. This is an independent community plugin.


## Removal and rollback

Close the game and move `BepInEx/plugins/Suantou.SelfRevive` out of SPT. Remove the optional host utility if present. Server settings persist. With the server stopped, save the current file, review any later changes, then restore the matching `fika.jsonc.SelfRevive-*.bak` as `fika.jsonc`. For a newly created file, the original Fika defaults were disabled downing and 60 seconds. Never post server configs or backups.

## Verification

A clean Fika host, a customized server and private co-op were tested with the 1.0.2 test bundle. The release client now reports 1.0.2. All 43 client method bodies matched the tested build and the host executable was byte-identical. This is a limited test report. Headless raids and simultaneous recoveries need further coverage.

BepInEx name **dasuantou-SelfRevive** · GUID `com.suantou.selfrevive`

## License

[Suantou.SelfRevive License 1.0](LICENSE.md)

Private use and free sharing among personal friends require no source disclosure. If you release a modified version publicly, publish its complete corresponding source at the same time under the same license. Link to it from the listing and the package or accompanying notice. Access must be free, with no registration or approval. Keep the full license, credits and third-party notices with every copy.

Do not sell copies or charge for access, bundles, updates, early access or feature unlocks. Video and streaming revenue, genuinely voluntary donations and separate hosting fees are allowed.

[Third-party terms](THIRD_PARTY_NOTICES.md) apply separately. See the complete license for details. The Chinese text controls if the two texts differ.
