using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using KinkedFury.Whip;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace KinkedFury.Tests
{
    /// <summary>
    /// Real swings against stand-in targets. A straight 6-unit whip from the hand at the origin: root 0-2,
    /// body 2-5.5, tip 5.5-6 (the last half unit). Checks the damage each zone deals, that the tip only hits once the whip is fully
    /// out, and that touching several zones in one swing adds up to just the highest damage.
    /// </summary>
    public class WhipDamageInPlayTests : InputTestFixture
    {
        private class Target : MonoBehaviour, IDamageable
        {
            public readonly List<float> Hits = new List<float>();
            public readonly List<float> Times = new List<float>();
            public float Total { get { float t = 0f; foreach (float h in Hits) t += h; return t; } }
            public bool TakeHit(float damage) { Hits.Add(damage); Times.Add(Time.time); return true; }
        }

        private Keyboard keyboard;
        private GameObject root;
        private WhipAttack attack;
        private WhipLoadoutHolder holder;
        private float swingStart;

        public override void Setup()
        {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();

            root = new GameObject("Test Root");
            holder = new GameObject("Holder").AddComponent<WhipLoadoutHolder>();
            holder.transform.SetParent(root.transform);

            var player = new GameObject("Player");
            player.transform.SetParent(root.transform);
            player.SetActive(false);
            Transform hand = new GameObject("Hand").transform;
            hand.SetParent(player.transform, false);
            attack = player.AddComponent<WhipAttack>();
            Field(attack, "loadoutSource").SetValue(attack, holder);
            Field(attack, "hand").SetValue(attack, hand);
            player.SetActive(true);

            var points = new List<Vector2> { Vector2.zero, new Vector2(6f, 0f) };
            holder.Loadout.SetShape(0, WhipShape.FromPoints(points, WhipStatCalculator.Calculate(points, new WhipStatTuning())));
        }

        public override void TearDown()
        {
            Object.DestroyImmediate(root);
            base.TearDown();
        }

        private static FieldInfo Field(object target, string name) =>
            target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);

        /// <summary>A thin target spanning x from <paramref name="fromX"/> to <paramref name="toX"/> along the whip.</summary>
        private Target MakeTarget(float fromX, float toX)
        {
            var go = new GameObject("Target");
            go.transform.SetParent(root.transform);
            go.transform.position = new Vector3((fromX + toX) * 0.5f, 0f, 0f);
            go.transform.localScale = new Vector3(toX - fromX, 0.4f, 1f);
            go.AddComponent<BoxCollider2D>();
            return go.AddComponent<Target>();
        }

        private IEnumerator SwingToTheEnd()
        {
            yield return null; // colliders and Start settle
            Press(keyboard.jKey);
            swingStart = Time.time;
            yield return null;
            Release(keyboard.jKey);

            float timeout = Time.time + 3f;
            while (attack.IsSwinging && Time.time < timeout) yield return null;
            Assert.IsFalse(attack.IsSwinging, "the swing never finished");
        }

        [UnityTest]
        public IEnumerator RootZone_DealsHalfDamage()
        {
            Target target = MakeTarget(0.6f, 1.2f);
            yield return SwingToTheEnd();
            Assert.AreEqual(5f, target.Total, 1e-3f);
        }

        [UnityTest]
        public IEnumerator BodyZone_DealsFullDamage()
        {
            Target target = MakeTarget(3f, 3.6f);
            yield return SwingToTheEnd();
            Assert.AreEqual(10f, target.Total, 1e-3f);
        }

        [UnityTest]
        public IEnumerator TipZone_DealsDoubleDamage_OnlyOnceTheWhipIsFullyExtended()
        {
            // Only the tip's hit circles can reach this far: the last body circle can be centred at most at 5.5,
            // so it reaches 5.75, while the tip circle centred on the end (6.0) reaches back to 5.75 and beyond.
            Target target = MakeTarget(5.8f, 6.2f);
            yield return SwingToTheEnd();

            Assert.AreEqual(20f, target.Total, 1e-3f);
            Assert.AreEqual(1, target.Hits.Count);
            // The 6-unit sweep takes 6 / 50 = 0.12 s; the tip must not have hit before that.
            Assert.GreaterOrEqual(target.Times[0] - swingStart, 0.1f, "the tip hit while the whip was still extending");
        }

        [UnityTest]
        public IEnumerator TargetSpanningRootAndBody_TakesOnlyTheBodyDamageInTotal()
        {
            Target target = MakeTarget(0.6f, 4f); // root and body
            yield return SwingToTheEnd();
            Assert.AreEqual(10f, target.Total, 1e-3f, "the second contact should add only the difference");
        }

        [UnityTest]
        public IEnumerator TargetSpanningEveryZone_TakesTheTipDamageInTotal()
        {
            Target target = MakeTarget(0.6f, 5.9f);
            yield return SwingToTheEnd();
            Assert.AreEqual(20f, target.Total, 1e-3f);
        }

        private LineRenderer ZoneLine(string zoneName)
        {
            foreach (LineRenderer lineRenderer in attack.GetComponentsInChildren<LineRenderer>())
            {
                if (lineRenderer.name == zoneName) return lineRenderer;
            }
            Assert.Fail("No zone line named " + zoneName);
            return null;
        }

        /// <summary>Line colours are stored at limited precision, so compare with a small tolerance.</summary>
        private static bool SameColour(Color a, Color b)
        {
            const float tolerance = 0.01f;
            return Mathf.Abs(a.r - b.r) < tolerance && Mathf.Abs(a.g - b.g) < tolerance &&
                   Mathf.Abs(a.b - b.b) < tolerance && Mathf.Abs(a.a - b.a) < tolerance;
        }

        private static float DrawnLength(LineRenderer lineRenderer)
        {
            float total = 0f;
            for (int i = 1; i < lineRenderer.positionCount; i++)
            {
                total += (lineRenderer.GetPosition(i) - lineRenderer.GetPosition(i - 1)).magnitude;
            }
            return total;
        }

        [UnityTest]
        public IEnumerator FullyExtendedWhip_IsDrawnAsRootBodyTip_InTheirOwnColours_SplitWhereTheZonesChange()
        {
            var rootColor = (Color)Field(attack, "rootColor").GetValue(attack);
            var bodyColor = (Color)Field(attack, "bodyColor").GetValue(attack);
            var tipColor = (Color)Field(attack, "tipColor").GetValue(attack);

            yield return null;
            Press(keyboard.jKey);
            yield return null;
            Release(keyboard.jKey);
            LineRenderer rootLine = ZoneLine("Root");
            LineRenderer bodyLine = ZoneLine("Body");
            LineRenderer tipLine = ZoneLine("Tip");

            // Watch every frame of the swing for one where the whole 6-unit whip is out and all zones are active.
            bool sawFullWhip = false;
            float timeout = Time.time + 3f;
            while (attack.IsSwinging && Time.time < timeout)
            {
                if (DrawnLength(rootLine) + DrawnLength(bodyLine) + DrawnLength(tipLine) > 5.99f && SameColour(tipLine.startColor, tipColor))
                {
                    sawFullWhip = true;
                    Assert.AreEqual(2f, DrawnLength(rootLine), 0.01f, "root is the first third of a 6-unit whip");
                    Assert.AreEqual(3.5f, DrawnLength(bodyLine), 0.01f);
                    Assert.AreEqual(0.5f, DrawnLength(tipLine), 0.01f, "the tip is the last half unit");
                    Assert.IsTrue(SameColour(rootColor, rootLine.startColor), "root colour");
                    Assert.IsTrue(SameColour(bodyColor, bodyLine.startColor), "body colour");
                    Assert.AreEqual(rootLine.GetPosition(rootLine.positionCount - 1), bodyLine.GetPosition(0), "no gap between root and body");
                    Assert.AreEqual(bodyLine.GetPosition(bodyLine.positionCount - 1), tipLine.GetPosition(0), "no gap between body and tip");
                }
                yield return null;
            }
            Assert.IsTrue(sawFullWhip, "never saw the whole whip drawn with an active tip");
        }

        [UnityTest]
        public IEnumerator WhileExtending_TheTipIsFaded_BecauseItDoesNoDamageYet()
        {
            var tipColor = (Color)Field(attack, "tipColor").GetValue(attack);
            Field(attack, "sweepSpeed").SetValue(attack, 6f); // a slow, 1-second sweep so extension spans many frames

            yield return null;
            Press(keyboard.jKey);
            swingStart = Time.time;
            yield return null;
            Release(keyboard.jKey);
            LineRenderer tipLine = ZoneLine("Tip");

            bool sawFadedTip = false;
            float timeout = Time.time + 1.1f;
            while (attack.IsSwinging && Time.time < timeout)
            {
                // Late in the sweep the tip is visible, but must not be at full tip colour yet.
                if (tipLine.positionCount > 1 && !SameColour(tipLine.startColor, tipColor)) sawFadedTip = true;
                Assert.IsFalse(tipLine.positionCount > 1 && SameColour(tipLine.startColor, tipColor) && Time.time - swingStart < 0.95f,
                               "tip coloured as active before the whip was fully out");
                yield return null;
            }
            Assert.IsTrue(sawFadedTip, "never saw the tip visible but faded during the sweep");
        }

        [UnityTest]
        public IEnumerator TargetBeyondTheTip_IsNotHit()
        {
            Target target = MakeTarget(6.6f, 7f);
            yield return SwingToTheEnd();
            Assert.AreEqual(0, target.Hits.Count);
        }
    }
}
