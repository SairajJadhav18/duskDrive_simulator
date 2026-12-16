using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Unity 6 renamed Rigidbody2D.velocity / drag / angularDrag to linearVelocity / linearDamping / angularDamping.
    /// These helpers keep the scripts compiling on both Unity 6 and 2022 LTS.
    /// </summary>
    public static class Rb2DCompat
    {
        public static Vector2 GetVelocity(this Rigidbody2D rb)
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }

        public static void SetVelocity(this Rigidbody2D rb, Vector2 v)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = v;
#else
            rb.velocity = v;
#endif
        }

        public static void SetDamping(this Rigidbody2D rb, float d)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearDamping = d;
#else
            rb.drag = d;
#endif
        }

        public static void SetAngularDamping(this Rigidbody2D rb, float d)
        {
#if UNITY_6000_0_OR_NEWER
            rb.angularDamping = d;
#else
            rb.angularDrag = d;
#endif
        }
    }
}
