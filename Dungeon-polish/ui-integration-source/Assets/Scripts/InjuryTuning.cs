using UnityEngine;

// Decision rule 2: every injury starting value from sections 26-32 as an Inspector asset,
// Assets/Resources/Injury/InjuryTuning.asset (select it and edit; changes apply in play at once). Code defaults below are
// the spec's starting values and are used when the asset is missing.
public enum HeartSource { Recorded, Synthesized }

[CreateAssetMenu(menuName="Dungeon/Injury Tuning",fileName="InjuryTuning")]
public sealed class InjuryTuning : ScriptableObject
{
    static InjuryTuning live;
    public static InjuryTuning Live
    {
        get
        {
            if(!live)
            {
                live=Resources.Load<InjuryTuning>("Injury/InjuryTuning");
                if(!live){live=CreateInstance<InjuryTuning>();live.hideFlags=HideFlags.DontSave;}
            }
            return live;
        }
        set=>live=value;
    }

    [Header("Section 27: injury bands")]
    [Tooltip("Upper edge of Wounded, Injured, Critical and Near death, as a share of maximum health. A band is entered at or below its edge.")]
    public float[] edges={.70f,.50f,.30f,.15f};
    [Tooltip("Movement factor per band: Healthy, Wounded, Injured, Critical, Near death.")]
    public float[] move={1f,1f,.95f,.85f,.75f};
    [Tooltip("How far above an edge health must rise to leave the worse band (hysteresis), share of maximum health.")]
    [Range(0,.15f)] public float hysteresis=.05f;
    [Tooltip("Use the curve below (movement factor by normalized health) instead of the stepped band factors.")]
    public bool useMoveCurve;
    [Tooltip("Movement factor by normalized health (0..1), used when 'Use Move Curve' is on.")]
    public AnimationCurve moveByHealth=new(new Keyframe(0,.75f),new Keyframe(.15f,.75f),new Keyframe(.3f,.85f),new Keyframe(.5f,.95f),new Keyframe(.7f,1),new Keyframe(1,1));
    [Tooltip("R27.7: degrees both shoulders are drawn up at full breathing weight (Wounded 0.5, Near death 1). Not with a two-handed grip.")]
    [Range(0,8)] public float shoulderTension=4f;
    [Tooltip("R27.16: how far a free hand comes in to protect the torso when hurt (0 off, 1 full at Near death; Injured about half). Out of any strike, guard, reaction, cast or interaction only.")]
    [Range(0,1)] public float torsoGuard=1f;
    [Tooltip("R27.16: where the protecting hand rests, from the chest bone in the body's frame (metres: outward to its own side, up, forward).")]
    public Vector3 torsoGuardAt=new(.11f,-.08f,.17f);
    [Tooltip("R27.21: how far a grimoire in hand is drawn toward the chest when hurt (share of the way to the held-close point, at Near death).")]
    [Range(0,1)] public float grimoireDraw=.7f;
    [Tooltip("R27.21: the held-close point for a grimoire, from the chest bone in the body's frame (metres: outward, up, forward).")]
    public Vector3 grimoireAt=new(.09f,-.08f,.24f);
    [Tooltip("R27.17: how far a dagger hand (both, when paired) is drawn in close when hurt (share of the way, at Near death).")]
    [Range(0,1)] public float daggerDraw=.6f;
    [Tooltip("R27.17: the close point for a dagger hand, from the chest bone (metres: outward, up, forward).")]
    public Vector3 daggerAt=new(.13f,-.12f,.21f);
    [Tooltip("R27.19: extra degrees a hurt body hunches to carry a greatsword or hammer (or any two-handed weapon at least heavyWeight) out of a strike or guard, at Near death.")]
    public float heavyEffort=5f;
    public float heavyWeight=8f;
    [Tooltip("R27.20: degrees a shield arm droops at rest when hurt (Near death; none while moving or guarding).")]
    public float shieldDroop=16f;
    [Tooltip("R27.22: most metres a staff's hand is lowered (its foot set toward the ground) while a limping step bears weight.")]
    public float staffSupport=.3f;
    [Tooltip("R27.22: most degrees the staff is swung steeper about its hand so its foot meets the ground for a limping step.")]
    public float staffSwing=55f;
    [Tooltip("R27.22: most metres the staff slides down through the hand (the hand moving up the shaft) for its foot to meet the ground.")]
    public float staffSlide=.25f;
    [Tooltip("R27.22: share of the staff support held steadily while limping (a walking stick); the rest comes and goes with each hurt step. Higher is calmer.")]
    [Range(0,1)] public float staffCarry=.75f;
    [Tooltip("Seconds-ish rate the body presentation (breathing, guard, limp, red edge) eases toward a band's targets.")]
    [Min(.1f)] public float presentationEase=2.5f;

    [Header("Section 30: load")]
    [Tooltip("Upper edge of each load band as a share of carry capacity: Light, Laden, Burdened, Heavy (above the last is Overloaded).")]
    public float[] loadEdges={.50f,.70f,.85f,1.00f};
    [Tooltip("Movement factor per load band: Light, Laden, Burdened, Heavy, Overloaded.")]
    public float[] loadMove={1f,.95f,.85f,.75f,.55f};
    [Tooltip("Lowest share of base speed that load x injury may leave for voluntary walking. Never lifts explicit slows, immobilization or death.")]
    [Range(0,1)] public float voluntaryFloor=.40f;

    [Header("Section 28: heartbeat")]
    [Tooltip("Health share at and below which the heartbeat is heard (silent above).")]
    public float heartStart=.40f;
    [Tooltip("Bracket edges below the start: above the first is bracket 0, and so on.")]
    public float[] heartEdges={.30f,.20f,.10f};
    [Tooltip("BPM per bracket (one lub-dub is one beat).")]
    public float[] heartBpm={80,95,115,130};
    [Tooltip("Which heartbeat takes play: the MOSS-SoundEffect recordings (Heartbeat_N, Heartbeat_Slow_N) or the synthesized originals (HeartSynth_N), kept as a fallback. Art/Sound/LICENSES.md has the provenance of both.")]
    public HeartSource heartSource=HeartSource.Recorded;
    [Tooltip("Brackets slower than this BPM use the longer Heartbeat_Slow takes (when present and shorter than the beat).")]
    public float slowBelowBpm=100;
    [Tooltip("Volume per bracket before the player's heartbeat volume setting.")]
    public float[] heartGain={.35f,.55f,.75f,.9f};
    [Tooltip("Seconds to fade in and to fade out.")]
    public float heartFadeIn=1.2f,heartFadeOut=2.5f;

    [Header("Sections 31-32: bleeding and evidence")]
    [Tooltip("Metres between drops (min, max) for severity 1, 2 and 3 (Bleeding stacks).")]
    public Vector2[] bloodSpacing={new(3,5),new(1.5f,3),new(.5f,1.5f)};
    [Tooltip("Spacing multiplier while sprinting (exertion).")]
    public float sprintSpacing=.75f;
    [Tooltip("Seconds standing still per pool, and pools at most at one spot.")]
    public float poolSeconds=2.5f;public int poolMax=3;
    [Tooltip("Visible blood mark lifetime, and the longer scent record lifetime (seconds).")]
    public float decalSeconds=120,scentSeconds=240;
    [Tooltip("A step longer than this in one frame is a teleport: no trail across it (metres).")]
    public float teleport=4;
    [Tooltip("Blood marks alive at once in the world (oldest reused).")]
    public int decalPool=96;
    [Tooltip("Share by which full worn armour (defense 0.8) shortens a player's bleeding.")]
    [Range(0,1)] public float armourBleed=.5f;
    [Tooltip("Seconds a bandage and a salve take to apply.")]
    public float bandageSeconds=1.6f,salveSeconds=2.0f;

    [Header("Section 32: surfaces")]
    [Tooltip("Blood falling into standing water leaves no mark (it disperses) but still a scent record: this share of the usual intensity...")]
    [Range(0,1)] public float waterScentShare=.5f;
    [Tooltip("...lasting this share of the usual scent lifetime.")]
    [Range(.05f,1)] public float waterScentLife=.5f;
    [Tooltip("A mark must lie flat on one surface: its edge points may sit at most this far (metres) off the surface's plane, or it is made smaller (stair treads, ledges).")]
    [Min(.005f)] public float markFitTolerance=.035f;
    [Tooltip("Smallest mark (metres). A spot where even this does not lie flat gets the scent record only.")]
    [Min(.02f)] public float markMinSize=.08f;

    [Header("Section 31: bleeding cue (separate from the injury edge)")]
    [Tooltip("Strength of the bleeding cue at one stack; each further stack adds bleedCuePerStack. Independent of health.")]
    [Range(0,1)] public float bleedCue=.45f,bleedCuePerStack=.1f;
    [Tooltip("Extra strength when a bleed tick lands, fading over bleedFlashSeconds.")]
    [Range(0,1)] public float bleedFlash=.4f;
    [Min(.05f)] public float bleedFlashSeconds=.5f;

    [Header("Section 26: hit reactions")]
    public HitTuning hits=new();
}
