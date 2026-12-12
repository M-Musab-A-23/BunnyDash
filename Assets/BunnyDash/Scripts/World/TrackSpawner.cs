using System;
using System.Collections.Generic;
using UnityEngine;

namespace BunnyDash
{
    /// <summary>
    /// Endless track generation. Obstacles come in rows; every row keeps a guaranteed path that moves at most one
    /// lane from the previous row's path, and only holds things you can jump or slide past. Carts never roll down
    /// the path lanes. Carrots trace the path, power-ups appear every few hundred metres, and each themed section
    /// starts with an arch and a short breather.
    /// </summary>
    public sealed class TrackSpawner
    {
        public const float ViewAhead = 175f, KeepBehind = 18f;
        const float Grace = 80f;                 // obstacle-free run-up at the start
        const float WarmUp = 220f;               // no walls or carts before this distance
        const int BlendStrips = 4;               // ground strips used to fade between worlds
        const float SectionBreather = 26f;       // no obstacles right around a section boundary

        public readonly List<TrackItem> items = new List<TrackItem>();
        public float originShift;                // world z + originShift = distance along the run
        public Func<PowerUpType, int> upgradeLevel = p => 0;

        readonly Transform root;
        readonly Dictionary<string, Stack<TrackItem>> pool = new Dictionary<string, Stack<TrackItem>>();
        System.Random rng = new System.Random();

        float nextGroundZ, nextRowZ, nextDecorL, nextDecorR, nextFarZ, lastPowerUpDist, powerUpGap;
        int safeLane = 1;
        readonly ObstacleKind?[] prevRow = new ObstacleKind?[3];
        int lastGateSection;

        public TrackSpawner(Transform root) { this.root = root; }

        float Dist(float z) { return z + originShift; }
        Theme ThemeAt(float z) { return Theme.For(Dist(z)); }

        public void Reset(float startZ, int seed)
        {
            for (int i = items.Count - 1; i >= 0; i--) Release(items[i]);
            items.Clear();
            rng = new System.Random(seed);
            nextGroundZ = startZ - 40f;
            nextRowZ = startZ + Grace;
            nextDecorL = nextDecorR = startZ - 30f;
            nextFarZ = startZ - 60f;
            safeLane = 1;
            for (int i = 0; i < 3; i++) prevRow[i] = null;
            lastPowerUpDist = Dist(startZ);
            powerUpGap = 180f;
            lastGateSection = 0;
        }

        public void Shift(float dz)
        {
            nextGroundZ += dz; nextRowZ += dz; nextDecorL += dz; nextDecorR += dz; nextFarZ += dz;
            originShift -= dz;
            foreach (var it in items) it.transform.position += new Vector3(0f, 0f, dz);
        }

        // ------------------------------------------------------------------ per frame
        public void Tick(float playerZ, float speed, float dt, float time)
        {
            float ahead = playerZ + ViewAhead;
            while (nextGroundZ < ahead) SpawnGround();
            while (nextRowZ < ahead) SpawnRow(speed);
            while (nextDecorL < ahead) nextDecorL += SpawnDecor(nextDecorL, -1);
            while (nextDecorR < ahead) nextDecorR += SpawnDecor(nextDecorR, 1);
            while (nextFarZ < ahead + 60f) SpawnFar();

            float activate = speed * 2.2f + 12f;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                var it = items[i];
                var tr = it.transform;
                Vector3 p = tr.position;
                switch (it.type)
                {
                    case ItemType.Obstacle:
                        if (it.flung)
                        {
                            it.flingVelocity.y -= 25f * dt;
                            p += it.flingVelocity * dt;
                            tr.position = p;
                            tr.Rotate(it.flingSpin * dt, Space.World);
                        }
                        else if (it.obstacle == ObstacleKind.Cart)
                        {
                            if (!it.rolling && p.z - playerZ < activate) it.rolling = true;
                            if (it.rolling)
                            {
                                p.z -= it.cartSpeed * dt;
                                tr.position = p;
                                if (it.wheels != null) foreach (var w in it.wheels) w.Rotate(Vector3.up, -it.cartSpeed * dt * 200f, Space.Self);
                            }
                        }
                        break;
                    case ItemType.Carrot:
                    case ItemType.PowerUp:
                        if (it.spinner != null)
                        {
                            it.spinner.localRotation = Quaternion.Euler(0f, time * (it.type == ItemType.PowerUp ? 120f : 200f) + it.phase * 50f, it.type == ItemType.Carrot ? 18f : 0f);
                            if (!it.magnetized) it.spinner.localPosition = new Vector3(0f, Mathf.Sin(time * 3f + it.phase) * 0.12f, 0f);
                        }
                        break;
                    case ItemType.Decor:
                        if (it.spinner != null) it.spinner.Rotate(Vector3.forward, dt * 40f, Space.Self);
                        break;
                }
                float end = it.type == ItemType.Ground ? p.z + it.length : p.z;
                if (end < playerZ - KeepBehind || p.y < -20f) { Release(it); items.RemoveAt(i); }
            }
        }

        // ------------------------------------------------------------------ pooling
        TrackItem Take(string key, Action<Transform, TrackItem> build)
        {
            TrackItem it;
            if (pool.TryGetValue(key, out var stack) && stack.Count > 0)
            {
                it = stack.Pop();
                it.gameObject.SetActive(true);
            }
            else
            {
                var go = new GameObject(key);
                go.transform.SetParent(root, false);
                it = go.AddComponent<TrackItem>();
                it.poolKey = key;
                build(go.transform, it);
            }
            it.rolling = it.magnetized = it.flung = false;
            it.transform.rotation = Quaternion.identity;
            it.phase = (float)rng.NextDouble() * 6f;
            items.Add(it);
            return it;
        }

        /// <summary>Returns an item to its pool (the caller removes it from <see cref="items"/>).</summary>
        public void Release(TrackItem it)
        {
            if (it == null) return;
            it.gameObject.SetActive(false);
            if (it.spinner != null && it.type != ItemType.Decor) it.spinner.localPosition = Vector3.zero;
            if (!pool.TryGetValue(it.poolKey, out var stack)) pool[it.poolKey] = stack = new Stack<TrackItem>();
            stack.Push(it);
        }

        public void Remove(TrackItem it)
        {
            int i = items.IndexOf(it);
            if (i >= 0) items.RemoveAt(i);
            Release(it);
        }

        static int ThemeIndex(Theme t) { return Array.IndexOf(Theme.All, t); }

        // ------------------------------------------------------------------ ground and scenery
        void SpawnGround()
        {
            var t = ThemeAt(nextGroundZ + 1f);
            string key = "Ground" + ThemeIndex(t);
            // the first strips of a new world still carry some of the old one's colours
            float d = Dist(nextGroundZ + 1f);
            int section = Mathf.FloorToInt(d / Theme.SectionLength), step = Mathf.FloorToInt((d - section * Theme.SectionLength) / PropFactory.GroundLength);
            if (section > 0 && step < BlendStrips)
            {
                var from = Theme.For(d - Theme.SectionLength);
                t = Theme.Blend(from, t, (step + 1f) / (BlendStrips + 1f));
                key += "b" + step;
            }
            var it = Take(key, (r, x) => PropFactory.Ground(r, t, x));
            it.transform.position = new Vector3(0f, 0f, nextGroundZ);
            nextGroundZ += PropFactory.GroundLength;
        }

        float SpawnDecor(float z, int side)
        {
            var t = ThemeAt(z);
            int v = rng.Next(PropFactory.DecorVariants);
            if (t.scenery == Scenery.Meadow && v == 4 && rng.NextDouble() < 0.6) v = 0;   // windmills are rare
            var it = Take("Decor" + ThemeIndex(t) + "_" + v, (r, x) => PropFactory.Decor(r, t, v, false, rng, x));
            bool small = (t.scenery == Scenery.Meadow && v == 3) || (t.scenery == Scenery.Autumn && v >= 3);
            float near = small ? 4.6f : t.scenery == Scenery.Meadow && v == 4 ? 12f : 6.2f;
            float x0 = side * (near + (float)rng.NextDouble() * 9f);
            if (t.scenery == Scenery.Cavern && v == 5) x0 = side * (11f + (float)rng.NextDouble() * 3f);
            it.transform.position = new Vector3(x0, 0f, z);
            it.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            if (t.scenery == Scenery.Meadow && v == 4) it.transform.rotation = Quaternion.identity;   // windmill faces the track
            return 3.5f + (float)rng.NextDouble() * 4f;
        }

        void SpawnFar()
        {
            var t = ThemeAt(nextFarZ);
            for (int side = -1; side <= 1; side += 2)
            {
                int v = rng.Next(3);
                var it = Take("Far" + ThemeIndex(t) + "_" + v, (r, x) => PropFactory.Decor(r, t, 0, true, rng, x));
                it.transform.position = new Vector3(side * (38f + (float)rng.NextDouble() * 25f), 0f, nextFarZ + (float)rng.NextDouble() * 20f);
                it.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            }
            nextFarZ += 26f + (float)rng.NextDouble() * 18f;
        }

        // ------------------------------------------------------------------ obstacle rows
        void SpawnRow(float speed)
        {
            float z = nextRowZ;
            float d = Dist(z);
            float late = Mathf.Clamp01((d - 4000f) / 6000f);       // keeps tightening long after the first lap
            float spacing = Mathf.Max(15f, speed * (1.12f - 0.14f * late)) + (float)rng.NextDouble() * 4f;
            nextRowZ += spacing;

            // section boundary: arch + breather
            int section = Mathf.FloorToInt(d / Theme.SectionLength);
            float intoSection = d - section * Theme.SectionLength;
            float toNext = Theme.SectionLength - intoSection;
            if (section > lastGateSection)
            {
                lastGateSection = section;
                var nt = Theme.For(section * Theme.SectionLength + 1f);
                float gz = section * Theme.SectionLength - originShift;
                var gate = Take("Gate" + ThemeIndex(nt), (r, x) => PropFactory.Gate(r, nt, x));
                gate.transform.position = new Vector3(0f, 0f, gz);
            }
            if (toNext < SectionBreather || intoSection < SectionBreather * 0.5f)
            {
                CarrotLine(safeLane, z, spacing, 0f);
                for (int i = 0; i < 3; i++) prevRow[i] = null;
                return;
            }

            var theme = Theme.For(d);
            float difficulty = Mathf.Clamp01(d / 4000f);

            // move the guaranteed path at most one lane
            int newSafe = safeLane;
            if (rng.NextDouble() < 0.5) newSafe = Mathf.Clamp(safeLane + (rng.NextDouble() < 0.5 ? -1 : 1), 0, 2);

            var row = new ObstacleKind?[3];
            double r0 = rng.NextDouble();
            float emptyChance = Mathf.Lerp(0.5f, 0.3f, difficulty) - 0.14f * late;
            if (r0 > emptyChance) row[newSafe] = rng.NextDouble() < theme.wLow / (theme.wLow + theme.wHigh) ? ObstacleKind.Low : ObstacleKind.High;

            for (int lane = 0; lane < 3; lane++)
            {
                if (lane == newSafe) continue;
                float wEmpty = theme.wEmpty * Mathf.Lerp(1.2f, 0.7f, difficulty);
                float total = wEmpty + theme.wLow + theme.wHigh + theme.wCart + theme.wBlock;
                double pick = rng.NextDouble() * total;
                ObstacleKind? k;
                if ((pick -= wEmpty) < 0) k = null;
                else if ((pick -= theme.wLow) < 0) k = ObstacleKind.Low;
                else if ((pick -= theme.wHigh) < 0) k = ObstacleKind.High;
                else if ((pick -= theme.wCart) < 0) k = ObstacleKind.Cart;
                else k = ObstacleKind.Block;
                // carts never roll down a lane on the path, nor into something in the previous row
                if (k == ObstacleKind.Cart && (lane == safeLane || prevRow[lane] != null)) k = ObstacleKind.Block;
                if (d < WarmUp && (k == ObstacleKind.Cart || k == ObstacleKind.Block)) k = ObstacleKind.Low;
                row[lane] = k;
            }
            // keep things interesting: rows with nothing hard get a blocker
            bool anyHard = false;
            for (int i = 0; i < 3; i++) if (row[i] == ObstacleKind.Block || row[i] == ObstacleKind.Cart) anyHard = true;
            if (!anyHard && d >= WarmUp && rng.NextDouble() < 0.35 + difficulty * 0.4)
            {
                int lane = (newSafe + 1 + rng.Next(2)) % 3;
                row[lane] = ObstacleKind.Block;
            }

            for (int lane = 0; lane < 3; lane++)
            {
                if (row[lane] == null) continue;
                var kind = row[lane].Value;
                var it = Take("Obs" + ThemeIndex(theme) + "_" + kind, (r, x) => PropFactory.Obstacle(r, kind, theme, x));
                float oz = z + (kind == ObstacleKind.Cart || kind == ObstacleKind.Block ? it.halfZ : 0f);
                it.transform.position = new Vector3(BunnyRunner.LaneX(lane), 0f, oz);
            }

            // carrots along the path
            if (row[newSafe] == ObstacleKind.Low) CarrotArc(newSafe, z);
            else if (row[newSafe] == ObstacleKind.High) CarrotLine(newSafe, z - 2.2f, 5f, 0f, 3);
            if (rng.NextDouble() < 0.75) CarrotLine(newSafe, z + 3.5f, spacing - 5f, 0f);
            // bonus carrots high above a blocked lane, for super hops
            for (int lane = 0; lane < 3; lane++)
                if (row[lane] == ObstacleKind.Cart && rng.NextDouble() < 0.35) CarrotLine(lane, z - 2f, 6f, 2.4f, 3);

            // power-ups
            if (d - lastPowerUpDist > powerUpGap)
            {
                lastPowerUpDist = d;
                powerUpGap = 220f + (float)rng.NextDouble() * 180f;
                var type = PickPowerUp();
                var pu = Take("Power" + (int)type, (r, x) => PropFactory.PowerUp(r, type, x));
                pu.transform.position = new Vector3(BunnyRunner.LaneX(newSafe), 1.1f, z + spacing * 0.5f);
                pu.baseY = 1.1f;
            }

            for (int i = 0; i < 3; i++) prevRow[i] = row[i];
            safeLane = newSafe;
        }

        PowerUpType PickPowerUp()
        {
            double r = rng.NextDouble();
            if (r < 0.3) return PowerUpType.WhiskerPull;
            if (r < 0.55) return PowerUpType.BurrowBubble;
            if (r < 0.8) return PowerUpType.LuckyClover;
            return PowerUpType.BouncePaws;
        }

        void CarrotLine(int lane, float z, float length, float y, int forceCount = -1)
        {
            int n = forceCount > 0 ? forceCount : Mathf.Clamp(Mathf.FloorToInt(length / 2.4f), 0, 7);
            for (int i = 0; i < n; i++) PlaceCarrot(lane, z + i * 2.4f, 0.8f + y);
        }

        void CarrotArc(int lane, float z)
        {
            for (int i = 0; i < 5; i++)
            {
                float u = (i - 2) / 2f;
                PlaceCarrot(lane, z + u * 3.2f, 0.8f + 1.3f * (1f - u * u));
            }
        }

        void PlaceCarrot(int lane, float z, float y)
        {
            bool golden = rng.NextDouble() < 0.07;
            var it = Take(golden ? "GoldCarrot" : "Carrot", (r, x) => PropFactory.Carrot(r, golden, x));
            it.transform.position = new Vector3(BunnyRunner.LaneX(lane), y, z);
            it.baseY = y;
        }
    }
}
