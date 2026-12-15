using System;
using System.Globalization;
using System.IO;
using CampingEmpire.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace CampingEmpire.UI
{
    /// <summary>Shows dirt and the bin. Cleaning spends the station's material once. The board remains the authority.</summary>
    public sealed class CleanScreen : MonoBehaviour
    {
        public const string PanelName = "clean-panel";

        private Housekeeping care;
        private string roomId;
        private string armedActorId;
        private GameLanguage language;
        private Label error;

        public void Show(Housekeeping source, string id, GameLanguage spoken)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            if (spoken != GameLanguage.German && spoken != GameLanguage.English)
                throw new ArgumentOutOfRangeException(nameof(spoken));

            care = source;
            roomId = id;
            language = spoken;
            armedActorId = Housekeeping.PlayerId;
            Rebuild();
        }

        public void Arm(string actorId)
        {
            if (actorId == null)
                throw new ArgumentNullException(nameof(actorId));
            armedActorId = actorId;
            if (care != null)
                Rebuild();
        }

        public void UseLanguage(GameLanguage spoken)
        {
            if (spoken != GameLanguage.German && spoken != GameLanguage.English)
                throw new ArgumentOutOfRangeException(nameof(spoken));
            language = spoken;
            Rebuild();
        }

        public void Tend() => Run(() => care.FinishClean(roomId, armedActorId));

        public void TogglePause() => Run(() =>
        {
            if (care.Paused)
                care.Resume();
            else
                care.Pause();
        });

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
            var title = new Label(Text("Reinigung", "Cleaning")) { name = "clean-title" };
            title.style.fontSize = 32;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            panel.Add(title);

            panel.Add(Caption("point-caption", "Reinigungspunkt", "Cleaning point"));
            panel.Add(new Label(Housekeeping.PointId) { name = "point-id" });
            panel.Add(Caption("supply-caption", "Mittel", "Supply"));
            panel.Add(new Label(care.Stock(Housekeeping.SoapId).ToString(CultureInfo.InvariantCulture))
            {
                name = "supply-value"
            });
            panel.Add(Caption("dirt-caption", "Schmutz", "Dirt"));
            var rooms = care.Rooms();
            for (int i = 0; i < rooms.Count; i++)
                panel.Add(Row(rooms[i]));

            AddButton(panel, "tend", Text("Reinigen", "Clean"), Tend);
            AddButton(panel, "toggle-pause", care.Paused ? Text("Weiter", "Resume") : Text("Pause", "Pause"), TogglePause);
            AddButton(panel, "toggle-language", Text("Sprache: Deutsch", "Language: English"),
                () => UseLanguage(language == GameLanguage.German ? GameLanguage.English : GameLanguage.German));
            error = new Label(string.Empty) { name = "screen-error" };
            error.style.whiteSpace = WhiteSpace.Normal;
            error.style.color = new Color(1f, 0.55f, 0.45f);
            panel.Add(error);
            root.Add(panel);
        }

        private VisualElement Row(CleanRoom room)
        {
            var row = new VisualElement { name = "row-" + room.Id };
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.FlexEnd;
            row.style.marginTop = 8;
            var caption = new Label(KindText(room.Kind)) { name = "kind-" + room.Id };
            caption.style.width = 140;
            caption.style.unityFontStyleAndWeight = FontStyle.Bold;
            row.Add(caption);
            var amount = new Label(room.Dirt.ToString(CultureInfo.InvariantCulture)) { name = "dirt-" + room.Id };
            amount.style.width = 48;
            row.Add(amount);
            var trash = new Label(room.Trash.ToString(CultureInfo.InvariantCulture) + "/"
                + room.Capacity.ToString(CultureInfo.InvariantCulture))
            {
                name = "trash-" + room.Id
            };
            trash.style.width = 48;
            row.Add(trash);
            var bar = new VisualElement { name = "bar-" + room.Id };
            bar.style.width = 36;
            bar.style.height = new Length(room.Dirt, LengthUnit.Pixel);
            bar.style.backgroundColor = new Color(0.45f, 0.38f, 0.28f, 1f);
            row.Add(bar);
            return row;
        }

        private string KindText(CleanRoomKind kind)
        {
            if (kind == CleanRoomKind.Toilet)
                return Text("WC", "Toilet");
            if (kind == CleanRoomKind.Shower)
                return Text("Dusche", "Shower");
            if (kind == CleanRoomKind.Lodging)
                return Text("Unterkunft", "Lodging");
            throw new InvalidDataException("Unknown room.");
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
