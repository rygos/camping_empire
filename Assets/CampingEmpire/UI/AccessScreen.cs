using System;
using System.Globalization;
using System.IO;
using CampingEmpire.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace CampingEmpire.UI
{
    /// <summary>Zone card, holder and the visible reason. The gate remains the authority.</summary>
    public sealed class AccessScreen : MonoBehaviour
    {
        public const string PanelName = "access-panel";

        private AccessGate gate;
        private string cardId;
        private string armedZoneId;
        private GameLanguage language;
        private int nowMinute;
        private Label error;

        public void Show(AccessGate source, string passId, GameLanguage spoken, int minute)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (passId == null)
                throw new ArgumentNullException(nameof(passId));
            if (spoken != GameLanguage.German && spoken != GameLanguage.English)
                throw new ArgumentOutOfRangeException(nameof(spoken));
            if (minute < 0)
                throw new InvalidDataException("Day minute cannot be negative.");

            gate = source;
            cardId = passId;
            language = spoken;
            nowMinute = minute;
            armedZoneId = gate.Card(cardId).ZoneId;
            Rebuild();
        }

        public void Arm(string zoneId)
        {
            if (zoneId == null)
                throw new ArgumentNullException(nameof(zoneId));
            armedZoneId = zoneId;
            if (gate != null)
                Rebuild();
        }

        public void SetMinute(int minute)
        {
            if (minute < 0)
                throw new InvalidDataException("Day minute cannot be negative.");
            nowMinute = minute;
            Rebuild();
        }

        public void UseLanguage(GameLanguage spoken)
        {
            if (spoken != GameLanguage.German && spoken != GameLanguage.English)
                throw new ArgumentOutOfRangeException(nameof(spoken));
            language = spoken;
            Rebuild();
        }

        public void Admit() => Run(() => gate.Admit(cardId, armedZoneId, nowMinute));

        public void Checkout() => Run(() => gate.Checkout(cardId, nowMinute));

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
            AccessDetail card = gate.Card(cardId);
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
            var title = new Label(Text("Zugang", "Access")) { name = "access-title" };
            title.style.fontSize = 32;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            panel.Add(title);

            panel.Add(Caption("holder-caption", "Inhaber", "Holder"));
            panel.Add(new Label(card.HolderId) { name = "holder-id" });
            panel.Add(new Label(HolderKind(card.Holder)) { name = "holder-kind" });
            panel.Add(Caption("zone-caption", "Zone", "Zone"));
            panel.Add(new Label(armedZoneId) { name = "zone-id" });
            panel.Add(Caption("expiry-caption", "gültig bis", "valid until"));
            panel.Add(new Label(card.ExpiresMinute.ToString(CultureInfo.InvariantCulture)) { name = "expiry-minute" });
            panel.Add(Caption("state-caption", "Status", "Status"));
            panel.Add(new Label(StateText(card)) { name = "card-state" });

            AddButton(panel, "admit", Text("Einlassen", "Admit"), Admit);
            AddButton(panel, "check-out", Text("Abmelden", "Check out"), Checkout);
            AddButton(panel, "toggle-language", Text("Sprache: Deutsch", "Language: English"),
                () => UseLanguage(language == GameLanguage.German ? GameLanguage.English : GameLanguage.German));
            error = new Label(string.Empty) { name = "screen-error" };
            error.style.whiteSpace = WhiteSpace.Normal;
            error.style.color = new Color(1f, 0.55f, 0.45f);
            panel.Add(error);
            root.Add(panel);
        }

        private string HolderKind(AccessHolder holder)
        {
            if (holder == AccessHolder.Guest)
                return Text("Gast", "guest");
            if (holder == AccessHolder.Visitor)
                return Text("Tagesgast", "day guest");
            throw new InvalidDataException("Unknown card holder.");
        }

        private string StateText(AccessDetail card)
        {
            if (card.Revoked)
                return Text("widerrufen", "revoked");
            if (nowMinute >= card.ExpiresMinute)
                return Text("abgelaufen", "expired");
            return Text("gültig", "valid");
        }

        private Label Caption(string name, string german, string english)
        {
            var label = new Label(Text(german, english)) { name = name };
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.marginTop = 8;
            return label;
        }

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
