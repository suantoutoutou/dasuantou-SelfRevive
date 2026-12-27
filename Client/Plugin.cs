using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using EFT;
using EFT.HealthSystem;
using EFT.UI;
using Fika.Core;
using Fika.Core.Main.ClientClasses;
using Fika.Core.Main.Components;
using Fika.Core.Main.GameMode;
using Fika.Core.Main.Players;
using Fika.Core.Main.Utils;
using Fika.Core.Networking.LiteNetLib;
using Fika.Core.Networking.Packets.Player.Common.SubPackets;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace Suantou.SelfRevive;

[BepInPlugin(Plugin.Id, "dasuantou-SelfRevive", "1.0.2")]
[BepInDependency("com.fika.core")]
public sealed class Plugin : BasePlugin
{
    public const string Id = "com.suantou.selfrevive";
    private static ManualLogSource? log;
    private static bool active, stopped, reconnectSeen, ready, selfExecuting, teammateReviving, faulted;
    private static bool allowSolo, allowCoop, english, uiLanguageResolved;
    private static ConfigEntry<bool> followGameLanguage=null!;
    private static ConfigEntry<string> manualUiLanguage=null!;
    private static int maxSelf, used;
    private static float holdSeconds, heldFrom = -1f, lastUpdate = float.NegativeInfinity;
    private static float nextUi, retryAfter;
    private static bool released;
    private static string? lastGateDiagnostic, lastContextDiagnostic;
    private static KeyCode key;
    private static object? raid;
    private static FikaPlayer? downedPlayer;
    private static ClientHealthController? downedHealth;
    private static TextMeshProUGUI? overlay;
    private static string? originalText, lastText;
    private static Vector4 originalMargin;
    private static bool marginCaptured, hudFailed;
    private static float hudRaise;
    private static FieldInfo ownerField = null!, bledField = null!, maxField = null!, countField = null!;
    private static MethodInfo damageInfoGetter = null!;
    private static PropertyInfo? damageTypeProperty;
    private static FieldInfo? damageTypeField;
    private static FieldInfo bleedField = null!, bleedHealth = null!, bleedText = null!, bleedCounter = null!, bleedTime = null!, givingUp = null!;

    public override void Load()
    {
        log = Log;
        if (Application.isBatchMode || FikaBackendUtils.IsHeadless || !Config.Bind("General", "Enabled", true,
            "Enable private Fika hold-to-self-revive; restart to apply.").Value) return;
        followGameLanguage=Config.Bind("General","FollowGameLanguage",true,"Use EFT client language for the self-revive HUD. Chinese uses Chinese; other languages use English. Disable for the Language override.");
        manualUiLanguage=Config.Bind("General","Language","Chinese","Chinese or English; used when FollowGameLanguage=false or game locale is unavailable. Applies next raid.");
        allowSolo = Config.Bind("General", "AllowSolo", true, "Allow a single human, including a headless-hosted raid.").Value;
        allowCoop = Config.Bind("General", "AllowCoop", true, "Allow human players in cooperative raids.").Value;
        maxSelf = Math.Clamp(Config.Bind("General", "MaxSelfRevives", 1, "Separate self-revive quota per map raid; 0 disables self-revive.").Value, 0, 10);
        holdSeconds = Math.Clamp(Config.Bind("General", "DelaySeconds", 15f, "Continuous key hold in seconds (5-60); release resets progress.").Value, 5f, 60f);
        key = Config.Bind("General", "SelfReviveKey", KeyCode.F10, "Hold while downed; must differ from Fika give-up and extract keys.").Value;
        hudRaise = Math.Clamp(Config.Bind("HUD", "RaiseOffset", 180f,
            "Raise only the downed text above the native Fika bleedout panel (TMP layout units, 80-400). Restart to apply.").Value, 80f, 400f);
        if (!float.IsFinite(hudRaise)) hudRaise = 180f;
        var harmony = new Harmony(Id);
        try
        {
            var health = typeof(ClientHealthController);
            var player = typeof(FikaPlayer);
            var bleed = AccessTools.TypeByName("Fika.Core.Main.Components.Bleedout") ?? throw new TypeLoadException("Fika Bleedout");
            ownerField = Field(health, "_fikaPlayer", player);
            damageInfoGetter = AccessTools.DeclaredPropertyGetter(player, "LatestDamageInfo") ?? throw new MissingMethodException("LatestDamageInfo");
            damageTypeProperty = AccessTools.Property(damageInfoGetter.ReturnType, "DamageType");
            damageTypeField = damageTypeProperty == null ? AccessTools.Field(damageInfoGetter.ReturnType, "DamageType") : null;
            if (damageTypeProperty == null && damageTypeField == null) throw new MissingMemberException("DamageInfo.DamageType");
            bledField = Field(health, "_bledOut", typeof(bool));
            maxField = Field(health, "_maxRevives", typeof(int));
            countField = Field(health, "_revives", typeof(int));
            bleedField = Field(player, "_bleedout", bleed);
            bleedHealth = Field(bleed, "_healthController", health);
            bleedText = Field(bleed, "_giveUpText", typeof(TextMeshProUGUI));
            bleedCounter = Field(bleed, "_counter", typeof(float));
            bleedTime = Field(bleed, "_bleedoutTime", typeof(float));
            givingUp = Field(bleed, "_givingUp", typeof(bool));
            var methods = new (MethodInfo Target, string? Prefix, string? Postfix)[]
            {
                (AccessTools.DeclaredPropertyGetter(health, "CanBeDowned") ?? throw new MissingMethodException("CanBeDowned"), null, nameof(Gate)),
                (Target(player, "ToggleDowned", typeof(bool)), nameof(BeforeDowned), nameof(AfterDowned)),
                (Target(player, "ToggleRevive", typeof(bool), typeof(string)), null, nameof(AfterTeammateStart)),
                (Target(bleed, "OnPlayerDeath", player), nameof(BeforeTeamWipe), null),
                (Target(typeof(CoopHandler), "Update"), null, nameof(AfterUpdate)),
                (Target(typeof(CoopHandler), "ProcessQuitting"), nameof(BeforeQuit), null),
                (Target(player, "OnDead", typeof(EDamageType)), nameof(BeforeDeath), null),
                (Target(typeof(CoopGame), "Stop", typeof(string), typeof(ExitStatus), typeof(string), typeof(float)), nameof(BeforeStop), null)
            };
            foreach (var m in methods)
            {
                var owners = Harmony.GetPatchInfo(m.Target)?.Owners;
                if (owners == null || !owners.Any()) continue;
                // Stop is observed only for our own cleanup. Never replace or skip native Stop,
                // and do not remove any existing Fika or other mod patches.
                if (m.Target.DeclaringType == typeof(CoopGame) && m.Prefix == nameof(BeforeStop) && m.Postfix == null)
                {
                    Log.LogInfo("SelfRevive: Stop cleanup observer coexists with existing owners: " + string.Join(", ", owners));
                    continue;
                }
                throw new InvalidOperationException("Existing patch on " + m.Target.DeclaringType?.FullName + "." + m.Target.Name +
                    " (owners: " + string.Join(", ", owners) + "); refusing to stack experimental hooks.");
            }
            foreach (var m in methods)
                harmony.Patch(m.Target, prefix: m.Prefix == null ? null : new HarmonyMethod(typeof(Plugin), m.Prefix),
                    postfix: m.Postfix == null ? null : new HarmonyMethod(typeof(Plugin), m.Postfix));
            if (methods.Any(m => Harmony.GetPatchInfo(m.Target)?.Owners.Contains(Id) != true))
                throw new InvalidOperationException("Hook verification failed");
            active = true;
            Log.LogInfo($"SelfRevive: 8/8 targets installed; hold {key} {holdSeconds}s; self={maxSelf}; solo={allowSolo}, coop={allowCoop}.");
        }
        catch (Exception ex)
        {
            active = false;
            try { harmony.UnpatchSelf(); } catch { }
            Log.LogError("SelfRevive: initialization failed; disabled: " + ex);
        }
    }

    private static FieldInfo Field(Type type, string name, Type expected)
    {
        var f = AccessTools.Field(type, name);
        return f?.FieldType == expected ? f : throw new MissingFieldException(type.FullName, name);
    }
    private static MethodInfo Target(Type type, string name, params Type[] parameters) =>
        AccessTools.DeclaredMethod(type, name, parameters) ?? throw new MissingMethodException(type.FullName, name);
    private static int NativeCount(ClientHealthController h) => (int)countField.GetValue(h)!;
    private static int NativeMax(ClientHealthController h) => (int)maxField.GetValue(h)!;
    private static int TeamLeft(ClientHealthController h) => NativeMax(h) == 0 ? int.MaxValue : Math.Max(0, NativeMax(h) - NativeCount(h));
    private static int SelfLeft => Math.Max(0, maxSelf - used);
    private static bool Bled(ClientHealthController h) => (bool)bledField.GetValue(h)!;
    private static FikaPlayer? Owner(ClientHealthController h) => ownerField.GetValue(h) as FikaPlayer;
    private static bool Local(FikaPlayer? p) => p != null && p.IsYourPlayer && !p.IsAI;
    private static bool KeyValid() => key != KeyCode.None && key != FikaPlugin.Instance.Settings.GiveUpKey.Value.MainKey && key != FikaPlugin.Instance.Settings.ExtractKey.Value.MainKey;
    private static void ResetHold() { heldFrom = -1f; released = false; }

    private static void ClearDowned(bool restoreText = true)
    {
        if (restoreText) RestoreOverlay();
        overlay = null; originalText = lastText = null;
        marginCaptured = hudFailed = false;
        downedPlayer = null; downedHealth = null;
        teammateReviving = false; nextUi = retryAfter = 0f;
        ResetHold();
    }
    private static void Track(CoopHandler handler)
    {
        var current = handler.LocalGameInstance;
        if (current == null) return;
        if (!ReferenceEquals(raid, current))
        {
            ClearDowned(); raid = current; used = 0; stopped = ready = faulted = false;
            uiLanguageResolved=false;
            lastUpdate = float.NegativeInfinity; reconnectSeen = false;
            lastGateDiagnostic = lastContextDiagnostic = null;
        }
        if (FikaBackendUtils.IsReconnect) reconnectSeen = true;
    }
    private static bool Context(FikaPlayer? p, out CoopHandler handler)
    {
        handler = null!;
        if (!active || !Local(p) || FikaBackendUtils.IsHeadless || FikaBackendUtils.IsSpectator ||
            !CoopHandler.TryGetCoopHandler(out handler) || handler == null) return false;
        Track(handler);
        return !stopped && !faulted && !reconnectSeen && Time.realtimeSinceStartup - lastUpdate <= 1.5f &&
            handler.LocalGameInstance is CoopGame game && handler.ShouldSync && game.Status == GameStatus.Started &&
            handler.MyPlayer == p && handler.HumanPlayers != null && handler.AmountOfHumans >= 1 &&
            handler.HumanPlayers.Contains(p!) && handler.ExtractedPlayers != null && !handler.ExtractedPlayers.Contains(p!.NetId) &&
            p.PacketSender?.NetworkManager != null;
    }
    private static bool ModeAllowed(CoopHandler h) => h.AmountOfHumans == 1 ? allowSolo : allowCoop;
    private static bool SelfAvailable(ClientHealthController health, CoopHandler handler) =>
        SelfLeft > 0 && ModeAllowed(handler) && health.ReviveEnabled && !Bled(health) && KeyValid() &&
        health.ShouldBleedOut && health.BleedoutTime > holdSeconds + 2f;
    private static int LiveTeammates(CoopHandler h, FikaPlayer p)
    {
        int n = 0;
        foreach (var other in h.HumanPlayers)
            if (other != null && other != p && !other.IsAI && !other.Downed && other.HealthController.IsAlive &&
                !h.ExtractedPlayers.Contains(other.NetId)) n++;
        return n;
    }
    private static object? Bleed(FikaPlayer p) => bleedField.GetValue(p);
    private static float Remaining(object b) => (float)bleedTime.GetValue(b)! - (float)bleedCounter.GetValue(b)!;
    private static bool GivingUp(object b) => (bool)givingUp.GetValue(b)!;

    private static void GateDiagnostic(string message)
    {
        if (lastGateDiagnostic == message) return;
        lastGateDiagnostic = message;
        log?.LogInfo("SelfRevive: gate " + message);
    }
    private static string DescribeContext(FikaPlayer? p)
    {
        if (!CoopHandler.TryGetCoopHandler(out var h) || h == null) return "no CoopHandler";
        var game = h.LocalGameInstance as CoopGame;
        return $"status={game?.Status}, sync={h.ShouldSync}, local={Local(p)}, ownerMatch={h.MyPlayer == p}, " +
            $"humans={h.HumanPlayers?.Count}, listed={p != null && h.HumanPlayers?.Contains(p) == true}, " +
            $"extracted={p != null && h.ExtractedPlayers?.Contains(p.NetId) == true}, " +
            $"network={p?.PacketSender?.NetworkManager != null}, stopped={stopped}, faulted={faulted}, reconnect={reconnectSeen}, " +
            $"headless={FikaBackendUtils.IsHeadless}, spectator={FikaBackendUtils.IsSpectator}";
    }

    // Native teammate result remains unchanged. Only add a separate self route.
    public static void Gate(ClientHealthController __instance, ref bool __result)
    {
        if (__result || !active) return;
        try
        {
            var p = Owner(__instance);
            if (!Local(p)) return;
            if (!Context(p, out var h)) { GateDiagnostic("context unavailable: " + DescribeContext(p)); return; }
            if (!SelfAvailable(__instance, h))
            {
                GateDiagnostic($"self unavailable: self={SelfLeft}, mode={ModeAllowed(h)}, reviveEnabled={__instance.ReviveEnabled}, bled={Bled(__instance)}, keyValid={KeyValid()}, bleedout={__instance.BleedoutTime}");
                return;
            }
            if (__instance.CheckIfDamageShouldInstantKill()) { GateDiagnostic("native instant-kill rule"); return; }
            var damage = damageInfoGetter.Invoke(p, null);
            if (damage == null) { GateDiagnostic("missing LatestDamageInfo"); return; }
            var type = damageTypeProperty != null ? damageTypeProperty.GetValue(damage) : damageTypeField!.GetValue(damage);
            if (type == null || (Convert.ToInt32(type) & 0xB0000) != 0) { GateDiagnostic("native excluded damage type: " + type); return; }
            __result = true;
            GateDiagnostic("self downing allowed; damage=" + type);
        }
        catch (Exception ex) { log?.LogWarning("SelfRevive: gate left native: " + ex.Message); }
    }

    // State = native count immediately before a legitimate downed -> alive call.
    public static bool BeforeDowned(FikaPlayer __instance, bool __0, out int __state)
    {
        __state = -1;
        if (!active || __0 || !Local(__instance)) return true;
        try
        {
            if (!Context(__instance, out _) || __instance.ActiveHealthController is not ClientHealthController h ||
                !h.Downed || !__instance.Downed || Bled(h)) return true;
            if (!selfExecuting && TeamLeft(h) == 0)
            {
                // A peer may still have a vanilla revive interaction when only self quota remains.
                // Reject on the owner; reassert the existing Fika downed packet so observers recreate the interaction.
                teammateReviving = false; ResetHold(); retryAfter = Time.realtimeSinceStartup + 0.5f;
                __instance.ToggleRevive(false, string.Empty);
                var packet = new DownedSyncPacket(true);
                __instance.PacketSender.NetworkManager.SendPlayerPacket(in packet, __instance.NetId, DeliveryMethod.ReliableOrdered, broadcast: true);
                log?.LogInfo("SelfRevive: rejected teammate revive; native teammate quota exhausted; reasserted downed state.");
                return false;
            }
            __state = NativeCount(h);
        }
        catch (Exception ex)
        {
            log?.LogError("SelfRevive: revive precheck error: " + ex);
            // Preserve original native path on unrelated calls; fail closed on our own tracked downed player.
            if (downedPlayer == __instance) return false;
        }
        return true;
    }

    public static void AfterDowned(FikaPlayer __instance, bool __0, int __state)
    {
        if (!active || !Local(__instance)) return;
        try
        {
            if (__instance.ActiveHealthController is not ClientHealthController h) return;
            if (__0)
            {
                if (!Context(__instance, out var handler) || !h.Downed || !__instance.Downed || Bled(h)) return;
                if (downedPlayer == __instance && downedHealth == h) return;
                ClearDowned(); downedPlayer = __instance; downedHealth = h;
                log?.LogInfo($"SelfRevive: downed; team={FormatTeam(h)}, self={SelfLeft}, humans={handler.AmountOfHumans}.");
                RefreshUi(handler, __instance, h, 0f);
                return;
            }
            if (__state < 0 || h.Downed || __instance.Downed || !__instance.HealthController.IsAlive) return;
            if (selfExecuting)
            {
                if (NativeCount(h) != __state + 1) throw new InvalidOperationException("Unexpected native revive counter change.");
                countField.SetValue(h, __state); // self does not consume Fika teammate quota
                log?.LogInfo($"SelfRevive: self recovery complete; team={FormatTeam(h)}, self={SelfLeft}.");
            }
            else log?.LogInfo($"SelfRevive: teammate recovery complete; team={FormatTeam(h)}, self={SelfLeft}.");
            ClearDowned(false); // native destroys its overlay on successful revive
        }
        catch (Exception ex)
        {
            log?.LogError("SelfRevive: downed/recovery bookkeeping failed: " + ex);
            if (!__0) { used = maxSelf; ClearDowned(false); }
        }
    }
    public static void AfterTeammateStart(FikaPlayer __instance, bool __0)
    {
        if (!active || downedPlayer != __instance) return;
        teammateReviving = __0;
        ResetHold();
        retryAfter = Time.realtimeSinceStartup + 0.5f;
    }
    public static bool BeforeTeamWipe(object __instance, FikaPlayer __0)
    {
        if (!active) return true;
        try
        {
            var health = bleedHealth.GetValue(__instance) as ClientHealthController;
            var p = health == null ? null : Owner(health);
            // Native event would immediately bleed out a downed player when everyone else is down.
            // Preserve the timer only if this player still has a usable self-revive.
            if (health != null && p != null && Context(p, out var h) && health.Downed && p.Downed &&
                SelfAvailable(health, h) && Remaining(__instance) > 0f && !GivingUp(__instance)) return false;
        }
        catch (Exception ex) { log?.LogWarning("SelfRevive: team wipe left native: " + ex.Message); }
        return true;
    }
    public static bool BeforeQuit(CoopHandler __instance)
    {
        if (!active) return true;
        try
        {
            var p = __instance.MyPlayer;
            // Fika's extraction shortcut regards downed as dead; native give-up is separate.
            return !Context(p, out var handler) || p.ActiveHealthController is not ClientHealthController h || !p.Downed || !h.Downed || !SelfAvailable(h, handler);
        }
        catch { return true; }
    }
    private static void EnsureRaidUiLanguage()
    {
        if(uiLanguageResolved)return;
        uiLanguageResolved=true;
        english=GameLanguage.UseEnglish(followGameLanguage.Value,manualUiLanguage.Value,out string source);
        log?.LogInfo("SelfRevive: UI language="+(english?"English":"Chinese")+"; "+source);
    }
    private static string FormatTeam(ClientHealthController h) => TeamLeft(h) == int.MaxValue ? (english?"Unlimited":"无限") : TeamLeft(h).ToString();
    // HUD only: Fika's green BattleUiPanelExtraction is a separate native UI.
    // Keep its countdown, give-up handling and teammate messages untouched.
    private static void RestoreOverlay()
    {
        if (overlay == null) return;
        try { if (marginCaptured) overlay.margin = originalMargin; } catch { }
        try { if (originalText != null) overlay.text = originalText; } catch { }
    }

    private static void RefreshUi(CoopHandler handler, FikaPlayer p, ClientHealthController h, float progress)
    {
        if (hudFailed) return;
        try
        {
            var b = Bleed(p);
            if (b == null) return;
            var t = bleedText.GetValue(b) as TextMeshProUGUI;
            if (t == null) return;
            EnsureRaidUiLanguage();
            if (overlay != t)
            {
                RestoreOverlay();
                overlay = t; originalText = t.text; lastText = null;
                marginCaptured = false;
                originalMargin = t.margin;
                marginCaptured = true;
                // TMP Vector4 margin = left, top, right, bottom.
                // Native text is bottom-aligned. More bottom margin raises the block.
                var raised = originalMargin;
                raised.w += hudRaise;
                t.margin = raised;
                log?.LogInfo($"SelfRevive: HUD raised by {hudRaise:0} layout units; native countdown unchanged.");
            }
            int alive = LiveTeammates(handler, p);
            var self = SelfAvailable(h, handler);
            string status = teammateReviving ? "队友正在救援，自救暂停" : GivingUp(b) ? "正在放弃救援" :
                !self ? "当前不可自救" : Remaining(b) <= holdSeconds - progress ? "剩余倒地时间不足以自救" :
                heldFrom >= 0f ? $"自救进度 {Math.Min(holdSeconds, progress):0.0}/{holdSeconds:0} 秒（松开重置）" : $"按住 [{key}] {holdSeconds:0} 秒自救";
            var giveUpKey = FikaPlugin.Instance.Settings.GiveUpKey.Value.MainKey;
            string content = $"队友救援剩余：{FormatTeam(h)}" + (alive == 0 ? "（无可救援队友）" : "") +
                $"   自救剩余：{SelfLeft}/{maxSelf}\n{status}\n按住 [{giveUpKey}] 放弃救援";
            if(english)
            {
                status = teammateReviving ? "Teammate reviving you; self-revive paused" : GivingUp(b) ? "Giving up" :
                    !self ? "Self-revive unavailable" : Remaining(b) <= holdSeconds - progress ? "Not enough bleedout time to self-revive" :
                    heldFrom >= 0f ? $"Self-revive {Math.Min(holdSeconds, progress):0.0}/{holdSeconds:0} s (release to reset)" : $"Hold [{key}] for {holdSeconds:0} s to self-revive";
                content = $"Team revives left: {FormatTeam(h)}" + (alive==0?" (no eligible teammate)":"") +
                    $"   Self-revives left: {SelfLeft}/{maxSelf}\n{status}\nHold [{giveUpKey}] to give up";
            }
            if (content != lastText) { t.text = content; lastText = content; }
        }
        catch (Exception ex)
        {
            // A presentation error must not disable the already-working revival logic.
            hudFailed = true;
            try { RestoreOverlay(); } catch { }
            log?.LogWarning("SelfRevive: HUD layout failed; native HUD restored for this downing: " + ex.Message);
        }
    }
    public static void AfterUpdate(CoopHandler __instance)
    {
        if (!active) return;
        try
        {
            if (!CoopHandler.TryGetCoopHandler(out var current) || current == null || current != __instance) return;
            Track(__instance);
            float now = Time.realtimeSinceStartup;
            lastUpdate = now;
            var p = __instance.MyPlayer;
            if (!Context(p, out var handler))
            {
                if (!ready && Local(p))
                {
                    string reason = DescribeContext(p);
                    if (reason != lastContextDiagnostic)
                    {
                        lastContextDiagnostic = reason;
                        log?.LogInfo("SelfRevive: waiting for raid context: " + reason);
                    }
                }
                if (downedPlayer != null) ClearDowned();
                return;
            }
            if (!ready)
            {
                ready = true;
                log?.LogInfo($"SelfRevive: raid heartbeat verified; humans={handler.AmountOfHumans}; host={FikaBackendUtils.IsServer}; key valid={KeyValid()}.");
            }
            if (p.ActiveHealthController is not ClientHealthController h || !p.Downed || !h.Downed || Bled(h))
            { if (downedPlayer != null) ClearDowned(); return; }
            // Reacquire UI on a native downing even if the callback was not observed.
            if (downedPlayer != p || downedHealth != h) { ClearDowned(); downedPlayer = p; downedHealth = h; }
            var b = Bleed(p);
            if (b == null) return;
            bool pressed = Input.GetKey(key);
            if (!pressed) { heldFrom = -1f; released = true; }
            if (!SelfAvailable(h, handler) || teammateReviving || GivingUp(b) || !Application.isFocused || now < retryAfter)
                ResetHold();
            else if (pressed && released)
            {
                if (heldFrom < 0f && Remaining(b) > holdSeconds + 0.25f)
                { heldFrom = now; log?.LogInfo("SelfRevive: hold started."); }
                if (heldFrom >= 0f && Remaining(b) <= 0.25f) ResetHold();
                if (heldFrom >= 0f && now - heldFrom >= holdSeconds)
                {
                    used++; // spend before native recovery; no retry or double revive on partial failure
                    selfExecuting = true;
                    ResetHold();
                    try
                    {
                        p.ToggleDowned(false); // native health, movement, effects and DownedSyncPacket(false)
                        if (p.Downed || h.Downed || !p.HealthController.IsAlive)
                        { used = maxSelf; log?.LogError("SelfRevive: native recovery incomplete; further self-revives disabled this raid."); }
                    }
                    catch (Exception ex) { used = maxSelf; log?.LogError("SelfRevive: native recovery threw; no retry: " + ex); }
                    finally { selfExecuting = false; ClearDowned(false); }
                    return;
                }
            }
            if (now >= nextUi) { nextUi = now + 0.15f; RefreshUi(handler, p, h, heldFrom < 0f ? 0f : now - heldFrom); }
        }
        catch (Exception ex)
        {
            used = maxSelf; faulted = true; ClearDowned();
            log?.LogError("SelfRevive: update failed; further self-revives disabled this raid: " + ex);
        }
    }
    public static void BeforeDeath(FikaPlayer __instance)
    {
        try { if (Local(__instance) && downedPlayer == __instance) { stopped = true; ClearDowned(); } }
        catch { ClearDowned(); }
    }
    public static void BeforeStop(CoopGame __instance)
    {
        if (!ReferenceEquals(raid, __instance)) return;
        stopped = true; ClearDowned();
    }
}
