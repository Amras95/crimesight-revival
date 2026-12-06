// CRIMESIGHT Revival - Discord invites.
//
// When you accept an invite in Discord, the launcher joins that server, opens the game and leaves the invite in
// csr_live/invite.json ({"room", "inviter", "at"}). Once you are past the title screen and on the home screen, the
// plugin hands it to the game the way a Steam invite arrives (NetworkManager.OnReceiveInvitation): the game asks the
// server for the room and shows its own "Match Invitation" window, where you choose Join or Cancel.
using System;
using System.IO;
using System.Text.Json;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace CrimeSightRevival.Mods
{
    static class Invite
    {
        class Invitation
        {
            public string room { get; set; }
            public string inviter { get; set; }
            public long at { get; set; }
        }

        const long MaxAge = 300;          // seconds: an invite older than this (the game took too long to start) is dropped
        const float Settle = 0.5f;        // seconds on the home screen before showing it (the screen is still being built)
        static string File_ => Path.Combine(LiveMods.LiveDir, "invite.json");
        static float _next, _homeSince = -1f;

        internal static void Frame()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.25f;
            if (!File.Exists(File_) || Rejoin.Asking || Rejoin.CatchingUp) return;
            bool home = false;
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<Home>()))
                if (o != null && o.TryCast<Home>() != null) { home = true; break; }
            if (!home) { _homeSince = -1f; return; }
            if (_homeSince < 0) { _homeSince = Time.unscaledTime; Plugin.L.LogInfo("[Invite] invite found, home screen reached"); }
            if (Time.unscaledTime - _homeSince < Settle) return;
            var nm = NetworkManager.Instance;
            if (nm == null) return;

            Invitation inv = null;
            try { inv = JsonSerializer.Deserialize<Invitation>(File.ReadAllText(File_)); } catch { }
            try { File.Delete(File_); } catch { }
            if (string.IsNullOrEmpty(inv?.room)) { Plugin.L.LogWarning("[Invite] unreadable invite"); return; }
            if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() - inv.at > MaxAge)
            {
                Plugin.L.LogInfo("[Invite] too old, dropped: room " + inv.room);
                return;
            }
            try
            {
                nm.OnReceiveInvitation(inv.inviter ?? "", inv.room);
                Plugin.L.LogInfo("[Invite] " + inv.inviter + " invites you to room " + inv.room + ": the game's invitation window");
            }
            catch (Exception e) { Plugin.L.LogWarning("[Invite] showing the invitation: " + e); }
        }
    }
}
