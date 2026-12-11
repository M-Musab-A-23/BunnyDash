using UnityEngine;

namespace BunnyDash
{
    public enum ItemType { Ground, Decor, Obstacle, Carrot, PowerUp }
    public enum ObstacleKind { Low, High, Cart, Block }

    /// <summary>Anything placed on or beside the track. The spawner pools these by <see cref="poolKey"/>.</summary>
    [DisallowMultipleComponent]
    public sealed class TrackItem : MonoBehaviour
    {
        public ItemType type;
        public ObstacleKind obstacle;
        public PowerUpType power;
        public string poolKey;
        public string label;                 // shown on the game-over screen ("a hay bale")

        // obstacle box: x/z half sizes around the transform, absolute y range
        public float halfX, halfZ, yMin, yMax;
        public float length;                 // for ground strips (despawn when fully behind)

        public bool golden;                  // golden carrots are worth more
        public float cartSpeed;              // carts roll towards the bunny once it gets close
        public bool rolling, magnetized, flung;
        public Vector3 flingVelocity, flingSpin;
        public float baseY, phase;
        public Transform spinner;            // part that spins or bobs (carrots, power-ups, windmills)
        public Transform[] wheels;
    }
}
