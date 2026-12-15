using System;
using System.Collections.Generic;
using System.IO;

namespace CampingEmpire.Core
{
    public enum OpinionReason
    {
        Wait = 1,
        Hygiene = 2,
        Noise = 3,
        Wifi = 4
    }

    public sealed class StayReview
    {
        public string StayId { get; }
        public string GuestId { get; }
        public int Score { get; }
        public int ReturnBasisPoints { get; }
        public IReadOnlyList<OpinionReason> Reasons { get; }

        internal StayReview(string stayId, string guestId, int score, int returnBasisPoints, OpinionReason[] reasons)
        {
            StayId = stayId;
            GuestId = guestId;
            Score = score;
            ReturnBasisPoints = returnBasisPoints;
            Reasons = reasons;
        }
    }

    public sealed class StayComplaint
    {
        public string StayId { get; }
        public string GuestId { get; }
        public string PlaceId { get; }
        public int Minute { get; }

        internal StayComplaint(string stayId, string guestId, string placeId, int minute)
        {
            StayId = stayId;
            GuestId = guestId;
            PlaceId = placeId;
            Minute = minute;
        }
    }

    /// <summary>
    /// One review per stay. Worse service lowers the score and the return weight.
    /// The book does not post, does not check a guest out, and does not draw a random number.
    /// </summary>
    public sealed class GuestOpinion
    {
        public const int PerfectScore = 1_000;
        public const int WaitPenaltyPerMinute = 10;
        public const int HygienePenalty = 200;
        public const int NoisePenalty = 150;
        public const int WifiPenalty = 100;

        private readonly GuestBook book;
        private readonly HashSet<string> places = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, Visit> stays = new Dictionary<string, Visit>(StringComparer.Ordinal);
        private readonly Dictionary<string, StayReview> reviews = new Dictionary<string, StayReview>(StringComparer.Ordinal);
        private readonly Dictionary<string, StayComplaint> complaints = new Dictionary<string, StayComplaint>(StringComparer.Ordinal);

        private GuestOpinion(GuestBook book) => this.book = book;

        public static GuestOpinion Open(GuestBook book)
        {
            if (book == null)
                throw new ArgumentNullException(nameof(book));
            return new GuestOpinion(book);
        }

        public void AddPlace(string id)
        {
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            if (!ModIdentity.IsValidId(id))
                throw new InvalidDataException("Place ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (!places.Add(id))
                throw new InvalidDataException("Place id is already used.");
        }

        public void OpenStay(string stayId, string guestId, int expectedWaitMinutes, bool expectsClean, bool expectsQuiet,
            bool expectsWifi)
        {
            if (stayId == null)
                throw new ArgumentNullException(nameof(stayId));
            if (guestId == null)
                throw new ArgumentNullException(nameof(guestId));
            if (!ModIdentity.IsValidId(stayId))
                throw new InvalidDataException("Stay ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (stays.ContainsKey(stayId))
                throw new InvalidDataException("Stay id is already used.");
            if (expectedWaitMinutes < 0)
                throw new InvalidDataException("Expected wait cannot be negative.");

            GuestHousehold household = book.Require(guestId);
            stays.Add(stayId, new Visit(stayId, household.Id, expectedWaitMinutes, expectsClean, expectsQuiet, expectsWifi));
        }

        public void Note(string stayId, string placeId, int waitMinutes, bool clean, bool quiet, bool wifi)
        {
            if (placeId == null)
                throw new ArgumentNullException(nameof(placeId));
            Visit visit = RequireStay(stayId);
            if (reviews.ContainsKey(stayId))
                throw new InvalidDataException("Stay already has a review.");
            if (waitMinutes < 0)
                throw new InvalidDataException("Wait cannot be negative.");
            if (!ModIdentity.IsValidId(placeId))
                throw new InvalidDataException("Place ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (places.Count == 0)
                throw new InvalidDataException("Opinion book needs a place.");
            if (!places.Contains(placeId))
                throw new InvalidDataException("Unknown place.");
            if (!visit.NotePlace(placeId, waitMinutes, clean, quiet, wifi))
                throw new InvalidDataException("Place already noted.");
        }

        public StayReview Assess(string stayId) => Score(RequireStay(stayId));

        public StayReview Publish(string stayId)
        {
            Visit visit = RequireStay(stayId);
            if (reviews.ContainsKey(stayId))
                throw new InvalidDataException("Stay already has a review.");

            StayReview review = Score(visit);
            reviews.Add(stayId, review);
            return review;
        }

        public StayReview Find(string stayId)
        {
            RequireStay(stayId);
            if (!reviews.TryGetValue(stayId, out StayReview review))
                throw new InvalidDataException("Stay has no review.");
            return review;
        }

        public StayComplaint Complain(string stayId, string placeId, int minute)
        {
            if (placeId == null)
                throw new ArgumentNullException(nameof(placeId));
            Visit visit = RequireStay(stayId);
            if (complaints.ContainsKey(stayId))
                throw new InvalidDataException("Stay already has a complaint.");
            if (minute < 0)
                throw new InvalidDataException("Day minute cannot be negative.");
            if (!ModIdentity.IsValidId(placeId))
                throw new InvalidDataException("Place ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (places.Count == 0)
                throw new InvalidDataException("Opinion book needs a place.");
            if (!places.Contains(placeId))
                throw new InvalidDataException("Unknown place.");
            if (!visit.Experienced(placeId))
                throw new InvalidDataException("Place was not experienced.");

            var complaint = new StayComplaint(visit.StayId, visit.GuestId, placeId, minute);
            complaints.Add(stayId, complaint);
            return complaint;
        }

        /// <summary>Returns the complaint, or null when this stay has none.</summary>
        public StayComplaint Complaint(string stayId)
        {
            RequireStay(stayId);
            complaints.TryGetValue(stayId, out StayComplaint complaint);
            return complaint;
        }

        public string ExperiencedPlace(string stayId)
        {
            Visit visit = RequireStay(stayId);
            if (visit.FirstPlace == null)
                throw new InvalidDataException("Stay has no experience.");
            return visit.FirstPlace;
        }

        private Visit RequireStay(string stayId)
        {
            if (stayId == null)
                throw new ArgumentNullException(nameof(stayId));
            if (!ModIdentity.IsValidId(stayId))
                throw new InvalidDataException("Stay ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (!stays.TryGetValue(stayId, out Visit visit))
                throw new InvalidDataException("Unknown stay.");
            return visit;
        }

        private static StayReview Score(Visit visit)
        {
            long penalty = 0;
            bool wait = false;
            bool hygiene = false;
            bool noise = false;
            bool wifi = false;
            for (int i = 0; i < visit.Notes.Count; i++)
            {
                Experience note = visit.Notes[i];
                if (note.WaitMinutes > visit.ExpectedWaitMinutes)
                {
                    penalty += (long)(note.WaitMinutes - visit.ExpectedWaitMinutes) * WaitPenaltyPerMinute;
                    wait = true;
                }

                if (visit.ExpectsClean && !note.Clean)
                {
                    penalty += HygienePenalty;
                    hygiene = true;
                }

                if (visit.ExpectsQuiet && !note.Quiet)
                {
                    penalty += NoisePenalty;
                    noise = true;
                }

                if (visit.ExpectsWifi && !note.Wifi)
                {
                    penalty += WifiPenalty;
                    wifi = true;
                }
            }

            long score = PerfectScore - penalty;
            if (score < 0)
                score = 0;
            var reasons = new List<OpinionReason>(4);
            if (wait)
                reasons.Add(OpinionReason.Wait);
            if (hygiene)
                reasons.Add(OpinionReason.Hygiene);
            if (noise)
                reasons.Add(OpinionReason.Noise);
            if (wifi)
                reasons.Add(OpinionReason.Wifi);
            int points = (int)score;
            return new StayReview(visit.StayId, visit.GuestId, points, points, reasons.ToArray());
        }

        private struct Experience
        {
            public string PlaceId;
            public int WaitMinutes;
            public bool Clean;
            public bool Quiet;
            public bool Wifi;
        }

        private sealed class Visit
        {
            private readonly List<Experience> notes = new List<Experience>();

            public string StayId { get; }
            public string GuestId { get; }
            public int ExpectedWaitMinutes { get; }
            public bool ExpectsClean { get; }
            public bool ExpectsQuiet { get; }
            public bool ExpectsWifi { get; }
            public string FirstPlace => notes.Count == 0 ? null : notes[0].PlaceId;
            public IReadOnlyList<Experience> Notes => notes;

            public Visit(string stayId, string guestId, int expectedWaitMinutes, bool expectsClean, bool expectsQuiet,
                bool expectsWifi)
            {
                StayId = stayId;
                GuestId = guestId;
                ExpectedWaitMinutes = expectedWaitMinutes;
                ExpectsClean = expectsClean;
                ExpectsQuiet = expectsQuiet;
                ExpectsWifi = expectsWifi;
            }

            public bool Experienced(string placeId)
            {
                for (int i = 0; i < notes.Count; i++)
                {
                    if (string.Equals(notes[i].PlaceId, placeId, StringComparison.Ordinal))
                        return true;
                }

                return false;
            }

            public bool NotePlace(string placeId, int waitMinutes, bool clean, bool quiet, bool wifi)
            {
                if (Experienced(placeId))
                    return false;
                notes.Add(new Experience
                {
                    PlaceId = placeId,
                    WaitMinutes = waitMinutes,
                    Clean = clean,
                    Quiet = quiet,
                    Wifi = wifi
                });
                return true;
            }
        }
    }
}
