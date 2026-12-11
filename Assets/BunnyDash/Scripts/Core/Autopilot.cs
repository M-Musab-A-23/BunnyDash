using System.Collections.Generic;
using UnityEngine;

namespace BunnyDash
{
    /// <summary>
    /// Demo mode (F2): the bunny plays by itself. It looks ahead in each lane, moves towards the lane that stays
    /// clear the longest, and jumps or slides past low and high obstacles in its own lane.
    /// </summary>
    public sealed class Autopilot
    {
        float cooldown;

        public enum Action { None, Left, Right, Jump, Slide }

        public Action Decide(BunnyRunner bunny, List<TrackItem> items, float speed, bool superHop, float dt)
        {
            cooldown -= dt;
            float look = speed * 1.6f + 10f;
            float[] clear = { look, look, look };
            float[] blockedBeside = { 0f, 0f, 0f };
            TrackItem nextInLane = null;
            float nextDist = float.MaxValue;
            int lane = bunny.Lane;

            foreach (var it in items)
            {
                if (it.type != ItemType.Obstacle || it.flung) continue;
                var p = it.transform.position;
                int l = Mathf.RoundToInt(p.x / BunnyRunner.LaneWidth) + 1;
                if (l < 0 || l > 2) continue;
                float front = p.z - it.halfZ - bunny.Z, back = p.z + it.halfZ - bunny.Z;
                if (back < -0.6f) continue;
                if (front < 1.2f) blockedBeside[l] = 1f;
                if (front > look) continue;

                bool passable = it.obstacle == ObstacleKind.Low || it.obstacle == ObstacleKind.High ||
                                (it.obstacle == ObstacleKind.Cart && superHop);
                float eff = it.rolling ? front * speed / (speed + it.cartSpeed) : front;
                if (!passable) clear[l] = Mathf.Min(clear[l], Mathf.Max(0f, eff));
                if (l == lane && front > -0.4f && front < nextDist) { nextDist = front; nextInLane = it; }
            }

            // lane choice
            if (cooldown <= 0f && !bunny.ChangingLane)
            {
                int best = lane;
                float bestScore = clear[lane] + 2f;
                for (int dir = -1; dir <= 1; dir += 2)
                {
                    int l = lane + dir;
                    if (l < 0 || l > 2 || blockedBeside[l] > 0f) continue;
                    // also look one lane further, through this one
                    float score = clear[l];
                    int l2 = l + dir;
                    if (l2 >= 0 && l2 <= 2 && blockedBeside[l2] <= 0f) score = Mathf.Max(score, Mathf.Min(clear[l2], clear[l] + 6f) - 2f);
                    if (score > bestScore) { bestScore = score; best = l; }
                }
                if (best != lane && clear[lane] < look * 0.95f)
                {
                    cooldown = 0.18f;
                    return best < lane ? Action.Left : Action.Right;
                }
            }

            if (nextInLane != null)
            {
                bool cart = nextInLane.obstacle == ObstacleKind.Cart;
                float closing = speed + (nextInLane.rolling ? nextInLane.cartSpeed : 0f);
                if ((nextInLane.obstacle == ObstacleKind.Low || (cart && superHop)) && bunny.Grounded && nextDist < closing * (cart ? 0.16f : 0.2f) + 0.6f)
                    return Action.Jump;
                if (nextInLane.obstacle == ObstacleKind.High && !bunny.Sliding && nextDist < speed * 0.22f + 0.8f)
                    return Action.Slide;
            }
            return Action.None;
        }
    }
}
