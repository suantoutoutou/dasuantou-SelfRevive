# Build 1.0.2

Use Windows x64 and .NET SDK 10.0.405. Prepare a separate SPT 5.0.0 installation with Fika 3.0.0. Launch it once to generate BepInEx interop assemblies, then close the game. In a clean checkout outside the game folder, replace the sample path in this PowerShell example.

~~~powershell
dotnet build .\Client\Suantou.SelfRevive.csproj -c Release "-p:GameDir=D:\SPT" --configfile .\Client\NuGet.Config -o .\artifacts\client
dotnet publish .\Host\Host.csproj -c Release --configfile .\Host\NuGet.Config -o .\artifacts\host
Get-FileHash .\artifacts\client\Suantou.SelfRevive.dll, .\artifacts\host\SelfRevive-Host.exe -Algorithm SHA256
~~~

The client resolves local references from BepInEx core, interop, sptushonka and Fika. The host is a framework-dependent .NET 10 single-file utility for win-x64. Neither project requires a NuGet feed. Build outside SPT. Compare the binaries with the player ZIP using the same SDK, runtime packs and local references.

## Package

Start with an empty staging folder. Copy the contents of Docs into it. Add the host EXE, LICENSE.md, THIRD_PARTY_NOTICES.md and DEPENDENCIES.md at the root. Also copy LICENSE.md and THIRD_PARTY_NOTICES.md into BepInEx/plugins/Suantou.SelfRevive/ so players who install only the plugin retain the notices. Put Suantou.SelfRevive.dll inside BepInEx/plugins/Suantou.SelfRevive/. Zip the contents of staging. Exclude all other build output, settings, backups and logs.

## Verification

On a scratch server, run setup on a new configuration, an enabled 60-second configuration and an enabled 180-second configuration. The first two should result in enabled downing and 180 seconds. The last should remain byte-identical. Check that cancellation makes no changes and that the backup of a changed file matches the original. Test an eligible down, interrupt F10 once, then hold for 15 seconds and compare teammate and self counters. Retest a teammate rescue with two humans.

## 中文

准备 Windows x64、.NET 10 SDK 及已启动过一次的 SPT 5.0.0 与 Fika 3.0.0。在游戏目录外操作，将示例中的 D 盘路径换为本机 SPT 根目录。第一条命令编译插件，第二条编译服主工具，第三条计算文件摘要。命令不会修改游戏目录。打包时，在安装包根目录和 BepInEx/plugins/Suantou.SelfRevive/ 中各附一份 LICENSE.md 和 THIRD_PARTY_NOTICES.md，根目录另附 DEPENDENCIES.md。
