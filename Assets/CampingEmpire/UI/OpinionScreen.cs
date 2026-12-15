using System;
using System.Collections.Generic;
using System.Globalization;
using CampingEmpire.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace CampingEmpire.UI
{
    /// <summary>Review score, return weight and the complaint. The opinion book remains the authority.</summary>
    public sealed class OpinionScreen : MonoBehaviour
    {
        public const string PanelName = "opinion-panel";

        private GuestOpinion opinion;
        private string stayId;
        private string armedPlaceId;
        private GameLanguage language;
        private int minute;
        private Label error;

        public void Show(GuestOpinion source, string id, GameLanguage spoken, int nowMinute)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            if (spoken != GameLanguage.German && spoken != GameLanguage.English)
                throw new ArgumentOutOfRangeException(nameof(spoken));
            if (nowMinute < 0)
                throw new System.IO.InvalidDataException("Day minute cannot be negative.");

            opinion = source;
            stayId = id;
            language = spoken;
            minute = nowMinute;
            armedPlaceId = opinion.ExperiencedPlace(stayId);
            Rebuild();
        }

        public void Arm(string placeId)
        {
            if (placeId == null)
                throw new ArgumentNullException(nameof(placeId));
            armedPlaceId = placeId;
            if (opinion != null)
                Rebuild();
        }

        public void UseLanguage(GameLanguage spoken)
        {
            if (spoken != GameLanguage.German && spoken != GameLanguage.English)
                throw new ArgumentOutOfRangeException(nameof(spoken));
            language = spoken;
            Rebuild();
        }

        public void Publish() => Run(() => opinion.Publish(stayId));

        public void Complain() => Run(() => opinion.Complain(stayId, armedPlaceId, minute));

        private void Run(Action action)
        {
            try
            {
                action();
                Rebuild();
            }
            catch (Exception exception)
            {
                if (error != null)
                    error.text = exception.Message;
            }
        }

        private void Rebuild()
        {
            StayReview review = opinion.Assess(stayId);
            StayComplaint complaint = opinion.Complaint(stayId);
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            root.style.flexGrow = 1;
            var panel = new VisualElement { name = PanelName };
            panel.style.width = new Length(90, LengthUnit.Percent);
            panel.style.maxWidth = 640;
            panel.style.paddingLeft = 24;
            panel.style.paddingRight = 24;
            panel.style.paddingTop = 24;
            panel.style.paddingBottom = 24;
            panel.style.backgroundColor = new Color(0.08f, 0.13f, 0.10f, 0.95f);
            panel.style.color = Color.white;
            var title = new Label(Text("Zufriedenheit", "Satisfaction")) { name = "opinion-title" };
            title.style.fontSize = 32;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            panel.Add(title);

            panel.Add(Caption("score-caption", "Wert", "Score"));
            panel.Add(Amount("score-value", review.Score));
            panel.Add(Caption("return-caption", "Wiederkehr", "Return"));
            panel.Add(Amount("return-value", review.ReturnBasisPoints));
            panel.Add(Caption("comment-caption", "Kommentar", "Comment"));
            AddComments(panel, review.Reasons);
            panel.Add(Caption("complaint-caption", "Beschwerde", "Complaint"));
            panel.Add(new Label(complaint == null ? Text("kein Gast", "no guest") : complaint.GuestId)
            {
                name = "complaint-guest"
            });
            panel.Add(new Label(complaint == null ? Text("kein Ort", "no place") : complaint.PlaceId)
            {
                name = "complaint-place"
            });

            AddButton(panel, "publish", Text("Bewerten", "Review"), Publish);
            AddButton(panel, "complain", Text("Beschweren", "Complain"), Complain);
            AddButton(panel, "toggle-language", Text("Sprache: Deutsch", "Language: English"),
                () => UseLanguage(language == GameLanguage.German ? GameLanguage.English : GameLanguage.German));
            error = new Label(string.Empty) { name = "screen-error" };
            error.style.whiteSpace = WhiteSpace.Normal;
            error.style.color = new Color(1f, 0.55f, 0.45f);
            panel.Add(error);
            root.Add(panel);
        }

        private void AddComments(VisualElement panel, IReadOnlyList<OpinionReason> reasons)
        {
            if (reasons.Count == 0)
            {
                panel.Add(new Label(Text("Der Aufenthalt entsprach der Erwartung.", "Stay matched the expectation."))
                {
                    name = "comment-0"
                });
                return;
            }

            for (int i = 0; i < reasons.Count; i++)
            {
                panel.Add(new Label(ReasonText(reasons[i]))
                {
                    name = "comment-" + i.ToString(CultureInfo.InvariantCulture)
                });
            }
        }

        private string ReasonText(OpinionReason reason)
        {
            if (reason == OpinionReason.Wait)
                return Text("Die Wartezeit war länger als erwartet.", "Wait was longer than expected.");
            if (reason == OpinionReason.Hygiene)
                return Text("Der Ort war schmutzig.", "Place was dirty.");
            if (reason == OpinionReason.Noise)
                return Text("Der Ort war laut.", "Place was loud.");
            if (reason == OpinionReason.Wifi)
                return Text("WLAN fehlte.", "Wifi was missing.");
            throw new System.IO.InvalidDataException("Unknown opinion reason.");
        }

        private Label Caption(string name, string german, string english)
        {
            var label = new Label(Text(german, english)) { name = name };
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.marginTop = 8;
            return label;
        }

        private static Label Amount(string name, int value) =>
            new Label(value.ToString(CultureInfo.InvariantCulture)) { name = name };

        private string Text(string german, string english) =>
            language == GameLanguage.German ? german : english;

        private static void AddButton(VisualElement parent, string name, string text, Action callback)
        {
            var button = new Button(callback) { name = name, text = text };
            button.style.minHeight = 38;
            button.style.marginTop = 6;
            parent.Add(button);
        }
    }
}
