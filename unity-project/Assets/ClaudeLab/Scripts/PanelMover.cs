using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ClaudeLab
{
    /// <summary>
    /// Adds a "Grab here to move" bar along the bottom of a world-space panel. Grabbing the bar with a
    /// controller ray, a hand, or the simulator moves the whole panel; it stays upright and turns to face
    /// the viewer. Only the bar has a collider, so pointing at buttons still presses them.
    /// It can also come to the student: the left controller's X button (B on the keyboard in the Editor) brings it
    /// in front of them, and if they walk far away from it, it glides over by itself.
    /// ClaudeLabPanel adds this at Play time when its Movable box is ticked.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class PanelMover : MonoBehaviour
    {
        public float handleHeight = 40f;
        public Color handleColor = new Color(0.30f, 0.34f, 0.42f);
        public Color handleTextColor = new Color(0.85f, 0.88f, 0.92f);

        [Tooltip("While moving, keep the panel upright and turned toward the viewer.")]
        public bool faceViewer = true;

        [Header("Bringing it back")]
        [Tooltip("Controller button that brings the panel in front of the student. The default is X on the left " +
                 "controller, which the XRI default input actions leave free. Empty turns it off.")]
        public string summonButton = "<XRController>{LeftHand}/{PrimaryButton}";
        [Tooltip("Keyboard key that does the same in the Editor (the XR simulator doesn't use B).")]
        public Key summonKey = Key.B;
        [Tooltip("When the student is farther than Follow Distance from the panel for Follow Delay seconds, " +
                 "the panel glides back to them by itself. Useful with hand tracking, where there's no X button.")]
        public bool followWhenFar = true;
        [Range(1.5f, 6f)] public float followDistance = 3f;
        [Range(0f, 5f)] public float followDelay = 1.5f;
        [Tooltip("Where the panel arrives: this far from the head, this many degrees to the left of where the " +
                 "student is looking (the same spot new panels start in), so it doesn't block the experiment.")]
        public float summonDistance = 1.1f;
        [Range(0f, 90f)] public float summonAngleLeft = 45f;
        [Tooltip("Seconds the glide takes.")]
        public float glideSeconds = 0.35f;
        [Tooltip("Where the panel's center sits when it comes back at a new height: this far below eye level.")]
        public float readingHeightBelowEyes = 0.15f;
        [Tooltip("When it comes back, the panel keeps its height if that's within this many meters of the reading " +
                 "height; otherwise it moves to the reading height.")]
        [Range(0.2f, 2f)] public float keepHeightWithin = 0.6f;
        [Tooltip("The panel also follows when it's this many meters above or below the reading height, even if " +
                 "it's close sideways (sent into the sky, say). Larger than Keep Height Within so crouching to look " +
                 "at an experiment doesn't set it off.")]
        [Range(0.5f, 3f)] public float followHeightOff = 1.2f;

        XRGrabInteractable _grab;
        BoxCollider _collider;
        RectTransform _handle;
        InputAction _summonAction;
        float _farSince = -1f;
        bool _gliding;
        Vector3 _glideFrom, _glideTo;
        Quaternion _glideFromRot, _glideToRot;
        float _glideStart;

        void Awake()
        {
            _handle = CreateHandle();

            // The collider must exist before XRGrabInteractable wakes up: it collects its colliders then.
            _collider = _handle.gameObject.AddComponent<BoxCollider>();

            var body = GetComponent<Rigidbody>();
            if (body == null) body = gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            _grab = gameObject.AddComponent<XRGrabInteractable>();
            _grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            _grab.trackRotation = false; // we turn it to face the viewer instead of copying the controller's tilt
            _grab.trackScale = false;
            _grab.throwOnDetach = false;
            _grab.useDynamicAttach = true; // keeps the grab point where the ray hit, so the panel doesn't jump
        }

        void Start()
        {
            // Size the collider to the bar once the panel's layout has placed it.
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);
            Rect r = _handle.rect;
            _collider.center = new Vector3(r.center.x, r.center.y, 0f);
            _collider.size = new Vector3(r.width, r.height, 20f); // canvas units; 20 = 2 cm deep
        }

        void OnEnable()
        {
            if (string.IsNullOrEmpty(summonButton)) return;
            _summonAction = new InputAction("Summon Claude Lab panel", InputActionType.Button, summonButton);
            _summonAction.performed += OnSummonPressed;
            _summonAction.Enable();
        }

        void OnDisable()
        {
            if (_summonAction == null) return;
            _summonAction.performed -= OnSummonPressed;
            _summonAction.Dispose();
            _summonAction = null;
        }

        void OnSummonPressed(InputAction.CallbackContext _) => Summon();

        void Update()
        {
            // The typed-input box disables the keyboard while it has focus, so typing a "b" there doesn't summon.
            var kb = Keyboard.current;
            if (kb != null && summonKey != Key.None && kb[summonKey].wasPressedThisFrame) Summon();

            var cam = Camera.main;
            if (!followWhenFar || cam == null || _gliding || (_grab != null && _grab.isSelected))
            {
                _farSince = -1f;
                return;
            }
            Vector3 apart = Vector3.ProjectOnPlane(transform.position - cam.transform.position, Vector3.up);
            float offHeight = Mathf.Abs(transform.position.y - ReadingHeight(cam.transform.position));
            if (apart.magnitude <= followDistance && offHeight <= followHeightOff)
            {
                _farSince = -1f;
                return;
            }
            if (_farSince < 0f) _farSince = Time.unscaledTime;
            else if (Time.unscaledTime - _farSince >= followDelay) Summon();
        }

        /// <summary>Glide the panel to the student's left front, facing them. Also on the ⋮ menu in Play mode.</summary>
        [ContextMenu("Bring Panel To Viewer")]
        public void Summon()
        {
            _farSince = -1f;
            var cam = Camera.main;
            if (cam == null || (_grab != null && _grab.isSelected)) return;

            Vector3 head = cam.transform.position;
            Vector3 fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
            if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.ProjectOnPlane(cam.transform.up, Vector3.up); // looking straight down
            if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.forward;
            Vector3 dir = Quaternion.AngleAxis(-summonAngleLeft, Vector3.up) * fwd.normalized;

            Vector3 to = head + dir * summonDistance;
            // Keep the height the panel was given if it's a sensible reading height; a panel sent into the sky or
            // the floor comes back just below eye level instead.
            float reading = ReadingHeight(head);
            to.y = Mathf.Abs(transform.position.y - reading) <= keepHeightWithin ? transform.position.y : reading;
            // A world-space canvas is read from behind its +Z, so point +Z away from the viewer.
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);

            _glideFrom = transform.position;
            _glideFromRot = transform.rotation;
            _glideTo = to;
            _glideToRot = rot;
            _glideStart = Time.unscaledTime;
            _gliding = true;
        }

        float ReadingHeight(Vector3 head) => head.y - readingHeightBelowEyes;

        void LateUpdate()
        {
            if (_gliding)
            {
                if (_grab != null && _grab.isSelected)
                {
                    _gliding = false; // the student grabbed it mid-glide: let them have it
                }
                else
                {
                    float t = glideSeconds <= 0f ? 1f : Mathf.Clamp01((Time.unscaledTime - _glideStart) / glideSeconds);
                    float eased = t * t * (3f - 2f * t);
                    transform.SetPositionAndRotation(Vector3.Lerp(_glideFrom, _glideTo, eased),
                                                     Quaternion.Slerp(_glideFromRot, _glideToRot, eased));
                    if (t >= 1f) _gliding = false;
                    return;
                }
            }

            if (!faceViewer || _grab == null || !_grab.isSelected) return;
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 away = Vector3.ProjectOnPlane(transform.position - cam.transform.position, Vector3.up);
            if (away.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(away.normalized, Vector3.up); // canvas front faces the camera
        }

        RectTransform CreateHandle()
        {
            var go = new GameObject("Move Handle", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            // Default layer, not UI: the grab ray's physics raycast may skip the UI layer.
            go.layer = 0;
            go.transform.SetParent(transform, false);
            go.transform.SetAsLastSibling();
            var image = go.GetComponent<Image>();
            image.color = handleColor;
            image.raycastTarget = false; // UI clicks pass through; grabbing uses the collider
            go.GetComponent<LayoutElement>().preferredHeight = handleHeight;

            var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.layer = go.layer;
            label.transform.SetParent(go.transform, false);
            var rt = (RectTransform)label.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var tmp = label.GetComponent<TextMeshProUGUI>();
            tmp.text = "= Grab here to move (X brings it back) =";
            tmp.fontSize = 20f;
            tmp.color = handleTextColor;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            return (RectTransform)go.transform;
        }
    }
}
