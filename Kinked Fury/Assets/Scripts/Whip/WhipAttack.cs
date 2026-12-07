using System.Collections.Generic;
using KinkedFury.Controller;
using KinkedFury.Enemies;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace KinkedFury.Whip
{
    /// <summary>
    /// Plays the most recently drawn whip shape out from the player's hand: the whip sweeps out to its tip,
    /// holds briefly, then retracts (each motion shaped by an Inspector curve). Hits are found by testing a chain of overlapping circles along the visible
    /// part of the whip each frame, so spirals and tight bends register as reliably as straight lines.
    /// Controls: with a Loadout Source, J/K/L each swing their own slot (the press selects the slot and swings it).
    /// Without one (the prototype whip scene), F or right mouse swings the tester's drawing. Facing comes from a
    /// PlayerMover or PlayerController on the same object if there is one (so the whip faces the way the sprite
    /// does); otherwise A/D (or arrow keys) just set facing.
    /// </summary>
    public class WhipAttack : MonoBehaviour, ISwingPose
    {
        [Header("References")]
        [Tooltip("Prototype source: swings the tester's latest drawing. Ignored when a Loadout Source is set.")]
        [SerializeField] private WhipDrawingTester shapeSource;
        [Tooltip("Swings the loadout slots: J/K/L each swing their own slot. Takes priority over Shape Source.")]
        [SerializeField] private WhipLoadoutHolder loadoutSource;
        [Tooltip("The whip's first point is anchored here.")]
        [SerializeField] private Transform hand;
        [SerializeField] private LayerMask targetLayers = ~0;

        [Header("Audio")]
        [SerializeField] private AudioSource swingAudio;
        [SerializeField] private AudioClip rootHitClip;
        [SerializeField] private AudioClip tipHitClip;
        [SerializeField] private AudioClip reflectClip;
        [FormerlySerializedAs("missClip")]
        [SerializeField] private AudioClip standardClip;

        [Header("Feel")]
        [Tooltip("How fast the tip travels while extending, in world units per second.")]
        [SerializeField] private float sweepSpeed = 50f;
        [Tooltip("Shortest allowed sweep duration, so very short whips don't look instant.")]
        [SerializeField] private float minSweepTime = 0.05f;
        [Tooltip("How long the fully extended whip stays out (and keeps hitting) before disappearing.")]
        [SerializeField] private float holdTime = 0.12f;
        [Tooltip("Easing of the sweep. X = progress through the sweep time (0-1), Y = how much of the whip is out (0-1). " +
                 "Linear keeps the tip at constant speed; a curve that rises steeply then flattens gives a fast snap with a soft finish. " +
                 "Sweep time still comes from Sweep Speed, so the curve only reshapes the motion.")]
        [SerializeField] private AnimationCurve extendCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        [Tooltip("How long the whip takes to pull back to the hand after the hold. 0 = it vanishes instantly.")]
        [SerializeField] private float retractTime = 0.1f;
        [Tooltip("Easing of the retraction. X = progress through the retract time (0-1), Y = how much of the whip is still out (1 down to 0).")]
        [SerializeField] private AnimationCurve retractCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
        [Tooltip("If off, the whip is harmless while pulling back (the visible line still moves).")]
        [SerializeField] private bool hitWhileRetracting = false;
        [SerializeField] private float lineWidth = 0.1f;

        [Header("Damage zone colours")]
        [Tooltip("First third of the whip: reduced damage.")]
        [SerializeField] private Color rootColor = new Color(0.55f, 0.4f, 1f, 1f);
        [Tooltip("Middle of the whip: base damage.")]
        [FormerlySerializedAs("lineColor")]
        [SerializeField] private Color bodyColor = new Color(0f, 0.9f, 1f, 1f);
        [Tooltip("Last stretch of the whip: extra damage.")]
        [SerializeField] private Color tipColor = new Color(1f, 0.45f, 0.1f, 1f);
        [Tooltip("How much a zone fades to grey while it cannot hurt anything (the tip while extending, everything while retracting). 0 = no fade.")]
        [Range(0f, 1f)]
        [SerializeField] private float inactiveFade = 0.65f;

        // Highest damage each target has taken this swing, so a higher-zone contact only adds the difference.
        private readonly Dictionary<IDamageable, float> damageDealt = new Dictionary<IDamageable, float>();
        private readonly Dictionary<IDamageable, (float Damage, AudioClip Clip)> bestThisFrame =
            new Dictionary<IDamageable, (float Damage, AudioClip Clip)>();
        private static readonly float[] StandardPitches = { 0.85f, 1f, 1.15f };
        private readonly AudioSource[] standardVoices = new AudioSource[StandardPitches.Length];
        private readonly Collider2D[] overlapBuffer = new Collider2D[16];
        private List<Vector2> worldCenters = new List<Vector2>();
        private WhipShape shape;
        // The visible whip is drawn as three solid-colour lines (root, body, tip) split at the exact zone
        // boundaries; one line with a colour gradient would blend the colours between vertices.
        private readonly LineRenderer[] zoneLines = new LineRenderer[3];
        private readonly List<Vector2> rootPoints = new List<Vector2>();
        private readonly List<Vector2> bodyPoints = new List<Vector2>();
        private readonly List<Vector2> tipPoints = new List<Vector2>();
        private PlayerMover mover;    // optional; supplies facing when present
        private PlayerController controller; // optional; supplies facing when present
        private bool swinging;
        private bool reflectedProjectile;
        private float elapsed;
        private float sweepTime;
        private int facing = 1;       // live facing, 1 = right, -1 = left
        private int swingFacing = 1;  // facing locked at the start of the swing
        private GUIStyle labelStyle;

        private void Start()
        {
            mover = GetComponent<PlayerMover>();
            controller = GetComponent<PlayerController>();
            var visual = new GameObject("Whip Visual");
            visual.transform.SetParent(transform, false);
            var sharedMaterial = new Material(Shader.Find("Sprites/Default"));
            string[] zoneNames = { "Root", "Body", "Tip" };
            for (int i = 0; i < zoneLines.Length; i++)
            {
                var zoneObject = new GameObject(zoneNames[i]);
                zoneObject.transform.SetParent(visual.transform, false);
                LineRenderer zoneLine = zoneObject.AddComponent<LineRenderer>();
                zoneLine.useWorldSpace = true;
                zoneLine.material = sharedMaterial;
                zoneLine.startWidth = lineWidth;
                zoneLine.endWidth = lineWidth;
                zoneLine.numCapVertices = 0; // flat ends so neighbouring zones meet cleanly without overlapping
                zoneLine.numCornerVertices = 4;
                zoneLine.sortingOrder = 5;
                zoneLine.positionCount = 0;
                zoneLines[i] = zoneLine;
            }

            if (hand == null) Debug.LogError("WhipAttack needs a hand Transform.", this);
            if (shapeSource == null && loadoutSource == null) Debug.LogError("WhipAttack needs a Loadout Source or a WhipDrawingTester to take shapes from.", this);
        }

        /// <summary>True from the moment a swing starts until the whip has fully retracted.</summary>
        public bool IsSwinging => swinging;

        /// <summary>The swing's current phase (None between swings); the player's animation follows it.</summary>
        public SwingPhase Phase { get; private set; }

        /// <summary>Progress through the current phase by time, 0 to 1 (not eased).</summary>
        public float PhaseProgress { get; private set; }

        private void Update()
        {
            ReadInput();
            if (swinging) AdvanceSwing(Time.deltaTime);
        }

        private void ReadInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (mover != null)
            {
                facing = mover.Facing; // the mover owns facing when present
            }
            else if (controller != null)
            {
                facing = controller.Facing; // so the whip and the sprite always face the same way
            }
            else if (keyboard != null)
            {
                if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame) facing = -1;
                if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame) facing = 1;
            }

            if (swinging) return; // one swing at a time; presses during a swing are ignored

            if (loadoutSource != null)
            {
                if (keyboard == null) return;
                for (int slot = 0; slot < WhipLoadout.SlotCount; slot++)
                {
                    if (!keyboard[WhipLoadoutHolder.SlotKey(slot)].wasPressedThisFrame) continue;
                    // Select first so the HUD and the drawing menu follow the slot that was last used.
                    loadoutSource.Loadout.Select(slot);
                    StartSwing(); // does nothing if that slot is empty
                    return;
                }
                return;
            }

            // Prototype whip scene: swing the tester's drawing.
            bool attackPressed = (keyboard != null && keyboard.fKey.wasPressedThisFrame)
                                 || (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame);
            if (attackPressed) StartSwing();
        }

        private void StartSwing()
        {
            if (hand == null) return;
            WhipShape current = null;
            bool found = loadoutSource != null
                ? loadoutSource.TryGetSelectedShape(out current)
                : shapeSource != null && shapeSource.TryGetShape(out current);
            if (!found) return; // nothing drawn or saved yet

            shape = current;
            swingFacing = facing;
            elapsed = 0f;
            sweepTime = Mathf.Max(shape.Stats.Length / Mathf.Max(sweepSpeed, 0.01f), minSweepTime);
            damageDealt.Clear();
            reflectedProjectile = false;
            swinging = true;
        }

        private void PlaySwingSound(AudioClip clip)
        {
            if (swingAudio == null || !swingAudio.isActiveAndEnabled || clip == null) return;
            if (clip != standardClip)
            {
                swingAudio.PlayOneShot(clip);
                return;
            }

            // Give each pitch its own voice so overlapping sounds keep their original pitch.
            int index = Random.Range(0, StandardPitches.Length);
            AudioSource voice = standardVoices[index];
            if (voice == null)
            {
                voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.pitch = StandardPitches[index];
                standardVoices[index] = voice;
            }

            voice.outputAudioMixerGroup = swingAudio.outputAudioMixerGroup;
            voice.spatialBlend = swingAudio.spatialBlend;
            voice.volume = swingAudio.volume;
            voice.mute = swingAudio.mute;
            voice.PlayOneShot(clip);
        }

        private void AdvanceSwing(float deltaTime)
        {
            elapsed += deltaTime;
            float retract = Mathf.Max(retractTime, 0f);
            if (elapsed >= sweepTime + holdTime + retract)
            {
                if (damageDealt.Count == 0 && !reflectedProjectile) PlaySwingSound(standardClip);
                EndSwing();
                return;
            }

            // Phases: extend (eased) -> hold at full length -> retract (eased). Curves are clamped so an
            // overshooting curve can't ask for more than the whole whip or less than none of it.
            float fraction;
            bool canHit = true;
            bool extending = elapsed < sweepTime;
            if (extending)
            {
                fraction = extendCurve.Evaluate(elapsed / sweepTime);
                Phase = SwingPhase.Extending;
                PhaseProgress = elapsed / sweepTime;
            }
            else if (elapsed < sweepTime + holdTime)
            {
                fraction = 1f;
                Phase = SwingPhase.Holding;
                PhaseProgress = (elapsed - sweepTime) / holdTime;
            }
            else
            {
                float retractProgress = (elapsed - sweepTime - holdTime) / retract;
                fraction = retractCurve.Evaluate(retractProgress);
                canHit = hitWhileRetracting;
                Phase = SwingPhase.Retracting;
                PhaseProgress = retractProgress;
            }
            fraction = Mathf.Clamp01(fraction);
            List<Vector2> visibleLocal = WhipSweep.VisiblePrefix(shape.LocalPoints, fraction);

            // Draw the visible line, re-anchored every frame so it follows the hand.
            // The hand's offset from the player is mirrored too, so a left-facing whip starts on the left side.
            Vector2 handOffset = hand.position - transform.position;
            if (swingFacing < 0) handOffset.x = -handOffset.x;
            Vector2 handPosition = (Vector2)transform.position + handOffset;
            DrawZones(visibleLocal, handPosition, canHit, extending);

            // Hit circles along the visible line.
            if (!canHit)
            {
                worldCenters.Clear();
                return;
            }
            float radius = shape.Stats.HitboxRadius;
            WhipDamageProfile zones = shape.Stats.Zones;
            float totalLength = shape.Stats.Length;
            List<Vector2> localCenters = WhipSweep.CircleChain(visibleLocal, radius, out List<float> distances);
            worldCenters = localCenters;
            bestThisFrame.Clear();
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = targetLayers, useTriggers = true };
            for (int c = 0; c < localCenters.Count; c++)
            {
                Vector2 center = WhipSweep.ToWorld(localCenters[c], handPosition, swingFacing);
                worldCenters[c] = center;

                // The tip deals no damage while the whip is still extending; it starts hitting once fully out.
                float distance = distances[c];
                bool isTip = zones.IsTip(distance, totalLength);
                if (extending && isTip) continue;

                bool isRoot = zones.IsRoot(distance, totalLength);
                bool usesTip = isTip && (!isRoot || zones.TipMultiplier >= zones.RootMultiplier);
                bool usesRoot = isRoot && !usesTip;
                AudioClip hitClip = usesTip ? tipHitClip : usesRoot ? rootHitClip : standardClip;
                float damage = zones.DamageAt(distance, totalLength);
                int count = Physics2D.OverlapCircle(center, radius, filter, overlapBuffer);
                for (int i = 0; i < count; i++)
                {
                    Collider2D overlap = overlapBuffer[i];
                    if (usesRoot && overlap.TryGetComponent(out WizardProjectile bolt) && bolt.TryReflect(zones.BaseDamage))
                    {
                        reflectedProjectile = true;
                        PlaySwingSound(reflectClip);
                    }

                    IDamageable target = overlap.GetComponentInParent<IDamageable>();
                    if (target == null) continue;
                    // A target touching several zones takes the highest damage.
                    if (!bestThisFrame.TryGetValue(target, out var best) || damage > best.Damage)
                        bestThisFrame[target] = (damage, hitClip);
                }
            }

            // Hit on first contact; if a higher zone reaches the same target later in the swing, add only the
            // difference, so the total for one swing equals the highest damage it touched.
            foreach (var contact in bestThisFrame)
            {
                damageDealt.TryGetValue(contact.Key, out float already);
                var (damage, clip) = contact.Value;
                if (damage <= already || !contact.Key.TakeHit(damage - already)) continue;
                damageDealt[contact.Key] = damage;
                PlaySwingSound(clip);
            }
        }

        /// <summary>
        /// Draws the visible whip with each damage zone in its own colour so it is clear where a hit lands.
        /// Zones that cannot hurt anything right now are faded: the tip while the whip is extending, and
        /// everything while retracting (unless hit-while-retracting is on).
        /// </summary>
        private void DrawZones(List<Vector2> visibleLocal, Vector2 handPosition, bool canHit, bool extending)
        {
            float visibleLength = WhipSweep.Length(visibleLocal);
            shape.Stats.Zones.ZoneBoundaries(shape.Stats.Length, visibleLength, out float rootEnd, out float tipStart);
            WhipSweep.SplitByDistance(visibleLocal, rootEnd, tipStart, rootPoints, bodyPoints, tipPoints);

            SetZoneLine(zoneLines[0], rootPoints, FadeIf(rootColor, !canHit), handPosition);
            SetZoneLine(zoneLines[1], bodyPoints, FadeIf(bodyColor, !canHit), handPosition);
            SetZoneLine(zoneLines[2], tipPoints, FadeIf(tipColor, !canHit || extending), handPosition);
        }

        private void SetZoneLine(LineRenderer zoneLine, List<Vector2> localPoints, Color color, Vector2 handPosition)
        {
            zoneLine.positionCount = localPoints.Count;
            zoneLine.startColor = color;
            zoneLine.endColor = color;
            for (int i = 0; i < localPoints.Count; i++)
            {
                zoneLine.SetPosition(i, WhipSweep.ToWorld(localPoints[i], handPosition, swingFacing));
            }
        }

        private Color FadeIf(Color color, bool fade)
        {
            return fade ? Color.Lerp(color, new Color(0.55f, 0.55f, 0.6f, 1f), inactiveFade) : color;
        }

        private void EndSwing()
        {
            swinging = false;
            Phase = SwingPhase.None;
            PhaseProgress = 0f;
            foreach (LineRenderer zoneLine in zoneLines) zoneLine.positionCount = 0;
            worldCenters.Clear();
        }

        private void OnGUI()
        {
            labelStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 14, normal = { textColor = new Color(0.8f, 0.8f, 0.8f) } };
            string facingText = facing > 0 ? "right" : "left";
            GUI.Label(new Rect(12, Screen.height - 32, 900, 26),
                $"Hold LMB: draw   |   F or RMB: swing   |   A/D: move (facing {facingText})", labelStyle);
        }

        private void OnDrawGizmos()
        {
            // Show the hit-circle chain while swinging.
            if (!swinging || shape == null) return;
            Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.6f);
            foreach (Vector2 center in worldCenters) Gizmos.DrawWireSphere(center, shape.Stats.HitboxRadius);
        }
    }
}
