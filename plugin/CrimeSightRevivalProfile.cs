// CRIMESIGHT Revival - Profile screen: Watson's points total looks like the other roles'.
//
// Watson was added to the game later, and its "{sidekickPoint} Pts" text came with a slip: in English and German
// it has two spaces before "Pts"/"Pkt." (and in Italian it lacks the dot), so on the Profile screen Watson's total
// sits further from the number than Sherlock's, Moriarty's and Irene's. Right before the screen writes the totals,
// Watson's text is made from Sherlock's in the game's current language (same spacing, same abbreviation).
using System;
using HarmonyLib;

namespace CrimeSightRevival.Mods
{
    static class ProfileText
    {
        const string Watson = "ctg_outgame_common_watsonPoint_value", WatsonTag = "{sidekickPoint}";
        const string Sherlock = "ctg_outgame_common_detectivePoint_value", SherlockTag = "{detectivePoint}";
        static bool _warned;

        public static void Init(Harmony h)
        {
            foreach (var name in new[] { "SetScore", "SetText" })
            {
                try
                {
                    h.Patch(AccessTools.Method(typeof(OutGameProfile), name),
                        prefix: new HarmonyMethod(typeof(ProfileText), nameof(Fix)));
                }
                catch (Exception e) { Plugin.L.LogWarning("[Profile] " + name + ": " + e.Message); }
            }
        }

        static void Fix()
        {
            try
            {
                var lt = TextManager.Instance?.LangText;
                if (lt == null || !lt.ContainsKey(Sherlock) || !lt.ContainsKey(Watson)) return;
                string model = lt[Sherlock];
                if (string.IsNullOrEmpty(model) || !model.Contains(SherlockTag)) return;
                string text = model.Replace(SherlockTag, WatsonTag);
                if (lt[Watson] != text) lt[Watson] = text;
            }
            catch (Exception e)
            {
                if (!_warned) { _warned = true; Plugin.L.LogWarning("[Profile] " + e.Message); }
            }
        }
    }
}
