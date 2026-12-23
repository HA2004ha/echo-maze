using EchoMaze.Audio;
using EchoMaze.Core;
using EchoMaze.Data;
using UnityEngine;

namespace EchoMaze.Gameplay
{
    /// <summary>
    /// A door: one leaf, hinged at one end, standing in the mouth of a corridor.
    ///
    /// The leaf is placed on the boundary between the corridor the player walks down and the cell beyond
    /// it, not in the middle of the cell. That is what makes a doorway read as a doorway: the leaf spans
    /// the corridor exactly, end to end, flush with the two wall faces that flank the opening, so a shut
    /// door is a wall across the corridor and a swing of 90 degrees clears the whole opening. A leaf at
    /// the cell centre leaves half a cell of extra corridor in front of it, and any stub added to fill
    /// that gap is a little wall standing in a corridor — which is the thing this geometry exists to
    /// avoid.
    ///
    /// The door is the one object the game *draws*: one leaf seen from above, hinged at one end. The
    /// sprite is not always visible, because the black screen is the design's premise — it is shown only
    /// once the player has earned it with one of the game's two senses: a wave that reached the leaf, or
    /// a body close enough to use the door. The drawn leaf and the leaf's collider are the same box in
    /// the same place, so the picture and the thing the wave measures cannot disagree.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Door : MonoBehaviour, IInteractable
    {
        /// <summary>
        /// Depth of the leaf along the passage, as a fraction of the cell. Thicker than a real door on
        /// purpose: at a tenth of a cell the leaf is a six-pixel bar and the wood, straps and handle the
        /// art draws cannot be seen at all. Still unmistakably a door, not a wall.
        /// </summary>
        const float ThicknessCells = 0.17f;

        [Header("Leaf")]
        [Tooltip("Tint of the drawn leaf. Warm and almost neutral: the leaf's wood and iron come from the " +
                 "generated texture, so this only decides whether the door reads warm or cold under the wave.")]
        [SerializeField] Color leafColor = new Color(1f, 0.93f, 0.82f, 1f);
        [Tooltip("Sorting order on the Default layer. -1 keeps the leaf behind the player; the Echo layer sorts " +
                 "above Default and is for things meant to read over the body (touch marks, arcs).")]
        [SerializeField] int leafSortingOrder = -1;

        [Header("Motion")]
        [Tooltip("Seconds the leaf takes to swing 90 degrees about its hinge.")]
        [SerializeField, Range(0.05f, 1.5f)] float swingSeconds = 0.4f;

        [Header("Reveal")]
        [Tooltip("The leaf is drawn while the player is this close, in world units. About three times " +
                 "interactionRange, so the door is fully drawn before the open prompt appears.")]
        [SerializeField, Min(0.5f)] float revealDistance = 3.5f;
        [Tooltip("Seconds the leaf stays drawn after a ping reached it. Also the hold used when the player " +
                 "opens or closes it, so the swing is seen even if they step back.")]
        [SerializeField, Min(0f)] float pingRevealSeconds = 4f;
        [Tooltip("Seconds the leaf takes to fade in or out. It is disabled entirely once invisible, so an " +
                 "undiscovered door costs no draw call.")]
        [SerializeField, Range(0.02f, 1f)] float fadeSeconds = 0.25f;

        EchoDirector director;
        Player player;
        Collider2D leafCollider;
        bool startClosed = true;
        bool isLocked;

        Transform hinge;
        SpriteRenderer leaf;
        SpriteRenderer[] hardware;
        MaterialPropertyBlock leafBlock;
        Vector2 leafPosition;
        float leafLength = 2f;
        float leafThickness = 0.2f;
        float closedAngle;
        float swingSign = 1f;
        float shown;
        float swung;
        float revealedUntil = float.NegativeInfinity;
        float waveUntil = float.NegativeInfinity;
        float nextLampPoll;
        bool built;

        ContactFilter2D revealFilter;
        readonly RaycastHit2D[] revealHits = new RaycastHit2D[4];

        public bool IsClosed { get; private set; }

        /// <summary>True for a door only the room can open. It still has a prompt, and the prompt says so.</summary>
        public bool IsLocked => isLocked;

        /// <summary>
        /// Opens or closes the leaf without a player interaction. Used by a valve, a resonance plate or a
        /// holdout timer: the room can decide the door, and the same reveal and collider rules apply.
        /// </summary>
        public void SetOpen(bool open)
        {
            if (IsClosed == !open)
            {
                return;
            }

            IsClosed = !open;
            ApplyBlocks();
            Reveal();
        }

        /// <summary>
        /// Set by whoever builds the door — the maze builder at runtime, or a test rig. The door owns all of
        /// its own geometry: a door cell is a door, so the leaf, its collider and the drawn leaf are created
        /// here rather than by the level.
        /// </summary>
        /// <param name="corridorDirection">Unit direction of travel from the corridor the player approaches
        /// down, into the door's cell. The leaf is placed on the boundary behind the cell, so the corridor
        /// ends at the door and everything past the leaf is the new corridor.</param>
        /// <param name="cellSize">The grid cell the door occupies, which is the width of the corridor and
        /// therefore the length of the leaf.</param>
        public void Build(EchoDirector owningDirector, Player owningPlayer, bool closedAtStart,
                          Vector2 corridorDirection, float cellSize, bool locked = false)
        {
            director = owningDirector;
            player = owningPlayer;
            startClosed = closedAtStart;
            IsClosed = closedAtStart;
            isLocked = locked;

            Vector2 intoCell = corridorDirection.sqrMagnitude > 1e-6f
                ? corridorDirection.normalized
                : Vector2.up;

            // Across the corridor, i.e. along the leaf. The hinge is the -across end: it is the corner of
            // the wall face the leaf closes against, and the swing therefore goes into the new cell, away
            // from the player still standing in the corridor.
            Vector2 across = new Vector2(-intoCell.y, intoCell.x);
            leafPosition = (Vector2)transform.position - intoCell * (cellSize * 0.5f);
            closedAngle = Mathf.Atan2(across.y, across.x) * Mathf.Rad2Deg;
            swingSign = Mathf.Sign(across.x * intoCell.y - across.y * intoCell.x);
            if (Mathf.Approximately(swingSign, 0f))
            {
                swingSign = 1f;
            }

            leafLength = Mathf.Max(0.2f, cellSize);
            leafThickness = Mathf.Max(0.05f, cellSize * ThicknessCells);

            BuildHinge(across);
            BuildCollider();
            ApplyBlocks();
            ApplyLeaf();

            if (director != null)
            {
                director.PingEmitted += OnPing;
                revealFilter = RayFan.BuildFilter(director.EchoLayerMask);
                built = true;
            }
        }

        public string Prompt => isLocked ? "E   LOCKED" : IsClosed ? "E   OPEN THE DOOR" : "E   CLOSE THE DOOR";

        public bool CanInteract(Player player) => leafCollider != null && !isLocked;

        public void Interact(Player player)
        {
            IsClosed = !IsClosed;
            ApplyBlocks();

            // The player is standing at the door, but they may walk away before the swing finishes: hold the
            // leaf on screen for the reveal window so the animation is always seen by the person who caused it.
            Reveal();

            // Opening and closing are different noises in the GDD's table (low / medium): the first is the
            // wake trigger of every chase space, the second is the move the player makes while being hunted.
            EchoTuningProfile profile = director != null ? director.Profile : null;
            if (director != null && profile != null)
            {
                Vector2 here = transform.position;
                director.ReportNoise(here, IsClosed ? profile.doorCloseLoudness : profile.doorOpenLoudness,
                                     IsClosed ? NoiseKind.DoorClose : NoiseKind.DoorOpen);
            }

            // Heard from the doorway rather than from the player's head: which side of the room a door is
            // on is information, and a flat sound would throw it away.
            SoundBoard.PlayAt(IsClosed ? SoundId.DoorClose : SoundId.DoorOpen, transform.position);
        }

        /// <summary>
        /// Back to the state the map authored. Called on a checkpoint restart, because a door the player
        /// opened on the run that got them killed has to be shut again: an open door is the one piece of
        /// information a corpse cannot have given away, and leaving it open lets a retry win the room with
        /// the noise it paid for the first time.
        ///
        /// The leaf snaps rather than animating: a restart is a state restore, not an event, and nobody is
        /// watching the doorway while the death screen is up.
        /// </summary>
        public void ResetToStart()
        {
            IsClosed = startClosed;
            ApplyBlocks();

            swung = IsClosed ? 0f : 1f;
            shown = 0f;
            revealedUntil = float.NegativeInfinity;
            ApplyLeaf();
        }

        void Update()
        {
            if (!built)
            {
                return;
            }

            if (player != null &&
                ((Vector2)player.Position - leafPosition).sqrMagnitude <= revealDistance * revealDistance)
            {
                revealedUntil = Mathf.Max(revealedUntil, Time.time + fadeSeconds);
            }

            // A lamp beside the doorway is light the player already paid for. The lamp knows which
            // colliders it reached, so asking it here cannot light a leaf through a wall.
            if (Time.time >= nextLampPoll)
            {
                nextLampPoll = Time.time + 0.2f;
                if (leafCollider != null && LanternLights(leafCollider))
                {
                    revealedUntil = Mathf.Max(revealedUntil, Time.time + fadeSeconds);
                }
            }

            float targetAlpha = Time.time < revealedUntil ? 1f : 0f;
            float targetSwing = IsClosed ? 0f : 1f;
            bool changed = false;

            if (!Mathf.Approximately(shown, targetAlpha))
            {
                shown = Mathf.MoveTowards(shown, targetAlpha, Time.deltaTime / Mathf.Max(0.02f, fadeSeconds));
                changed = true;
            }

            if (!Mathf.Approximately(swung, targetSwing))
            {
                swung = Mathf.MoveTowards(swung, targetSwing, Time.deltaTime / Mathf.Max(0.05f, swingSeconds));
                changed = true;
            }

            if (changed || shown > 0.002f)
            {
                ApplyLeaf();
            }
        }

        /// <summary>
        /// A ping reveals the door only if its fan actually reached the leaf: same cone, same reach and same
        /// echo mask the wave used, and the nearest thing on the ray has to be the leaf itself. An open leaf
        /// is switched off as a collider, so an open doorway does not echo; a door the player has left open
        /// stays findable by walking up to it.
        /// </summary>
        void OnPing(PingRecord ping)
        {
            if (!built || ping == null || !ping.Allocated || leafCollider == null || !leafCollider.enabled)
            {
                return;
            }

            Vector2 toDoor = leafPosition - ping.origin;
            float distance = toDoor.magnitude;
            if (distance > ping.radius)
            {
                return;
            }

            if (!ping.fullCircle && distance > 1e-4f)
            {
                Vector2 aim = new Vector2(Mathf.Cos(ping.aimAngleRad), Mathf.Sin(ping.aimAngleRad));
                if (Vector2.Angle(toDoor, aim) > ping.coneHalfRad * Mathf.Rad2Deg)
                {
                    return;
                }
            }

            if (Peek(ping.origin, leafPosition))
            {
                Reveal();
                waveUntil = Mathf.Max(waveUntil, Time.time + WaveTail);
            }
        }

        /// <summary>True when a ray from the ping origin reaches the leaf and meets nothing else first.</summary>
        bool Peek(Vector2 origin, Vector2 target)
        {
            Vector2 toTarget = target - origin;
            float distance = toTarget.magnitude;
            if (distance <= 1e-4f)
            {
                return true;
            }

            int count = Physics2D.Raycast(origin, toTarget / distance, revealFilter, revealHits, distance + 0.05f);
            int nearest = -1;
            float nearestDistance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = revealHits[i];
                if (hit.collider != null && hit.distance > 0f && hit.distance < nearestDistance)
                {
                    nearestDistance = hit.distance;
                    nearest = i;
                }
            }

            return nearest >= 0 && revealHits[nearest].collider == leafCollider;
        }

        void Reveal() => revealedUntil = Mathf.Max(revealedUntil, Time.time + pingRevealSeconds);

        void BuildHinge(Vector2 across)
        {
            var hingeObject = new GameObject(name + " hinge");
            hingeObject.transform.SetParent(transform, false);
            hingeObject.transform.position = leafPosition - across * (leafLength * 0.5f);
            hingeObject.transform.rotation = Quaternion.Euler(0f, 0f, closedAngle);
            hinge = hingeObject.transform;

            var leafObject = new GameObject(name + " leaf");
            leafObject.transform.SetParent(hinge, false);
            leafObject.transform.localPosition = new Vector3(leafLength * 0.5f, 0f, 0f);

            Sprite sprite = SurfaceArt.SpriteOf(SurfaceStyle.WoodDoor);
            Vector2 native = sprite != null ? sprite.bounds.size : Vector2.one;
            leafObject.transform.localScale = new Vector3(
                leafLength / Mathf.Max(0.001f, native.x),
                leafThickness / Mathf.Max(0.001f, native.y), 1f);

            leafBlock = new MaterialPropertyBlock();
            leaf = leafObject.AddComponent<SpriteRenderer>();
            leaf.sprite = sprite;
            leaf.sharedMaterial = SurfaceArt.Material;
            leaf.sortingLayerName = "Default";
            leaf.sortingOrder = leafSortingOrder;
            leaf.enabled = false;

            BuildHardware();
        }

        /// <summary>
        /// A hinge boss and a latch boss at the two ends of the leaf. They are the thing that makes the
        /// door read as a made object at a glance: a bar is a plank, a bar with iron at both ends is a door.
        /// </summary>
        void BuildHardware()
        {
            Sprite capSprite = SurfaceArt.SpriteOf(SurfaceStyle.MetalPlate);
            if (capSprite == null)
            {
                return;
            }

            Vector2 native = capSprite.bounds.size;
            float scale = 0.36f / Mathf.Max(0.001f, Mathf.Max(native.x, native.y));
            hardware = new SpriteRenderer[2];

            for (int i = 0; i < hardware.Length; i++)
            {
                var cap = new GameObject(i == 0 ? "Door hinge boss" : "Door latch boss");
                cap.transform.SetParent(hinge, false);
                cap.transform.localPosition = new Vector3(i == 0 ? 0.16f : leafLength - 0.16f, 0f, 0f);
                cap.transform.localScale = Vector3.one * scale;

                var renderer = cap.AddComponent<SpriteRenderer>();
                renderer.sprite = capSprite;
                renderer.sharedMaterial = SurfaceArt.Material;
                renderer.sortingLayerName = "Default";
                renderer.sortingOrder = leafSortingOrder + 1;
                renderer.enabled = false;
                hardware[i] = renderer;
            }
        }

        /// <summary>
        /// The door's body in the world: one thin leaf across the corridor mouth, an <see cref="EchoSurface"/>
        /// of kind <see cref="SurfaceKind.Plain"/> on `EchoTarget`, i.e. a thing the rays read. It is the only
        /// collider the door owns — a closed leaf is the wall the corridor ends at, and once it swings away
        /// the opening is clear, with no stub left standing in the passage.
        /// </summary>
        void BuildCollider()
        {
            var go = new GameObject(name + " leaf blocker");
            go.transform.SetParent(transform, false);
            go.transform.position = leafPosition;
            go.transform.rotation = Quaternion.Euler(0f, 0f, closedAngle);
            go.layer = LayerMask.NameToLayer("EchoTarget");

            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(leafLength, leafThickness);

            var surface = go.AddComponent<EchoSurface>();
            surface.kind = SurfaceKind.Plain;
            surface.reflectivity = 1f;
            leafCollider = collider;
        }

        void ApplyLeaf()
        {
            if (leaf == null || hinge == null)
            {
                return;
            }

            float swing = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(swung));
            hinge.localRotation = Quaternion.Euler(0f, 0f, closedAngle + 90f * swingSign * swing);

            float reveal = Mathf.Clamp01(shown);
            float wave = WaveLevel();
            float lamp = LampLevel();

            leafBlock.SetFloat("_Reveal", reveal);
            Color waveColour = director != null && director.Profile != null
                ? director.Profile.surfaceWaveColor
                : new Color(0.55f, 0.93f, 1f, 1f);
            leafBlock.SetVector("_Wave", new Vector4(waveColour.r, waveColour.g, waveColour.b, wave));
            Color lampColour = director != null && director.Profile != null
                ? director.Profile.lanternColor
                : new Color(1f, 0.78f, 0.45f, 1f);
            leafBlock.SetVector("_Light", new Vector4(lampColour.r, lampColour.g, lampColour.b, lamp));
            leafBlock.SetFloat("_Pulse", 0f);
            leaf.SetPropertyBlock(leafBlock);

            leaf.color = leafColor;
            leaf.enabled = reveal > 0.002f;

            if (hardware != null)
            {
                for (int i = 0; i < hardware.Length; i++)
                {
                    SpriteRenderer cap = hardware[i];
                    if (cap == null)
                    {
                        continue;
                    }

                    cap.SetPropertyBlock(leafBlock);
                    cap.color = new Color(0.78f, 0.86f, 0.9f, 1f);
                    cap.enabled = leaf.enabled;
                }
            }
        }

        void ApplyBlocks()
        {
            if (leafCollider != null)
            {
                leafCollider.enabled = IsClosed;
            }
        }

        const float WaveTail = 1.1f;

        static bool LanternLights(Collider2D collider)
        {
            for (int i = 0; i < Lantern.ActiveCount; i++)
            {
                Lantern lamp = Lantern.ActiveAt(i);
                if (lamp != null && lamp.IsLit && lamp.Lights(collider))
                {
                    return true;
                }
            }

            return false;
        }

        float WaveLevel()
        {
            float remaining = waveUntil - Time.time;
            if (remaining <= 0f)
            {
                return 0f;
            }

            float t = Mathf.Clamp01(remaining / WaveTail);
            return t * t;
        }

        float LampLevel()
        {
            if (director == null || leafCollider == null)
            {
                return 0f;
            }

            float best = 0f;
            for (int i = 0; i < Lantern.ActiveCount; i++)
            {
                Lantern lamp = Lantern.ActiveAt(i);
                if (lamp == null || !lamp.IsLit || !lamp.Lights(leafCollider))
                {
                    continue;
                }

                float radius = lamp.RevealRadius;
                float distance = Vector2.Distance(lamp.transform.position, leafPosition);
                float fadeFraction = director.Profile != null
                    ? director.Profile.lanternEdgeFadeFraction
                    : 0.35f;
                float edge = Mathf.Max(0.1f, fadeFraction) * radius;
                float level = Mathf.Clamp01((radius - distance) / Mathf.Max(0.05f, edge));
                if (level > best)
                {
                    best = level;
                }
            }

            return Mathf.SmoothStep(0f, 1f, best);
        }

        void OnDestroy()
        {
            if (director != null)
            {
                director.PingEmitted -= OnPing;
            }
        }
    }
}
