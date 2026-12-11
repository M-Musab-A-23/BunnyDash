using UnityEngine;

namespace BunnyDash
{
    /// <summary>
    /// Movement for the bunny: three lanes, jump (or super hop with Bounce Paws), slide and fast-fall.
    /// Forward motion is driven by the game; this class owns the sideways and vertical motion.
    /// </summary>
    public sealed class BunnyRunner
    {
        public const float LaneWidth = 2.2f, LaneSpeed = 15f;
        public const float JumpVelocity = 9.8f, SuperVelocity = 13.8f, Gravity = 31f, FastFall = 26f, SlideTime = 0.78f;
        public const float StandHeight = 1.35f, SlideHeight = 0.62f, HalfWidth = 0.32f, HalfDepth = 0.3f;

        public readonly Transform root;
        public readonly BunnyModel model;

        public int Lane { get; private set; } = 1;
        public float X, Y, Z, VY;
        public bool Grounded { get; private set; } = true;
        public bool Sliding { get { return slide > 0f; } }
        public float Height { get { return Sliding ? SlideHeight : StandHeight; } }
        public bool ChangingLane { get { return Mathf.Abs(X - LaneX(Lane)) > 0.05f; } }
        public float Lateral { get; private set; }
        public Vector3 Position { get { return new Vector3(X, Y, Z); } }

        int prevLane = 1;
        float slide;
        bool slideOnLand;
        // crash tumble
        float crashVz;

        public static float LaneX(int lane) { return (lane - 1) * LaneWidth; }

        public BunnyRunner()
        {
            root = new GameObject("Bunny").transform;
            model = new BunnyModel(root);
        }

        public void ResetAt(float z)
        {
            Lane = prevLane = 1;
            X = 0f; Y = 0f; VY = 0f; Z = z; Lateral = 0f;
            Grounded = true; slide = 0f; slideOnLand = false;
            model.ResetPose();
            root.position = Position;
        }

        public bool MoveLane(int dir)
        {
            int target = Mathf.Clamp(Lane + dir, 0, 2);
            if (target == Lane) return false;
            prevLane = Lane;
            Lane = target;
            return true;
        }

        /// <summary>Side bump: go back to the lane we came from.</summary>
        public void BounceBack()
        {
            int back = prevLane;
            prevLane = Lane;
            Lane = back;
            model.Wobble();
        }

        public bool Jump(bool super)
        {
            if (!Grounded) return false;
            VY = super ? SuperVelocity : JumpVelocity;
            Grounded = false;
            slide = 0f;
            model.OnJump(super);
            return true;
        }

        public bool Slide()
        {
            if (Grounded)
            {
                if (slide > SlideTime * 0.6f) return false;
                slide = SlideTime;
                return true;
            }
            // in the air: dive down and slide on landing
            VY = Mathf.Min(VY, -FastFall);
            slideOnLand = true;
            return true;
        }

        /// <summary>Advances lane and vertical motion. Returns true on the frame the bunny lands.</summary>
        public bool Tick(float dt)
        {
            float oldX = X;
            X = Mathf.MoveTowards(X, LaneX(Lane), LaneSpeed * dt);
            Lateral = dt > 0f ? (X - oldX) / dt : 0f;
            bool landed = false;
            if (!Grounded)
            {
                VY -= Gravity * (VY < 0f ? 1.15f : 1f) * dt;
                Y += VY * dt;
                if (Y <= 0f)
                {
                    Y = 0f; VY = 0f; Grounded = true; landed = true;
                    model.OnLand();
                    if (slideOnLand) { slide = SlideTime; slideOnLand = false; }
                }
            }
            if (slide > 0f) slide -= dt;
            return landed;
        }

        public void BeginCrash()
        {
            VY = 6.5f;
            Grounded = false;
            slide = 0f;
            crashVz = -4f;
        }

        public void TickCrash(float dt)
        {
            Z += crashVz * dt;
            crashVz = Mathf.MoveTowards(crashVz, 0f, dt * 4f);
            if (Y > 0f || VY > 0f)
            {
                VY -= Gravity * dt;
                Y = Mathf.Max(0f, Y + VY * dt);
                if (Y <= 0f) VY = 0f;
            }
            model.Tumble(dt);
            Sync();
        }

        public void Sync() { root.position = Position; }
    }
}
