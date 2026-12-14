using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace CampingEmpire.Core
{
    public enum PresenceChannel
    {
        Gameplay = 1,
        Vehicle = 2,
        Planner = 3,
        Ui = 4
    }

    public enum PresenceAction
    {
        MoveForward = 1,
        MoveBackward = 2,
        MoveLeft = 3,
        MoveRight = 4,
        Run = 5,
        Interact = 6,
        LookX = 7,
        LookY = 8,
        UiSubmit = 9,
        UiCancel = 10
    }

    /// <summary>Horizontal body position in centimeters and look angles in millidegrees.</summary>
    public readonly struct BodyPose
    {
        public long XCentimeters { get; }
        public long ZCentimeters { get; }
        public int YawMillidegrees { get; }
        public int PitchMillidegrees { get; }
        public int FieldOfViewMillidegrees { get; }

        public BodyPose(long xCentimeters, long zCentimeters, int yawMillidegrees, int pitchMillidegrees, int fieldOfViewMillidegrees)
        {
            PlayerPresence.RequireFieldOfView(fieldOfViewMillidegrees);
            XCentimeters = xCentimeters;
            ZCentimeters = zCentimeters;
            YawMillidegrees = PlayerPresence.WrapYaw(yawMillidegrees);
            PitchMillidegrees = PlayerPresence.ClampPitch(pitchMillidegrees);
            FieldOfViewMillidegrees = fieldOfViewMillidegrees;
        }
    }

    public readonly struct MoveIntent
    {
        public int ForwardPerMille { get; }
        public int StrafePerMille { get; }
        public int LookYawMillidegrees { get; }
        public int LookPitchMillidegrees { get; }
        public bool Run { get; }

        public MoveIntent(int forwardPerMille, int strafePerMille, int lookYawMillidegrees, int lookPitchMillidegrees, bool run)
        {
            RequirePerMille(forwardPerMille, nameof(forwardPerMille));
            RequirePerMille(strafePerMille, nameof(strafePerMille));
            RequireLook(lookYawMillidegrees);
            RequireLook(lookPitchMillidegrees);
            ForwardPerMille = forwardPerMille;
            StrafePerMille = strafePerMille;
            LookYawMillidegrees = lookYawMillidegrees;
            LookPitchMillidegrees = lookPitchMillidegrees;
            Run = run;
        }

        private static void RequirePerMille(int value, string name)
        {
            if (value < -1000 || value > 1000)
                throw new InvalidDataException("Move input must be between -1000 and 1000.");
        }

        private static void RequireLook(int value)
        {
            if (value < -PlayerPresence.MaximumLookDeltaMillidegrees || value > PlayerPresence.MaximumLookDeltaMillidegrees)
                throw new InvalidDataException("Look input exceeds the limit.");
        }
    }

    /// <summary>Axis-aligned solid in the horizontal plane. The body cannot pass through it.</summary>
    public readonly struct SolidBox
    {
        public long MinX { get; }
        public long MaxX { get; }
        public long MinZ { get; }
        public long MaxZ { get; }

        public SolidBox(long minX, long maxX, long minZ, long maxZ)
        {
            if (minX > maxX || minZ > maxZ)
                throw new InvalidDataException("Solid bounds must be ordered.");
            MinX = minX;
            MaxX = maxX;
            MinZ = minZ;
            MaxZ = maxZ;
        }
    }

    public readonly struct Interactable
    {
        public string Id { get; }
        public long XCentimeters { get; }
        public long YCentimeters { get; }
        public long ZCentimeters { get; }
        public bool Enabled { get; }
        public string BlockKey { get; }

        public Interactable(string id, long xCentimeters, long yCentimeters, long zCentimeters, bool enabled, string blockKey)
        {
            if (!ModIdentity.IsValidId(id))
                throw new InvalidDataException("Interaction ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (!enabled && string.IsNullOrEmpty(blockKey))
                throw new InvalidDataException("A blocked interaction needs a reason key.");
            Id = id;
            XCentimeters = xCentimeters;
            YCentimeters = yCentimeters;
            ZCentimeters = zCentimeters;
            Enabled = enabled;
            BlockKey = blockKey ?? string.Empty;
        }
    }

    public readonly struct InteractionPrompt
    {
        public string TargetId { get; }
        public string TextKey { get; }
        public bool CanUse { get; }

        public InteractionPrompt(string targetId, string textKey, bool canUse)
        {
            TargetId = targetId;
            TextKey = textKey;
            CanUse = canUse;
        }
    }

    /// <summary>Look vector scaled by one million. Yaw 0 and pitch 0 point along positive Z.</summary>
    public readonly struct LookDirection
    {
        public const int Scale = 1_000_000;

        public int X { get; }
        public int Y { get; }
        public int Z { get; }

        private LookDirection(int x, int y, int z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static LookDirection From(int yawMillidegrees, int pitchMillidegrees)
        {
            int horizontal = CosUnit(pitchMillidegrees);
            int x = (int)((long)SinUnit(yawMillidegrees) * horizontal / Scale);
            int y = SinUnit(pitchMillidegrees);
            int z = (int)((long)CosUnit(yawMillidegrees) * horizontal / Scale);
            return new LookDirection(x, y, z);
        }

        private static int CosUnit(int millidegrees) => SinUnit(millidegrees + 90_000);

        private static int SinUnit(int millidegrees)
        {
            int angle = PlayerPresence.WrapYaw(millidegrees);
            int sign = 1;
            if (angle > 180_000)
            {
                angle = 360_000 - angle;
                sign = -1;
            }

            if (angle > 90_000)
                angle = 180_000 - angle;
            int degree = (angle + 500) / 1000;
            if (degree > 90)
                degree = 90;
            return sign * SineMillions[degree];
        }

        // Millions of sine for whole degrees 0..90. sin(30) = 500000 and sin(45) = 707107.
        private static readonly int[] SineMillions =
        {
            0, 17452, 34899, 52336, 69756, 87156, 104528, 121869, 139173, 156434,
            173648, 190809, 207912, 224951, 241922, 258819, 275637, 292372, 309017, 325568,
            342020, 358368, 374607, 390731, 406737, 422618, 438371, 453990, 469472, 484810,
            500000, 515038, 529919, 544639, 559193, 573576, 587785, 601815, 615661, 629320,
            642788, 656059, 669131, 681998, 694658, 707107, 719340, 731354, 743145, 754710,
            766044, 777146, 788011, 798636, 809017, 819152, 829038, 838671, 848048, 857167,
            866025, 874620, 882948, 891007, 898794, 906308, 913545, 920505, 927184, 933580,
            939693, 945519, 951057, 956305, 961262, 965926, 970296, 974370, 978148, 981627,
            984808, 987688, 990268, 992546, 994522, 996195, 997564, 998630, 999391, 999848,
            1000000
        };
    }

    /// <summary>Keyboard and mouse paths for the four presence maps. Vehicle and planner actions stay later packages.</summary>
    public sealed class ControlBindings
    {
        private static readonly Regex PathPattern = new Regex(@"\A<(Keyboard|Mouse)>/[A-Za-z0-9/]{1,48}\z", RegexOptions.CultureInvariant);
        private readonly string[] paths;

        private ControlBindings(string[] paths) => this.paths = paths;

        public static ControlBindings Defaults { get; } = new ControlBindings(DefaultPaths());

        public string Path(PresenceAction action)
        {
            RequireAction(action);
            return paths[(int)action];
        }

        public ControlBindings Rebind(PresenceAction action, string path)
        {
            RequireAction(action);
            if (path == null)
                throw new ArgumentNullException(nameof(path));
            if (string.IsNullOrWhiteSpace(path))
                throw new InvalidDataException("Binding path is empty.");
            if (!PathPattern.IsMatch(path))
                throw new InvalidDataException("Binding path is not a keyboard or mouse control.");

            for (int i = 1; i < paths.Length; i++)
            {
                if (i != (int)action && string.Equals(paths[i], path, StringComparison.Ordinal))
                    throw new InvalidDataException("Binding path is already used.");
            }

            var copy = (string[])paths.Clone();
            copy[(int)action] = path;
            return new ControlBindings(copy);
        }

        private static string[] DefaultPaths()
        {
            var paths = new string[11];
            paths[(int)PresenceAction.MoveForward] = "<Keyboard>/w";
            paths[(int)PresenceAction.MoveBackward] = "<Keyboard>/s";
            paths[(int)PresenceAction.MoveLeft] = "<Keyboard>/a";
            paths[(int)PresenceAction.MoveRight] = "<Keyboard>/d";
            paths[(int)PresenceAction.Run] = "<Keyboard>/leftShift";
            paths[(int)PresenceAction.Interact] = "<Keyboard>/e";
            paths[(int)PresenceAction.LookX] = "<Mouse>/delta/x";
            paths[(int)PresenceAction.LookY] = "<Mouse>/delta/y";
            paths[(int)PresenceAction.UiSubmit] = "<Keyboard>/enter";
            paths[(int)PresenceAction.UiCancel] = "<Keyboard>/escape";
            return paths;
        }

        private static void RequireAction(PresenceAction action)
        {
            if (!Enum.IsDefined(typeof(PresenceAction), action))
                throw new InvalidDataException("Unknown input action.");
        }
    }

    public static class InteractionText
    {
        public const string UseKey = "interact.use";
        public const string BlockedKey = "interact.blocked";

        public static string Localize(GameLanguage language, string key)
        {
            if (key == null)
                throw new ArgumentNullException(nameof(key));
            if (language != GameLanguage.German && language != GameLanguage.English)
                throw new InvalidDataException("Unknown interaction language.");

            bool german = language == GameLanguage.German;
            if (key == UseKey)
                return german ? "Benutzen" : "Use";
            if (key == BlockedKey)
                return german ? "Gerade nicht benutzbar" : "Not usable right now";
            throw new InvalidDataException("Unknown interaction text.");
        }
    }

    /// <summary>
    /// On-foot presence. Locomotion uses an explicit step duration and does not advance the simulation clock.
    /// The player has no hunger, thirst, or sleep.
    /// </summary>
    public sealed class PlayerPresence
    {
        public const int EyeHeightCentimeters = 160;
        public const int BodyRadiusCentimeters = 30;
        public const int WalkCentimetersPerSecond = 150;
        public const int RunCentimetersPerSecond = 450;
        public const int DefaultReachCentimeters = 200;
        public const int MaximumReachCentimeters = 500;
        public const int SelectionRadiusCentimeters = 40;
        public const int DefaultFieldOfViewMillidegrees = 75_000;
        public const int MinimumFieldOfViewMillidegrees = 60_000;
        public const int MaximumFieldOfViewMillidegrees = 110_000;
        public const int PitchLimitMillidegrees = 89_000;
        public const int DefaultLookSensitivity = 100;
        public const int MaximumLookSensitivity = 1_000;
        public const int MaximumStepMilliseconds = 1_000;
        public const int MaximumLookDeltaMillidegrees = 180_000;
        public const bool TracksPersonalNeeds = false;

        private PlayerPresence(BodyPose pose, PresenceChannel channel, ControlBindings bindings, int reachCentimeters,
            int lookSensitivity, bool invertLook)
        {
            Pose = pose;
            Channel = channel;
            Bindings = bindings;
            ReachCentimeters = reachCentimeters;
            LookSensitivity = lookSensitivity;
            InvertLook = invertLook;
        }

        public BodyPose Pose { get; }
        public PresenceChannel Channel { get; }
        public ControlBindings Bindings { get; }
        public int ReachCentimeters { get; }
        public int LookSensitivity { get; }
        public bool InvertLook { get; }

        public static PlayerPresence Start() => new PlayerPresence(
            new BodyPose(0, 0, 0, 0, DefaultFieldOfViewMillidegrees),
            PresenceChannel.Gameplay, ControlBindings.Defaults, DefaultReachCentimeters, DefaultLookSensitivity, false);

        public static int RequireFieldOfView(int millidegrees)
        {
            if (millidegrees < MinimumFieldOfViewMillidegrees || millidegrees > MaximumFieldOfViewMillidegrees)
                throw new InvalidDataException("Field of view must be between 60 and 110 degrees.");
            return millidegrees;
        }

        public static int ScaleLook(int deviceUnits, int sensitivity)
        {
            if (sensitivity < 1 || sensitivity > MaximumLookSensitivity)
                throw new InvalidDataException("Look sensitivity exceeds the limit.");
            if (deviceUnits < -10_000 || deviceUnits > 10_000)
                throw new InvalidDataException("Look input exceeds the limit.");
            return deviceUnits * sensitivity;
        }

        public static int ApplyInvert(int scaled, bool invert) => invert ? -scaled : scaled;

        public static bool Allows(PresenceChannel channel, PresenceAction action)
        {
            if (!Enum.IsDefined(typeof(PresenceChannel), channel))
                throw new InvalidDataException("Unknown input channel.");
            if (!Enum.IsDefined(typeof(PresenceAction), action))
                throw new InvalidDataException("Unknown input action.");
            if (action == PresenceAction.UiCancel)
                return true;
            if (channel == PresenceChannel.Gameplay)
                return action != PresenceAction.UiSubmit;
            if (channel == PresenceChannel.Ui)
                return action == PresenceAction.UiSubmit;
            return false;
        }

        public PlayerPresence WithChannel(PresenceChannel channel)
        {
            if (!Enum.IsDefined(typeof(PresenceChannel), channel))
                throw new InvalidDataException("Unknown input channel.");
            return new PlayerPresence(Pose, channel, Bindings, ReachCentimeters, LookSensitivity, InvertLook);
        }

        public PlayerPresence WithBindings(ControlBindings bindings)
        {
            if (bindings == null)
                throw new ArgumentNullException(nameof(bindings));
            return new PlayerPresence(Pose, Channel, bindings, ReachCentimeters, LookSensitivity, InvertLook);
        }

        public PlayerPresence WithFieldOfView(int millidegrees) => new PlayerPresence(
            new BodyPose(Pose.XCentimeters, Pose.ZCentimeters, Pose.YawMillidegrees, Pose.PitchMillidegrees,
                RequireFieldOfView(millidegrees)),
            Channel, Bindings, ReachCentimeters, LookSensitivity, InvertLook);

        public PlayerPresence WithLook(int sensitivity, bool invert)
        {
            if (sensitivity < 1 || sensitivity > MaximumLookSensitivity)
                throw new InvalidDataException("Look sensitivity exceeds the limit.");
            return new PlayerPresence(Pose, Channel, Bindings, ReachCentimeters, sensitivity, invert);
        }

        public PlayerPresence WithPosition(long xCentimeters, long zCentimeters) => new PlayerPresence(
            new BodyPose(xCentimeters, zCentimeters, Pose.YawMillidegrees, Pose.PitchMillidegrees, Pose.FieldOfViewMillidegrees),
            Channel, Bindings, ReachCentimeters, LookSensitivity, InvertLook);

        public PlayerPresence Step(MoveIntent intent, int durationMilliseconds, IReadOnlyList<SolidBox> solids)
        {
            if (durationMilliseconds <= 0)
                throw new InvalidDataException("Step duration must be positive.");
            if (durationMilliseconds > MaximumStepMilliseconds)
                throw new InvalidDataException("Step duration exceeds the limit.");
            if (solids == null)
                throw new ArgumentNullException(nameof(solids));
            if (Channel != PresenceChannel.Gameplay)
                return this;

            int yaw = WrapYaw(Pose.YawMillidegrees + intent.LookYawMillidegrees);
            int pitch = ClampPitch(Pose.PitchMillidegrees + intent.LookPitchMillidegrees);
            long distance = Distance(intent, durationMilliseconds);
            LookDirection facing = LookDirection.From(yaw, 0);
            long dx = 0;
            long dz = 0;
            if (distance > 0)
            {
                long wishX = (long)facing.X * intent.ForwardPerMille / 1000 + (long)facing.Z * intent.StrafePerMille / 1000;
                long wishZ = (long)facing.Z * intent.ForwardPerMille / 1000 - (long)facing.X * intent.StrafePerMille / 1000;
                long length = SquareRoot(wishX * wishX + wishZ * wishZ);
                if (length > 0)
                {
                    dx = distance * wishX / length;
                    dz = distance * wishZ / length;
                }
            }

            var boxes = new SolidBox[solids.Count];
            for (int i = 0; i < boxes.Length; i++)
                boxes[i] = solids[i];
            long x = CollideAxis(Pose.XCentimeters, dx, Pose.ZCentimeters, true, boxes);
            long z = CollideAxis(Pose.ZCentimeters, dz, x, false, boxes);
            return new PlayerPresence(new BodyPose(x, z, yaw, pitch, Pose.FieldOfViewMillidegrees),
                Channel, Bindings, ReachCentimeters, LookSensitivity, InvertLook);
        }

        public InteractionPrompt Probe(IReadOnlyList<Interactable> targets)
        {
            if (targets == null)
                throw new ArgumentNullException(nameof(targets));
            if (!Allows(Channel, PresenceAction.Interact))
                return new InteractionPrompt(null, null, false);

            LookDirection look = LookDirection.From(Pose.YawMillidegrees, Pose.PitchMillidegrees);
            string bestId = null;
            string bestKey = null;
            bool bestUse = false;
            long bestAlong = long.MaxValue;
            foreach (Interactable target in targets)
            {
                long ox = target.XCentimeters - Pose.XCentimeters;
                long oy = target.YCentimeters - EyeHeightCentimeters;
                long oz = target.ZCentimeters - Pose.ZCentimeters;
                if (ox > ReachCentimeters || ox < -ReachCentimeters || oy > ReachCentimeters || oy < -ReachCentimeters
                    || oz > ReachCentimeters || oz < -ReachCentimeters)
                    continue;

                long along = ox * look.X + oy * look.Y + oz * look.Z;
                if (along <= 0)
                    continue;
                long distanceSquared = ox * ox + oy * oy + oz * oz;
                long reachSquared = (long)ReachCentimeters * ReachCentimeters;
                if (distanceSquared > reachSquared)
                    continue;
                long scaleSquared = (long)LookDirection.Scale * LookDirection.Scale;
                long lateral = distanceSquared * scaleSquared - along * along;
                long radius = (long)SelectionRadiusCentimeters * SelectionRadiusCentimeters * scaleSquared;
                if (lateral > radius)
                    continue;
                if (bestId != null && (along > bestAlong || (along == bestAlong && string.CompareOrdinal(target.Id, bestId) >= 0)))
                    continue;

                bestAlong = along;
                bestId = target.Id;
                bestUse = target.Enabled && string.IsNullOrEmpty(target.BlockKey);
                bestKey = bestUse ? InteractionText.UseKey : (string.IsNullOrEmpty(target.BlockKey) ? InteractionText.BlockedKey : target.BlockKey);
            }

            return bestId == null
                ? new InteractionPrompt(null, null, false)
                : new InteractionPrompt(bestId, bestKey, bestUse);
        }

        public string Use(InteractionPrompt prompt)
        {
            if (!Allows(Channel, PresenceAction.Interact) || prompt.TargetId == null)
                throw new InvalidDataException("No interaction target is in range.");
            if (!prompt.CanUse)
                throw new InvalidDataException("Interaction target is not usable.");
            return prompt.TargetId;
        }

        internal static int WrapYaw(int millidegrees)
        {
            int wrapped = millidegrees % 360_000;
            return wrapped < 0 ? wrapped + 360_000 : wrapped;
        }

        internal static int ClampPitch(int millidegrees)
        {
            if (millidegrees < -PitchLimitMillidegrees)
                return -PitchLimitMillidegrees;
            if (millidegrees > PitchLimitMillidegrees)
                return PitchLimitMillidegrees;
            return millidegrees;
        }

        private static long Distance(MoveIntent intent, int durationMilliseconds)
        {
            long magnitude = SquareRoot((long)intent.ForwardPerMille * intent.ForwardPerMille
                + (long)intent.StrafePerMille * intent.StrafePerMille);
            if (magnitude > 1000)
                magnitude = 1000;
            if (magnitude == 0)
                return 0;
            int speed = intent.Run ? RunCentimetersPerSecond : WalkCentimetersPerSecond;
            return speed * (long)durationMilliseconds / 1000 * magnitude / 1000;
        }

        private static long CollideAxis(long position, long delta, long across, bool alongX, SolidBox[] boxes)
        {
            long next = position + delta;
            if (delta == 0)
                return next;
            int radius = BodyRadiusCentimeters;
            foreach (SolidBox box in boxes)
            {
                long minAlong = (alongX ? box.MinX : box.MinZ) - radius;
                long maxAlong = (alongX ? box.MaxX : box.MaxZ) + radius;
                long minAcross = (alongX ? box.MinZ : box.MinX) - radius;
                long maxAcross = (alongX ? box.MaxZ : box.MaxX) + radius;
                if (across <= minAcross || across >= maxAcross)
                    continue;

                long candidate = next;
                if (delta > 0 && position <= minAlong && next > minAlong)
                    candidate = minAlong;
                else if (delta < 0 && position >= maxAlong && next < maxAlong)
                    candidate = maxAlong;
                else if (position > minAlong && position < maxAlong)
                    candidate = position;
                if (delta > 0 && candidate < next)
                    next = candidate;
                else if (delta < 0 && candidate > next)
                    next = candidate;
            }

            return next;
        }

        private static long SquareRoot(long value)
        {
            if (value < 0)
                throw new InvalidDataException("Move distance overflows.");
            if (value <= 1)
                return value;
            long previous = value;
            long current = (previous + value / previous) >> 1;
            while (current < previous)
            {
                previous = current;
                current = (previous + value / previous) >> 1;
            }

            return previous;
        }
    }
}
