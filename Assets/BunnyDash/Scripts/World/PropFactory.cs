using UnityEngine;

namespace BunnyDash
{
    /// <summary>
    /// Builds every prop from simple shapes: obstacles in four flavours per theme, carrots, power-ups,
    /// track strips, roadside scenery and the arches between sections. Each builder fills an empty root.
    /// </summary>
    public static class PropFactory
    {
        public const int DecorVariants = 6;
        public const float GroundLength = 20f, TrackHalfWidth = 3.6f;

        static readonly Color Dark = new Color(0.18f, 0.16f, 0.2f);
        static readonly Color Orange = new Color(1f, 0.55f, 0.12f), Leaf = new Color(0.3f, 0.75f, 0.25f);
        static readonly Color Gold = new Color(1f, 0.8f, 0.2f), White = new Color(0.97f, 0.97f, 0.95f);

        static Transform P(Transform r, Shape s, float x, float y, float z, float sx, float sy, float sz, Color c,
                           Look look = Look.Matte, float ex = 0f, float ey = 0f, float ez = 0f, bool shadows = true)
        {
            return Shapes.Part(r, s, new Vector3(x, y, z), new Vector3(sx, sy, sz), c, look, new Vector3(ex, ey, ez), shadows);
        }

        // ================================================================== obstacles
        public static void Obstacle(Transform r, ObstacleKind kind, Theme t, TrackItem it)
        {
            it.type = ItemType.Obstacle;
            it.obstacle = kind;
            switch (kind)
            {
                case ObstacleKind.Low: it.halfX = 1.0f; it.halfZ = 0.3f; it.yMin = 0f; it.yMax = 0.85f; break;
                case ObstacleKind.High: it.halfX = 1.0f; it.halfZ = 0.3f; it.yMin = 1.0f; it.yMax = 2.4f; break;
                case ObstacleKind.Cart: it.halfX = 0.82f; it.halfZ = 1.25f; it.yMin = 0f; it.yMax = 1.6f; it.cartSpeed = 7f; break;
                default: it.halfX = 1.0f; it.halfZ = 1.2f; it.yMin = 0f; it.yMax = 3.2f; break;
            }
            switch (t.scenery)
            {
                case Scenery.Meadow: Meadow(r, kind, t, it); break;
                case Scenery.Autumn: Autumn(r, kind, t, it); break;
                case Scenery.Snow: Snow(r, kind, t, it); break;
                default: Cavern(r, kind, t, it); break;
            }
        }

        static void SlideSign(Transform r, Color board, Color arrow, Look look = Look.Matte)
        {
            P(r, Shape.Cube, 0f, 1.98f, 0f, 1.1f, 0.74f, 0.12f, board, look);
            P(r, Shape.Cube, 0f, 2.07f, -0.07f, 0.14f, 0.36f, 0.04f, arrow, Look.Glow);
            P(r, Shape.Cube, -0.1f, 1.85f, -0.07f, 0.11f, 0.28f, 0.04f, arrow, Look.Glow, 0f, 0f, 45f);
            P(r, Shape.Cube, 0.1f, 1.85f, -0.07f, 0.11f, 0.28f, 0.04f, arrow, Look.Glow, 0f, 0f, -45f);
        }

        static void Wheels(Transform r, TrackItem it, Color c, float y = 0.32f)
        {
            it.wheels = new Transform[4];
            int i = 0;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    it.wheels[i++] = P(r, Shape.Cylinder, sx * 0.82f, y, sz * 0.78f, y * 2f, 0.07f, y * 2f, c, Look.Matte, 0f, 0f, 90f);
        }

        static void Meadow(Transform r, ObstacleKind k, Theme t, TrackItem it)
        {
            switch (k)
            {
                case ObstacleKind.Low:   // white picket fence
                    it.label = "a garden fence";
                    for (int i = 0; i < 6; i++)
                    {
                        float x = -0.9f + i * 0.36f;
                        P(r, Shape.Cube, x, 0.4f, 0f, 0.16f, 0.8f, 0.07f, t.prop);
                        P(r, Shape.Cube, x, 0.8f, 0f, 0.113f, 0.113f, 0.07f, t.prop, Look.Matte, 0f, 0f, 45f);
                    }
                    P(r, Shape.Cube, 0f, 0.28f, 0.06f, 2.1f, 0.1f, 0.06f, t.propDark);
                    P(r, Shape.Cube, 0f, 0.6f, 0.06f, 2.1f, 0.1f, 0.06f, t.propDark);
                    break;
                case ObstacleKind.High:  // striped garden gate beam
                    it.label = "a garden gate";
                    P(r, Shape.Cube, -1.12f, 1.5f, 0f, 0.18f, 3.0f, 0.18f, t.propDark);
                    P(r, Shape.Cube, 1.12f, 1.5f, 0f, 0.18f, 3.0f, 0.18f, t.propDark);
                    P(r, Shape.Cube, 0f, 1.33f, 0f, 2.3f, 0.5f, 0.2f, new Color(0.9f, 0.3f, 0.27f));
                    for (int i = -2; i <= 2; i += 2) P(r, Shape.Cube, i * 0.46f, 1.33f, 0f, 0.26f, 0.51f, 0.22f, White);
                    SlideSign(r, t.propDark, t.accent2);
                    break;
                case ObstacleKind.Cart:  // runaway veggie cart
                    it.label = "a runaway veggie cart";
                    P(r, Shape.Cube, 0f, 0.85f, 0f, 1.55f, 0.75f, 2.4f, new Color(0.85f, 0.28f, 0.23f));
                    P(r, Shape.Cube, 0f, 1.25f, 0f, 1.65f, 0.08f, 2.5f, t.propDark);
                    for (int i = 0; i < 6; i++)
                    {
                        float x = -0.45f + (i % 3) * 0.45f, z = i < 3 ? -0.5f : 0.5f;
                        P(r, Shape.Cone, x, 1.62f, z, 0.24f, -0.5f, 0.24f, Orange);
                        P(r, Shape.Cone, x, 1.6f, z, 0.16f, 0.22f, 0.16f, Leaf);
                    }
                    Wheels(r, it, Dark);
                    break;
                default:                 // stacked hay bales
                    it.label = "a stack of hay bales";
                    Color hay = new Color(0.93f, 0.78f, 0.36f), hay2 = new Color(0.86f, 0.7f, 0.3f);
                    P(r, Shape.Cube, -0.49f, 0.55f, 0f, 0.96f, 1.1f, 2.3f, hay);
                    P(r, Shape.Cube, 0.49f, 0.55f, 0f, 0.96f, 1.1f, 2.3f, hay2);
                    P(r, Shape.Cube, 0f, 1.65f, 0f, 1.9f, 1.1f, 2.2f, hay);
                    P(r, Shape.Cube, 0f, 2.7f, 0.1f, 1.3f, 1.0f, 1.8f, hay2);
                    P(r, Shape.Cube, 0f, 1.65f, 0.55f, 1.92f, 1.12f, 0.07f, t.propDark);
                    P(r, Shape.Cube, 0f, 1.65f, -0.55f, 1.92f, 1.12f, 0.07f, t.propDark);
                    break;
            }
        }

        static void Autumn(Transform r, ObstacleKind k, Theme t, TrackItem it)
        {
            Color bark = t.trunk, ring = new Color(0.85f, 0.66f, 0.42f);
            switch (k)
            {
                case ObstacleKind.Low:   // fallen log
                    it.label = "a fallen log";
                    P(r, Shape.Cylinder, 0f, 0.38f, 0f, 0.76f, 1.05f, 0.76f, bark, Look.Matte, 0f, 0f, 90f);
                    P(r, Shape.Cylinder, -1.06f, 0.38f, 0f, 0.62f, 0.02f, 0.62f, ring, Look.Matte, 0f, 0f, 90f);
                    P(r, Shape.Cylinder, 1.06f, 0.38f, 0f, 0.62f, 0.02f, 0.62f, ring, Look.Matte, 0f, 0f, 90f);
                    P(r, Shape.Gem, 0.3f, 0.78f, 0f, 0.35f, 0.15f, 0.3f, t.foliage[0]);
                    P(r, Shape.Gem, -0.5f, 0.76f, 0.05f, 0.3f, 0.12f, 0.25f, t.foliage[1]);
                    break;
                case ObstacleKind.High:  // low branch between two trunks
                    it.label = "a low branch";
                    P(r, Shape.Cylinder, -1.2f, 1.6f, 0f, 0.4f, 1.6f, 0.4f, bark);
                    P(r, Shape.Cylinder, 1.2f, 1.6f, 0f, 0.4f, 1.6f, 0.4f, bark);
                    P(r, Shape.Cylinder, 0f, 1.32f, 0f, 0.42f, 1.25f, 0.42f, bark, Look.Matte, 0f, 0f, 90f);
                    P(r, Shape.Gem, -0.7f, 1.85f, 0f, 1.0f, 0.8f, 0.9f, t.foliage[0]);
                    P(r, Shape.Gem, 0.1f, 2.0f, 0f, 1.1f, 0.8f, 1.0f, t.foliage[1]);
                    P(r, Shape.Gem, 0.8f, 1.85f, 0f, 0.9f, 0.7f, 0.9f, t.foliage[2]);
                    break;
                case ObstacleKind.Cart:  // barrel wagon
                    it.label = "a rolling barrel wagon";
                    P(r, Shape.Cube, 0f, 0.75f, 0f, 1.55f, 0.3f, 2.4f, t.prop);
                    for (int i = 0; i < 3; i++)
                    {
                        float z = -0.75f + i * 0.75f;
                        P(r, Shape.Cylinder, 0f, 1.2f, z, 0.7f, 0.35f, 0.7f, new Color(0.66f, 0.43f, 0.22f));
                        P(r, Shape.Cylinder, 0f, 1.2f, z, 0.72f, 0.05f, 0.72f, Dark);
                    }
                    Wheels(r, it, t.propDark, 0.38f);
                    break;
                default:                 // giant stump with a mushroom
                    it.label = "a giant tree stump";
                    P(r, Shape.Cylinder, 0f, 1.5f, 0f, 1.95f, 1.5f, 1.95f, bark);
                    P(r, Shape.Cylinder, 0f, 3.0f, 0f, 1.75f, 0.02f, 1.75f, ring);
                    P(r, Shape.Cylinder, 0f, 3.05f, 0f, 1.1f, 0.03f, 1.1f, new Color(0.72f, 0.52f, 0.32f));
                    P(r, Shape.Gem, 0.9f, 0.25f, -0.6f, 0.7f, 0.5f, 0.7f, bark);
                    P(r, Shape.Gem, -0.95f, 0.25f, 0.5f, 0.7f, 0.5f, 0.7f, bark);
                    P(r, Shape.Cylinder, 0.4f, 3.2f, 0.3f, 0.12f, 0.2f, 0.12f, t.accent2);
                    P(r, Shape.Sphere, 0.4f, 3.42f, 0.3f, 0.45f, 0.25f, 0.45f, t.accent);
                    break;
            }
        }

        static void Snow(Transform r, ObstacleKind k, Theme t, TrackItem it)
        {
            Color ice = t.prop, iceDark = t.propDark;
            switch (k)
            {
                case ObstacleKind.Low:   // snow drift with an ice ridge
                    it.label = "a snow drift";
                    P(r, Shape.Gem, 0f, 0.2f, 0f, 2.2f, 1.0f, 1.1f, White);
                    P(r, Shape.Cone, -0.5f, 0.3f, 0f, 0.3f, 0.5f, 0.3f, ice, Look.Shiny, 0f, 0f, 10f);
                    P(r, Shape.Cone, 0.35f, 0.3f, 0.1f, 0.35f, 0.55f, 0.35f, ice, Look.Shiny, 0f, 0f, -12f);
                    break;
                case ObstacleKind.High:  // icy beam with icicles
                    it.label = "an icicle beam";
                    P(r, Shape.Cube, -1.12f, 1.5f, 0f, 0.2f, 3.0f, 0.2f, iceDark, Look.Shiny);
                    P(r, Shape.Cube, 1.12f, 1.5f, 0f, 0.2f, 3.0f, 0.2f, iceDark, Look.Shiny);
                    P(r, Shape.Cube, 0f, 1.42f, 0f, 2.3f, 0.45f, 0.3f, ice, Look.Shiny);
                    P(r, Shape.Cube, 0f, 1.68f, 0f, 2.36f, 0.12f, 0.36f, White);
                    for (int i = 0; i < 6; i++) P(r, Shape.Cone, -0.85f + i * 0.34f, 1.2f, 0f, 0.14f, -0.22f + (i % 2) * -0.06f, 0.14f, White, Look.Shiny);
                    SlideSign(r, iceDark, t.accent);
                    break;
                case ObstacleKind.Cart:  // runaway sled with presents
                    it.label = "a runaway sled";
                    P(r, Shape.Cube, -0.6f, 0.1f, 0f, 0.1f, 0.1f, 2.6f, Dark);
                    P(r, Shape.Cube, 0.6f, 0.1f, 0f, 0.1f, 0.1f, 2.6f, Dark);
                    P(r, Shape.Cube, 0f, 0.6f, 0f, 1.5f, 0.75f, 2.3f, t.accent);
                    P(r, Shape.Cube, -0.3f, 1.25f, -0.4f, 0.55f, 0.55f, 0.55f, new Color(0.3f, 0.75f, 0.45f));
                    P(r, Shape.Cube, 0.35f, 1.2f, 0.4f, 0.5f, 0.45f, 0.5f, t.accent2);
                    P(r, Shape.Cube, -0.3f, 1.25f, -0.4f, 0.57f, 0.57f, 0.12f, White);
                    break;
                default:                 // wall of ice blocks
                    it.label = "a wall of ice";
                    P(r, Shape.Cube, 0f, 0.8f, 0f, 1.95f, 1.6f, 2.2f, ice, Look.Shiny);
                    P(r, Shape.Cube, 0.1f, 2.3f, 0f, 1.7f, 1.4f, 2.0f, iceDark, Look.Shiny);
                    P(r, Shape.Gem, 0f, 3.05f, 0f, 1.9f, 0.5f, 2.1f, White);
                    break;
            }
        }

        static void Cavern(Transform r, ObstacleKind k, Theme t, TrackItem it)
        {
            Color rock = t.rock, glowA = t.foliage[1], glowB = t.foliage[0];
            switch (k)
            {
                case ObstacleKind.Low:   // crystal ridge
                    it.label = "a crystal ridge";
                    P(r, Shape.Gem, 0f, 0.15f, 0f, 2.2f, 0.55f, 0.9f, rock);
                    for (int i = 0; i < 4; i++) P(r, Shape.Cone, -0.75f + i * 0.5f, 0.15f, 0f, 0.26f, 0.7f, 0.26f, glowA, Look.Glow, 0f, 0f, (i - 1.5f) * 12f, false);
                    break;
                case ObstacleKind.High:  // rock slab with hanging crystals
                    it.label = "a hanging crystal slab";
                    P(r, Shape.Gem, -1.2f, 1.6f, 0f, 0.5f, 3.3f, 0.6f, rock);
                    P(r, Shape.Gem, 1.2f, 1.6f, 0f, 0.5f, 3.3f, 0.6f, rock);
                    P(r, Shape.Cube, 0f, 2.25f, 0f, 2.4f, 1.6f, 0.55f, rock);
                    for (int i = 0; i < 5; i++) P(r, Shape.Cone, -0.8f + i * 0.4f, 1.46f, 0f, 0.24f, -0.38f, 0.24f, glowB, Look.Glow, 0f, 0f, 0f, false);
                    break;
                case ObstacleKind.Cart:  // runaway mine cart
                    it.label = "a runaway mine cart";
                    P(r, Shape.Cube, 0f, 0.85f, 0f, 1.5f, 0.85f, 2.25f, new Color(0.42f, 0.44f, 0.5f), Look.Shiny);
                    P(r, Shape.Cube, 0f, 1.28f, 0f, 1.6f, 0.08f, 2.35f, new Color(0.3f, 0.3f, 0.35f), Look.Shiny);
                    P(r, Shape.Gem, -0.3f, 1.35f, -0.3f, 0.5f, 0.5f, 0.5f, glowB, Look.Glow);
                    P(r, Shape.Gem, 0.3f, 1.35f, 0.4f, 0.45f, 0.45f, 0.45f, glowA, Look.Glow);
                    P(r, Shape.Sphere, 0f, 1.0f, -1.15f, 0.3f, 0.3f, 0.15f, t.accent, Look.Glow, 0f, 0f, 0f, false);
                    Wheels(r, it, Dark, 0.3f);
                    break;
                default:                 // crystal pillar
                    it.label = "a crystal pillar";
                    P(r, Shape.Gem, 0f, 0.4f, 0f, 2.0f, 1.2f, 2.0f, rock);
                    P(r, Shape.Cone, 0f, 0.5f, 0f, 1.0f, 2.8f, 1.0f, t.prop, Look.Glow, 0f, 20f, 0f);
                    P(r, Shape.Cone, -0.5f, 0.5f, 0.3f, 0.5f, 1.7f, 0.5f, glowA, Look.Glow, 0f, 0f, 14f, false);
                    P(r, Shape.Cone, 0.55f, 0.5f, -0.3f, 0.45f, 1.5f, 0.45f, glowB, Look.Glow, 0f, 0f, -16f, false);
                    break;
            }
        }

        // ================================================================== collectibles
        public static void Carrot(Transform r, bool golden, TrackItem it)
        {
            it.type = ItemType.Carrot;
            it.golden = golden;
            var spin = Shapes.Group(r, "Spin", Vector3.zero);
            spin.localEulerAngles = new Vector3(0f, 0f, 18f);
            float s = golden ? 1.25f : 1f;
            Color body = golden ? Gold : Orange, top = golden ? new Color(1f, 0.95f, 0.55f) : Leaf;
            Look look = golden ? Look.Glow : Look.Matte;
            P(spin, Shape.Cone, 0f, 0.3f * s, 0f, 0.34f * s, -0.8f * s, 0.34f * s, body, look);
            P(spin, Shape.Cube, 0f, 0.0f * s, 0f, 0.36f * s, 0.035f, 0.36f * s, body * 0.85f, look, 0f, 45f, 0f, false);
            P(spin, Shape.Cube, 0f, -0.2f * s, 0f, 0.28f * s, 0.03f, 0.28f * s, body * 0.85f, look, 0f, 20f, 0f, false);
            P(spin, Shape.Capsule, 0f, 0.48f * s, 0f, 0.07f, 0.17f * s, 0.07f, top, look, 0f, 0f, 0f, false);
            P(spin, Shape.Capsule, -0.08f, 0.44f * s, 0f, 0.06f, 0.14f * s, 0.06f, top, look, 0f, 0f, 30f, false);
            P(spin, Shape.Capsule, 0.08f, 0.44f * s, 0f, 0.06f, 0.14f * s, 0.06f, top, look, 0f, 0f, -30f, false);
            it.spinner = spin;
        }

        public static void PowerUp(Transform r, PowerUpType p, TrackItem it)
        {
            it.type = ItemType.PowerUp;
            it.power = p;
            Color c = PowerUps.Tint(p);
            var spin = Shapes.Group(r, "Spin", Vector3.zero);
            switch (p)
            {
                case PowerUpType.WhiskerPull:   // horseshoe of whiskers
                    P(spin, Shape.Cube, -0.22f, 0.05f, 0f, 0.16f, 0.5f, 0.16f, c, Look.Glow);
                    P(spin, Shape.Cube, 0.22f, 0.05f, 0f, 0.16f, 0.5f, 0.16f, c, Look.Glow);
                    P(spin, Shape.Cube, 0f, -0.22f, 0f, 0.6f, 0.16f, 0.16f, c, Look.Glow);
                    P(spin, Shape.Cube, -0.22f, 0.34f, 0f, 0.17f, 0.12f, 0.17f, White, Look.Shiny);
                    P(spin, Shape.Cube, 0.22f, 0.34f, 0f, 0.17f, 0.12f, 0.17f, White, Look.Shiny);
                    break;
                case PowerUpType.BurrowBubble:  // round burrow door
                    P(spin, Shape.Cylinder, 0f, 0f, 0f, 0.7f, 0.06f, 0.7f, c, Look.Glow, 90f, 0f, 0f);
                    P(spin, Shape.Cylinder, 0f, 0f, -0.02f, 0.5f, 0.07f, 0.5f, new Color(0.45f, 0.3f, 0.18f), Look.Matte, 90f, 0f, 0f);
                    P(spin, Shape.Sphere, 0.12f, 0f, -0.07f, 0.08f, 0.08f, 0.08f, Gold, Look.Shiny);
                    break;
                case PowerUpType.LuckyClover:   // four-leaf clover
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * 90f + 45f;
                        var leaf = Shapes.Group(spin, "Leaf", Vector3.zero);
                        leaf.localEulerAngles = new Vector3(0f, 0f, a);
                        P(leaf, Shape.Sphere, 0f, 0.2f, 0f, 0.3f, 0.36f, 0.08f, c, Look.Glow);
                    }
                    P(spin, Shape.Cylinder, 0.05f, -0.3f, 0f, 0.05f, 0.18f, 0.05f, c * 0.7f, Look.Matte, 0f, 0f, 20f);
                    break;
                default:                        // spring-loaded paw
                    for (int i = 0; i < 3; i++) P(spin, Shape.Cylinder, 0f, -0.3f + i * 0.16f, 0f, 0.45f, 0.03f, 0.45f, new Color(0.8f, 0.82f, 0.86f), Look.Shiny);
                    P(spin, Shape.Sphere, 0f, 0.2f, 0f, 0.55f, 0.32f, 0.55f, c, Look.Glow);
                    P(spin, Shape.Sphere, -0.13f, 0.32f, 0.12f, 0.13f, 0.1f, 0.13f, new Color(1f, 0.7f, 0.78f));
                    P(spin, Shape.Sphere, 0.13f, 0.32f, 0.12f, 0.13f, 0.1f, 0.13f, new Color(1f, 0.7f, 0.78f));
                    P(spin, Shape.Sphere, 0f, 0.36f, -0.05f, 0.13f, 0.1f, 0.13f, new Color(1f, 0.7f, 0.78f));
                    break;
            }
            P(r, Shape.Sphere, 0f, 0f, 0f, 1.25f, 1.25f, 1.25f, new Color(c.r, c.g, c.b, 0.22f), Look.Glass);
            it.spinner = spin;
        }

        // ================================================================== track and scenery
        public static void Ground(Transform r, Theme t, TrackItem it)
        {
            it.type = ItemType.Ground;
            it.length = GroundLength;
            MaterialBank.Flat = true;
            float half = GroundLength * 0.5f;
            P(r, Shape.Cube, 0f, -0.5f, half, 90f, 1f, GroundLength, t.ground, Look.Matte, 0f, 0f, 0f, false);
            P(r, Shape.Cube, 0f, -0.08f, half, TrackHalfWidth * 2f, 0.2f, GroundLength, t.track, Look.Matte, 0f, 0f, 0f, false);
            P(r, Shape.Cube, -TrackHalfWidth - 0.15f, 0.06f, half, 0.3f, 0.25f, GroundLength, t.curb, Look.Matte, 0f, 0f, 0f, false);
            P(r, Shape.Cube, TrackHalfWidth + 0.15f, 0.06f, half, 0.3f, 0.25f, GroundLength, t.curb, Look.Matte, 0f, 0f, 0f, false);
            Look lineLook = t.glowLines ? Look.Glow : Look.Matte;
            P(r, Shape.Cube, -BunnyRunner.LaneWidth * 0.5f, 0.025f, half, 0.08f, 0.02f, GroundLength, t.laneLine, lineLook, 0f, 0f, 0f, false);
            P(r, Shape.Cube, BunnyRunner.LaneWidth * 0.5f, 0.025f, half, 0.08f, 0.02f, GroundLength, t.laneLine, lineLook, 0f, 0f, 0f, false);
            for (int i = 0; i < 4; i++)
                P(r, Shape.Cube, 0f, 0.022f, 2.5f + i * 5f, TrackHalfWidth * 2f - 0.1f, 0.02f, 1.2f, t.trackStripe, Look.Matte, 0f, 0f, 0f, false);
            // darker grass patches for a sense of speed
            P(r, Shape.Cube, -9f, 0.005f, 5f, 6f, 0.02f, 4f, t.groundDark, Look.Matte, 0f, 0f, 0f, false);
            P(r, Shape.Cube, 10f, 0.005f, 14f, 7f, 0.02f, 5f, t.groundDark, Look.Matte, 0f, 0f, 0f, false);
            MaterialBank.Flat = false;
        }

        /// <summary>Roadside scenery. Variants 0..DecorVariants-1 are near props; the far variant is a hill or mountain.</summary>
        public static void Decor(Transform r, Theme t, int variant, bool far, System.Random rng, TrackItem it)
        {
            it.type = ItemType.Decor;
            if (far)
            {
                MaterialBank.Flat = true;
                Far(r, t, rng);
                MaterialBank.Flat = false;
                return;
            }
            Color f(int i) { return t.foliage[i % t.foliage.Length]; }
            switch (t.scenery)
            {
                case Scenery.Meadow:
                    switch (variant)
                    {
                        case 0: case 1: // round tree
                            P(r, Shape.Cylinder, 0f, 1.0f, 0f, 0.45f, 1.0f, 0.45f, t.trunk);
                            P(r, Shape.Gem, 0f, 2.9f, 0f, 2.8f, 2.5f, 2.8f, f(variant));
                            P(r, Shape.Gem, 0.6f, 3.7f, 0.3f, 1.6f, 1.4f, 1.6f, f(variant + 2));
                            break;
                        case 2: // bush with berries
                            P(r, Shape.Gem, 0f, 0.45f, 0f, 1.6f, 1.1f, 1.5f, f(1));
                            P(r, Shape.Sphere, 0.4f, 0.8f, -0.5f, 0.16f, 0.16f, 0.16f, t.accent);
                            P(r, Shape.Sphere, -0.3f, 0.9f, -0.55f, 0.16f, 0.16f, 0.16f, t.accent);
                            break;
                        case 3: // flowers
                            for (int i = 0; i < 5; i++)
                            {
                                float x = (i - 2) * 0.35f, z = (i % 2) * 0.4f;
                                P(r, Shape.Cylinder, x, 0.25f, z, 0.05f, 0.25f, 0.05f, f(0), Look.Matte, 0f, 0f, 0f, false);
                                P(r, Shape.Sphere, x, 0.54f, z, 0.22f, 0.12f, 0.22f, i % 2 == 0 ? t.accent : t.accent2, Look.Matte, 0f, 0f, 0f, false);
                            }
                            break;
                        case 4: // windmill
                            P(r, Shape.Cone, 0f, 0f, 0f, 2.4f, 7f, 2.4f, White);
                            P(r, Shape.Cone, 0f, 6.3f, 0f, 1.4f, 1.6f, 1.4f, new Color(0.85f, 0.3f, 0.27f));
                            var hub = Shapes.Group(r, "Blades", new Vector3(0f, 5.8f, -0.95f));
                            P(hub, Shape.Cube, 0f, 0f, 0f, 0.4f, 6f, 0.08f, t.propDark);
                            P(hub, Shape.Cube, 0f, 0f, 0f, 6f, 0.4f, 0.08f, t.propDark);
                            it.spinner = hub;
                            break;
                        default: // rock
                            P(r, Shape.Gem, 0f, 0.25f, 0f, 1.2f, 0.7f, 1.0f, t.rock);
                            break;
                    }
                    break;

                case Scenery.Autumn:
                    switch (variant)
                    {
                        case 0: case 1: case 2: // maple tree
                            P(r, Shape.Cylinder, 0f, 1.3f, 0f, 0.5f, 1.3f, 0.5f, t.trunk);
                            P(r, Shape.Gem, 0f, 3.3f, 0f, 3.0f, 2.4f, 3.0f, f(variant));
                            P(r, Shape.Gem, -0.8f, 2.7f, 0.4f, 1.8f, 1.5f, 1.8f, f(variant + 1));
                            P(r, Shape.Gem, 0.7f, 4.2f, -0.2f, 1.6f, 1.3f, 1.6f, f(variant + 2));
                            break;
                        case 3: // mushrooms
                            P(r, Shape.Cylinder, 0f, 0.3f, 0f, 0.25f, 0.3f, 0.25f, t.accent2);
                            P(r, Shape.Sphere, 0f, 0.62f, 0f, 0.9f, 0.45f, 0.9f, t.accent);
                            P(r, Shape.Sphere, 0.2f, 0.78f, -0.2f, 0.12f, 0.06f, 0.12f, White);
                            P(r, Shape.Cylinder, 0.6f, 0.18f, 0.3f, 0.15f, 0.18f, 0.15f, t.accent2);
                            P(r, Shape.Sphere, 0.6f, 0.38f, 0.3f, 0.5f, 0.26f, 0.5f, t.accent);
                            break;
                        case 4: // pumpkins
                            P(r, Shape.Gem, 0f, 0.35f, 0f, 0.9f, 0.65f, 0.9f, new Color(1f, 0.55f, 0.1f));
                            P(r, Shape.Cylinder, 0f, 0.72f, 0f, 0.08f, 0.08f, 0.08f, new Color(0.35f, 0.5f, 0.2f));
                            P(r, Shape.Gem, 0.9f, 0.25f, 0.4f, 0.6f, 0.45f, 0.6f, new Color(0.95f, 0.6f, 0.15f));
                            break;
                        default: // leaf pile
                            P(r, Shape.Gem, 0f, 0.1f, 0f, 1.8f, 0.5f, 1.4f, f(1));
                            P(r, Shape.Gem, 0.4f, 0.2f, 0.2f, 1.0f, 0.4f, 0.9f, f(2));
                            break;
                    }
                    break;

                case Scenery.Snow:
                    switch (variant)
                    {
                        case 0: case 1: case 2: // snowy pine
                            P(r, Shape.Cylinder, 0f, 0.5f, 0f, 0.35f, 0.5f, 0.35f, t.trunk);
                            P(r, Shape.Cone, 0f, 0.8f, 0f, 2.6f, 2.0f, 2.6f, f(variant));
                            P(r, Shape.Cone, 0f, 2.0f, 0f, 2.0f, 1.8f, 2.0f, f(variant));
                            P(r, Shape.Cone, 0f, 3.1f, 0f, 1.4f, 1.6f, 1.4f, f(variant));
                            P(r, Shape.Cone, 0f, 4.05f, 0f, 0.6f, 0.7f, 0.6f, White);
                            break;
                        case 3: // snow bunny statue
                            P(r, Shape.Sphere, 0f, 0.55f, 0f, 1.2f, 1.1f, 1.2f, White);
                            P(r, Shape.Sphere, 0f, 1.4f, 0.1f, 0.8f, 0.75f, 0.8f, White);
                            P(r, Shape.Capsule, -0.18f, 2.05f, 0f, 0.2f, 0.4f, 0.12f, White, Look.Matte, 0f, 0f, -10f);
                            P(r, Shape.Capsule, 0.18f, 2.05f, 0f, 0.2f, 0.4f, 0.12f, White, Look.Matte, 0f, 0f, 10f);
                            P(r, Shape.Cone, 0f, 1.35f, 0.45f, 0.1f, 0.3f, 0.1f, Orange, Look.Matte, 90f, 0f, 0f);
                            P(r, Shape.Sphere, -0.15f, 1.5f, 0.42f, 0.08f, 0.08f, 0.08f, Dark);
                            P(r, Shape.Sphere, 0.15f, 1.5f, 0.42f, 0.08f, 0.08f, 0.08f, Dark);
                            P(r, Shape.Cylinder, 0f, 1.05f, 0.05f, 0.85f, 0.08f, 0.85f, t.accent);
                            break;
                        case 4: // ice rocks
                            P(r, Shape.Gem, 0f, 0.4f, 0f, 1.4f, 1.2f, 1.2f, t.prop, Look.Shiny);
                            P(r, Shape.Gem, 0.8f, 0.25f, 0.3f, 0.8f, 0.7f, 0.8f, t.propDark, Look.Shiny);
                            break;
                        default: // snow mound
                            P(r, Shape.Gem, 0f, 0f, 0f, 2.4f, 1.0f, 2.0f, White);
                            break;
                    }
                    break;

                default: // caverns
                    switch (variant)
                    {
                        case 0: case 1: // glowing mushroom
                            P(r, Shape.Cylinder, 0f, 0.7f, 0f, 0.25f, 0.7f, 0.25f, t.trunk);
                            P(r, Shape.Sphere, 0f, 1.45f, 0f, 1.5f, 0.65f, 1.5f, f(variant), Look.Glow, 0f, 0f, 0f, false);
                            P(r, Shape.Cylinder, 0.7f, 0.35f, 0.4f, 0.15f, 0.35f, 0.15f, t.trunk);
                            P(r, Shape.Sphere, 0.7f, 0.75f, 0.4f, 0.7f, 0.32f, 0.7f, f(variant + 1), Look.Glow, 0f, 0f, 0f, false);
                            break;
                        case 2: case 3: // crystal cluster
                            for (int i = 0; i < 4; i++)
                                P(r, Shape.Cone, (i - 1.5f) * 0.35f, 0f, (i % 2) * 0.3f, 0.45f, 1.2f + (i % 3) * 0.5f, 0.45f, f(i + variant), Look.Glow, 0f, i * 40f, (i - 1.5f) * 14f, false);
                            break;
                        case 4: // rock pillar
                            P(r, Shape.Gem, 0f, 3f, 0f, 2.2f, 7f, 2.2f, t.rock);
                            break;
                        default: // cave wall boulder
                            P(r, Shape.Gem, 0f, 1.5f, 0f, 4.5f, 4.5f, 4f, t.propDark);
                            break;
                    }
                    break;
            }
        }

        static void Far(Transform r, Theme t, System.Random rng)
        {
            float s = 0.8f + (float)rng.NextDouble() * 0.6f;
            switch (t.scenery)
            {
                case Scenery.Meadow:
                    P(r, Shape.Gem, 0f, -4f * s, 0f, 34f * s, 18f * s, 30f * s, t.foliage[(int)(s * 10) % t.foliage.Length], Look.Matte, 0f, 0f, 0f, false);
                    break;
                case Scenery.Autumn:
                    P(r, Shape.Gem, 0f, -4f * s, 0f, 32f * s, 20f * s, 30f * s, Color.Lerp(t.foliage[0], t.ground, 0.4f), Look.Matte, 0f, 0f, 0f, false);
                    break;
                case Scenery.Snow:
                    P(r, Shape.Cone, 0f, -2f, 0f, 36f * s, 34f * s, 36f * s, new Color(0.55f, 0.65f, 0.8f), Look.Matte, 0f, 0f, 0f, false);
                    P(r, Shape.Cone, 0f, -2f + 34f * s * 0.62f, 0f, 36f * s * 0.38f, 34f * s * 0.38f, 36f * s * 0.38f, White, Look.Matte, 0f, 0f, 0f, false);
                    break;
                default:
                    P(r, Shape.Gem, 0f, 6f * s, 0f, 20f * s, 30f * s, 20f * s, t.rock * 0.8f, Look.Matte, 0f, 0f, 0f, false);
                    break;
            }
        }

        /// <summary>The arch the bunny runs through when a new section starts.</summary>
        public static void Gate(Transform r, Theme t, TrackItem it)
        {
            it.type = ItemType.Decor;
            Look look = t.scenery == Scenery.Cavern ? Look.Glow : Look.Matte;
            Color a = t.scenery == Scenery.Cavern ? t.prop : t.curb, b = t.accent;
            P(r, Shape.Cube, -4.3f, 2.7f, 0f, 0.6f, 5.4f, 0.6f, a);
            P(r, Shape.Cube, 4.3f, 2.7f, 0f, 0.6f, 5.4f, 0.6f, a);
            P(r, Shape.Cube, 0f, 5.6f, 0f, 9.4f, 0.7f, 0.7f, a);
            P(r, Shape.Cube, 0f, 4.75f, 0f, 4.4f, 0.9f, 0.2f, b, look);
            // bunny ears on top of the arch
            P(r, Shape.Capsule, -0.45f, 6.75f, 0f, 0.45f, 0.85f, 0.25f, a, Look.Matte, 0f, 0f, 12f);
            P(r, Shape.Capsule, 0.45f, 6.75f, 0f, 0.45f, 0.85f, 0.25f, a, Look.Matte, 0f, 0f, -12f);
            P(r, Shape.Capsule, -0.45f, 6.75f, -0.1f, 0.22f, 0.6f, 0.1f, b, look, 0f, 0f, 12f);
            P(r, Shape.Capsule, 0.45f, 6.75f, -0.1f, 0.22f, 0.6f, 0.1f, b, look, 0f, 0f, -12f);
        }
    }
}
