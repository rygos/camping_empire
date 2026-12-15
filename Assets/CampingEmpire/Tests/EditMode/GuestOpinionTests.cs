using System.IO;
using CampingEmpire.Core;
using CampingEmpire.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace CampingEmpire.Tests
{
    public sealed class GuestOpinionTests
    {
        private const int ExpectedWait = 5;

        [TearDown]
        public void DestroyScreen()
        {
            var screens = UnityEngine.Object.FindObjectsByType<OpinionScreen>(FindObjectsInactive.Include);
            foreach (var screen in screens)
            {
                if (screen != null)
                    UnityEngine.Object.DestroyImmediate(screen.gameObject);
            }
        }

        [Test]
        public void WorseServiceScoresLowerThanTheMatchingStay()
        {
            GuestBook guests = GuestBook.Open(417);
            GuestOpinion opinion = GuestOpinion.Open(guests);
            InvalidDataException empty = Assert.Throws<InvalidDataException>(() =>
                opinion.Note("stay.good", "sanitary.voice", ExpectedWait, true, true, true));
            Assert.That(empty.Message, Is.EqualTo("Unknown stay."));

            GuestHousehold family = guests.Draw("party.family", GuestBook.FamilyProfileId, 0, 1_440);
            opinion.OpenStay("stay.good", "party.family", ExpectedWait, true, true, true);
            InvalidDataException needsPlace = Assert.Throws<InvalidDataException>(() =>
                opinion.Note("stay.good", "sanitary.voice", ExpectedWait, true, true, true));
            Assert.That(needsPlace.Message, Is.EqualTo("Opinion book needs a place."));
            opinion.AddPlace("sanitary.voice");
            opinion.AddPlace("shower.voice");
            InvalidDataException duplicatePlace = Assert.Throws<InvalidDataException>(() => opinion.AddPlace("sanitary.voice"));
            Assert.That(duplicatePlace.Message, Is.EqualTo("Place id is already used."));

            opinion.Note("stay.good", "sanitary.voice", ExpectedWait, true, true, true);
            StayReview good = opinion.Publish("stay.good");
            Assert.That(good.Score, Is.EqualTo(GuestOpinion.PerfectScore));
            Assert.That(good.ReturnBasisPoints, Is.EqualTo(good.Score));
            Assert.That(good.Reasons.Count, Is.EqualTo(0));
            Assert.That(good.GuestId, Is.EqualTo("party.family"));
            InvalidDataException second = Assert.Throws<InvalidDataException>(() => opinion.Publish("stay.good"));
            Assert.That(second.Message, Is.EqualTo("Stay already has a review."));
            Assert.That(opinion.Find("stay.good").Score, Is.EqualTo(GuestOpinion.PerfectScore));
            InvalidDataException frozen = Assert.Throws<InvalidDataException>(() =>
                opinion.Note("stay.good", "shower.voice", ExpectedWait, false, true, true));
            Assert.That(frozen.Message, Is.EqualTo("Stay already has a review."));

            int waitGap = 15 * GuestOpinion.WaitPenaltyPerMinute;
            StayReview waited = Publish(opinion, "stay.wait", 20, true, true, true);
            Assert.That(waited.Score, Is.EqualTo(GuestOpinion.PerfectScore - waitGap));
            Assert.That(waited.Score, Is.LessThan(good.Score));
            Assert.That(waited.ReturnBasisPoints, Is.LessThan(good.ReturnBasisPoints));
            Assert.That(waited.Reasons.Count, Is.EqualTo(1));
            Assert.That(waited.Reasons[0], Is.EqualTo(OpinionReason.Wait));

            StayReview dirty = Publish(opinion, "stay.dirty", ExpectedWait, false, true, true);
            Assert.That(dirty.Score, Is.EqualTo(GuestOpinion.PerfectScore - GuestOpinion.HygienePenalty));
            Assert.That(dirty.Score, Is.LessThan(good.Score));
            Assert.That(dirty.Reasons[0], Is.EqualTo(OpinionReason.Hygiene));

            StayReview loud = Publish(opinion, "stay.loud", ExpectedWait, true, false, true);
            Assert.That(loud.Score, Is.EqualTo(GuestOpinion.PerfectScore - GuestOpinion.NoisePenalty));
            Assert.That(loud.Score, Is.LessThan(good.Score));
            Assert.That(loud.Reasons[0], Is.EqualTo(OpinionReason.Noise));

            StayReview offline = Publish(opinion, "stay.offline", ExpectedWait, true, true, false);
            Assert.That(offline.Score, Is.EqualTo(GuestOpinion.PerfectScore - GuestOpinion.WifiPenalty));
            Assert.That(offline.Score, Is.LessThan(good.Score));
            Assert.That(offline.Reasons[0], Is.EqualTo(OpinionReason.Wifi));

            StayReview bad = Publish(opinion, "stay.bad", 20, false, false, false);
            int combined = GuestOpinion.PerfectScore - waitGap - GuestOpinion.HygienePenalty - GuestOpinion.NoisePenalty
                - GuestOpinion.WifiPenalty;
            Assert.That(bad.Score, Is.EqualTo(combined));
            Assert.That(bad.Score, Is.LessThan(waited.Score));
            Assert.That(bad.ReturnBasisPoints, Is.EqualTo(bad.Score));
            Assert.That(bad.Reasons.Count, Is.EqualTo(4));
            Assert.That(bad.Reasons[0], Is.EqualTo(OpinionReason.Wait));
            Assert.That(bad.Reasons[1], Is.EqualTo(OpinionReason.Hygiene));
            Assert.That(bad.Reasons[2], Is.EqualTo(OpinionReason.Noise));
            Assert.That(bad.Reasons[3], Is.EqualTo(OpinionReason.Wifi));

            opinion.OpenStay("stay.both", "party.family", ExpectedWait, true, true, true);
            opinion.Note("stay.both", "sanitary.voice", ExpectedWait, false, true, true);
            opinion.Note("stay.both", "shower.voice", ExpectedWait, false, true, true);
            StayReview both = opinion.Publish("stay.both");
            Assert.That(both.Score, Is.EqualTo(GuestOpinion.PerfectScore - (2 * GuestOpinion.HygienePenalty)));
            Assert.That(both.Reasons.Count, Is.EqualTo(1));
            Assert.That(both.Score, Is.LessThan(dirty.Score));

            opinion.OpenStay("stay.patient", "party.family", ExpectedWait, true, true, false);
            opinion.Note("stay.patient", "sanitary.voice", ExpectedWait, true, true, false);
            Assert.That(opinion.Publish("stay.patient").Score, Is.EqualTo(GuestOpinion.PerfectScore));

            opinion.OpenStay("stay.heavy", "party.family", 0, true, true, true);
            opinion.Note("stay.heavy", "sanitary.voice", 200, true, true, true);
            StayReview heavy = opinion.Publish("stay.heavy");
            Assert.That(heavy.Score, Is.EqualTo(0));
            Assert.That(heavy.ReturnBasisPoints, Is.EqualTo(0));

            guests.Draw("party.nature", GuestBook.NatureProfileId, 0, 1_440);
            opinion.OpenStay("stay.nature", "party.nature", ExpectedWait, true, true, true);
            opinion.Note("stay.nature", "sanitary.voice", ExpectedWait, true, true, true);
            Assert.That(opinion.Publish("stay.nature").Score, Is.EqualTo(good.Score));

            StayComplaint complaint = opinion.Complain("stay.bad", "sanitary.voice", 600);
            Assert.That(complaint.GuestId, Is.EqualTo("party.family"));
            Assert.That(complaint.PlaceId, Is.EqualTo("sanitary.voice"));
            Assert.That(complaint.StayId, Is.EqualTo("stay.bad"));
            Assert.That(complaint.Minute, Is.EqualTo(600));
            Assert.That(opinion.Complaint("stay.bad").GuestId, Is.EqualTo(family.Id));
            InvalidDataException again = Assert.Throws<InvalidDataException>(() =>
                opinion.Complain("stay.bad", "shower.voice", 600));
            Assert.That(again.Message, Is.EqualTo("Stay already has a complaint."));
            Assert.That(opinion.Complaint("stay.good"), Is.Null);
            InvalidDataException unknownGuest = Assert.Throws<InvalidDataException>(() =>
                opinion.OpenStay("stay.missing", "party.missing", ExpectedWait, true, true, true));
            Assert.That(unknownGuest.Message, Is.EqualTo("Unknown guest."));
            Assert.That(family.SpentCents, Is.EqualTo(0));
            Assert.That(family.OnSite, Is.False);
            Assert.That(family.CheckedOut, Is.False);
            Assert.That(guests.Memories.Count, Is.EqualTo(0));
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));
        }

        [Test]
        public void TheOpinionShowsTheReviewAndTheComplaint()
        {
            GuestBook guests = GuestBook.Open(417);
            guests.Draw("party.family", GuestBook.FamilyProfileId, 0, 1_440);
            var opinion = GuestOpinion.Open(guests);
            opinion.AddPlace("sanitary.voice");
            opinion.OpenStay("stay.good", "party.family", ExpectedWait, true, true, true);
            opinion.Note("stay.good", "sanitary.voice", ExpectedWait, true, true, true);
            opinion.OpenStay("stay.bad", "party.family", ExpectedWait, true, true, true);
            opinion.Note("stay.bad", "sanitary.voice", 20, false, false, false);

            OpinionScreen screen = NewScreen();
            screen.Show(opinion, "stay.good", GameLanguage.German, 600);
            VisualElement root = screen.GetComponent<UIDocument>().rootVisualElement;
            Assert.That(root.Q<Label>("opinion-title").text, Is.EqualTo("Zufriedenheit"));
            Assert.That(root.Q<Label>("score-caption").text, Is.EqualTo("Wert"));
            Assert.That(root.Q<Label>("score-value").text, Is.EqualTo("1000"));
            Assert.That(root.Q<Label>("return-caption").text, Is.EqualTo("Wiederkehr"));
            Assert.That(root.Q<Label>("return-value").text, Is.EqualTo("1000"));
            Assert.That(root.Q<Label>("comment-caption").text, Is.EqualTo("Kommentar"));
            Assert.That(root.Q<Label>("comment-0").text, Is.EqualTo("Der Aufenthalt entsprach der Erwartung."));
            Assert.That(root.Q<Label>("complaint-caption").text, Is.EqualTo("Beschwerde"));
            Assert.That(root.Q<Label>("complaint-guest").text, Is.EqualTo("kein Gast"));
            Assert.That(root.Q<Label>("complaint-place").text, Is.EqualTo("kein Ort"));
            Assert.That(root.Q<Button>("publish").text, Is.EqualTo("Bewerten"));
            Assert.That(root.Q<Button>("complain").text, Is.EqualTo("Beschweren"));
            Assert.That(root.Q<Button>("toggle-language").text, Is.EqualTo("Sprache: Deutsch"));
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo(string.Empty));

            screen.Show(opinion, "stay.bad", GameLanguage.German, 600);
            Assert.That(root.Q<Label>("score-value").text, Is.EqualTo("400"));
            Assert.That(root.Q<Label>("return-value").text, Is.EqualTo("400"));
            Assert.That(root.Q<Label>("comment-0").text, Is.EqualTo("Die Wartezeit war länger als erwartet."));
            Assert.That(root.Q<Label>("comment-1").text, Is.EqualTo("Der Ort war schmutzig."));
            Assert.That(root.Q<Label>("comment-2").text, Is.EqualTo("Der Ort war laut."));
            Assert.That(root.Q<Label>("comment-3").text, Is.EqualTo("WLAN fehlte."));
            Assert.That(root.Q<Label>("complaint-guest").text, Is.EqualTo("kein Gast"));

            screen.Publish();
            Assert.That(root.Q<Label>("score-value").text, Is.EqualTo("400"));
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo(string.Empty));
            Assert.That(opinion.Find("stay.bad").Score, Is.EqualTo(400));
            screen.Publish();
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo("Stay already has a review."));
            Assert.That(root.Q<Label>("score-value").text, Is.EqualTo("400"));
            Assert.That(root.Q<Label>("complaint-guest").text, Is.EqualTo("kein Gast"));

            screen.Complain();
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo(string.Empty));
            Assert.That(root.Q<Label>("complaint-guest").text, Is.EqualTo("party.family"));
            Assert.That(root.Q<Label>("complaint-place").text, Is.EqualTo("sanitary.voice"));
            Assert.That(root.Q<Label>("score-value").text, Is.EqualTo("400"));
            screen.Complain();
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo("Stay already has a complaint."));
            Assert.That(root.Q<Label>("complaint-guest").text, Is.EqualTo("party.family"));
            Assert.That(root.Q<Label>("complaint-place").text, Is.EqualTo("sanitary.voice"));

            screen.UseLanguage(GameLanguage.English);
            Assert.That(root.Q<Label>("opinion-title").text, Is.EqualTo("Satisfaction"));
            Assert.That(root.Q<Label>("score-caption").text, Is.EqualTo("Score"));
            Assert.That(root.Q<Label>("return-caption").text, Is.EqualTo("Return"));
            Assert.That(root.Q<Label>("comment-caption").text, Is.EqualTo("Comment"));
            Assert.That(root.Q<Label>("complaint-caption").text, Is.EqualTo("Complaint"));
            Assert.That(root.Q<Label>("comment-0").text, Is.EqualTo("Wait was longer than expected."));
            Assert.That(root.Q<Label>("comment-1").text, Is.EqualTo("Place was dirty."));
            Assert.That(root.Q<Label>("comment-2").text, Is.EqualTo("Place was loud."));
            Assert.That(root.Q<Label>("comment-3").text, Is.EqualTo("Wifi was missing."));
            Assert.That(root.Q<Label>("score-value").text, Is.EqualTo("400"));
            Assert.That(root.Q<Label>("return-value").text, Is.EqualTo("400"));
            Assert.That(root.Q<Label>("complaint-guest").text, Is.EqualTo("party.family"));
            Assert.That(root.Q<Label>("complaint-place").text, Is.EqualTo("sanitary.voice"));
            Assert.That(root.Q<Button>("publish").text, Is.EqualTo("Review"));
            Assert.That(root.Q<Button>("complain").text, Is.EqualTo("Complain"));
            Assert.That(root.Q<Button>("toggle-language").text, Is.EqualTo("Language: English"));

            Assert.That(UnityEngine.Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Include), Has.Length.EqualTo(1));
            Assert.That(screen.GetComponent<AudioListener>() == null, Is.True);
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));
        }

        private static StayReview Publish(GuestOpinion opinion, string stayId, int waitMinutes, bool clean, bool quiet, bool wifi)
        {
            opinion.OpenStay(stayId, "party.family", ExpectedWait, true, true, true);
            opinion.Note(stayId, "sanitary.voice", waitMinutes, clean, quiet, wifi);
            return opinion.Publish(stayId);
        }

        private static OpinionScreen NewScreen()
        {
            var host = new GameObject("Opinion Screen");
            var document = host.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(
                "Assets/CampingEmpire/UI/OfflinePanelSettings.asset");
            Assert.That(document.panelSettings, Is.Not.Null);
            return host.AddComponent<OpinionScreen>();
        }
    }
}
