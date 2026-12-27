using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;

internal static class Program
{
    private static readonly string Root = AppContext.BaseDirectory;
    private const string Rel = @"SPT_Runtime\user\mods\fika-server\assets\configs\fika.jsonc";
    private static readonly string FileName = Path.Combine(Root,Rel);
    private static readonly string Server = Path.Combine(Root,@"SPT_Runtime\SPT.Server.exe");
    private static readonly string Client = Path.Combine(Root,"EscapeFromTarkov.exe");
    private static readonly string Fika = Path.Combine(Root,@"SPT_Runtime\user\mods\fika-server\FikaServer.dll");
    private static readonly byte[] Fresh = "{\r\n  \"client\": {\r\n    \"reviveConfig\": {\r\n      \"enabled\": false,\r\n      \"bleedoutTime\": 60\r\n    }\r\n  }\r\n}\r\n"u8.ToArray();

    private static void CheckStopped()
    {
        foreach(string exe in new[]{Server,Client})
            foreach(var process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(exe)))
                using(process)
                {
                    string? running;
                    try { running = process.MainModule?.FileName; }
                    catch (InvalidOperationException) { continue; }
                    catch (System.ComponentModel.Win32Exception) { running = null; }
                    if (running == null || string.Equals(exe,running,StringComparison.OrdinalIgnoreCase))
                        throw new SetupError("请先关闭此目录的服务端与游戏。 / Close the server and game before setup.");
                }
    }

    private static void CheckInstall()
    {
        if (!File.Exists(Server) || !File.Exists(Fika))
            throw new SetupError("未找到 SPT 5.0 + Fika 服务端。请把本工具放到 SPT_Runtime 同级再运行。\nPlace this tool beside SPT_Runtime on the machine hosting Fika.");
        var version = FileVersionInfo.GetVersionInfo(Fika);
        if (version.FileMajorPart != 3 || version.FileMinorPart != 0 || version.FileBuildPart != 0)
            throw new SetupError("仅适配 Fika Server 3.0.0。 / Expected Fika Server 3.0.0.");
        string current = Root;
        foreach (string part in Rel.Split('\\'))
        {
            current=Path.Combine(current,part);
            if ((File.Exists(current) || Directory.Exists(current)) && (File.GetAttributes(current)&FileAttributes.ReparsePoint)!=0)
                throw new SetupError("配置路径里有链接，已停止。 / Refusing a linked configuration path.");
        }
        CheckStopped();
    }

    private static float LocalHold()
    {
        string path=Path.Combine(Root,@"BepInEx\config\com.suantou.selfrevive.cfg");
        float hold = 15;
        bool general = false;
        if (!File.Exists(path)) return hold;
        foreach(string line in File.ReadLines(path))
        {
            string t=line.Trim();
            if (t.StartsWith('[')) { general=t.Equals("[General]",StringComparison.OrdinalIgnoreCase); continue; }
            if (!general || t.Length==0 || t[0]=='#') continue;
            string[] parts=t.Split('=',2);
            if(parts.Length!=2)continue;
            string value=parts[1].Trim();
            switch(parts[0].Trim().ToLowerInvariant())
            {
                case "delayseconds":
                    if(!float.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out var sec) || !float.IsFinite(sec))
                        throw new SetupError("请先检查客户端 DelaySeconds。 / Invalid client DelaySeconds.");
                    hold=Math.Clamp(sec,5f,60f);
                    break;
                case "enabled": case "allowsolo": case "allowcoop": case "maxselfrevives":
                    if(value.Equals("false",StringComparison.OrdinalIgnoreCase) || value=="0")
                        Console.WriteLine("注意 / Check client setting: "+parts[0].Trim()+" = "+value);
                    break;
            }
        }
        return hold;
    }

    private static void Commit(byte[]? before,byte[] after)
    {
        CheckInstall();
        string dir = Path.GetDirectoryName(FileName)!;
        Directory.CreateDirectory(dir);
        string tmp = Path.Combine(dir,".selfrevive-"+Guid.NewGuid().ToString("N")+".tmp");
        bool owned=false;
        try
        {
            using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                owned=true;
                stream.Write(after);
                stream.Flush(true);
            }
            if(!File.ReadAllBytes(tmp).AsSpan().SequenceEqual(after)) throw new IOException();
            if(before==null) File.Move(tmp,FileName,false);
            else
            {
                if (!File.ReadAllBytes(FileName).AsSpan().SequenceEqual(before))
                    throw new SetupError("确认期间配置已更改，请重新运行。 / File changed. Please run again.");
                string backup=FileName+".SelfRevive-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fffffff",CultureInfo.InvariantCulture)+".bak";
                if(File.Exists(backup)) throw new IOException();
                File.Replace(tmp,FileName,backup);
                Console.WriteLine("原文件备份 / Backup: "+Path.GetFileName(backup));
                if(!File.ReadAllBytes(backup).AsSpan().SequenceEqual(before)) throw new IOException();
            }
            if(!File.ReadAllBytes(FileName).AsSpan().SequenceEqual(after))throw new IOException();
        }
        finally { if(owned && File.Exists(tmp)) File.Delete(tmp); }
    }

    private static int Run()
    {
        Console.WriteLine("dasuantou SelfRevive  |  Fika 3.0.0  |  服主设置 / Host setup 1.0.2");
        Console.WriteLine("--------------------------------------------------------------");
        CheckInstall();
        Console.WriteLine(FileName);
        if(!File.Exists(Path.Combine(Root,@"BepInEx\plugins\Suantou.SelfRevive\Suantou.SelfRevive.dll")))
            Console.WriteLine("提醒 / Client DLL not found here. 真人玩家需安装 BepInEx 客户端插件。");
        bool exists=File.Exists(FileName);
        if (exists && new FileInfo(FileName).Length>4*1024*1024)
            throw new SetupError("配置文件过大，请手动检查。 / Unexpected config size.");
        byte[]? before=exists ? File.ReadAllBytes(FileName) : null;
        Plan plan=ReviveConfig.Prepare(before ?? Fresh,LocalHold());
        Console.WriteLine();
        Console.WriteLine($"本机自救长按 / Hold: {plan.Hold:0.##} s     client.reviveConfig");
        if(!exists)Console.WriteLine("首次配置 / New config. Fika 首次启动会补齐其余默认值。");
        Console.WriteLine("  enabled       "+(plan.Enabled ? "true" : "false  ->  true"));
        Console.WriteLine($"  bleedoutTime  {plan.Timer} s"+(plan.Timer!=Plan.TargetSeconds ? $"  ->  {Plan.TargetSeconds} s" : ""));
        if (plan.Headshots || plan.Fragments)
            Console.WriteLine("保留直接致死规则 / Instant kills unchanged: "+ (plan.Headshots?"headshotKills ":"")+(plan.Fragments?"grenadesKills":""));
        if (plan.Replacement==null)
        {
            Console.WriteLine("\n配置已符合要求，无需写入。 / Already set. No changes.");
            return 0;
        }
        if (exists) Console.WriteLine("\n保留其他配置，同目录备份原文件。 / Other settings stay intact. Original saved as .bak.");
        Console.WriteLine("将对这台服务器的所有玩家生效。 / Applies to everyone on this server.");
        Console.Write("确认应用请输入 Y 再回车，其他输入取消 / Type Y then Enter to apply: ");
        if(!string.Equals(Console.ReadLine()?.Trim(),"Y",StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("\n操作已取消。 / Cancelled. No changes.");
            return 2;
        }
        Console.WriteLine();
        Commit(before,plan.Replacement);
        Console.WriteLine("\n已启用倒地，倒计时 180 秒（3 分钟）。请启动服务端，再启动游戏。 / Enabled for 180 s. Start server and clients.");
        Console.WriteLine("日志检查 / Check BepInEx\\LogOutput.log: [ReviveConfig] Enabled: True   [ReviveConfig] BleedoutTime: 180");
        Console.WriteLine("倒地后松开再按住自救键。 / Release, then hold your self-revive key when downed.");
        return 0;
    }

    public static int Main()
    {
        Console.OutputEncoding=new UTF8Encoding(false);
        try { return Run(); }
        catch (SetupError ex) { Console.WriteLine("\n"+ex.Message); }
        catch (Exception ex) when(ex is JsonException or DecoderFallbackException)
        { Console.WriteLine("\n配置格式异常，未写入。 / Invalid UTF-8 JSONC, duplicate keys or invalid revive values. No changes."); }
        catch(Exception ex)
        { Console.WriteLine("\n无法完成操作。请检查文件权限、文件占用和备份。 / Check file access, locks and any backup. ("+ex.GetType().Name+")"); }
        finally
        {
            if(!Console.IsInputRedirected)
            {
                Console.Write("\n按回车退出 / Press Enter to close.");
                Console.ReadLine();
            }
        }
        return 1;
    }
}