using System;
using System.Collections.Generic;
using System.IO;
using CampingEmpire.Core;
using NUnit.Framework;

namespace CampingEmpire.Tests
{
    public sealed class GuestBookTests
    {
        [Test]
        public void FamilyWithADogMatchesOnlyTheDogPitch()
        {
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));
            GuestBook book = GuestBook.Open(417);
            GuestHousehold household = book.Draw("party.family", GuestBook.FamilyProfileId, 0, 1_440);
            Assert.That(household.Profile.Id, Is.EqualTo("profile.family"));
            Assert.That(household.Profile.Family, Is.True);
            Assert.That(household.Profile.Quiet, Is.False);
            Assert.That(household.People.Count, Is.EqualTo(4));
            Assert.That(household.People[0].Role, Is.EqualTo(GuestRole.Adult));
            Assert.That(household.People[1].Role, Is.EqualTo(GuestRole.Adult));
            Assert.That(household.People[2].Role, Is.EqualTo(GuestRole.Child));
            Assert.That(household.People[3].Role, Is.EqualTo(GuestRole.Child));
            Assert.That(household.People[0].Id, Is.EqualTo("party.family.p0"));
            Assert.That(household.People[3].Id, Is.EqualTo("party.family.p3"));
            Assert.That(household.Dog, Is.True);
            Assert.That(household.People[0].Mobility, Is.False);
            Assert.That(household.People[1].Mobility, Is.False);
            Assert.That(household.NeedsAccess, Is.False);
            Assert.That(household.BudgetCents, Is.EqualTo(80_000));
            Assert.That(household.SpentCents, Is.EqualTo(0));
            Assert.That(household.RemainingCents, Is.EqualTo(80_000));
            Assert.That(household.OnSite, Is.False);
            Assert.That(household.PitchId, Is.Null);
            Assert.That(book.Memories.Count, Is.EqualTo(0));

            Assert.That(book.Matches("party.family", FamilyDog()), Is.True);
            Assert.That(book.Matches("party.family", PlainFamily()), Is.False);
            Assert.That(book.Matches("party.family", NatureQuiet()), Is.False);
            GuestPitch chosen = book.Select("party.family", new[] { PlainFamily(), FamilyDog(), NatureQuiet() });
            Assert.That(chosen.Id, Is.EqualTo("pitch.family-dog"));
            Assert.That(household.SpentCents, Is.EqualTo(0));
            Assert.That(household.PitchId, Is.Null);

            InvalidDataException none = Assert.Throws<InvalidDataException>(() =>
                book.Select("party.family", new GuestPitch[0]));
            Assert.That(none.Message, Is.EqualTo("No pitch matches the party."));
            Assert.Throws<ArgumentNullException>(() => book.Accept("party.family", null));
            InvalidDataException early = Assert.Throws<InvalidDataException>(() => book.Accept("party.family", FamilyDog()));
            Assert.That(early.Message, Is.EqualTo("Guest is not on site."));
            Assert.That(book.Require("party.family").OnSite, Is.False);
        }

        [Test]
        public void NatureCamperMatchesTheQuietPitch()
        {
            GuestBook book = GuestBook.Open(417);
            book.Draw("party.family", GuestBook.FamilyProfileId, 0, 10);
            GuestHousehold nature = book.Draw("party.nature", GuestBook.NatureProfileId, 0, 10);
            Assert.That(nature.Dog, Is.False);
            Assert.That(nature.People[0].Mobility, Is.False);
            Assert.That(nature.NeedsAccess, Is.False);
            Assert.That(nature.People.Count, Is.EqualTo(2));
            Assert.That(nature.People[0].Role, Is.EqualTo(GuestRole.Adult));
            Assert.That(nature.People[1].Role, Is.EqualTo(GuestRole.Adult));
            Assert.That(nature.People[0].Id, Is.EqualTo("party.nature.p0"));
            Assert.That(nature.People[1].Id, Is.EqualTo("party.nature.p1"));
            Assert.That(nature.Profile.Id, Is.EqualTo("profile.nature"));
            Assert.That(nature.Profile.Quiet, Is.True);
            Assert.That(nature.Profile.Family, Is.False);
            Assert.That(nature.BudgetCents, Is.EqualTo(40_000));
            Assert.That(book.Matches("party.nature", NatureQuiet()), Is.True);
            Assert.That(book.Matches("party.nature", PlainFamily()), Is.False);
            Assert.That(book.Matches("party.nature", FamilyDog()), Is.False);
            GuestPitch free = new GuestPitch("pitch.nature-free", 2, 0, false, true, false, false);
            Assert.That(book.Matches("party.nature", free), Is.True);
            GuestPitch chosen = book.Select("party.nature", new[] { PlainFamily(), NatureQuiet() });
            Assert.That(chosen.Id, Is.EqualTo("pitch.nature"));
            Assert.That(nature.SpentCents, Is.EqualTo(0));
        }

        [Test]
        public void MobilityOnTheFirstAdultMatchesTheAccessiblePitch()
        {
            GuestBook book = GuestBook.Open(417);
            book.Draw("party.0", GuestBook.FamilyProfileId, 0, 10);
            book.Draw("party.1", GuestBook.NatureProfileId, 0, 10);
            book.Draw("party.2", GuestBook.FamilyProfileId, 0, 10);
            GuestHousehold access = book.Draw("party.access", GuestBook.FamilyProfileId, 0, 10);
            Assert.That(access.Dog, Is.False);
            Assert.That(access.People[0].Mobility, Is.True);
            Assert.That(access.People[1].Mobility, Is.False);
            Assert.That(access.People[2].Mobility, Is.False);
            Assert.That(access.People[3].Mobility, Is.False);
            Assert.That(access.NeedsAccess, Is.True);
            Assert.That(book.Matches("party.access", FamilyAccess()), Is.True);
            Assert.That(book.Matches("party.access", PlainFamily()), Is.False);
            Assert.That(book.Matches("party.access", FamilyDog()), Is.False);
            GuestPitch chosen = book.Select("party.access", new[] { PlainFamily(), FamilyDog(), FamilyAccess() });
            Assert.That(chosen.Id, Is.EqualTo("pitch.family-access"));
        }

        [Test]
        public void BudgetStopsAtTheRemainingCentAndCheckoutWritesOneMemory()
        {
            GuestBook book = GuestBook.Open(417);
            GuestHousehold family = book.Draw("party.family", GuestBook.FamilyProfileId, 60, 180);
            Assert.That(family.Dog, Is.True);

            InvalidDataException before = Assert.Throws<InvalidDataException>(() => book.CheckIn("party.family", 59));
            Assert.That(before.Message, Is.EqualTo("Guest has not arrived."));
            Assert.That(book.Require("party.family").OnSite, Is.False);
            InvalidDataException absent = Assert.Throws<InvalidDataException>(() => book.Checkout("party.family", 60));
            Assert.That(absent.Message, Is.EqualTo("Guest is not on site."));
            InvalidDataException closed = Assert.Throws<InvalidDataException>(() => book.CheckIn("party.family", 180));
            Assert.That(closed.Message, Is.EqualTo("Guest has departed."));
            Assert.That(book.Require("party.family").OnSite, Is.False);

            book.CheckIn("party.family", 60);
            InvalidDataException twice = Assert.Throws<InvalidDataException>(() => book.CheckIn("party.family", 61));
            Assert.That(twice.Message, Is.EqualTo("Guest is already on site."));

            InvalidDataException noPitch = Assert.Throws<InvalidDataException>(() => book.Checkout("party.family", 60));
            Assert.That(noPitch.Message, Is.EqualTo("Guest has no pitch."));
            Assert.That(book.Memories.Count, Is.EqualTo(0));
            Assert.That(book.Require("party.family").OnSite, Is.True);

            InvalidDataException structure = Assert.Throws<InvalidDataException>(() => book.Accept("party.family", PlainFamily()));
            Assert.That(structure.Message, Is.EqualTo("No pitch matches the party."));
            // The first family has a dog, so this pitch allows dogs and only the price misses.
            InvalidDataException over = Assert.Throws<InvalidDataException>(() => book.Accept("party.family", Expensive()));
            Assert.That(over.Message, Is.EqualTo("Stay cost exceeds the household budget."));
            Assert.That(book.Require("party.family").SpentCents, Is.EqualTo(0));
            Assert.That(book.Require("party.family").PitchId, Is.Null);

            book.Accept("party.family", FamilyDog());
            GuestHousehold stayed = book.Require("party.family");
            Assert.That(stayed.PitchId, Is.EqualTo("pitch.family-dog"));
            Assert.That(stayed.SpentCents, Is.EqualTo(22_000));
            Assert.That(stayed.RemainingCents, Is.EqualTo(58_000));
            InvalidDataException again = Assert.Throws<InvalidDataException>(() => book.Accept("party.family", FamilyDog()));
            Assert.That(again.Message, Is.EqualTo("Pitch is already accepted."));
            Assert.That(book.Require("party.family").SpentCents, Is.EqualTo(22_000));

            InvalidDataException late = Assert.Throws<InvalidDataException>(() => book.Checkout("party.family", 181));
            Assert.That(late.Message, Is.EqualTo("Guest has departed."));
            Assert.That(book.Memories.Count, Is.EqualTo(0));
            Assert.That(book.Require("party.family").OnSite, Is.True);

            GuestMemory memory = book.Checkout("party.family", 180);
            Assert.That(memory.HouseholdId, Is.EqualTo("party.family"));
            Assert.That(memory.PitchId, Is.EqualTo("pitch.family-dog"));
            Assert.That(memory.SpentCents, Is.EqualTo(22_000));
            Assert.That(memory.DepartureMinute, Is.EqualTo(180));
            Assert.That(book.Memories.Count, Is.EqualTo(1));
            Assert.That(book.Memories[0].HouseholdId, Is.EqualTo("party.family"));
            GuestHousehold departed = book.Require("party.family");
            Assert.That(departed.OnSite, Is.False);
            Assert.That(departed.CheckedOut, Is.True);
            Assert.That(departed.PitchId, Is.EqualTo("pitch.family-dog"));
            InvalidDataException second = Assert.Throws<InvalidDataException>(() => book.Checkout("party.family", 180));
            Assert.That(second.Message, Is.EqualTo("Guest is already checked out."));
            InvalidDataException returned = Assert.Throws<InvalidDataException>(() => book.CheckIn("party.family", 60));
            Assert.That(returned.Message, Is.EqualTo("Guest is already checked out."));

            book.Draw("party.nature", GuestBook.NatureProfileId, 0, 10);
            GuestHousehold exact = book.Draw("party.exact", GuestBook.FamilyProfileId, 0, 10);
            Assert.That(exact.Dog, Is.False);
            Assert.That(exact.NeedsAccess, Is.False);
            book.CheckIn("party.exact", 0);
            book.Accept("party.exact", new GuestPitch("pitch.exact", 4, 80_000, true, false, false, false));
            Assert.That(book.Require("party.exact").SpentCents, Is.EqualTo(80_000));
            Assert.That(book.Require("party.exact").RemainingCents, Is.EqualTo(0));

            GuestHousehold bridge = book.Draw("party.bridge", GuestBook.FamilyProfileId, 0, 10);
            Assert.That(bridge.People[0].Mobility, Is.True);
            Assert.That(bridge.Dog, Is.False);

            GuestHousehold cent = book.Draw("party.over", GuestBook.FamilyProfileId, 0, 10);
            Assert.That(cent.Dog, Is.False);
            Assert.That(cent.NeedsAccess, Is.False);
            book.CheckIn("party.over", 0);
            InvalidDataException extra = Assert.Throws<InvalidDataException>(() =>
                book.Accept("party.over", new GuestPitch("pitch.over", 4, 80_001, true, false, false, false)));
            Assert.That(extra.Message, Is.EqualTo("Stay cost exceeds the household budget."));
            Assert.That(book.Require("party.over").SpentCents, Is.EqualTo(0));
            Assert.That(book.Require("party.over").PitchId, Is.Null);
            Assert.That(book.Memories.Count, Is.EqualTo(1));
        }

        [Test]
        public void SeedsReplayAndRejectTheGuestBeyondTheLimit()
        {
            GuestBook first = GuestBook.Open(417);
            Assert.Throws<ArgumentNullException>(() => first.Draw(null, GuestBook.FamilyProfileId, 0, 10));
            InvalidDataException badId = Assert.Throws<InvalidDataException>(() =>
                first.Draw("Party", GuestBook.FamilyProfileId, 0, 10));
            Assert.That(badId.Message, Is.EqualTo("Guest ids must use lowercase letters, digits, '.', '_' or '-'."));
            InvalidDataException colon = Assert.Throws<InvalidDataException>(() =>
                first.Draw("base:pitch", GuestBook.FamilyProfileId, 0, 10));
            Assert.That(colon.Message, Is.EqualTo("Guest ids must use lowercase letters, digits, '.', '_' or '-'."));
            InvalidDataException profile = Assert.Throws<InvalidDataException>(() =>
                first.Draw("party.unknown", "profile.luxury", 0, 10));
            Assert.That(profile.Message, Is.EqualTo("Unknown guest profile."));
            string tooLong = "a" + new string('b', 60);
            Assert.That(tooLong.Length, Is.EqualTo(61));
            InvalidDataException longId = Assert.Throws<InvalidDataException>(() =>
                first.Draw(tooLong, GuestBook.FamilyProfileId, 0, 10));
            Assert.That(longId.Message, Is.EqualTo("Guest ids must use lowercase letters, digits, '.', '_' or '-'."));
            InvalidDataException negative = Assert.Throws<InvalidDataException>(() =>
                first.Draw("party.early", GuestBook.FamilyProfileId, -1, 10));
            Assert.That(negative.Message, Is.EqualTo("Arrival minute cannot be negative."));
            InvalidDataException sameMinute = Assert.Throws<InvalidDataException>(() =>
                first.Draw("party.order", GuestBook.FamilyProfileId, 10, 10));
            Assert.That(sameMinute.Message, Is.EqualTo("Departure must follow arrival."));
            Assert.That(first.Households.Count, Is.EqualTo(0));

            var seen = new HashSet<string>();
            var bits = new System.Text.StringBuilder();
            for (int i = 0; i < 6; i++)
            {
                GuestHousehold household = first.Draw("seq." + i, GuestBook.FamilyProfileId, 0, 10);
                Assert.That(seen.Add(household.Id), Is.True);
                for (int index = 0; index < household.People.Count; index++)
                    Assert.That(seen.Add(household.People[index].Id), Is.True);
                if (i > 0)
                    bits.Append(',');
                bits.Append(household.Dog ? 'D' : 'd');
                bits.Append(household.People[0].Mobility ? 'M' : 'm');
            }

            Assert.That(bits.ToString(), Is.EqualTo("Dm,dm,dm,dM,dm,dm"));
            InvalidDataException duplicate = Assert.Throws<InvalidDataException>(() =>
                first.Draw("seq.0", GuestBook.FamilyProfileId, 0, 10));
            Assert.That(duplicate.Message, Is.EqualTo("Guest id is already used."));
            Assert.That(first.Households.Count, Is.EqualTo(6));

            GuestBook replay = GuestBook.Open(417);
            GuestHousehold again = replay.Draw("seq.0", GuestBook.FamilyProfileId, 0, 10);
            Assert.That(again.Dog, Is.True);
            Assert.That(again.People[0].Mobility, Is.False);
            Assert.That(again.People[0].Id, Is.EqualTo("seq.0.p0"));
            Assert.That(again.BudgetCents, Is.EqualTo(80_000));
            Assert.That(first.Households.Count, Is.EqualTo(6));

            GuestBook shifted = GuestBook.Open(418);
            GuestHousehold other = shifted.Draw("seq.0", GuestBook.FamilyProfileId, 0, 10);
            Assert.That(other.Dog, Is.False);
            Assert.That(other.People[0].Mobility, Is.False);

            GuestBook nested = GuestBook.Open(417);
            nested.Draw("nest.p0", GuestBook.FamilyProfileId, 0, 10);
            InvalidDataException collision = Assert.Throws<InvalidDataException>(() =>
                nested.Draw("nest", GuestBook.FamilyProfileId, 0, 10));
            Assert.That(collision.Message, Is.EqualTo("Guest id is already used."));
            Assert.That(nested.Households.Count, Is.EqualTo(1));
            string sixty = "a" + new string('b', 59);
            GuestHousehold fitted = nested.Draw(sixty, GuestBook.NatureProfileId, 0, 10);
            Assert.That(fitted.People[0].Id.Length, Is.EqualTo(63));
            Assert.That(fitted.People[1].Id.Length, Is.EqualTo(63));

            InvalidDataException capacity = Assert.Throws<InvalidDataException>(() =>
                new GuestPitch("pitch.bad", 0, 10, true, false, false, false));
            Assert.That(capacity.Message, Is.EqualTo("Pitch capacity must be positive."));
            InvalidDataException priced = Assert.Throws<InvalidDataException>(() =>
                new GuestPitch("pitch.bad", 1, -1, true, false, false, false));
            Assert.That(priced.Message, Is.EqualTo("Pitch price cannot be negative."));
            InvalidDataException pitchId = Assert.Throws<InvalidDataException>(() =>
                new GuestPitch("Pitch", 1, 0, true, false, false, false));
            Assert.That(pitchId.Message, Is.EqualTo("Pitch ids must use lowercase letters, digits, '.', '_' or '-'."));
            Assert.That(new GuestPitch("pitch.free", 1, 0, true, false, false, false).PriceCents, Is.EqualTo(0));

            GuestBook full = GuestBook.Open(417);
            for (int i = 0; i < GuestBook.MaximumHouseholds; i++)
                full.Draw("h" + i, GuestBook.FamilyProfileId, 0, 10);
            InvalidDataException limit = Assert.Throws<InvalidDataException>(() =>
                full.Draw("h128", GuestBook.FamilyProfileId, 0, 10));
            Assert.That(limit.Message, Is.EqualTo("Guest limit reached."));
            Assert.That(full.Households.Count, Is.EqualTo(128));
            InvalidDataException missing = Assert.Throws<InvalidDataException>(() => full.Require("h128"));
            Assert.That(missing.Message, Is.EqualTo("Unknown guest."));
            InvalidDataException member = Assert.Throws<InvalidDataException>(() => full.Require("h0.p0"));
            Assert.That(member.Message, Is.EqualTo("Unknown guest."));
        }

        // The first drawn family has a dog and no mobility need. Dogs are the only reason this pitch can reach the budget rule.
        private static GuestPitch Expensive() => new GuestPitch("pitch.expensive", 4, 90_000, true, false, true, false);

        private static GuestPitch PlainFamily() => new GuestPitch("pitch.family", 4, 20_000, true, false, false, false);

        private static GuestPitch FamilyDog() => new GuestPitch("pitch.family-dog", 4, 22_000, true, false, true, false);

        private static GuestPitch NatureQuiet() => new GuestPitch("pitch.nature", 2, 12_000, false, true, false, false);

        private static GuestPitch FamilyAccess() => new GuestPitch("pitch.family-access", 4, 25_000, true, false, false, true);
    }
}
