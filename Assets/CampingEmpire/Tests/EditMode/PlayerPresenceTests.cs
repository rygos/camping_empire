using System;
using System.IO;
using System.Reflection;
using CampingEmpire.Core;
using CampingEmpire.UnityAdapters;
using NUnit.Framework;
using UnityEngine;

namespace CampingEmpire.Tests
{
    public sealed class PlayerPresenceTests
    {
        [TearDown]
        public void DestroyPresence()
        {
            var found = UnityEngine.Object.FindObjectsByType<FirstPersonPresence>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var presence in found)
            {
                if (presence != null)
                    UnityEngine.Object.DestroyImmediate(presence.gameObject);
            }
        }

        [Test]
        public void WalkOneSecondMovesOneHundredFiftyCentimeters()
        {
            var presence = PlayerPresence.Start();
            var forward = new MoveIntent(1000, 0, 0, 0, false);
            presence = presence.Step(forward, 1000, Array.Empty<SolidBox>());
            Assert.That(presence.Pose.ZCentimeters, Is.EqualTo(150));
            Assert.That(presence.Pose.XCentimeters, Is.EqualTo(0));
            presence = presence.Step(forward, 1000, Array.Empty<SolidBox>());
            Assert.That(presence.Pose.ZCentimeters, Is.EqualTo(300));

            var diagonal = PlayerPresence.Start().Step(new MoveIntent(1000, 1000, 0, 0, false), 1000, Array.Empty<SolidBox>());
            Assert.That(diagonal.Pose.XCentimeters, Is.EqualTo(106));
            Assert.That(diagonal.Pose.ZCentimeters, Is.EqualTo(106));

            var walked = PlayerPresence.Start();
            for (int i = 0; i < 5; i++)
                walked = walked.Step(forward, 1000, Array.Empty<SolidBox>());
            Assert.That(walked.Pose.ZCentimeters, Is.EqualTo(750));
            Assert.That(walked.Channel, Is.EqualTo(PresenceChannel.Gameplay));
            Assert.That(walked.ReachCentimeters, Is.EqualTo(PlayerPresence.DefaultReachCentimeters));
            Assert.That(walked.InvertLook, Is.False);

            var zero = Assert.Throws<InvalidDataException>(() => PlayerPresence.Start().Step(forward, 0, Array.Empty<SolidBox>()));
            var over = Assert.Throws<InvalidDataException>(() => PlayerPresence.Start().Step(forward, 1001, Array.Empty<SolidBox>()));
            Assert.That(zero.Message, Does.Contain("positive"));
            Assert.That(over.Message, Does.Contain("limit"));
            Assert.Throws<ArgumentNullException>(() => PlayerPresence.Start().Step(forward, 1000, null));
        }

        [Test]
        public void RunIsFasterThanWalk()
        {
            var run = PlayerPresence.Start().Step(new MoveIntent(1000, 0, 0, 0, true), 1000, Array.Empty<SolidBox>());
            Assert.That(run.Pose.ZCentimeters, Is.EqualTo(450));
            Assert.That(PlayerPresence.RunCentimetersPerSecond, Is.GreaterThan(PlayerPresence.WalkCentimetersPerSecond));
        }

        [Test]
        public void LookYawTurnsAndPitchClamps()
        {
            var level = LookDirection.From(0, 0);
            Assert.That(level.X, Is.EqualTo(0));
            Assert.That(level.Y, Is.EqualTo(0));
            Assert.That(level.Z, Is.EqualTo(LookDirection.Scale));
            var right = LookDirection.From(90_000, 0);
            Assert.That(right.X, Is.EqualTo(LookDirection.Scale));
            Assert.That(right.Z, Is.EqualTo(0));
            Assert.That(LookDirection.From(0, 45_000).Y, Is.EqualTo(707107));

            var turned = PlayerPresence.Start()
                .Step(new MoveIntent(0, 0, 180_000, 0, false), 1, Array.Empty<SolidBox>())
                .Step(new MoveIntent(0, 0, 180_000, 0, false), 1, Array.Empty<SolidBox>());
            Assert.That(turned.Pose.YawMillidegrees, Is.EqualTo(0));
            var wrapped = PlayerPresence.Start().Step(new MoveIntent(0, 0, -1000, 0, false), 1, Array.Empty<SolidBox>());
            Assert.That(wrapped.Pose.YawMillidegrees, Is.EqualTo(359_000));

            var up = PlayerPresence.Start().Step(new MoveIntent(0, 0, 0, 100_000, false), 1, Array.Empty<SolidBox>());
            var down = PlayerPresence.Start().Step(new MoveIntent(0, 0, 0, -100_000, false), 1, Array.Empty<SolidBox>());
            Assert.That(up.Pose.PitchMillidegrees, Is.EqualTo(89_000));
            Assert.That(down.Pose.PitchMillidegrees, Is.EqualTo(-89_000));

            var facing = PlayerPresence.Start().Step(new MoveIntent(0, 0, 90_000, 0, false), 1, Array.Empty<SolidBox>());
            facing = facing.Step(new MoveIntent(1000, 0, 0, 0, false), 1000, Array.Empty<SolidBox>());
            Assert.That(facing.Pose.XCentimeters, Is.EqualTo(150));
            Assert.That(facing.Pose.ZCentimeters, Is.EqualTo(0));

            Assert.That(PlayerPresence.ScaleLook(10, 100), Is.EqualTo(1000));
            Assert.That(PlayerPresence.ApplyInvert(1000, true), Is.EqualTo(-1000));
            Assert.That(PlayerPresence.ApplyInvert(1000, false), Is.EqualTo(1000));
            Assert.Throws<InvalidDataException>(() => PlayerPresence.ScaleLook(10_001, 100));
            Assert.Throws<InvalidDataException>(() => PlayerPresence.Start().WithLook(0, false));
        }

        [Test]
        public void FieldOfViewRejectsOutOfRange()
        {
            Assert.That(PlayerPresence.Start().WithFieldOfView(75_000).Pose.FieldOfViewMillidegrees, Is.EqualTo(75_000));
            Assert.That(PlayerPresence.Start().WithFieldOfView(110_000).Pose.FieldOfViewMillidegrees, Is.EqualTo(110_000));
            var low = Assert.Throws<InvalidDataException>(() => PlayerPresence.Start().WithFieldOfView(59_000));
            var high = Assert.Throws<InvalidDataException>(() => PlayerPresence.Start().WithFieldOfView(110_001));
            Assert.That(low.Message, Does.Contain("60").And.Contain("110"));
            Assert.That(high.Message, Does.Contain("60").And.Contain("110"));
        }

        [Test]
        public void RebindReplacesAndRejectsDuplicate()
        {
            Assert.That(ControlBindings.Defaults.Path(PresenceAction.Interact), Is.EqualTo("<Keyboard>/e"));
            Assert.That(ControlBindings.Defaults.Path(PresenceAction.LookX), Is.Not.EqualTo(ControlBindings.Defaults.Path(PresenceAction.LookY)));
            var duplicate = Assert.Throws<InvalidDataException>(() => ControlBindings.Defaults.Rebind(PresenceAction.MoveForward, "<Keyboard>/e"));
            var changed = ControlBindings.Defaults.Rebind(PresenceAction.Interact, "<Keyboard>/f");
            Assert.That(changed.Path(PresenceAction.Interact), Is.EqualTo("<Keyboard>/f"));
            Assert.That(ControlBindings.Defaults.Path(PresenceAction.Interact), Is.EqualTo("<Keyboard>/e"));
            var empty = Assert.Throws<InvalidDataException>(() => ControlBindings.Defaults.Rebind(PresenceAction.Interact, " "));
            var invalid = Assert.Throws<InvalidDataException>(() => ControlBindings.Defaults.Rebind(PresenceAction.Interact, "keyboard/e"));
            Assert.That(duplicate.Message, Does.Contain("already used"));
            Assert.That(empty.Message, Does.Contain("empty"));
            Assert.That(invalid.Message, Does.Contain("not a keyboard or mouse control"));
            Assert.Throws<ArgumentNullException>(() => ControlBindings.Defaults.Rebind(PresenceAction.Interact, null));
            Assert.That(changed.Rebind(PresenceAction.Interact, "<Keyboard>/f").Path(PresenceAction.Interact), Is.EqualTo("<Keyboard>/f"));
        }

        [Test]
        public void InteractionOnlyWithinReachAndForward()
        {
            var presence = PlayerPresence.Start();
            var ahead = new Interactable("post", 0, PlayerPresence.EyeHeightCentimeters, 150, true, "");
            var behind = new Interactable("rear", 0, PlayerPresence.EyeHeightCentimeters, -40, true, "");
            var beside = new Interactable("side", 80, PlayerPresence.EyeHeightCentimeters, 100, true, "");
            var blocked = new Interactable("pump", 0, PlayerPresence.EyeHeightCentimeters, 100, false, InteractionText.BlockedKey);
            var hit = presence.Probe(new[] { ahead, behind, beside });
            Assert.That(hit.TargetId, Is.EqualTo("post"));
            Assert.That(hit.CanUse, Is.True);
            Assert.That(hit.TextKey, Is.EqualTo(InteractionText.UseKey));
            Assert.That(presence.Use(hit), Is.EqualTo("post"));
            Assert.That(presence.Probe(new[] { behind }).TargetId, Is.Null);
            Assert.That(presence.Probe(new[] { beside }).TargetId, Is.Null);

            var denied = presence.Probe(new[] { blocked });
            Assert.That(denied.TargetId, Is.EqualTo("pump"));
            Assert.That(denied.CanUse, Is.False);
            Assert.That(denied.TextKey, Is.EqualTo(InteractionText.BlockedKey));
            var unusable = Assert.Throws<InvalidDataException>(() => presence.Use(denied));
            Assert.That(unusable.Message, Does.Contain("not usable"));
            var missing = Assert.Throws<InvalidDataException>(() => presence.Use(presence.Probe(new[] { behind })));
            Assert.That(missing.Message, Does.Contain("in range"));

            var hidden = presence.WithChannel(PresenceChannel.Ui).Probe(new[] { ahead });
            Assert.That(hidden.TargetId, Is.Null);

            var low = new Interactable("low-post", 0, 60, 100, true, "");
            Assert.That(presence.Probe(new[] { low }).TargetId, Is.Null);
            var dipped = presence.Step(new MoveIntent(0, 0, 0, -45_000, false), 1, Array.Empty<SolidBox>());
            Assert.That(dipped.Probe(new[] { low }).TargetId, Is.EqualTo("low-post"));

            var tie = presence.Probe(new[]
            {
                new Interactable("b-post", 0, PlayerPresence.EyeHeightCentimeters, 120, true, ""),
                new Interactable("a-post", 0, PlayerPresence.EyeHeightCentimeters, 120, true, "")
            });
            Assert.That(tie.TargetId, Is.EqualTo("a-post"));
            Assert.Throws<InvalidDataException>(() => new Interactable("Bad", 0, 0, 0, true, ""));
        }

        [Test]
        public void UiChannelBlocksMoveAndInteract()
        {
            Assert.That(PlayerPresence.Allows(PresenceChannel.Gameplay, PresenceAction.MoveForward), Is.True);
            Assert.That(PlayerPresence.Allows(PresenceChannel.Gameplay, PresenceAction.Interact), Is.True);
            Assert.That(PlayerPresence.Allows(PresenceChannel.Gameplay, PresenceAction.UiSubmit), Is.False);
            Assert.That(PlayerPresence.Allows(PresenceChannel.Gameplay, PresenceAction.UiCancel), Is.True);
            Assert.That(PlayerPresence.Allows(PresenceChannel.Ui, PresenceAction.UiSubmit), Is.True);
            Assert.That(PlayerPresence.Allows(PresenceChannel.Ui, PresenceAction.Interact), Is.False);
            Assert.That(PlayerPresence.Allows(PresenceChannel.Ui, PresenceAction.UiCancel), Is.True);
            Assert.That(PlayerPresence.Allows(PresenceChannel.Vehicle, PresenceAction.MoveForward), Is.False);
            Assert.That(PlayerPresence.Allows(PresenceChannel.Vehicle, PresenceAction.UiCancel), Is.True);
            Assert.That(PlayerPresence.Allows(PresenceChannel.Planner, PresenceAction.Interact), Is.False);

            var intent = new MoveIntent(1000, 0, 10_000, 5_000, true);
            var ui = PlayerPresence.Start().WithChannel(PresenceChannel.Ui);
            var vehicle = PlayerPresence.Start().WithChannel(PresenceChannel.Vehicle);
            Assert.That(ReferenceEquals(ui.Step(intent, 1000, Array.Empty<SolidBox>()), ui), Is.True);
            Assert.That(vehicle.Step(intent, 1000, Array.Empty<SolidBox>()).Pose.ZCentimeters, Is.EqualTo(0));
            Assert.That(vehicle.Step(intent, 1000, Array.Empty<SolidBox>()).Pose.YawMillidegrees, Is.EqualTo(0));
        }

        [Test]
        public void WallStopsForwardButAllowsStrafe()
        {
            var wall = new[] { new SolidBox(-100, 100, 100, 200) };
            var stopped = PlayerPresence.Start().Step(new MoveIntent(1000, 0, 0, 0, false), 1000, wall);
            Assert.That(stopped.Pose.ZCentimeters, Is.EqualTo(70));
            Assert.That(stopped.Pose.XCentimeters, Is.EqualTo(0));
            var along = stopped.Step(new MoveIntent(0, 1000, 0, 0, false), 1000, wall);
            Assert.That(along.Pose.ZCentimeters, Is.EqualTo(70));
            Assert.That(along.Pose.XCentimeters, Is.EqualTo(150));
        }

        [Test]
        public void NoPersonalNeedsOnThePresence()
        {
            foreach (var member in typeof(PlayerPresence).GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static))
            {
                string name = member.Name.ToLowerInvariant();
                Assert.That(name, Does.Not.Contain("hunger"));
                Assert.That(name, Does.Not.Contain("thirst"));
                Assert.That(name, Does.Not.Contain("sleep"));
                Assert.That(name, Does.Not.Contain("stamina"));
                Assert.That(name, Does.Not.Contain("fatigue"));
                Assert.That(name, Does.Not.Contain("bladder"));
            }

            Assert.That(PlayerPresence.TracksPersonalNeeds, Is.False);
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));
        }

        [Test]
        public void PromptLocalizesGermanAndEnglish()
        {
            Assert.That(InteractionText.Localize(GameLanguage.German, InteractionText.UseKey), Is.EqualTo("Benutzen"));
            Assert.That(InteractionText.Localize(GameLanguage.English, InteractionText.UseKey), Is.EqualTo("Use"));
            Assert.That(InteractionText.Localize(GameLanguage.German, InteractionText.BlockedKey), Is.EqualTo("Gerade nicht benutzbar"));
            Assert.That(InteractionText.Localize(GameLanguage.English, InteractionText.BlockedKey), Is.EqualTo("Not usable right now"));
            var unknown = Assert.Throws<InvalidDataException>(() => InteractionText.Localize(GameLanguage.German, "interact.other"));
            Assert.That(unknown.Message, Does.Contain("Unknown interaction text"));
            Assert.Throws<ArgumentNullException>(() => InteractionText.Localize(GameLanguage.German, null));
        }

        [Test]
        public void MapsFollowTheActiveChannel()
        {
            var body = Spawn();
            Assert.That(body.Map(PresenceChannel.Gameplay).name, Is.EqualTo("Gameplay"));
            Assert.That(body.Map(PresenceChannel.Vehicle).name, Is.EqualTo("Vehicle"));
            Assert.That(body.Map(PresenceChannel.Planner).name, Is.EqualTo("Planner"));
            Assert.That(body.Map(PresenceChannel.Ui).name, Is.EqualTo("UI"));
            Assert.That(body.Map(PresenceChannel.Gameplay).enabled, Is.True);
            Assert.That(body.Map(PresenceChannel.Ui).enabled, Is.False);

            body.SetChannel(PresenceChannel.Ui);
            Assert.That(body.Map(PresenceChannel.Gameplay).enabled, Is.False);
            Assert.That(body.Map(PresenceChannel.Ui).enabled, Is.True);
            Assert.That(body.Map(PresenceChannel.Vehicle).enabled, Is.False);
            Assert.That(body.Presence.Channel, Is.EqualTo(PresenceChannel.Ui));
        }

        [Test]
        public void ApplyMovesOnlyInGameplayAndFacesTheCoreYaw()
        {
            var body = Spawn();
            var camera = body.GetComponentInChildren<Camera>();
            var moved = body.Apply(new MoveIntent(1000, 0, 0, 0, false), 1000, Array.Empty<SolidBox>(), Array.Empty<Interactable>());
            Assert.That(moved.Pose.ZCentimeters, Is.EqualTo(150));
            Assert.That(body.transform.position.z, Is.EqualTo(1.5f).Within(0.001f));
            Assert.That(Vector3.Dot(body.transform.forward, Vector3.forward), Is.GreaterThan(0.99f));
            Assert.That(camera.transform.localPosition.y, Is.EqualTo(1.6f).Within(0.001f));

            var looked = body.Apply(new MoveIntent(0, 0, 0, 10_000, false), 1, Array.Empty<SolidBox>(), Array.Empty<Interactable>());
            Assert.That(looked.Pose.PitchMillidegrees, Is.EqualTo(10_000));
            float eulerX = camera.transform.localEulerAngles.x;
            if (eulerX > 180f)
                eulerX -= 360f;
            Assert.That(eulerX, Is.EqualTo(-10f).Within(0.05f));

            body.SetChannel(PresenceChannel.Ui);
            var blocked = body.Apply(new MoveIntent(1000, 0, 20_000, 0, true), 1000, Array.Empty<SolidBox>(), Array.Empty<Interactable>());
            Assert.That(blocked.Pose.ZCentimeters, Is.EqualTo(150));
            Assert.That(blocked.Pose.YawMillidegrees, Is.EqualTo(0));
        }

        [Test]
        public void RebindFieldOfViewAndPromptFollowThePresence()
        {
            var body = Spawn();
            var camera = body.GetComponentInChildren<Camera>();
            body.Rebind(PresenceAction.Interact, "<Keyboard>/f");
            Assert.That(body.Presence.Bindings.Path(PresenceAction.Interact), Is.EqualTo("<Keyboard>/f"));
            Assert.That(body.Map(PresenceChannel.Gameplay).FindAction("Interact").bindings[0].path, Is.EqualTo("<Keyboard>/f"));
            Assert.That(body.Map(PresenceChannel.Gameplay).enabled, Is.True);

            body.SetFieldOfView(90_000);
            Assert.That(camera.fieldOfView, Is.EqualTo(90f).Within(0.01f));
            Assert.That(body.Presence.Pose.FieldOfViewMillidegrees, Is.EqualTo(90_000));

            string seen = null;
            body.SetLanguage(GameLanguage.German);
            body.SetPrompt(text => seen = text);
            var target = new Interactable("post", 0, PlayerPresence.EyeHeightCentimeters, 100, true, "");
            body.Apply(new MoveIntent(0, 0, 0, 0, false), 1, Array.Empty<SolidBox>(), new[] { target });
            Assert.That(seen, Is.EqualTo("Benutzen"));

            body.SetLanguage(GameLanguage.English);
            body.Apply(new MoveIntent(0, 0, 0, 0, false), 1, Array.Empty<SolidBox>(), new[] { target });
            Assert.That(seen, Is.EqualTo("Use"));

            body.SetChannel(PresenceChannel.Ui);
            body.Apply(new MoveIntent(0, 0, 0, 0, false), 1, Array.Empty<SolidBox>(), new[] { target });
            Assert.That(seen, Is.EqualTo(string.Empty));
            Assert.That(camera.GetComponent<AudioListener>(), Is.Null);
        }

        private static FirstPersonPresence Spawn()
        {
            var cameraObject = new GameObject("Presence Test Camera");
            var camera = cameraObject.AddComponent<Camera>();
            return FirstPersonPresence.Ensure(camera);
        }
    }
}
