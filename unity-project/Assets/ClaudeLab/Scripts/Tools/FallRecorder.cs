using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ClaudeLab
{
    /// <summary>
    /// Added to every ball and block by spawn_object. Can hold the object frozen in mid-air until
    /// Release (so students see the drop start), and records each drop: from release (the Release button,
    /// release_objects, or a student letting go of it) to the first thing it hits. measure_object reads these numbers.
    /// Recording happens here, every physics step, because Claude's tool calls arrive a second or more
    /// after the object has already landed.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class FallRecorder : MonoBehaviour
    {
        public float floorY;

        [Tooltip("Start frozen in place and wait for Release() instead of falling straight away.")]
        public bool startWaiting;

        /// <summary>Frozen in mid-air, waiting for Release().</summary>
        public bool IsWaiting { get; private set; }
        /// <summary>A student is holding it with a controller or hand.</summary>
        public bool IsHeld { get; private set; }
        public bool HasDrop { get; private set; }
        public bool HasLanded { get; private set; }
        public float ReleaseHeight { get; private set; }
        public float PeakHeight { get; private set; }
        public float FallTime { get; private set; }
        public float ImpactSpeed { get; private set; }
        public int DropCount { get; private set; }
        /// <summary>
        /// The last drop ended where it started: the object was let go while resting on the floor or on something
        /// else, so it didn't fall. Its fall time and impact speed are 0.
        /// </summary>
        public bool RestedOnRelease { get; private set; }
        /// <summary>What it was resting on when it was let go, if <see cref="RestedOnRelease"/>: "the floor" or an object's name.</summary>
        public string RestingOn { get; private set; }

        /// <summary>
        /// The ramp spawn_object placed it on (on_ramp), until a student grabs it or set_property moves it. Touching
        /// this ramp doesn't end a drop, so the run lasts from Release until it reaches the floor or hits something
        /// else, instead of ending after the 1 cm it falls onto the slope.
        /// </summary>
        public Collider Ramp { get; set; }
        /// <summary>The last drop started on <see cref="Ramp"/>: a run down the slope rather than a fall.</summary>
        public bool StartedOnRamp { get; private set; }
        /// <summary>Name of the ramp the last run started on.</summary>
        public string RampName { get; private set; }

        /// <summary>An object released with its bottom this close to the floor counts as already landed.</summary>
        const float OnFloor = 0.005f;
        /// <summary>
        /// An object let go while touching something under it, that then stays slower than StillSpeed for StillTime,
        /// counts as landed where it was let go. StillTime is short enough to come before Unity puts the body to
        /// sleep (which stops OnCollisionStay), and long enough that the top of a throw (slow for a few hundredths
        /// of a second, and touching nothing) never counts.
        /// </summary>
        const float StillSpeed = 0.05f;
        const float StillTime = 0.1f;
        /// <summary>A contact counts as "under" the object when its normal points at least this far up (60 deg from level).</summary>
        const float SupportNormalY = 0.5f;

        Rigidbody _body;
        Collider _collider;
        float _releaseTime;
        bool _clockPending;     // the drop started; its clock starts at the next physics step
        float _stepTime;        // state at the start of the latest physics step of this drop
        float _stepHeight;
        Vector3 _stepVelocity;
        bool _supported;        // touched something under it during the latest physics step
        string _supportName;
        float _stillFor;        // how long it has been still on something since the drop started

        public Rigidbody Body => _body;
        /// <summary>Height of the object's lowest point above the floor, matching spawn_object's height_m.</summary>
        public float Height => (_collider != null ? _collider.bounds.min.y : transform.position.y) - floorY;

        void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _collider = GetComponent<Collider>();
            var grab = GetComponent<XRGrabInteractable>();
            if (grab != null)
            {
                grab.selectEntered.AddListener(_ =>
                {
                    IsHeld = true;
                    Ramp = null; // taken off the ramp: from now on its drops are ordinary falls
                    Unfreeze(); // a student grabbed it before Release; it falls normally when they let go
                });
                grab.selectExited.AddListener(_ => { IsHeld = false; StartDrop(); });
            }
        }

        void Start()
        {
            if (startWaiting)
            {
                IsWaiting = true;
                // Constraints, not isKinematic: XRGrabInteractable saves and restores isKinematic and
                // useGravity around a grab, but leaves constraints alone.
                _body.constraints = RigidbodyConstraints.FreezeAll;
            }
            else
            {
                StartDrop();
            }
        }

        /// <summary>Velocity given to the object when it is released (set_property velocity on a waiting object).</summary>
        public Vector3? LaunchVelocity { get; set; }

        /// <summary>Let go of a waiting object. Returns false if it wasn't waiting.</summary>
        public bool Release()
        {
            if (!IsWaiting) return false;
            Unfreeze();
            if (LaunchVelocity.HasValue)
            {
                _body.linearVelocity = LaunchVelocity.Value;
                LaunchVelocity = null;
            }
            StartDrop();
            return true;
        }

        /// <summary>
        /// Stop the object where it is now and, if <paramref name="wait"/>, freeze it there until Release;
        /// otherwise start a new drop from here. Used when set_property moves it to a new height.
        /// </summary>
        public void Reset(bool wait)
        {
            Ramp = null; // moved to a new height, off the ramp
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            if (wait)
            {
                IsWaiting = true;
                _body.constraints = RigidbodyConstraints.FreezeAll;
            }
            else
            {
                Unfreeze();
                StartDrop();
            }
        }

        /// <summary>Give a moving (not waiting) object a new velocity now, recorded as a new drop.</summary>
        public void Launch(Vector3 velocity)
        {
            Unfreeze();
            _body.linearVelocity = velocity;
            StartDrop();
        }

        void Unfreeze()
        {
            if (!IsWaiting) return;
            IsWaiting = false;
            _body.constraints = RigidbodyConstraints.None;
            _body.WakeUp();
        }

        void StartDrop()
        {
            HasDrop = true;
            HasLanded = false;
            DropCount++;
            _releaseTime = Time.time;
            _clockPending = true;
            ReleaseHeight = Height;
            PeakHeight = ReleaseHeight;
            FallTime = 0f;
            ImpactSpeed = 0f;
            RestedOnRelease = false;
            RestingOn = null;
            StartedOnRamp = Ramp != null;
            RampName = Ramp != null ? Ramp.name : null;
            _stillFor = 0f;
            _supported = false;
            _supportName = null;
            // Awake for the start of every drop: a sleeping body gets no contact callbacks, and FixedUpdate takes
            // sleep to mean it's resting on something.
            _body.WakeUp();

            // Already on the floor and not launched upward: it has landed, a 0 m drop. It was touching the floor
            // before the drop started, so OnCollisionEnter will never come.
            if (ReleaseHeight <= OnFloor && _body.linearVelocity.y <= 0.01f)
                LandWhereReleased("the floor");
            // Resting on another object instead (a block on a block) is caught in FixedUpdate, once it has stayed still.
        }

        void LandWhereReleased(string restingOn)
        {
            HasLanded = true;
            _clockPending = false;
            FallTime = 0f;
            ImpactSpeed = 0f;
            RestedOnRelease = true;
            RestingOn = restingOn;
        }

        void FixedUpdate()
        {
            if (IsWaiting || IsHeld || HasLanded) return;
            // The fall really starts at the first physics step after release, not when Release was pressed
            // between steps; timing from the press made every fall read up to one step (0.02 s) short.
            if (_clockPending)
            {
                _releaseTime = Time.fixedTime;
                _clockPending = false;
            }
            _stepTime = Time.fixedTime;
            _stepHeight = Height;
            _stepVelocity = _body.linearVelocity;
            PeakHeight = Mathf.Max(PeakHeight, _stepHeight);

            // Let go while resting on another object (a block on a block): it was already touching that object, so
            // OnCollisionEnter never comes and it used to read "falling" until something moved it. If it sits still
            // on something under it for a moment, it has landed where it was let go. A ball let go on a ramp rolls,
            // so it isn't still. Contacts arrive after each physics step, so _supported is from the step before.
            // A sleeping body gets no OnCollisionStay, but with gravity on it can only sleep resting on something.
            bool resting = _body.IsSleeping()
                ? Physics.gravity.sqrMagnitude > 0.0001f
                : _supported && _body.linearVelocity.magnitude < StillSpeed;
            _stillFor = resting ? _stillFor + Time.fixedDeltaTime : 0f;
            _supported = false;
            if (_stillFor >= StillTime - 0.0001f)
                LandWhereReleased(_supportName ?? "something");
        }

        void OnCollisionStay(Collision collision) => NoteSupport(collision);

        /// <summary>Remember whether this collision touches the object from below, and what with.</summary>
        void NoteSupport(Collision collision)
        {
            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y >= SupportNormalY)
                {
                    _supported = true;
                    _supportName = collision.collider != null ? collision.collider.name : null;
                    return;
                }
            }
        }

        void OnCollisionEnter(Collision collision)
        {
            NoteSupport(collision);
            if (IsWaiting || IsHeld || HasLanded || !HasDrop) return;
            // Placed on a ramp: reaching the slope after the 1 cm gap isn't the end of the run (before 2026-12-24 it
            // was, so measure_object reported a 0.05 s "drop" and nothing about the roll).
            if (StartedOnRamp && Ramp != null && collision.collider == Ramp) return;
            HasLanded = true;
            Ramp = null; // off the ramp now, so a later drop (set_property velocity) is an ordinary one
            ImpactSpeed = collision.relativeVelocity.magnitude;
            if (_clockPending)
            {
                FallTime = Time.time - _releaseTime;
                return;
            }
            float dt = Time.fixedDeltaTime;
            if (StartedOnRamp)
            {
                // A run down a ramp: the sub-step timing and speed correction below assume a free fall, so use the
                // end of the step it was noticed in (within 0.02 s) and the speed at that step's start.
                FallTime = Mathf.Max(0f, _stepTime - _releaseTime + dt);
                return;
            }
            bool exact = TimeIntoStep(collision, out float into);
            FallTime = Mathf.Max(0f, _stepTime - _releaseTime + into + 0.5f * dt);

            // Unity reports the speed from the start of the step, before the last bit of the fall (2-3% low
            // for 2-10 m drops). For a hit on something that isn't moving (the floor, a ramp, a wall), use the
            // speed at the moment of contact instead. Velocity in Unity's stepping is exact at each step's start,
            // so the speed at contact is that velocity plus gravity over the rest of the fall.
            bool hitStill = collision.rigidbody == null || collision.rigidbody.isKinematic;
            if (exact && hitStill)
                ImpactSpeed = (_stepVelocity + Physics.gravity * (into + 0.5f * dt)).magnitude;
        }

        /// <summary>
        /// How far into the latest physics step the object's lowest point reached what it hit, so the fall time
        /// ends at the moment of contact. Physics runs in steps
        /// (0.02 s by default), so a hit is only noticed at the end of a step, and up to about 1 cm early (the
        /// contact offset). Instead of the step's time, this solves for when, within that step, the object
        /// reached the contact. Unity's integration also runs half a step ahead of exact free fall, so the
        /// half step is added back. In a test of Unity's stepping this matched sqrt(2h/g) within 1 ms
        /// for 0.5 to 25 m drops.
        /// </summary>
        /// <returns>Whether the time into the step was solved; otherwise <paramref name="into"/> is the whole step.</returns>
        bool TimeIntoStep(Collision collision, out float into)
        {
            float dt = Time.fixedDeltaTime;
            into = dt; // fallback: the whole step
            if (collision.contactCount > 0)
            {
                float lowestContact = float.MaxValue;
                for (int i = 0; i < collision.contactCount; i++)
                    lowestContact = Mathf.Min(lowestContact, collision.GetContact(i).point.y);
                float drop = _stepHeight - (lowestContact - floorY); // how far its bottom had left to fall
                float g = -Physics.gravity.y;
                float v = -_stepVelocity.y;                          // downward speed at the step's start
                float t = float.NaN;
                if (Mathf.Abs(g) > 0.0001f)
                {
                    float disc = v * v + 2f * g * drop;
                    if (disc >= 0f) t = (-v + Mathf.Sqrt(disc)) / g;
                }
                else if (v > 0.0001f)
                {
                    t = drop / v;
                }
                if (!float.IsNaN(t) && t >= 0f && t <= dt)
                {
                    into = t;
                    return true;
                }
            }
            return false;
        }
    }
}
