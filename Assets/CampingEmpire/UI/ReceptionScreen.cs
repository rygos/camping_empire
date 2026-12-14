using System;
using System.Collections.Generic;
using System.Globalization;
using CampingEmpire.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace CampingEmpire.UI
{
    /// <summary>Reception calendar, deposit, key and the final invoice. The desk remains the authority.</summary>
    public sealed class ReceptionScreen : MonoBehaviour
    {
        public const string PanelName = "reception-panel";

        private ReceptionDesk desk;
        private string reservationId;
        private GameLanguage language;
        private long nowMinutes;
        private int checkInMinute;
        private int checkOutMinute;
        private long openingWattHours;
        private long openingLiters;
        private long closingWattHours;
        private long closingLiters;
        private Label error;

        public void Show(ReceptionDesk source, string stayId, GameLanguage spoken, long minute)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (stayId == null)
                throw new ArgumentNullException(nameof(stayId));
            if (spoken != GameLanguage.German && spoken != GameLanguage.English)
                throw new ArgumentOutOfRangeException(nameof(spoken));

            desk = source;
            reservationId = stayId;
            language = spoken;
            nowMinutes = minute;
            Rebuild();
        }

        public void Arm(int arrivalMinute, int departureMinute, long openWattHours, long openLiters, long closeWattHours,
            long closeLiters)
        {
            checkInMinute = arrivalMinute;
            checkOutMinute = departureMinute;
            openingWattHours = openWattHours;
            openingLiters = openLiters;
            closingWattHours = closeWattHours;
            closingLiters = closeLiters;
        }

        public void UseLanguage(GameLanguage spoken)
        {
            if (spoken != GameLanguage.German && spoken != GameLanguage.English)
                throw new ArgumentOutOfRangeException(nameof(spoken));
            language = spoken;
            Rebuild();
        }

        public void CheckIn() => Run(() => desk.CheckIn(reservationId, checkInMinute, openingWattHours, openingLiters));

        public void CheckOut() => Run(() => desk.CheckOut(reservationId, checkOutMinute, closingWattHours, closingLiters));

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
            ReceptionStay stay = desk.Find(reservationId);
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
            var title = new Label(Text("Rezeption", "Reception")) { name = "reception-title" };
            title.style.fontSize = 32;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            panel.Add(title);

            panel.Add(Caption("lodging-caption", "Übernachtung", "Lodging"));
            panel.Add(Amount("lodging-cents", stay.LodgingCents));
            panel.Add(Caption("deposit-caption", "Anzahlung", "Deposit"));
            panel.Add(Amount("deposit-cents", stay.DepositCents));
            panel.Add(Caption("meter-caption", "Zähler", "Meters"));
            panel.Add(Amount("meter-cents", stay.MeterCents));
            panel.Add(Caption("due-caption", "Schlussrechnung", "Final invoice"));
            panel.Add(Amount("due-cents", stay.DueCents));
            panel.Add(Caption("nights-caption", "Nächte", "Nights"));
            panel.Add(new Label(stay.Nights.ToString(CultureInfo.InvariantCulture)) { name = "night-count" });
            panel.Add(Caption("key-caption", "Schlüssel", "Key"));
            panel.Add(new Label(stay.KeyId ?? Text("kein Schlüssel", "no key")) { name = "key-state" });

            IReadOnlyList<ReceptionNight> nights = desk.Calendar(stay.Arrival, stay.Departure.AddDays(1), nowMinutes);
            for (int i = 0; i < nights.Count; i++)
            {
                ReceptionNight night = nights[i];
                string mark = night.ReservationId ?? Text("frei", "free");
                string text = night.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + " "
                    + night.PitchId.ToString(CultureInfo.InvariantCulture) + " " + mark;
                panel.Add(new Label(text) { name = "night-" + i.ToString(CultureInfo.InvariantCulture) });
            }

            AddButton(panel, "check-in", Text("Einchecken", "Check in"), CheckIn);
            AddButton(panel, "check-out", Text("Abreise", "Depart"), CheckOut);
            AddButton(panel, "toggle-language", Text("Sprache: Deutsch", "Language: English"),
                () => UseLanguage(language == GameLanguage.German ? GameLanguage.English : GameLanguage.German));
            error = new Label(string.Empty) { name = "screen-error" };
            error.style.whiteSpace = WhiteSpace.Normal;
            error.style.color = new Color(1f, 0.55f, 0.45f);
            panel.Add(error);
            root.Add(panel);
        }

        private Label Caption(string name, string german, string english)
        {
            var label = new Label(Text(german, english)) { name = name };
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.marginTop = 8;
            return label;
        }

        private static Label Amount(string name, long cents) =>
            new Label(cents.ToString(CultureInfo.InvariantCulture)) { name = name };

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
