using System;
using System.Globalization;
using System.IO;
using CampingEmpire.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace CampingEmpire.UI
{
    /// <summary>Shows a fault and its part. Repair spends the bench stock once. The board remains the authority.</summary>
    public sealed class RepairScreen : MonoBehaviour
    {
        public const string PanelName = "repair-panel";

        private SiteRepair repair;
        private string fixtureId;
        private string armedActorId;
        private GameLanguage language;
        private Label error;

        public void Show(SiteRepair source, string id, GameLanguage spoken)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            if (spoken != GameLanguage.German && spoken != GameLanguage.English)
                throw new ArgumentOutOfRangeException(nameof(spoken));

            source.Find(id);
            repair = source;
            fixtureId = id;
            language = spoken;
            armedActorId = SiteRepair.PlayerId;
            Rebuild();
        }

        public void Arm(string actorId)
        {
            if (actorId == null)
                throw new ArgumentNullException(nameof(actorId));
            armedActorId = actorId;
            if (repair != null)
                Rebuild();
        }

        public void UseLanguage(GameLanguage spoken)
        {
            if (spoken != GameLanguage.German && spoken != GameLanguage.English)
                throw new ArgumentOutOfRangeException(nameof(spoken));
            language = spoken;
            Rebuild();
        }

        public void Mend() => Run(() => repair.FinishRepair(fixtureId, armedActorId));

        public void TogglePause() => Run(() =>
        {
            if (repair.Paused)
                repair.Resume();
            else
                repair.Pause();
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
            var title = new Label(Text("Reparatur", "Repair")) { name = "repair-title" };
            title.style.fontSize = 32;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            panel.Add(title);

            panel.Add(Caption("point-caption", "Werkbank", "Workbench"));
            panel.Add(new Label(SiteRepair.PointId) { name = "point-id" });
            Fixture selected = repair.Find(fixtureId);
            panel.Add(Caption("supply-caption", "Teil", "Part"));
            panel.Add(new Label(repair.Stock(SiteRepair.PartFor(selected.Kind)).ToString(CultureInfo.InvariantCulture))
            {
                name = "supply-value"
            });
            panel.Add(Caption("reach-caption", "Reichweite", "Reach"));
            panel.Add(new Label(SiteRepair.ReachCentimeters.ToString(CultureInfo.InvariantCulture))
            {
                name = "reach-value"
            });
            panel.Add(Caption("fault-caption", "Defekt", "Fault"));
            panel.Add(Caption("distance-caption", "Abstand", "Distance"));
            var fixtures = repair.Fixtures();
            for (int i = 0; i < fixtures.Count; i++)
                panel.Add(Row(fixtures[i]));

            AddButton(panel, "mend", Text("Reparieren", "Repair"), Mend);
            AddButton(panel, "toggle-pause", repair.Paused ? Text("Weiter", "Resume") : Text("Pause", "Pause"), TogglePause);
            AddButton(panel, "toggle-language", Text("Sprache: Deutsch", "Language: English"),
                () => UseLanguage(language == GameLanguage.German ? GameLanguage.English : GameLanguage.German));
            error = new Label(string.Empty) { name = "screen-error" };
            error.style.whiteSpace = WhiteSpace.Normal;
            error.style.color = new Color(1f, 0.55f, 0.45f);
            panel.Add(error);
            root.Add(panel);
        }

        private VisualElement Row(Fixture fixture)
        {
            var row = new VisualElement { name = "row-" + fixture.Id };
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.FlexEnd;
            row.style.marginTop = 8;
            var caption = new Label(KindText(fixture.Kind)) { name = "kind-" + fixture.Id };
            caption.style.width = 140;
            caption.style.unityFontStyleAndWeight = FontStyle.Bold;
            row.Add(caption);
            var amount = new Label(fixture.Fault.ToString(CultureInfo.InvariantCulture)) { name = "fault-" + fixture.Id };
            amount.style.width = 48;
            row.Add(amount);
            var gap = new Label(repair.Gap(armedActorId, fixture.Id).ToString(CultureInfo.InvariantCulture))
            {
                name = "gap-" + fixture.Id
            };
            gap.style.width = 64;
            row.Add(gap);
            var tool = new Label(SiteRepair.ToolFor(fixture.Kind)) { name = "tool-" + fixture.Id };
            tool.style.width = 120;
            row.Add(tool);
            var bar = new VisualElement { name = "bar-" + fixture.Id };
            bar.style.width = 36;
            bar.style.height = new Length(fixture.Fault, LengthUnit.Pixel);
            bar.style.backgroundColor = new Color(0.75f, 0.28f, 0.18f, 1f);
            row.Add(bar);
            return row;
        }

        private string KindText(FixtureKind kind)
        {
            if (kind == FixtureKind.Lamp)
                return Text("Lampe", "Lamp");
            if (kind == FixtureKind.Fuse)
                return Text("Sicherung", "Fuse");
            if (kind == FixtureKind.Water)
                return Text("Wasser", "Water");
            if (kind == FixtureKind.Fence)
                return Text("Zaun", "Fence");
            if (kind == FixtureKind.Path)
                return Text("Weg", "Path");
            throw new InvalidDataException("Unknown fixture.");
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
