# 第三方声明 · Third-party notices

[Suantou.SelfRevive License 1.0](LICENSE.md) 仅适用于作者按该许可发布的自救插件和服主工具原创代码。EFT、SPT、Fika、BepInEx 等外部项目各自保留原有权利和许可。用户自行安装依赖，分发时请保留原作者署名和随附声明。

The [project license](LICENSE.md) covers the original code of the SelfRevive plugin and host utility released under it. External projects keep their own terms. Preserve the original credits and notices when sharing copies.

## Dependencies and attribution

This independent plugin loads in SPT 5.0.0 through BepInEx IL2CPP. Obtain these prerequisites from their respective projects. Their binaries are excluded from this source tree and the SelfRevive player package.

- [SPT](https://sp-mod.com/) and the player's own EFT installation provide the client environment, SPTushonka reflection and generated EFT, Unity and TextMeshPro interop references.
- [Project Fika](https://sp-mod.com/mod/2326/project-fika) by Lacyway and contributors provides the client APIs, downed HUD and network messages. [Client source](https://github.com/project-fika/Fika-Plugin) · [Server listing](https://sp-mod.com/mod/2357/project-fika-server) · [Server source](https://github.com/project-fika/Fika-Server-CSharp). Both Forge listings identify CC BY-NC-SA 4.0. The plugin references the installed Fika client and does not ship a Fika binary.
- [BepInEx](https://github.com/BepInEx/BepInEx), [Harmony](https://github.com/pardeike/Harmony) and [Il2CppInterop](https://github.com/BepInEx/Il2CppInterop) provide plugin loading, runtime patching and interop through the local installation.

- The optional Windows x64 host setup uses the [.NET 10 runtime](https://dotnet.microsoft.com/download/dotnet/10.0) on the operator’s machine. The tool is framework-dependent. It reads the installed Fika server file version, without bundling Fika or SPT.
- See the [.NET runtime license](https://github.com/dotnet/runtime/blob/v10.0.0/LICENSE.TXT) and [third-party notices](https://github.com/dotnet/runtime/blob/v10.0.0/THIRD-PARTY-NOTICES.TXT) for runtime components.

Each project retains its own license. This independent plugin has no official endorsement.
