using System.Reflection;

namespace Suantou.SelfRevive;

// Read the EFT client locale, not Windows/Unity system language or the SPT host.
// The installed SPT 5.0 interop exposes these getters; reflection also isolates
// a future game API change from map/revival gameplay and network hooks.
internal static class GameLanguage
{
    private const BindingFlags StaticFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    private const BindingFlags InstanceFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    internal static bool IsChinese(string? culture)
    {
        string code = (culture ?? "").Trim().Replace('_','-').ToLowerInvariant();
        return code is "ch" or "cn" or "chs" or "cht" or "zh" or "chinese" or "chinesesimplified" or "chinesetraditional"
            || code.StartsWith("zh-",StringComparison.Ordinal);
    }

    internal static bool UseEnglish(bool follow, string? manual, out string source)
    {
        bool manualEnglish = string.Equals(manual,"English",StringComparison.OrdinalIgnoreCase)
            || string.Equals(manual,"en",StringComparison.OrdinalIgnoreCase);
        if(!follow){source="manual override";return manualEnglish;}
        try
        {
            Type type=typeof(EFT.LocalizationManager);
            var instance=type.GetMethod("get_Instance",StaticFlags,null,Type.EmptyTypes,null)?.Invoke(null,null);
            if(instance!=null)
            {
                // Culture is the native localization culture. The applied application
                // culture is an exact, verified fallback if Culture is not set yet.
                string? culture=type.GetMethod("get_Culture",InstanceFlags,null,Type.EmptyTypes,null)?.Invoke(instance,null) as string;
                if(string.IsNullOrWhiteSpace(culture))
                    culture=type.GetMethod("get__currentApplicationCulture",InstanceFlags,null,Type.EmptyTypes,null)?.Invoke(instance,null) as string;
                if(!string.IsNullOrWhiteSpace(culture))
                {
                    source="game culture="+culture.Trim();
                    // Only Chinese and English UI resources exist. Other game
                    // languages deliberately use English, not the OS locale.
                    return !IsChinese(culture);
                }
            }
            source="game culture unavailable; manual fallback";
        }
        catch(Exception ex){source="game locale unavailable ("+ex.GetType().Name+"); manual fallback";}
        return manualEnglish;
    }
}
