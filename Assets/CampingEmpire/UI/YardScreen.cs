using System;
using System.Globalization;
using System.IO;
using CampingEmpire.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace CampingEmpire.UI
{
    /// <summary>Shows fuel, runtime and the detail band. The yard remains the authority.</summary>
    public sealed class YardScreen : MonoBehaviour
    {
        public const string PanelName = "yard-panel";
        public const int RunMinutes = 10;

        private MachineYard yard;
        private string machineId;
        private string armedActorId;
        private GameLanguage language;
        private Label error;

        public void Show(MachineYard source, string id, GameLanguage spoken)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            if (spoken != GameLanguage.German && spoken != GameLanguage.English)
                throw new ArgumentOutOfRangeException(nameof(spoken));

            source.Find(id);
            yard = source;
            machineId = id;
            language = spoken;
            armedActorId = MachineYard.PlayerId;
            Rebuild();
        }

        public void Arm(string actorId)
        {
            if (actorId == null)
                throw new ArgumentNullException(nameof(actorId));
            armedActorId = actorId;
            if (yard != null)
                Rebuild();
        }

        public void UseLanguage(GameLanguage spoken)
        {
            if (spoken != GameLanguage.German && spoken != GameLanguage.English)
                throw new ArgumentOutOfRangeException(nameof(spoken));
            language = spoken;
            Rebuild();
        }

        public void Board() => Run(() => yard.Board(machineId, armedActorId));

        public void Leave() => Run(() => yard.Disembark(machineId, armedActorId));

        public void Drive() => Run(() => yard.Tick(RunMinutes));

        public void GiveBack() => Run(() => yard.ReturnMachine(machineId, armedActorId));

        public void TogglePause() => Run(() =>
        {
            if (yard.Paused)
                yard.Resume();
            else
                yard.Pause();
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
            var title = new Label(Text("Geräte", "Machines")) { name = "yard-title" };
            title.style.fontSize = 32;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            panel.Add(title);

            panel.Add(Caption("point-caption", "Gerätehof", "Machine yard"));
            panel.Add(new Label(MachineYard.PointId) { name = "point-id" });
            panel.Add(Caption("fuel-caption", "Kraftstoff", "Fuel"));
            panel.Add(Caption("runtime-caption", "Laufzeit", "Runtime"));
            panel.Add(Caption("detail-caption", "Detailstufe", "Detail"));
            var machines = yard.Machines();
            for (int i = 0; i < machines.Count; i++)
                panel.Add(Row(machines[i]));

            AddButton(panel, "board", Text("Einsteigen", "Board"), Board);
            AddButton(panel, "leave", Text("Aussteigen", "Exit"), Leave);
            AddButton(panel, "drive", Text("Laufen", "Run"), Drive);
            AddButton(panel, "give-back", Text("Zurückgeben", "Return"), GiveBack);
            AddButton(panel, "toggle-pause", yard.Paused ? Text("Weiter", "Resume") : Text("Pause", "Pause"), TogglePause);
            AddButton(panel, "toggle-language", Text("Sprache: Deutsch", "Language: English"),
                () => UseLanguage(language == GameLanguage.German ? GameLanguage.English : GameLanguage.German));
            error = new Label(string.Empty) { name = "screen-error" };
            error.style.whiteSpace = WhiteSpace.Normal;
            error.style.color = new Color(1f, 0.55f, 0.45f);
            panel.Add(error);
            root.Add(panel);
        }

        private VisualElement Row(WorkMachine machine)
        {
            var row = new VisualElement { name = "row-" + machine.Id };
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.FlexEnd;
            row.style.marginTop = 8;
            var caption = new Label(KindText(machine.Kind)) { name = "kind-" + machine.Id };
            caption.style.width = 160;
            caption.style.unityFontStyleAndWeight = FontStyle.Bold;
            row.Add(caption);
            var fuel = new Label(machine.Fuel.ToString(CultureInfo.InvariantCulture)) { name = "fuel-" + machine.Id };
            fuel.style.width = 48;
            row.Add(fuel);
            var runtime = new Label(machine.Runtime.ToString(CultureInfo.InvariantCulture))
            {
                name = "runtime-" + machine.Id
            };
            runtime.style.width = 48;
            row.Add(runtime);
            var hold = new Label(machine.Holder ?? "-") { name = "hold-" + machine.Id };
            hold.style.width = 120;
            row.Add(hold);
            var band = new Label(BandText(machine.Detail)) { name = "lod-" + machine.Id };
            band.style.width = 72;
            row.Add(band);
            var bar = new VisualElement { name = "bar-" + machine.Id };
            bar.style.width = 36;
            bar.style.height = new Length(machine.Fuel, LengthUnit.Pixel);
            bar.style.backgroundColor = new Color(0.85f, 0.62f, 0.18f, 1f);
            row.Add(bar);
            return row;
        }

        private string KindText(MachineKind kind)
        {
            if (kind == MachineKind.Rider)
                return Text("Aufsitzmäher", "Rider");
            if (kind == MachineKind.Trimmer)
                return Text("Motorsense", "Trimmer");
            if (kind == MachineKind.Washer)
                return Text("Hochdruckreiniger", "Washer");
            if (kind == MachineKind.Cart)
                return Text("Golfcart", "Golf cart");
            if (kind == MachineKind.Tractor)
                return Text("Traktor", "Tractor");
            if (kind == MachineKind.Van)
                return Text("Transporter", "Van");
            if (kind == MachineKind.Trailer)
                return Text("Anhänger", "Trailer");
            if (kind == MachineKind.Plow)
                return Text("Schneepflug", "Snow plow");
            throw new InvalidDataException("Unknown machine.");
        }

        private string BandText(DetailBand band)
        {
            if (band == DetailBand.Near)
                return Text("Nah", "Near");
            if (band == DetailBand.Mid)
                return Text("Mittel", "Mid");
            if (band == DetailBand.Far)
                return Text("Fern", "Far");
            throw new InvalidDataException("Unknown detail.");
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
