# 蒜头倒地自救 1.0.2

[English](README.md) · [编译](BUILD.md) · [依赖及署名](DEPENDENCIES.md) · [许可](LICENSE.md) · [第三方声明](THIRD_PARTY_NOTICES.md)

**SPT 5.0.0 · Fika 3.0.0 · Windows x64**

单人倒地或队友一时赶不到时，看到自救提示后先松开 **F10**，再连续按住 **15 秒**。每人每张地图的战局默认有 **1 次自救**，不消耗队友救援次数，也不消耗药品。起身后的状态由 Fika 处理。

仅用于独立 SPT 和全员同意的私人合作局。单人也需要 [Fika 客户端](https://sp-mod.com/mod/2326/project-fika) 和 [Fika 服务端](https://sp-mod.com/mod/2357/project-fika-server)。不适用于官服。

## 安装与升级

1. 从 Releases 下载 `dasuantou-SelfRevive-1.0.2.zip`。关闭游戏，先把旧的 `Suantou.SelfRevive` 插件目录备份到游戏外。
2. **所有真人玩家**将包里的 `BepInEx` 合并到有 `EscapeFromTarkov.exe` 的 SPT 根目录。真人房主也要装。无头进程和服务端 mods 目录不用装客户端 DLL。
3. **自己开服或单人玩**，关闭服务端，把 `SelfRevive-Host.exe` 放到与 `SPT_Runtime` 同级，双击运行。核对变更，输入 Y 并回车。先开服，再开游戏。加入朋友服务器的玩家跳过这一步。
4. 日志中的插件名为 `dasuantou-SelfRevive 1.0.2`。旧联测包曾显示 1.0.0，建议所有真人玩家统一更新。保留旧配置即可。

### 服主工具会改什么

确认后，工具只修改 `SPT_Runtime/user/mods/fika-server/assets/configs/fika.jsonc` 下的 `client.reviveConfig`。它将 `enabled` 设为 `true`，将 `bleedoutTime` 设为 **180 秒**，对全服生效。原来设了更长时间或无限倒地也会被替换。工具需要 .NET 10，离线运行，确认后写入并退出。也可手动改这两项。

从 1.0.1 升级，若仍为 60 秒，请在实际服务端运行新版工具。只解压不会改设置。爆头、手雷、搜刮、队友救援次数、救援用时及网络设置保持原值。首次创建配置时，其他默认项由 Fika 启动时补齐。

## 自救规则

- 倒地提示会显示队友救援和自救的剩余次数。默认需要剩余时间超过 15.25 秒才能开始长按。手动设定的整局倒地时长须大于 `DelaySeconds + 2` 秒。
- 松键、切出游戏或队友开始救援都会重置进度，中途打断不扣次数。队友取消后，松开再按住。执行起身时扣除一次。如恢复过程异常，本局会停止继续自救。
- 保留 Fika 的直接致死规则。死亡、观战、检测到断线重连时不能自救。地图转移若新建战局，次数可能重置。


## 设置


首次启动后关闭客户端，编辑 `BepInEx\config\com.suantou.selfrevive.cfg`，保存并重启。已有配置优先。

| 配置项 | 默认值 | 用途 |
| --- | --- | --- |
| Enabled | true | 插件总开关 |
| AllowSolo / AllowCoop | true / true | 单人和多人自救 |
| SelfReviveKey | F10 | 不能与 Fika 的放弃、撤离键冲突 |
| DelaySeconds | 15 | 连续按住 5 至 60 秒 |
| MaxSelfRevives | 1 | 0 至 10 次，0 禁用自救 |
| FollowGameLanguage | true | 中文客户端显示中文，其他语言显示英文 |
| Language | Chinese | 关闭跟随或语言读取失败时使用，可设 English |
| HUD 下的 RaiseOffset | 180 | 文字上移量，范围 80 至 400 |


## 常见问题

在 `BepInEx/LogOutput.log` 中找以下内容。

| 现象 | 排查 |
| --- | --- |
| 直接进入 F8 观战 | 查看 `[ReviveConfig] Enabled: True` 和是否触发直接致死。已经死亡无法自救。 |
| 倒计时只有 60 秒 | 让实际服主运行新版工具，重启服务端和所有客户端。核对 `[ReviveConfig] BleedoutTime: 180`。 |
| F10 没反应 | 核对 `SelfRevive: 8/8 targets installed`、`raid heartbeat verified`、`key valid=True`。检查按键冲突、剩余时间和次数。 |

## 联机与卸载

插件通过当前 Fika 战局向房主和队员同步玩家网络 ID 及倒地状态。队友救援额度用完时，插件可能重发倒地状态，队友可能短暂看到救援提示。自救次数由本机记录。没有额外的遥测、更新或上传服务。要退出使用，入局前关闭 `Enabled` 并重启游戏。

关游戏后移出 `BepInEx/plugins/Suantou.SelfRevive` 并移除服主工具。服务器设置会保留。若要还原，关服并保存当前配置，核对后续改动后，将对应的 `fika.jsonc.SelfRevive-*.bak` 恢复成 `fika.jsonc`。首次生成没有备份时，默认值是关闭倒地、60 秒。请勿公开配置或备份。

纯净主机、自建服务器和私人联机均已用联测包测试。新版客户端只对齐了版本号，43 个方法的指令与联测版一致，服主工具逐字节一致。无头主机、全队同时倒地和同时完成救援等情形仍欢迎反馈。

作者 dasuantou · GitHub [suantoutoutou](https://github.com/suantoutoutou) · 插件 GUID `com.suantou.selfrevive`

## 许可

[Suantou.SelfRevive License 1.0](LICENSE.md)

自用或在相识的朋友间私下免费分享修改版，无须公开或交付源码。向公众提供修改版时，须同时按相同许可公开该版本的完整对应源码，在发布页和包内或随附说明中提供无需付费、注册或审核的源码链接。每份副本须保留许可全文、署名和第三方声明。

禁止收费获取 Mod、整合包、更新、抢先体验或功能解锁。允许视频和直播收益、无附加条件的自愿捐赠，以及独立的服务器托管服务收费。

第三方组件沿用[各自的条款](THIRD_PARTY_NOTICES.md)。以下载包所附许可全文为准，中英文有歧义时以中文为准。
