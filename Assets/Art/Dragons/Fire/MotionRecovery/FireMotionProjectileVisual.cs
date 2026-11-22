using UnityEngine;

namespace DragonIslandReborn.Art.FireDragon
{
    /// <summary>Display a confirmed projectile position or impact from the caller's simulation.</summary>
    public static class FireMotionProjectileVisual
    {
        public static bool Present(SpriteRenderer renderer, Vector3 position, Vector2 forward, float visualAge, bool hit)
        {
            if (renderer == null) return false;
            var pose = FireMotionSheet.Sample(hit ? "fx_hit" : "fx_bolt", Mathf.Max(0f, visualAge));
            if (pose == null) return false;
            renderer.sprite = pose;
            var rotation = hit ? Quaternion.identity
                : Quaternion.Euler(0f, 0f, Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg - 180f);
            renderer.transform.SetPositionAndRotation(position, rotation);
            return true;
        }
    }
}
