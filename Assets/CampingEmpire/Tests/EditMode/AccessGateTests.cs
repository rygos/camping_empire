using System.IO;
using CampingEmpire.Core;
using CampingEmpire.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace CampingEmpire.Tests
{
    public sealed class AccessGateTests
    {
        [TearDown]
        public void DestroyScreen()
        {
            var screens = UnityEngine.Object.FindObjectsByType<AccessScreen>(FindObjectsInactive.Include);
            foreach (var screen in screens)
            {
                if (screen != null)
                    UnityEngine.Object.DestroyImmediate(screen.gameObject);
            }
        }

        [Test]
        public void DayVisitorOnlyEntersTheBookedZone()
        {
            GuestBook guests = GuestBook.Open(417);
            AccessGate gate = AccessGate.Open(guests);
            InvalidDataException empty = Assert.Throws<InvalidDataException>(() =>
                gate.IssueVisitor("visitor.day", "card.day", "zone.sanitary", 400));
            Assert.That(empty.Message, Is.EqualTo("Access gate needs a zone."));
            InvalidDataException hours = Assert.Throws<InvalidDataException>(() => gate.AddZone("zone.bad", 1_200, 480));
            Assert.That(hours.Message, Is.EqualTo("Zone hours must fit one day."));

            gate.AddZone("zone.sanitary", 480, 1_200);
            gate.AddZone("zone.pool", 600, 1_080);
            InvalidDataException duplicate = Assert.Throws<InvalidDataException>(() =>
                gate.AddZone("zone.sanitary", 480, 1_200));
            Assert.That(duplicate.Message, Is.EqualTo("Zone id is already used."));

            AccessDetail day = gate.IssueVisitor("visitor.day", "card.day", "zone.sanitary", 400);
            Assert.That(day.Holder, Is.EqualTo(AccessHolder.Visitor));
            Assert.That(day.IssuedMinute, Is.EqualTo(400));
            Assert.That(day.ExpiresMinute, Is.EqualTo(580));
            Assert.That(day.Revoked, Is.False);

            InvalidDataException held = Assert.Throws<InvalidDataException>(() =>
                gate.IssueVisitor("visitor.day", "card.second", "zone.sanitary", 400));
            Assert.That(held.Message, Is.EqualTo("Holder already has a card."));
            InvalidDataException reused = Assert.Throws<InvalidDataException>(() =>
                gate.IssueVisitor("visitor.fresh", "card.day", "zone.pool", 400));
            Assert.That(reused.Message, Is.EqualTo("Card id already exists."));

            InvalidDataException early = Assert.Throws<InvalidDataException>(() =>
                gate.Admit("card.day", "zone.sanitary", 399));
            Assert.That(early.Message, Is.EqualTo("Card is not valid yet."));
            InvalidDataException closed = Assert.Throws<InvalidDataException>(() =>
                gate.Admit("card.day", "zone.sanitary", 400));
            Assert.That(closed.Message, Is.EqualTo("Zone is closed."));
            AccessDetail admitted = gate.Admit("card.day", "zone.sanitary", 480);
            Assert.That(admitted.CardId, Is.EqualTo("card.day"));
            InvalidDataException pool = Assert.Throws<InvalidDataException>(() =>
                gate.Admit("card.day", "zone.pool", 480));
            Assert.That(pool.Message, Is.EqualTo("Card does not open this zone."));
            InvalidDataException expired = Assert.Throws<InvalidDataException>(() =>
                gate.Admit("card.day", "zone.sanitary", 580));
            Assert.That(expired.Message, Is.EqualTo("Card has expired."));
            InvalidDataException missing = Assert.Throws<InvalidDataException>(() =>
                gate.Admit("card.missing", "zone.sanitary", 480));
            Assert.That(missing.Message, Is.EqualTo("Unknown card."));

            gate.IssueVisitor("visitor.closed", "card.closed", "zone.sanitary", 400);
            AccessDetail closedCheckout = gate.Checkout("card.closed", 400);
            Assert.That(closedCheckout.Revoked, Is.True);
            InvalidDataException closedRevoked = Assert.Throws<InvalidDataException>(() =>
                gate.Admit("card.closed", "zone.sanitary", 400));
            Assert.That(closedRevoked.Message, Is.EqualTo("Card is revoked."));

            gate.IssueVisitor("visitor.other", "card.other", "zone.sanitary", 480);
            AccessDetail revoked = gate.Checkout("card.other", 480);
            Assert.That(revoked.Revoked, Is.True);
            Assert.That(gate.Card("card.other").HolderId, Is.EqualTo("visitor.other"));
            InvalidDataException shut = Assert.Throws<InvalidDataException>(() =>
                gate.Admit("card.other", "zone.sanitary", 480));
            Assert.That(shut.Message, Is.EqualTo("Card is revoked."));
            InvalidDataException twice = Assert.Throws<InvalidDataException>(() => gate.Checkout("card.other", 480));
            Assert.That(twice.Message, Is.EqualTo("Card is already revoked."));

            GuestHousehold family = guests.Draw("party.family", GuestBook.FamilyProfileId, 0, 1_440);
            AccessDetail stay = gate.IssueGuest("party.family", "card.family", "zone.sanitary", 600);
            Assert.That(stay.Holder, Is.EqualTo(AccessHolder.Guest));
            Assert.That(stay.ExpiresMinute, Is.EqualTo(1_440));
            Assert.That(family.SpentCents, Is.EqualTo(0));
            gate.Checkout("card.family", 600);
            Assert.That(gate.Card("card.family").Revoked, Is.True);
            Assert.That(family.SpentCents, Is.EqualTo(0));
            Assert.That(family.OnSite, Is.False);
            Assert.That(family.CheckedOut, Is.False);
            AccessDetail renewed = gate.IssueGuest("party.family", "card.family.2", "zone.sanitary", 600);
            Assert.That(renewed.Revoked, Is.False);
            Assert.That(family.SpentCents, Is.EqualTo(0));

            guests.Draw("party.later", GuestBook.FamilyProfileId, 100, 1_440);
            InvalidDataException notArrived = Assert.Throws<InvalidDataException>(() =>
                gate.IssueGuest("party.later", "card.later", "zone.sanitary", 99));
            Assert.That(notArrived.Message, Is.EqualTo("Guest has not arrived."));
            InvalidDataException departed = Assert.Throws<InvalidDataException>(() =>
                gate.IssueGuest("party.later", "card.later", "zone.sanitary", 1_440));
            Assert.That(departed.Message, Is.EqualTo("Guest has departed."));
            InvalidDataException unknownGuest = Assert.Throws<InvalidDataException>(() =>
                gate.IssueGuest("party.missing", "card.missing", "zone.sanitary", 600));
            Assert.That(unknownGuest.Message, Is.EqualTo("Unknown guest."));

            AccessDetail nextDay = gate.IssueVisitor("visitor.nextday", "card.nextday", "zone.sanitary", 1_920);
            Assert.That(nextDay.ExpiresMinute, Is.EqualTo(2_100));
            Assert.That(gate.Admit("card.nextday", "zone.sanitary", 1_920).ZoneId, Is.EqualTo("zone.sanitary"));
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));
        }

        [Test]
        public void TheGateShowsWhyTheCardStaysShut()
        {
            AccessGate gate = OpenGate();
            gate.IssueVisitor("visitor.day", "card.day", "zone.sanitary", 400);
            AccessScreen screen = NewScreen();
            screen.Show(gate, "card.day", GameLanguage.German, 400);
            VisualElement root = screen.GetComponent<UIDocument>().rootVisualElement;

            Assert.That(root.Q<Label>("access-title").text, Is.EqualTo("Zugang"));
            Assert.That(root.Q<Label>("holder-caption").text, Is.EqualTo("Inhaber"));
            Assert.That(root.Q<Label>("holder-id").text, Is.EqualTo("visitor.day"));
            Assert.That(root.Q<Label>("holder-kind").text, Is.EqualTo("Tagesgast"));
            Assert.That(root.Q<Label>("zone-caption").text, Is.EqualTo("Zone"));
            Assert.That(root.Q<Label>("zone-id").text, Is.EqualTo("zone.sanitary"));
            Assert.That(root.Q<Label>("expiry-caption").text, Is.EqualTo("gültig bis"));
            Assert.That(root.Q<Label>("expiry-minute").text, Is.EqualTo("580"));
            Assert.That(root.Q<Label>("state-caption").text, Is.EqualTo("Status"));
            Assert.That(root.Q<Label>("card-state").text, Is.EqualTo("gültig"));
            Assert.That(root.Q<Button>("admit").text, Is.EqualTo("Einlassen"));
            Assert.That(root.Q<Button>("check-out").text, Is.EqualTo("Abmelden"));
            Assert.That(root.Q<Button>("toggle-language").text, Is.EqualTo("Sprache: Deutsch"));
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo(string.Empty));

            screen.Admit();
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo("Zone is closed."));
            Assert.That(root.Q<Label>("holder-id").text, Is.EqualTo("visitor.day"));
            Assert.That(root.Q<Label>("card-state").text, Is.EqualTo("gültig"));

            screen.SetMinute(480);
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo(string.Empty));
            Assert.That(root.Q<Label>("card-state").text, Is.EqualTo("gültig"));
            screen.Admit();
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo(string.Empty));

            screen.Arm("zone.pool");
            Assert.That(root.Q<Label>("zone-id").text, Is.EqualTo("zone.pool"));
            screen.Admit();
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo("Card does not open this zone."));
            Assert.That(root.Q<Label>("holder-id").text, Is.EqualTo("visitor.day"));
            Assert.That(root.Q<Label>("zone-id").text, Is.EqualTo("zone.pool"));

            screen.UseLanguage(GameLanguage.English);
            Assert.That(root.Q<Label>("access-title").text, Is.EqualTo("Access"));
            Assert.That(root.Q<Label>("holder-caption").text, Is.EqualTo("Holder"));
            Assert.That(root.Q<Label>("holder-kind").text, Is.EqualTo("day guest"));
            Assert.That(root.Q<Label>("zone-caption").text, Is.EqualTo("Zone"));
            Assert.That(root.Q<Label>("expiry-caption").text, Is.EqualTo("valid until"));
            Assert.That(root.Q<Label>("expiry-minute").text, Is.EqualTo("580"));
            Assert.That(root.Q<Label>("state-caption").text, Is.EqualTo("Status"));
            Assert.That(root.Q<Label>("card-state").text, Is.EqualTo("valid"));
            Assert.That(root.Q<Button>("admit").text, Is.EqualTo("Admit"));
            Assert.That(root.Q<Button>("check-out").text, Is.EqualTo("Check out"));
            Assert.That(root.Q<Button>("toggle-language").text, Is.EqualTo("Language: English"));
            Assert.That(root.Q<Label>("holder-id").text, Is.EqualTo("visitor.day"));

            screen.SetMinute(580);
            Assert.That(root.Q<Label>("card-state").text, Is.EqualTo("expired"));
            screen.Admit();
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo("Card has expired."));
            Assert.That(root.Q<Label>("card-state").text, Is.EqualTo("expired"));
            Assert.That(root.Q<Label>("holder-id").text, Is.EqualTo("visitor.day"));

            screen.Checkout();
            Assert.That(root.Q<Label>("card-state").text, Is.EqualTo("revoked"));
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo(string.Empty));
            screen.Admit();
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo("Card is revoked."));
            Assert.That(root.Q<Label>("holder-id").text, Is.EqualTo("visitor.day"));
            Assert.That(root.Q<Label>("card-state").text, Is.EqualTo("revoked"));
            screen.Checkout();
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo("Card is already revoked."));
            Assert.That(root.Q<Label>("card-state").text, Is.EqualTo("revoked"));

            Assert.That(UnityEngine.Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Include), Has.Length.EqualTo(1));
            Assert.That(screen.GetComponent<AudioListener>() == null, Is.True);
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));
        }

        private static AccessGate OpenGate()
        {
            var gate = AccessGate.Open(GuestBook.Open(417));
            gate.AddZone("zone.sanitary", 480, 1_200);
            gate.AddZone("zone.pool", 600, 1_080);
            return gate;
        }

        private static AccessScreen NewScreen()
        {
            var host = new GameObject("Access Screen");
            var document = host.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(
                "Assets/CampingEmpire/UI/OfflinePanelSettings.asset");
            Assert.That(document.panelSettings, Is.Not.Null);
            return host.AddComponent<AccessScreen>();
        }
    }
}
