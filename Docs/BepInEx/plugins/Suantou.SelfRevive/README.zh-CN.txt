整合包 1.0.2  |  以下是客户端说明。服主请先看根目录 SelfRevive-README.txt。
dasuantou-SelfRevive v1.0.2  |  倒地自救
作者　dasuantou（Forge） / suantoutoutou（GitHub）
BepInEx 显示版本 1.0.2，配置路径不变。
适用于 SPT 5.0 + Fika 3.0.0 的单人和私人合作战局。请让所有参与者先了解并同意自救规则。

快速安装
1. 关闭游戏。升级时先把原来的 Suantou.SelfRevive 文件夹备份到游戏目录外。
2. 将本包的 BepInEx 文件夹合并到含 EscapeFromTarkov.exe 的 SPT 根目录，按提示替换同名文件。保留其他插件和配置。
3. 确认下列文件存在，不要多套一层 BepInEx。
   BepInEx\plugins\Suantou.SelfRevive\Suantou.SelfRevive.dll
4. 普通房主和所有真人队员建议使用同版 DLL 和一致的设置。不要安装到无头客户端进程或 SPT 服务端 mods 目录。无需编译。
5. 由服主确认 Fika 的 client.reviveConfig.enabled 为 true，使用有限的倒地倒计时，bleedoutTime 必须大于 DelaySeconds + 2。默认长按 15 秒时，倒计时须超过 17 秒。
   常见位置为 SPT_Runtime\user\mods\fika-server\assets\configs\fika.jsonc。自己开服时可在 SPT 根目录运行 SelfRevive-Host.exe，确认后启用倒地并设置 180 秒倒计时。详见根目录 SelfRevive-README.txt。

倒地怎么操作
出现倒地提示后，先松开 F10，再连续按住 15 秒。进度走完才尝试自救。松键、切出游戏、开始放弃或队友开始救援都会重置长按进度。
默认每张地图的战局有 1 次自救机会。队友救援次数按 Fika 规则单独计算。开始执行自救时扣除次数，不消耗药品，恢复状态由 Fika 处理。
自救只在符合条件的倒地阶段有效。已死亡、原生判定直接死亡、倒计时不足、观战或检测到断线重连时不可用。转移至新战局时次数可能重置。

配置
首次启动后关闭游戏，用文本编辑器打开 BepInEx\config\com.suantou.selfrevive.cfg。旧配置会保留，改完重启客户端。
[General]
Enabled = true           总开关
AllowSolo = true         单人
AllowCoop = true         合作
MaxSelfRevives = 1       0 至 10 次，0 关闭自救
DelaySeconds = 15        连续按住 5 至 60 秒
SelfReviveKey = F10      不可与 Fika 的放弃或撤离按键相同
FollowGameLanguage = true    中文客户端显示中文，其他语言显示英文
Language = Chinese       关掉语言跟随后，可填 Chinese 或 English
[HUD]
RaiseOffset = 180        文字上移量，可调 80 至 400
以上右侧中文只作说明，编辑时只改配置里的值。

排查与卸载
BepInEx\LogOutput.log 中查找 SelfRevive: 8/8 targets installed，进局后检查 raid heartbeat verified 和 key valid=True。
若没有进度，确认已松开再按键、倒计时充足、Fika 已开启救援、按键无冲突，且不是断线重连。
多人同时救援、全队倒地、无头主机下真人自救等情况仍需实测。发现异常请附版本、模式、操作顺序和已隐去个人信息的相关日志。
关闭游戏后移出 BepInEx\plugins\Suantou.SelfRevive 文件夹即可卸载。要回退请放回备份。保留配置不影响卸载。

本整合包包含客户端插件、可选服主设置工具和说明。依赖由玩家自行安装，未附带游戏、SPT、BepInEx、Fika、地图或其他模组。无官方背书。

Suantou.SelfRevive License 1.0  |  LICENSE.md  ·  THIRD_PARTY_NOTICES.md
