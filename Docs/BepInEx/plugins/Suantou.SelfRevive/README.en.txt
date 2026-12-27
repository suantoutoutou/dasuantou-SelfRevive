Bundle 1.0.2  |  Client guide. Hosts should first read SelfRevive-README.txt in the root.
dasuantou-SelfRevive v1.0.2  |  Forge: dasuantou  /  GitHub: suantoutoutou
BepInEx reports version 1.0.2. The config path is unchanged.

For offline SPT 5.0 with Fika 3.0.0, including private co-op with consenting players. Install prerequisites separately.

Close the game and back up any older plugin outside the game folder. Merge BepInEx into the SPT root beside EscapeFromTarkov.exe. Verify this path.
BepInEx\plugins\Suantou.SelfRevive\Suantou.SelfRevive.dll
Use matching builds and settings on all human clients, including a player host. Do not install on the headless process or in server mods. No SDK required.

The Fika host must enable client.reviveConfig.enabled and use a finite bleedoutTime greater than DelaySeconds + 2 seconds. With defaults, use more than 17 seconds. Server operators may use SelfRevive-Host.exe from the SPT root to enable downing with a 180-second timer. See SelfRevive-README.txt.

When downed, release F10 first, then hold it continuously for 15 seconds. Releasing, losing focus, giving up or receiving a teammate rescue resets progress. Default allowance is one self-revive per map raid, separate from teammate rescues. An attempt is spent when recovery is initiated. Recovery uses Fika health rules and no medicine. It cannot reverse death or native instant kills. Spectating, detected reconnects and insufficient time prevent recovery. A transit may start a new allowance.

After first launch, close the game and edit BepInEx\config\com.suantou.selfrevive.cfg. Existing settings take priority. Restart after changes.
[General] Enabled, AllowSolo and AllowCoop default to true. MaxSelfRevives accepts 0–10 (0 disables). DelaySeconds accepts 5–60. SelfReviveKey must differ from Fika give-up and extract keys. FollowGameLanguage uses Chinese for Chinese clients and English otherwise. Set it to false and choose Chinese or English in Language to override.
[HUD] RaiseOffset adjusts the text height from 80 to 400. Default 180.

Check BepInEx\LogOutput.log for "SelfRevive: 8/8 targets installed" and "raid heartbeat verified". Simultaneous rescues, squad wipes and human clients with a headless host need further testing. Please redact personal information in logs.
To uninstall, close the game and move only the Suantou.SelfRevive plugin folder outside the game. Restore the old folder to roll back.

The package includes the client plugin, the optional host utility and documentation. No game, Fika, SPT, BepInEx, map assets or other mods are bundled. Unofficial community project.

Suantou.SelfRevive License 1.0  |  LICENSE.md  ·  THIRD_PARTY_NOTICES.md
