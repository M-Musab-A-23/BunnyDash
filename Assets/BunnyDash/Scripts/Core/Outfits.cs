using UnityEngine;

namespace BunnyDash
{
    /// <summary>A colour scheme for the bunny, bought with carrots in the Carrot Patch shop.</summary>
    public sealed class Outfit
    {
        public string name;
        public int cost;
        public Color fur, belly, earTip, innerEar, scarf, scarfStripe;

        static Color C(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        public static readonly Outfit[] All =
        {
            new Outfit { name = "Clover",    cost = 0,    fur = C("#fff1e0"), belly = C("#ffffff"), earTip = C("#a993ff"), innerEar = C("#ffadc4"), scarf = C("#22b8a8"), scarfStripe = C("#ffd166") },
            new Outfit { name = "Dusk",      cost = 250,  fur = C("#9aa3c4"), belly = C("#dfe3f2"), earTip = C("#ffcf70"), innerEar = C("#f7b3c8"), scarf = C("#8e4dc4"), scarfStripe = C("#ffcf70") },
            new Outfit { name = "Marmalade", cost = 500,  fur = C("#ffb26b"), belly = C("#fff2dc"), earTip = C("#fff2dc"), innerEar = C("#ff9fb0"), scarf = C("#3a7bd5"), scarfStripe = C("#ffffff") },
            new Outfit { name = "Snowdrop",  cost = 900,  fur = C("#fbfdff"), belly = C("#eaf6ff"), earTip = C("#8fd3ff"), innerEar = C("#ffb8cf"), scarf = C("#ff5a6e"), scarfStripe = C("#ffffff") },
            new Outfit { name = "Cocoa",     cost = 1400, fur = C("#8a5a3c"), belly = C("#e8c9a8"), earTip = C("#ffd8b0"), innerEar = C("#f2a7a0"), scarf = C("#ffd166"), scarfStripe = C("#e85d4f") },
        };
    }
}
