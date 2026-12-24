using UnityEngine;

namespace EchoMaze.Gameplay
{
    /// <summary>
    /// The character: which of the eight poses to show, and the small motions that make it a living thing
    /// rather than a sticker. Deliberately not an Animator — the stills and the frame lists below are
    /// plain sprites, so the only motion available is the kind you compute, and a state machine would add
    /// the project's first .anim/.controller assets to get there.
    ///
    /// Everything it writes goes to the <c>Visuals</c> child transform, never to this GameObject. The
    /// root carries the Rigidbody2D and the collider, so a squash on the root would resize what collides
    /// with walls and fight the body's interpolation.
    ///
    /// The component is optional by design. <c>Player</c> never looks at it, the PlayMode rigs never
    /// create it, and a game with no visual on the player behaves exactly as it did before this file
    /// existed. When its setup is incomplete it disables itself without a word: the scene builder is the
    /// thing that promises the sprites exist, and it has already warned if they do not.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerVisual : MonoBehaviour
    {
        [Header("Poses (wired by the scene builder)")]
        [Tooltip("Facing the camera, i.e. walking down the screen.")]
        [SerializeField] Sprite frontSprite;
        [Tooltip("Facing away, walking up the screen. The pose a retreating player sees.")]
        [SerializeField] Sprite backSprite;
        [Tooltip("The canonical side view, drawn facing screen right. Facing left is the same texture " +
                 "flipped: the two profile files are bit-exact mirrors (measured 2026-10-29 on the 4096 " +
                 "delivery: 0 differing pixels), so a second sprite would be 2.7 MB of memory (1024 squared, " +
                 "DXT5, with mip levels) to redraw nothing. If the art team ever lights the two sides " +
                 "differently, this stops being free — see Docs/ISSUES.md #5.")]
        [SerializeField] Sprite sideSprite;

        [Tooltip("The side walk cycle, in order, drawn facing screen right. Optional: an empty or " +
                 "incomplete list leaves the still profile above in place, which is what every scene built " +
                 "before the cycle landed has. The frames play once per footstep, so the footstep landing " +
                 "is frame 0; facing left is the same list mirrored, for the same reason the stills are.")]
        [SerializeField] Sprite[] walkRightSprites = new Sprite[0];
        [Tooltip("The down-diagonal: Player_34_front, the front view turned three-quarters. It is drawn " +
                 "facing screen LEFT (its rim and eye mass sit 121 px left of its own centre, against +197 " +
                 "in the profile), so the down-left pose is this file as-is and the down-right pose is the " +
                 "mirror. Not a bit-exact flip either way: the 3/4 pair is ~25% asymmetric about its own " +
                 "mirror, so flipping moves the light. See Docs/ISSUES.md #2.")]
        [SerializeField] Sprite diagonalDownSprite;
        [Tooltip("The up-diagonal: Player_34_back, the back view turned three-quarters, authored facing " +
                 "screen left like its front counterpart. The up-left pose is this file as-is; the up-right " +
                 "pose is the mirror.")]
        [SerializeField] Sprite diagonalUpSprite;

        [Header("Up/down walk (optional, wired by the scene builder)")]
        [Tooltip("The six-frame front walk cycle in play order, spanning two footstep periods: frames 0-2 " +
                 "cover the first step (contact, pass, other foot swinging) and frames 3-5 the second " +
                 "(opposite contact, pass, other foot swinging). Frame 0 is a footstep landing. An empty or " +
                 "incomplete list leaves the still frontSprite in place, which is what a scene built " +
                 "before this art has.")]
        [SerializeField] Sprite[] frontWalkSprites = new Sprite[0];
        [Tooltip("The six-frame back walk cycle in the same two-step contact/pass/swing order as the front " +
                 "one.")]
        [SerializeField] Sprite[] backWalkSprites = new Sprite[0];
        [Tooltip("The six-frame down-diagonal (3/4 front) walk cycle, authored facing screen left like " +
                 "Player_34_front and spanning the same two-step stride.")]
        [SerializeField] Sprite[] diagonalDownWalkSprites = new Sprite[0];
        [Tooltip("The six-frame up-diagonal (3/4 back) walk cycle, authored facing screen left like " +
                 "Player_34_back and spanning the same two-step stride.")]
        [SerializeField] Sprite[] diagonalUpWalkSprites = new Sprite[0];

        [Header("Idle breath")]
        [Tooltip("Fractional vertical scale swing while standing still. 0.012 of an 89 pixel body is about " +
                 "one pixel: enough to be alive, not enough to draw the eye off the wave.")]
        [Range(0f, 0.05f)] [SerializeField] float breatheAmplitude = 0.012f;
        [Range(0.1f, 2f)] [SerializeField] float breatheHz = 0.4f;

        [Header("Step")]
        [Tooltip("Hop height at the top of a stride, world units. 0.03 is 2.7 pixels: felt, not seen.")]
        [Range(0f, 0.1f)] [SerializeField] float bobHeight = 0.03f;
        [Tooltip("How far the body dips on the frame a footstep lands, as a fraction of its height.")]
        [Range(0f, 0.1f)] [SerializeField] float landSquash = 0.02f;

        [Header("Lean")]
        [Tooltip("Degrees the body tips into the direction it is moving, at full walk speed.")]
        [Range(0f, 10f)] [SerializeField] float leanDegrees = 3f;
        [Tooltip("The walkSpeed this lean was tuned against; it saturates here so a future speed change " +
                 "cannot make the character tip further. Re-tune if TUNING.md's walkSpeed moves.")]
        [Min(0.1f)] [SerializeField] float leanReferenceSpeed = 2.5f;

        [Tooltip("Seconds of holding Shift for all motion to flatten to nothing. Fast enough that the " +
                 "animation itself visibly goes quiet the moment you decide to be silent, slow enough " +
                 "that it does not snap.")]
        [Range(0.05f, 1f)] [SerializeField] float calmSeconds = 0.2f;

        [Header("Pose stability")]
        [Tooltip("Degrees past a sector boundary the heading has to clear before a neighbour is allowed. " +
                 "A cursor 10 px off the body turns one pixel of shake into ~5.7 degrees of aim, and a " +
                 "heading that grazes an edge on its way out and back is an eighth-turn of the character per " +
                 "wobble, so without a band the pose flips as often as those numbers move. 5 degrees on a " +
                 "22.5-degree sector leaves 17.5 degrees of responsive angle either side of a switch. It is " +
                 "half the old 10 because the fan has twice the boundaries to be sticky at " +
                 "(Docs/ISSUES.md #2), which keeps the total dead angle the same; the scene builder " +
                 "re-asserts it, because a scene generated for four poses still has 10 serialised in it.")]
        [Range(0f, 20f)] [SerializeField] float boundaryDegrees = 5f;
        [Tooltip("Shortest interval between two pose changes. This is the gate that kills the class " +
                 "wholesale, including the handover when a key is released, where the velocity crosses the " +
                 "movement deadzone constantly and hysteresis cannot see it because the direction is what " +
                 "changed, not its sector. Costs 100 ms of response, which is less than one stride.")]
        [Range(0f, 0.5f)] [SerializeField] float dwellSeconds = 0.1f;
        [Tooltip("Pointer-to-body separation below which the aim is noise: the angle exists but nothing " +
                 "about it is stable, so the current pose is held instead of resolved. 0.27 m is ~24 px at " +
                 "the 1080p target, about a quarter of the character's own width, and parking the cursor on " +
                 "the body is the normal resting state rather than an edge case.")]
        [Range(0f, 1f)] [SerializeField] float aimNoiseRadius = 0.27f;

        /// <summary>How far a stride has run since the last footstep landed. 0 when not walking.</summary>
        public float Phase { get; private set; }

        /// <summary>1 walking, 0 fully quieted by Shift. Every motion term is multiplied by it.</summary>
        public float Calm => calm;

        public PlayerPose CurrentPose { get; private set; } = PlayerPose.Front;

        Player player;
        Rigidbody2D body;
        Transform visuals;
        SpriteRenderer sprite;
        Sprite[] walkCycle;
        Sprite[] frontWalkCycle;
        Sprite[] backWalkCycle;
        Sprite[] diagonalDownWalkCycle;
        Sprite[] diagonalUpWalkCycle;
        int stepParity;
        float lastPhase;
        bool wasWalking;

        float calm = 1f;
        float lastPoseChangeTime = float.NegativeInfinity;

        void Awake()
        {
            player = GetComponent<Player>();
            body = GetComponent<Rigidbody2D>();
            visuals = transform.Find("Visuals");
            sprite = visuals != null ? visuals.GetComponent<SpriteRenderer>() : null;

            if (player == null || body == null || sprite == null ||
                frontSprite == null || backSprite == null || sideSprite == null ||
                diagonalDownSprite == null || diagonalUpSprite == null)
            {
                enabled = false;
                return;
            }

            walkCycle = UsableWalkCycle(walkRightSprites);
            frontWalkCycle = UsableWalkCycle(frontWalkSprites);
            backWalkCycle = UsableWalkCycle(backWalkSprites);
            diagonalDownWalkCycle = UsableWalkCycle(diagonalDownWalkSprites);
            diagonalUpWalkCycle = UsableWalkCycle(diagonalUpWalkSprites);
            ApplyPose(PlayerFacing.Resolve(body.linearVelocity, player.AimRadians));

            // The first answer is not a change, and the dwell is only meant to space real ones out.
            lastPoseChangeTime = float.NegativeInfinity;
        }

        void Update()
        {
            Vector2 velocity = body.linearVelocity;

            // Unscaled, because the retry after a death runs on unscaled time: the character should not
            // take an extra second to go quiet just because the world stopped.
            calm = Mathf.MoveTowards(calm, player.IsQuiet ? 0f : 1f,
                                     Time.unscaledDeltaTime / Mathf.Max(0.01f, calmSeconds));

            if (!player.IsAlive)
            {
                // Dead: hold the last pose and stand the body up straight rather than crumpling it, so
                // the black screen is the feedback and not the sprite. The still is put back deliberately
                // so a corpse does not freeze on a stride frame.
                Phase = 0f;
                wasWalking = false;
                lastPhase = 0f;
                stepParity = 0;
                ApplySprite(CurrentPose, false);
                ApplyMotion(Vector2.zero, 0f, 0f);
                return;
            }

            PlayerPose pose = ResolveSticky(velocity);
            if (pose != CurrentPose)
            {
                ApplyPose(pose);
            }

            Phase = PlayerFacing.StepPhase(Time.time, player.NextStepTime, player.FootstepPeriod);

            // The cycles are for the loud, ordinary walk. Shift still moves, but it deliberately removes
            // the motion that gives a step away, and a frame from the middle of a stride held while the
            // body slides is the worst of both: so the stills are what a silent step shows. The phase is
            // already 0 under Shift because Player stops advancing the footstep clock, which is the same
            // answer without a second clock to keep in step.
            bool walking = velocity.sqrMagnitude >= PlayerFacing.MoveDeadzoneSqr;
            bool loudWalk = walking && !player.IsQuiet;
            UpdateStepParity(loudWalk);
            ApplySprite(pose, loudWalk);
            ApplyMotion(velocity, Phase, Mathf.Clamp01(velocity.magnitude / 0.3f));
        }

        /// <summary>
        /// A cycle needs at least two pictures and no holes. Anything else is treated as "no cycle" rather
        /// than as an incomplete character: the walk art is an addition to a five-file set that already
        /// decides whether the visual runs at all, so a missing frame should cost the animation and not
        /// the whole character.
        /// </summary>
        static Sprite[] UsableWalkCycle(Sprite[] frames)
        {
            if (frames == null || frames.Length < 2)
            {
                return null;
            }

            for (int i = 0; i < frames.Length; i++)
            {
                if (frames[i] == null)
                {
                    return null;
                }
            }

            return frames;
        }

        /// <summary>
        /// The vertical cycles are two-step loops, so they need to know which half of the stride the
        /// footstep clock is in. <see cref="Phase"/> goes 0 to 1 once per footstep and wraps at the exact
        /// instant the next foot lands, which is when the half swaps. A quiet stretch stops the clock
        /// rather than resetting it, so the parity is only advanced while a loud walk is actually on
        /// screen; Shift-and-resume continues on the same foot instead of swapping in place.
        /// </summary>
        void UpdateStepParity(bool loudWalk)
        {
            if (!loudWalk)
            {
                wasWalking = false;
                lastPhase = Phase;
                return;
            }

            if (!wasWalking)
            {
                wasWalking = true;
                lastPhase = Phase;
                return;
            }

            if (Phase + 1e-4f < lastPhase)
            {
                stepParity ^= 1;
            }

            lastPhase = Phase;
        }

        /// <summary>
        /// Which frame of a vertical cycle to draw. The six delivered frames are a full stride: three per
        /// footstep, contact then pass then the other foot's swing, with the other half on the opposite
        /// parity. Putting two footsteps into one array is what lets both feet step instead of replaying
        /// the same leg twice.
        /// </summary>
        int VerticalWalkFrameIndex(int frameCount)
        {
            int half = Mathf.Max(1, frameCount / 2);
            int local = PlayerFacing.WalkFrameIndex(Phase, half);
            int index = (stepParity & 1) * half + local;
            return Mathf.Clamp(index, 0, frameCount - 1);
        }

        /// <summary>
        /// Which pose to show, with the three gates <c>Docs/ISSUES.md</c> #3 asks for, none of which belong
        /// in the pure resolver: the sector map stays boundary-deterministic so it stays testable, and the
        /// stickiness is a property of drawing, not of aiming.
        ///
        /// The order matters. The cursor radius is checked before anything is resolved, because a heading
        /// read off a pointer sitting on the character is not a measurement; the dwell is checked before the
        /// band, because it is the cheaper test and it also has to gate the movement/aim handover, where the
        /// direction changes without crossing anybody's boundary.
        /// </summary>
        PlayerPose ResolveSticky(Vector2 velocity)
        {
            bool walking = velocity.sqrMagnitude >= PlayerFacing.MoveDeadzoneSqr;

            if (!walking && player.AimDistance <= aimNoiseRadius)
            {
                return CurrentPose;
            }

            Vector2 heading = walking
                ? velocity
                : new Vector2(Mathf.Cos(player.AimRadians), Mathf.Sin(player.AimRadians));

            PlayerPose asked = PlayerFacing.ResolveDirection(heading);
            if (asked == CurrentPose)
            {
                return CurrentPose;
            }

            if (Time.unscaledTime - lastPoseChangeTime < dwellSeconds)
            {
                return CurrentPose;
            }

            // How far the heading has left the pose we are drawing. Vector2.Angle rather than arithmetic on
            // the aim, so the wrap at ±π stays somebody else's problem.
            if (Vector2.Angle(heading, PlayerFacing.PoseCentre(CurrentPose))
                <= PlayerFacing.SectorHalfWidthDegrees + boundaryDegrees)
            {
                return CurrentPose;
            }

            return asked;
        }

        void ApplyPose(PlayerPose pose)
        {
            CurrentPose = pose;
            lastPoseChangeTime = Time.unscaledTime;
            ApplySprite(pose, false);
        }

        /// <summary>
        /// The one place the renderer is written. Every loud-walk pose has a frame cycle to play while the
        /// player is walking loudly and its still otherwise. <c>flipX</c> is recomputed from the file
        /// actually chosen, because the side cycle is authored facing screen right like the still profile,
        /// the two 3/4 cycles are authored facing screen left like their stills, and the front/back frames
        /// face the camera and never mirror.
        /// </summary>
        void ApplySprite(PlayerPose pose, bool playWalkCycle)
        {
            Sprite file = SpriteFor(pose);
            if (playWalkCycle)
            {
                if (walkCycle != null && IsProfile(pose))
                {
                    file = walkCycle[PlayerFacing.WalkFrameIndex(Phase, walkCycle.Length)];
                }
                else if (frontWalkCycle != null && pose == PlayerPose.Front)
                {
                    file = frontWalkCycle[VerticalWalkFrameIndex(frontWalkCycle.Length)];
                }
                else if (backWalkCycle != null && pose == PlayerPose.Back)
                {
                    file = backWalkCycle[VerticalWalkFrameIndex(backWalkCycle.Length)];
                }
                else if (diagonalDownWalkCycle != null && IsDiagonalDown(pose))
                {
                    file = diagonalDownWalkCycle[VerticalWalkFrameIndex(diagonalDownWalkCycle.Length)];
                }
                else if (diagonalUpWalkCycle != null && IsDiagonalUp(pose))
                {
                    file = diagonalUpWalkCycle[VerticalWalkFrameIndex(diagonalUpWalkCycle.Length)];
                }
            }

            sprite.sprite = file;
            sprite.flipX = LooksLeft(pose) != IsAuthoredLeftward(file);
        }

        /// <summary>
        /// Five files, eight poses. Three of the poses are drawn by a file that was not authored for them.
        /// </summary>
        Sprite SpriteFor(PlayerPose pose)
        {
            switch (pose)
            {
                case PlayerPose.Front: return frontSprite;
                case PlayerPose.Back: return backSprite;
                case PlayerPose.ProfileLeft:
                case PlayerPose.ProfileRight: return sideSprite;
                case PlayerPose.DiagonalUpRight:
                case PlayerPose.DiagonalUpLeft: return diagonalUpSprite;
                default: return diagonalDownSprite;
            }
        }

        /// <summary>
        /// The two poses the side cycle can draw. Using the profile on a diagonal would snap the character
        /// a quarter-turn sideways whenever the movement crossed a sector boundary; the diagonals have
        /// their own 3/4 cycles instead.
        /// </summary>
        static bool IsProfile(PlayerPose pose)
        {
            return pose == PlayerPose.ProfileLeft || pose == PlayerPose.ProfileRight;
        }

        static bool IsDiagonalDown(PlayerPose pose)
        {
            return pose == PlayerPose.DiagonalDownLeft || pose == PlayerPose.DiagonalDownRight;
        }

        static bool IsDiagonalUp(PlayerPose pose)
        {
            return pose == PlayerPose.DiagonalUpLeft || pose == PlayerPose.DiagonalUpRight;
        }

        /// <summary>
        /// Which way the pose points, whatever draws it.
        /// </summary>
        static bool LooksLeft(PlayerPose pose)
        {
            return pose == PlayerPose.ProfileLeft
                || pose == PlayerPose.DiagonalDownLeft
                || pose == PlayerPose.DiagonalUpLeft;
        }

        /// <summary>
        /// Which way a delivered file was <em>drawn</em>, which is a different question and the one
        /// <c>Docs/ISSUES.md</c> #2 got wrong by answering both with the same list. The profile is authored
        /// facing screen right — issue 5 proved the pair is a bit-exact mirror, so the file in the repo is
        /// the right-facing one. The two 3/4 stills are authored facing screen <em>left</em>: their cyan rim
        /// and eye mass sits 121 px left of their own bounding-box centre, against 197 px right in the
        /// profile, and in this set the light is on the side the character faces. So the flip is the
        /// <em>disagreement</em> between the two lists rather than a property of either — which is also what
        /// makes the next asymmetric file one entry here, instead of a boolean swap that misnames itself.
        /// </summary>
        bool IsAuthoredLeftward(Sprite file)
        {
            return file == diagonalDownSprite || file == diagonalUpSprite
                || Contains(diagonalDownWalkCycle, file)
                || Contains(diagonalUpWalkCycle, file);
        }

        static bool Contains(Sprite[] frames, Sprite file)
        {
            if (frames == null)
            {
                return false;
            }

            for (int i = 0; i < frames.Length; i++)
            {
                if (frames[i] == file)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Four independent knobs, one write each. The breath only runs when still and the step only runs
        /// when moving, so the two never fight; <c>calm</c> multiplies the lot, which is what makes
        /// silent walking look like something rather than just a slower number.
        /// </summary>
        void ApplyMotion(Vector2 velocity, float phase, float moving)
        {
            // The breath is gated on being alive as well as on being still: without the first half of that
            // condition, the pose a dead body is held in rises and falls once every two and a half seconds.
            float breathe = player.IsAlive ? Mathf.Sin(Time.time * Mathf.PI * 2f * breatheHz) * (1f - moving) : 0f;
            float stride = Mathf.Sin(Mathf.PI * phase);
            float impact = Mathf.Clamp01(1f - phase * 4f) * moving;
            float lean = leanDegrees * Mathf.Clamp(velocity.x / leanReferenceSpeed, -1f, 1f);

            float k = calm;
            float stretch = (breatheAmplitude * breathe - landSquash * impact) * k;

            visuals.localPosition = new Vector3(0f, bobHeight * stride * moving * k, 0f);
            visuals.localScale = new Vector3(1f - stretch * 0.5f, 1f + stretch, 1f);
            visuals.localRotation = Quaternion.Euler(0f, 0f, -lean * k);
        }
    }
}
