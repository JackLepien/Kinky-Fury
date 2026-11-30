using System;
using System.Collections.Generic;
using UnityEngine;

namespace KinkedFury.Whip
{
    /// <summary>
    /// How much damage each stretch of a whip deals, as a multiple of the base damage, by distance along the
    /// line from the hand: the first third deals reduced damage, the last stretch (the tip) deals extra, and
    /// everything between deals the base amount. Where zones overlap on a very short whip, the highest applies.
    /// A snapshot taken when the whip is drawn, so later tuning changes never alter a saved whip.
    /// </summary>
    public readonly struct WhipDamageProfile
    {
        public readonly float BaseDamage;
        public readonly float TipLength;       // world units at the end of the line, e.g. 0.5
        public readonly float TipMultiplier;
        public readonly float RootFraction;    // share of the line (from the hand) that counts as the root, e.g. 1/3
        public readonly float RootMultiplier;

        public WhipDamageProfile(float baseDamage, float tipLength, float tipMultiplier,
                                 float rootFraction, float rootMultiplier)
        {
            BaseDamage = baseDamage;
            TipLength = tipLength;
            TipMultiplier = tipMultiplier;
            RootFraction = rootFraction;
            RootMultiplier = rootMultiplier;
        }

        /// <summary>True if a point <paramref name="distance"/> along a line of <paramref name="totalLength"/> is in the tip.</summary>
        public bool IsTip(float distance, float totalLength)
        {
            // A tiny tolerance so the very last hit circle (exactly at the end) always counts as tip.
            return TipLength > 0f && distance >= TipStart(totalLength) - 1e-4f;
        }

        /// <summary>Distance from the hand at which the tip begins.</summary>
        public float TipStart(float totalLength) => totalLength - TipLength;

        /// <summary>True if the point is in the root: the first <see cref="RootFraction"/> of the line.</summary>
        public bool IsRoot(float distance, float totalLength)
        {
            return distance < totalLength * RootFraction - 1e-4f;
        }

        /// <summary>
        /// Where the zones change along a (possibly partly extended) line, as distances from the hand: the root
        /// ends at <paramref name="rootEnd"/> and the tip begins at <paramref name="tipStart"/>, both clamped to the
        /// visible part of the line and kept in order even if the zones overlap on a very short whip.
        /// Used to colour each zone.
        /// </summary>
        public void ZoneBoundaries(float totalLength, float visibleLength, out float rootEnd, out float tipStart)
        {
            visibleLength = Mathf.Max(visibleLength, 0f);
            rootEnd = Mathf.Clamp(totalLength * RootFraction, 0f, visibleLength);
            tipStart = Mathf.Clamp(TipStart(totalLength), rootEnd, visibleLength);
        }

        /// <summary>Damage multiplier at a point on the line. 1 outside both zones; the higher one inside both.</summary>
        public float MultiplierAt(float distance, float totalLength)
        {
            bool tip = IsTip(distance, totalLength);
            bool root = IsRoot(distance, totalLength);
            if (tip && root) return Mathf.Max(TipMultiplier, RootMultiplier);
            if (tip) return TipMultiplier;
            if (root) return RootMultiplier;
            return 1f;
        }

        public float DamageAt(float distance, float totalLength) => BaseDamage * MultiplierAt(distance, totalLength);
    }

    /// <summary>Gameplay numbers derived from a drawn shape.</summary>
    public readonly struct WhipStats
    {
        public readonly float Length;         // world units along the line
        public readonly float Width;          // bounding box
        public readonly float Height;         // bounding box
        public readonly float LengthFraction; // Length / maxLength, 0..1
        public readonly float Defense;        // 0..1, driven by height (not used in combat yet)
        public readonly float HitboxRadius;   // collider radius along the whip: the same for every whip
        public readonly WhipDamageProfile Zones;

        /// <summary>Base damage: what the middle of the whip deals. Zero for a degenerate (empty) whip.</summary>
        public float Damage => Zones.BaseDamage;

        public WhipStats(float length, float width, float height, float lengthFraction,
                         float defense, float hitboxRadius, WhipDamageProfile zones)
        {
            Length = length;
            Width = width;
            Height = height;
            LengthFraction = lengthFraction;
            Defense = defense;
            HitboxRadius = hitboxRadius;
            Zones = zones;
        }
    }

    /// <summary>
    /// Tuning for the shape-to-stats rules. Damage depends only on where along the whip a hit lands, and
    /// whip thickness is fixed, so the one cost of a long whip is aiming: the tip is a fixed length, so it is a
    /// smaller share of a longer whip, and it only deals damage once the whip is fully extended.
    /// </summary>
    [Serializable]
    public class WhipStatTuning
    {
        [Tooltip("Hard cap on drawn whip length, in world units.")]
        public float maxLength = 12f;

        [Tooltip("Shortest allowed whip as a fraction of Max Length (0.3 = 30%). Drawings shorter than this are rejected.")]
        [Range(0f, 1f)] public float minLengthFraction = 0.3f;

        /// <summary>Shortest allowed whip, in world units.</summary>
        public float MinLength => maxLength * minLengthFraction;

        [Tooltip("Shape height (world units) at which defense reaches its maximum of 1. Defense is not used in combat yet.")]
        public float heightForFullDefense = 6f;

        [Tooltip("Thickness of the whip: the radius of the hit circles along it. The same for every whip.")]
        [Min(0.01f)] public float hitboxRadius = 0.25f;

        [Tooltip("Damage dealt by the middle of the whip. The same for every whip, whatever its length.")]
        public float baseDamage = 10f;

        [Tooltip("Length of the tip zone at the end of the whip, in world units. The tip only deals damage once the whip is fully extended.")]
        [Min(0f)] public float tipLength = 0.5f;

        [Tooltip("Damage multiplier in the tip zone.")]
        public float tipMultiplier = 2f;

        [Tooltip("Share of the line, measured from the hand, that is the root zone (1/3 = the first third).")]
        [Range(0f, 1f)] public float rootFraction = 1f / 3f;

        [Tooltip("Damage multiplier in the root zone.")]
        public float rootMultiplier = 0.5f;

        /// <summary>The damage zones for a drawn whip, with the given base damage.</summary>
        public WhipDamageProfile CreateProfile(float damage)
        {
            return new WhipDamageProfile(damage, tipLength, tipMultiplier, rootFraction, rootMultiplier);
        }
    }

    /// <summary>Pure function from a processed polyline to stats, so every rule can be unit tested.</summary>
    public static class WhipStatCalculator
    {
        public static WhipStats Calculate(IReadOnlyList<Vector2> points, WhipStatTuning tuning)
        {
            if (points == null || points.Count < 2)
            {
                return new WhipStats(0f, 0f, 0f, 0f, 0f, tuning.hitboxRadius, tuning.CreateProfile(0f));
            }

            float length = 0f;
            Vector2 min = points[0];
            Vector2 max = points[0];
            for (int i = 1; i < points.Count; i++)
            {
                length += (points[i] - points[i - 1]).magnitude;
                min = Vector2.Min(min, points[i]);
                max = Vector2.Max(max, points[i]);
            }

            float width = max.x - min.x;
            float height = max.y - min.y;
            float lengthFraction = tuning.maxLength > 0f ? Mathf.Clamp01(length / tuning.maxLength) : 0f;

            // Taller shapes are more defensive.
            float defense = tuning.heightForFullDefense > 0f
                ? Mathf.Clamp01(height / tuning.heightForFullDefense)
                : 0f;

            // Thickness and base damage are fixed; only the zones along the line vary the damage.
            return new WhipStats(length, width, height, lengthFraction, defense,
                                 tuning.hitboxRadius, tuning.CreateProfile(tuning.baseDamage));
        }
    }
}
