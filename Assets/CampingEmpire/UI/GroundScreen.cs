using System;
using System.Globalization;
using System.IO;
using CampingEmpire.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace CampingEmpire.UI
{
    /// <summary>Shows patch height. Mowing changes only the tended patch. The care board remains the authority.</summary>
    public sealed class GroundScreen : MonoBehaviour
    {
        public const string PanelName = "ground-panel";

        private GroundCare care;
        private string patchId;
        private string armedActorId;
        private GameLanguage language;
        private Label error;

        public void Show(GroundCare source, string id, GameLanguage spoken)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            if (spoken != GameLanguage.German && spoken != GameLanguage.English)
                throw new ArgumentOutOfRangeException(nameof(spoken));

            care = source;
            patchId = id;
            language = spoken;
            armedActorId = GroundCare.PlayerId;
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

        public void Tend() => Run(() => care.Finish(patchId, armedActorId));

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
            GroundPatch focus = care.Find(patchId);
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
            var title = new Label(Text("Pflege", "Grounds")) { name = "ground-title" };
            title.style.fontSize = 32;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            panel.Add(title);

            panel.Add(Caption("actor-caption", "Akteur", "Actor"));
            panel.Add(new Label(armedActorId) { name = "actor-id" });
            panel.Add(Caption("height-caption", "Höhe", "Height"));
            var patches = care.Patches();
            for (int i = 0; i < patches.Count; i++)
                panel.Add(Row(patches[i]));

            AddButton(panel, "tend", ActionText(focus.Cover), Tend);
            AddButton(panel, "toggle-pause", care.Paused ? Text("Weiter", "Resume") : Text("Pause", "Pause"), TogglePause);
            AddButton(panel, "toggle-language", Text("Sprache: Deutsch", "Language: English"),
                () => UseLanguage(language == GameLanguage.German ? GameLanguage.English : GameLanguage.German));
            error = new Label(string.Empty) { name = "screen-error" };
            error.style.whiteSpace = WhiteSpace.Normal;
            error.style.color = new Color(1f, 0.55f, 0.45f);
            panel.Add(error);
            root.Add(panel);
        }

        private VisualElement Row(GroundPatch patch)
        {
            var row = new VisualElement { name = "row-" + patch.Id };
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.FlexEnd;
            row.style.marginTop = 8;
            var caption = new Label(CoverText(patch.Cover)) { name = "cover-" + patch.Id };
            caption.style.width = 120;
            caption.style.unityFontStyleAndWeight = FontStyle.Bold;
            row.Add(caption);
            var amount = new Label(patch.HeightMillimeters.ToString(CultureInfo.InvariantCulture))
            {
                name = "mm-" + patch.Id
            };
            amount.style.width = 64;
            row.Add(amount);
            var bar = new VisualElement { name = "bar-" + patch.Id };
            bar.style.width = 36;
            bar.style.height = new Length(patch.HeightMillimeters, LengthUnit.Pixel);
            bar.style.backgroundColor = new Color(0.36f, 0.62f, 0.28f, 1f);
            row.Add(bar);
            return row;
        }

        private string ActionText(PatchCover cover)
        {
            if (cover == PatchCover.Lawn)
                return Text("Mähen", "Mow");
            if (cover == PatchCover.Hedge)
                return Text("Schneiden", "Trim");
            if (cover == PatchCover.Leaves)
                return Text("Rechen", "Rake");
            if (cover == PatchCover.Bed)
                return Text("Gießen", "Water");
            throw new InvalidDataException("Unknown ground cover.");
        }

        private string CoverText(PatchCover cover)
        {
            if (cover == PatchCover.Lawn)
                return Text("Rasen", "Lawn");
            if (cover == PatchCover.Hedge)
                return Text("Hecke", "Hedge");
            if (cover == PatchCover.Leaves)
                return Text("Laub", "Leaves");
            if (cover == PatchCover.Bed)
                return Text("Beet", "Bed");
            throw new InvalidDataException("Unknown ground cover.");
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
