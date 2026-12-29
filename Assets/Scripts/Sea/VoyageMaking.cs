using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// What the nine combinations do on a voyage. Things that stay rigged last as long as their parts are aboard.
    public sealed partial class Voyage
    {
        /// Made and still standing, by Recipe.Makes. Ask Standing, which also checks the parts are still here.
        public readonly HashSet<string> Rigged = new HashSet<string>();

        public bool Standing(string makes, string a, string b) => Rigged.Contains(makes) && Has(a) && Has(b);

        /// Everything that can be held together right now, with fish and fire among them. For Notebook.CanMake and for the hands.
        public void ToHand(ICollection<string> into)
        {
            into.Clear(); foreach (var i in Stores.Items) into.Add(i);
            if (Stores.Food > 0) into.Add("fish");
            if (Has("flint") || Has("lantern") || Stay != null && Stay.Fire && Ashore) into.Add("fire");
        }

        readonly HashSet<string> hand = new HashSet<string>();

        /// <summary>
        /// Hold these together. Returns what was made, or null if they make nothing or are not all here. Pass the result to
        /// Notebook.Made. Nothing is used up unless the thing itself is.
        /// </summary>
        public Recipe Make(params string[] held)
        {
            var r = Combinations.TryMake(held); if (r == null || Over) return null;
            ToHand(hand); if (!r.CanMake(hand)) return null;
            switch (r.Makes)
            {
                case "shark_lure": Spend("saltpork"); Shark.SendOff(); Shark.Hold(150f); break;
                case "fire_harpoon": Spend("rum"); Rigged.Add(r.Makes); break;         // good for one throw
                case "tarred_patch":
                    if (Hull.CrackedCount == 0) return null;
                    Spend("tar"); for (int n = 0, b; n < 2 && (b = Hull.NeedsMending(0)) >= 0; n++) Hull.Mend(b, true);
                    break;
                case "stew": Stores.Food--; Spend("limes"); Body.Eat(1.4f); Body.Warmth = Mathf.Min(1f, Body.Warmth + 0.4f); Body.Injury = Mathf.Max(0f, Body.Injury - 0.5f); break;
                default: Rigged.Add(r.Makes); break;
            }
            Cued?.Invoke("made_" + r.Makes); return r;
        }

        /// Throw the burning harpoon at whatever is circling. It does not come back that day.
        public bool ThrowFire()
        {
            if (!Rigged.Contains("fire_harpoon") || !Has("harpoon") || Shark.Mood == SharkMood.Away) return false;
            Rigged.Remove("fire_harpoon"); Shark.SendOff(); Shark.Hold(SeaTuning.DayLength); Cued?.Invoke("shark_burned"); return true;
        }

        float trap;
        void Rigs(float dt)
        {
            // The glowing trap fills by itself, faster in the dark.
            if (Ashore || !Standing("glowing_trap", "lantern", "net")) return;
            trap += dt * (Dark ? 1.6f : 1f); if (trap > 110f) { trap = 0f; Stores.Food++; Cued?.Invoke("fish"); }
        }
    }
}
