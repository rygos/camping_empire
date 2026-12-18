using System;
using System.Collections.Generic;
using CampingEmpire.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CampingEmpire.UnityAdapters
{
    /// <summary>
    /// Presents <see cref="PlayerPresence"/>. Yaw 0 faces world +Z and positive pitch looks up.
    /// The camera uses the negated pitch because Unity's positive local X looks down.
    /// </summary>
    public sealed class FirstPersonPresence : MonoBehaviour
    {
        private static readonly SolidBox[] NoSolids = Array.Empty<SolidBox>();
        private static readonly Interactable[] NoTargets = Array.Empty<Interactable>();

        private readonly Dictionary<PresenceChannel, InputActionMap> maps = new Dictionary<PresenceChannel, InputActionMap>();
        private PlayerPresence presence;
        private CharacterController body;
        private Camera eyes;
        private InputAction move;
        private InputAction lookX;
        private InputAction lookY;
        private InputAction run;
        private InputAction cancel;
        private GameLanguage language = GameLanguage.German;
        private Action<string> promptSink;

        public PlayerPresence Presence => presence;
        public bool CancelPressed => cancel != null && cancel.WasPressedThisFrame();

        public static FirstPersonPresence Ensure(Camera camera)
        {
            if (camera == null)
                throw new ArgumentNullException(nameof(camera));

            var existing = FindAnyObjectByType<FirstPersonPresence>();
            if (existing != null)
            {
                ConfigureBody(existing.gameObject);
                existing.Bind();
                existing.Attach(camera);
                return existing;
            }

            var player = new GameObject("Player");
            ConfigureBody(player);
            var created = player.GetComponent<FirstPersonPresence>() ?? player.AddComponent<FirstPersonPresence>();
            created.Bind();
            created.Attach(camera);
            return created;
        }

        public InputActionMap Map(PresenceChannel channel)
        {
            if (!maps.TryGetValue(channel, out var map))
                throw new InvalidOperationException("Input map is not built.");
            return map;
        }

        public void Attach(Camera camera)
        {
            if (camera == null)
                throw new ArgumentNullException(nameof(camera));
            eyes = camera;
            camera.transform.SetParent(transform, false);
            ApplyPose();
        }

        public void SetChannel(PresenceChannel channel)
        {
            presence = presence.WithChannel(channel);
            EnableActiveMap();
            UpdateCursor();
        }

        public void SetLanguage(GameLanguage value)
        {
            if (value != GameLanguage.German && value != GameLanguage.English)
                throw new ArgumentOutOfRangeException(nameof(value));
            language = value;
        }

        public void SetPrompt(Action<string> sink) => promptSink = sink;

        public void SetFieldOfView(int millidegrees)
        {
            presence = presence.WithFieldOfView(millidegrees);
            ApplyPose();
        }

        public void Rebind(PresenceAction action, string path)
        {
            presence = presence.WithBindings(presence.Bindings.Rebind(action, path));
            RebuildMaps();
        }

        public PlayerPresence Apply(MoveIntent intent, int durationMilliseconds, IReadOnlyList<SolidBox> solids,
            IReadOnlyList<Interactable> targets)
        {
            presence = presence.Step(intent, durationMilliseconds, solids);
            ApplyPose();
            var prompt = presence.Probe(targets);
            string text = prompt.TargetId == null ? string.Empty : InteractionText.Localize(language, prompt.TextKey);
            promptSink?.Invoke(text);
            return presence;
        }

        private void Awake() => Bind();

        private void Bind()
        {
            if (presence == null)
                presence = PlayerPresence.Start();
            if (body == null)
                body = GetComponent<CharacterController>();
            if (maps.Count == 0)
                RebuildMaps();
        }

        private void Update()
        {
            if (!UnityEngine.Application.isPlaying || presence.Channel != PresenceChannel.Gameplay)
            {
                UpdateCursor();
                return;
            }

            UpdateCursor();
            int duration = (int)Math.Round(Time.deltaTime * 1000.0, MidpointRounding.AwayFromZero);
            if (duration <= 0)
                return;
            if (duration > PlayerPresence.MaximumStepMilliseconds)
                duration = PlayerPresence.MaximumStepMilliseconds;
            Apply(ReadIntent(), duration, NoSolids, NoTargets);
        }

        private void OnDestroy() => DisposeMaps();

        private MoveIntent ReadIntent()
        {
            Vector2 stick = move.ReadValue<Vector2>();
            int yaw = PlayerPresence.ScaleLook(DeviceUnits(lookX.ReadValue<float>()), presence.LookSensitivity);
            int pitch = PlayerPresence.ScaleLook(DeviceUnits(lookY.ReadValue<float>()), presence.LookSensitivity);
            return new MoveIntent(PerMille(stick.y), PerMille(stick.x), yaw,
                PlayerPresence.ApplyInvert(pitch, presence.InvertLook), run.IsPressed());
        }

        private void RebuildMaps()
        {
            DisposeMaps();
            var bindings = presence.Bindings;
            maps.Add(PresenceChannel.Gameplay, BuildGameplayAndRemember(bindings));
            maps.Add(PresenceChannel.Vehicle, new InputActionMap("Vehicle"));
            maps.Add(PresenceChannel.Planner, new InputActionMap("Planner"));
            maps.Add(PresenceChannel.Ui, BuildUi(bindings));
            EnableActiveMap();
        }

        private static InputActionMap BuildGameplay(ControlBindings bindings)
        {
            var map = new InputActionMap("Gameplay");
            var movement = map.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            movement.AddCompositeBinding("2DVector")
                .With("Up", bindings.Path(PresenceAction.MoveForward))
                .With("Down", bindings.Path(PresenceAction.MoveBackward))
                .With("Left", bindings.Path(PresenceAction.MoveLeft))
                .With("Right", bindings.Path(PresenceAction.MoveRight));
            map.AddAction("Run", InputActionType.Button, bindings.Path(PresenceAction.Run));
            map.AddAction("Interact", InputActionType.Button, bindings.Path(PresenceAction.Interact));
            map.AddAction("LookX", InputActionType.Value, bindings.Path(PresenceAction.LookX));
            map.AddAction("LookY", InputActionType.Value, bindings.Path(PresenceAction.LookY));
            map.AddAction("UiCancel", InputActionType.Button, bindings.Path(PresenceAction.UiCancel));
            return map;
        }

        private InputActionMap BuildGameplayAndRemember(ControlBindings bindings)
        {
            var map = BuildGameplay(bindings);
            move = map.FindAction("Move");
            run = map.FindAction("Run");
            lookX = map.FindAction("LookX");
            lookY = map.FindAction("LookY");
            return map;
        }

        private static InputActionMap BuildUi(ControlBindings bindings)
        {
            var map = new InputActionMap("UI");
            map.AddAction("UiSubmit", InputActionType.Button, bindings.Path(PresenceAction.UiSubmit));
            map.AddAction("UiCancel", InputActionType.Button, bindings.Path(PresenceAction.UiCancel));
            return map;
        }

        private void EnableActiveMap()
        {
            cancel = maps[presence.Channel].FindAction("UiCancel");
            foreach (var entry in maps)
            {
                if (entry.Key == presence.Channel)
                    entry.Value.Enable();
                else
                    entry.Value.Disable();
            }
        }

        private void ApplyPose()
        {
            var pose = presence.Pose;
            var position = new Vector3(pose.XCentimeters / 100f, 0f, pose.ZCentimeters / 100f);
            var rotation = Quaternion.Euler(0f, pose.YawMillidegrees / 1000f, 0f);
            if (body != null)
                body.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            if (body != null)
                body.enabled = true;
            if (eyes == null)
                return;
            eyes.transform.localPosition = new Vector3(0f, PlayerPresence.EyeHeightCentimeters / 100f, 0f);
            eyes.transform.localRotation = Quaternion.Euler(-pose.PitchMillidegrees / 1000f, 0f, 0f);
            eyes.fieldOfView = pose.FieldOfViewMillidegrees / 1000f;
        }

        private void UpdateCursor()
        {
            if (!UnityEngine.Application.isPlaying || UnityEngine.Application.isBatchMode)
                return;
            bool capture = UnityEngine.Application.isFocused && presence.Channel == PresenceChannel.Gameplay;
            Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !capture;
        }

        private void DisposeMaps()
        {
            foreach (var map in maps.Values)
            {
                map.Disable();
                map.Dispose();
            }

            maps.Clear();
            move = null;
            lookX = null;
            lookY = null;
            run = null;
            cancel = null;
        }

        private static void ConfigureBody(GameObject player)
        {
            var controller = player.GetComponent<CharacterController>();
            if (controller == null)
                controller = player.AddComponent<CharacterController>();
            // EditMode can hand back a controller whose native body is not live. Play mode configures it.
            if (controller == null)
                return;
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.stepOffset = 0.3f;
        }

        private static int PerMille(float axis)
        {
            int value = (int)Math.Round(axis * 1000.0, MidpointRounding.AwayFromZero);
            if (value < -1000)
                return -1000;
            if (value > 1000)
                return 1000;
            return value;
        }

        private static int DeviceUnits(float value)
        {
            int units = (int)Math.Round(value, MidpointRounding.AwayFromZero);
            if (units < -10_000)
                return -10_000;
            if (units > 10_000)
                return 10_000;
            return units;
        }
    }
}
