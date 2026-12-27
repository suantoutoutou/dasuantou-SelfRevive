dasuantou  |  倒地自救 1.0.2  |  SPT 5.0.0 + Fika 3.0.0
服主工具会开启倒地，并把流血倒计时设为 180 秒（3 分钟）。客户端和服主工具都应显示 1.0.2。

自己开服或自己单人玩
1. 关闭游戏和 SPT 服务端。把本包解压到 SPT 根目录。SelfRevive-Host.exe 应与 SPT_Runtime、BepInEx 同级。
2. 双击 SelfRevive-Host.exe，核对窗口里的路径和变更。输入 Y 并回车确认。直接回车取消。配置已符合要求时无需确认。
3. 启动服务端，再启动客户端。倒地后松开 F10，再连续按住 15 秒。默认每人每张地图的战局 1 次。正式死亡后无法自救。
升级时所有真人玩家都要替换客户端插件。服主如需应用 180 秒设置，请运行新版 SelfRevive-Host.exe。仅解压不会改变倒计时。工具不会常驻，保存后可以移走。

加入别人的服务器
只合并 BepInEx 到有 EscapeFromTarkov.exe 的目录。请让实际运行 SPT.Server.exe 的服主操作服务端设置。所有真人客户端使用同版插件。不要把客户端 DLL 放到服务端 mods 或无头进程。

设置范围
工具适用于 Windows x64，使用 SPT 5.0 服务端需要的 .NET 10 运行时。只处理工具所在目录下的
SPT_Runtime\user\mods\fika-server\assets\configs\fika.jsonc
确认后将 client.reviveConfig.enabled 设为 true，bleedoutTime 设为 180 秒。所有连接这台服务器的玩家共用该规则。原有的 60 秒、自定义更长时间或无限倒地（0）都会改为 180 秒。自救按键和长按时长保持不变。
保留爆头、手雷破片、搜刮、队友救援次数、救援用时和网络设置。已开启的直接致死规则依然生效。未生成配置时可创建最小配置，Fika 启动后补齐其余默认项。
工具不联网。已有配置需要修改时，同目录保留 fika.jsonc.SelfRevive-时间戳.bak。配置和备份可能含服务器密钥，请勿外发。

回退
关闭服务端并保存当前配置，将此次 .bak 复制回同目录并改名为 fika.jsonc，确认覆盖前检查是否有后续改动。首次生成且没有备份时，可把 client.reviveConfig.enabled 调回 false、bleedoutTime 调回 60。移除客户端插件或工具不会自动还原服务端设置。

复测
BepInEx\LogOutput.log 中应能查到 [ReviveConfig] Enabled: True、[ReviveConfig] BleedoutTime: 180、SelfRevive: 8/8 targets installed 和进局后的 raid heartbeat verified。若仍直接进入 F8 观战，请保留该局脱敏后的 [ReviveConfig] 和 SelfRevive: 日志行。客户端设置和限制见 BepInEx\plugins\Suantou.SelfRevive 内的说明。

--------------------------------------------------------------

dasuantou SelfRevive 1.0.2  |  SPT 5.0.0 + Fika 3.0.0
The Windows x64 host utility now sets the bleedout timer to 180 seconds (3 minutes). Both components report version 1.0.2.

Own server, including solo
1. Close SPT Server and the game. Extract into the SPT root. SelfRevive-Host.exe belongs beside SPT_Runtime and BepInEx. Update the plugin on all human clients. Run the new host tool to apply the 180-second preset. Extracting alone does not apply settings.
2. Run SelfRevive-Host.exe. Check the path and proposed changes. Enter Y to apply or press Enter to cancel. An already compatible file stays untouched.
3. Start the server and relaunch all clients. Once downed, release F10, then hold it for 15 seconds. One self-revive per player per map raid by default. Final death cannot be reversed.

Joining a server
Merge only BepInEx next to EscapeFromTarkov.exe. All human clients should use the same plugin. The operator of SPT.Server.exe configures the server. Keep the client plugin out of the server mods directory and headless process.

Scope and rollback
The utility uses the .NET 10 runtime required by SPT Server. It works offline. It only edits client.reviveConfig in SPT_Runtime\user\mods\fika-server\assets\configs\fika.jsonc relative to this tool. It enables downing for everyone on the server. After confirmation it sets bleedoutTime to 180 seconds, replacing any previous value including 60, longer timers and unlimited (zero). Your self-revive key and hold duration stay unchanged. Instant kills, looting, teammate rescue quotas, revive time and network settings are preserved. A first run can create a minimal config, with remaining defaults supplied by Fika.
Changed files get a timestamped .bak in the same directory. Keep the file and backup private, as they may contain secrets. Stop the server, save a copy of your current file, and restore the matching backup as fika.jsonc to undo. Check for later changes before restoring. For a new file with no backup, restore the Fika defaults by setting client.reviveConfig.enabled to false and bleedoutTime to 60. Removing the utility or the client plugin does not undo server settings.
Check BepInEx\LogOutput.log for [ReviveConfig] Enabled: True, [ReviveConfig] BleedoutTime: 180, SelfRevive: 8/8 targets installed and raid heartbeat verified after starting a raid. Client settings and limits are documented in the plugin directory.

Suantou.SelfRevive License 1.0  |  LICENSE.md  ·  THIRD_PARTY_NOTICES.md
