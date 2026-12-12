using UnityEngine;

namespace BunnyDash
{
    /// <summary>
    /// Everything Bunny Dash remembers between sessions (stored in PlayerPrefs): high score, best distance,
    /// the carrot wallet, shop upgrades and outfits, and the sound setting.
    /// </summary>
    public sealed class SaveData
    {
        const string Prefix = "BunnyDash3D.";
        public const int MaxUpgrade = 5;
        static readonly int[] UpgradeCosts = { 60, 120, 220, 350, 500 };

        public int bestScore, bestDistance, carrots, totalCarrots, runs, outfit;
        public int ownedOutfits = 1;                 // bit mask, outfit 0 is free
        public readonly int[] upgrades = new int[PowerUps.Count];
        public bool muted;
        public int musicLevel = 3, sfxLevel = 4;       // volume steps, 0..VolumeSteps
        public const int VolumeSteps = 4;

        public static SaveData Load()
        {
            var s = new SaveData
            {
                bestScore = PlayerPrefs.GetInt(Prefix + "BestScore", 0),
                bestDistance = PlayerPrefs.GetInt(Prefix + "BestDistance", 0),
                carrots = PlayerPrefs.GetInt(Prefix + "Carrots", 0),
                totalCarrots = PlayerPrefs.GetInt(Prefix + "TotalCarrots", 0),
                runs = PlayerPrefs.GetInt(Prefix + "Runs", 0),
                outfit = PlayerPrefs.GetInt(Prefix + "Outfit", 0),
                ownedOutfits = PlayerPrefs.GetInt(Prefix + "OwnedOutfits", 1) | 1,
                muted = PlayerPrefs.GetInt(Prefix + "Muted", 0) == 1,
                musicLevel = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Music", 3), 0, VolumeSteps),
                sfxLevel = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Sfx", 4), 0, VolumeSteps),
            };
            for (int i = 0; i < s.upgrades.Length; i++)
                s.upgrades[i] = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Upgrade" + i, 0), 0, MaxUpgrade);
            if (s.outfit < 0 || s.outfit >= Outfit.All.Length || !s.Owns(s.outfit)) s.outfit = 0;
            return s;
        }

        public void Save()
        {
            PlayerPrefs.SetInt(Prefix + "BestScore", bestScore);
            PlayerPrefs.SetInt(Prefix + "BestDistance", bestDistance);
            PlayerPrefs.SetInt(Prefix + "Carrots", carrots);
            PlayerPrefs.SetInt(Prefix + "TotalCarrots", totalCarrots);
            PlayerPrefs.SetInt(Prefix + "Runs", runs);
            PlayerPrefs.SetInt(Prefix + "Outfit", outfit);
            PlayerPrefs.SetInt(Prefix + "OwnedOutfits", ownedOutfits);
            PlayerPrefs.SetInt(Prefix + "Muted", muted ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "Music", musicLevel);
            PlayerPrefs.SetInt(Prefix + "Sfx", sfxLevel);
            for (int i = 0; i < upgrades.Length; i++) PlayerPrefs.SetInt(Prefix + "Upgrade" + i, upgrades[i]);
            PlayerPrefs.Save();
        }

        public bool Owns(int outfitIndex) { return (ownedOutfits & (1 << outfitIndex)) != 0; }

        /// <summary>Cost of the next level of an upgrade, or -1 when it is maxed out.</summary>
        public int UpgradeCost(PowerUpType p)
        {
            int lvl = upgrades[(int)p];
            return lvl >= MaxUpgrade ? -1 : UpgradeCosts[lvl];
        }

        public bool BuyUpgrade(PowerUpType p)
        {
            int cost = UpgradeCost(p);
            if (cost < 0 || carrots < cost) return false;
            carrots -= cost;
            upgrades[(int)p]++;
            Save();
            return true;
        }

        /// <summary>Buys the outfit if needed, then wears it. Returns false if there are not enough carrots.</summary>
        public bool BuyOrWear(int outfitIndex)
        {
            if (!Owns(outfitIndex))
            {
                int cost = Outfit.All[outfitIndex].cost;
                if (carrots < cost) return false;
                carrots -= cost;
                ownedOutfits |= 1 << outfitIndex;
            }
            outfit = outfitIndex;
            Save();
            return true;
        }
    }
}
