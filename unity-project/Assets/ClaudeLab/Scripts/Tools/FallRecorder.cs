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

        /// <summary>An object released with its bottom this close to the floor counts as already landed.</summary>
        const float OnFloor = 0.005f;

        Rigidbody _body;
        Collider _collider;
        float _releaseTime;
        bool _clockPending;     // the drop started; its clock starts at the next physics step
        float _stepTime;        // state at the start of the latest physics step of this drop
        float _stepHeight;
        Vector3 _stepVelocity;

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

            // Already on the floor and not launched upward: it has landed, a 0 m drop. It was touching the floor
            // before the drop started, so OnCollisionEnter will never come.
            if (ReleaseHeight <= OnFloor && _body.linearVelocity.y <= 0.01f)
            {
                HasLanded = true;
                _clockPending = false;
            }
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
        }

        void OnCollisionEnter(Collision collision)
        {
            if (IsWaiting || IsHeld || HasLanded || !HasDrop) return;
            HasLanded = true;
            ImpactSpeed = collision.relativeVelocity.magnitude;
            if (_clockPending)
            {
                FallTime = Time.time - _releaseTime;
                return;
            }
            float dt = Time.fixedDeltaTime;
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
        /// How far into the latest physics step the object's lowest point reached what it hit, for the time from
        /// release to the moment the object's lowest point reached what it hit. Physics runs in steps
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
