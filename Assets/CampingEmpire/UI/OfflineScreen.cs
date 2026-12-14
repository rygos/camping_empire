using System;
using CampingEmpire.Application;
using CampingEmpire.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace CampingEmpire.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class OfflineScreen : MonoBehaviour
    {
        private Label error;
        private Label prompt;
        private Button navigation;
        private VisualElement controls;

        private static string Text(GameLanguage language, string german, string english)
            => language == GameLanguage.German ? german : english;

        public void ShowMenu(GameSettings settings, Action start, Action<GameLanguage, int> update)
        {
            var language = settings.Language;
            var panel = CreatePanel("Camping Empire", Text(language, "Entwicklungsstand: Grundgerüst", "Development build: skeleton"));
            navigation = AddButton(panel, "start-game", Text(language, "Neues Spiel", "New game"), start);
            controls = new VisualElement();
            panel.Add(controls);
            var heading = new Label(Text(language, "Einstellungen", "Settings"));
            heading.style.marginTop = 18;
            heading.style.unityFontStyleAndWeight = FontStyle.Bold;
            controls.Add(heading);
            var volume = new SliderInt(Text(language, "Gesamtlautstärke", "Master volume"), 0, 100)
            {
                name = "master-volume"
            };
            AddButton(controls, "toggle-language", Text(language, "Sprache: Deutsch", "Language: English"),
                () => update(language == GameLanguage.German ? GameLanguage.English : GameLanguage.German, volume.value));
            volume.SetValueWithoutNotify(settings.MasterVolumePercent);
            volume.RegisterValueChangedCallback(evt => update(language, evt.newValue));
            controls.Add(volume);
            error = AddError(panel);
        }

        public void ShowWorld(GameSettings settings, Action returnToMenu)
        {
            var language = settings.Language;
            var panel = CreatePanel(Text(language, "Campingplatz", "Campsite"),
                Text(language, "Technischer Szenenstart – noch kein Spielbetrieb.", "Technical scene startup – gameplay not yet available."));
            navigation = AddButton(panel, "return-menu", Text(language, "Zurück zum Hauptmenü", "Return to main menu"), returnToMenu);
            error = AddError(panel);
        }

        public static string PaceText(GameLanguage language, SimulationSpeed speed)
        {
            if (language != GameLanguage.German && language != GameLanguage.English)
                throw new ArgumentOutOfRangeException(nameof(language));

            switch (speed)
            {
                case SimulationSpeed.Paused:
                    return language == GameLanguage.German ? "Pause" : "Paused";
                case SimulationSpeed.Normal:
                    return "1\u00d7";
                case SimulationSpeed.Double:
                    return "2\u00d7";
                case SimulationSpeed.Fivefold:
                    return "5\u00d7";
                case SimulationSpeed.Tenfold:
                    return "10\u00d7";
                default:
                    throw new ArgumentOutOfRangeException(nameof(speed));
            }
        }

        public void ShowPace(GameLanguage language, SimulationSpeed speed, Action pause, Action tenfold)
        {
            if (pause == null)
                throw new ArgumentNullException(nameof(pause));
            if (tenfold == null)
                throw new ArgumentNullException(nameof(tenfold));

            string caption = PaceText(language, speed);
            var panel = GetComponent<UIDocument>().rootVisualElement?.Q("offline-panel");
            if (panel == null)
                throw new InvalidOperationException("The world screen has no panel.");

            var label = new Label(caption) { name = "simulation-speed" };
            label.style.marginTop = 12;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            panel.Add(label);
            AddButton(panel, "speed-pause", "Pause", pause);
            AddButton(panel, "speed-tenfold", "10\u00d7", tenfold);
        }

        public void SetPace(GameLanguage language, SimulationSpeed speed)
        {
            string caption = PaceText(language, speed);
            var label = GetComponent<UIDocument>().rootVisualElement?.Q<Label>("simulation-speed");
            if (label != null)
                label.text = caption;
        }

        public void SetNavigationPending(bool pending)
        {
            navigation?.SetEnabled(!pending);
            controls?.SetEnabled(!pending);
        }

        public void ShowError(string message)
        {
            if (error != null)
                error.text = message;
        }

        public void ShowPrompt(string text)
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            if (root == null)
                return;
            if (prompt == null || prompt.parent == null)
            {
                prompt = new Label { name = "interaction-prompt", pickingMode = PickingMode.Ignore };
                prompt.style.position = Position.Absolute;
                prompt.style.left = 0;
                prompt.style.right = 0;
                prompt.style.bottom = 72;
                prompt.style.fontSize = 20;
                prompt.style.unityTextAlign = TextAnchor.MiddleCenter;
                prompt.style.unityFontStyleAndWeight = FontStyle.Bold;
                root.Add(prompt);
            }

            prompt.text = text ?? string.Empty;
            prompt.style.display = string.IsNullOrEmpty(prompt.text) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private VisualElement CreatePanel(string title, string subtitle)
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            controls = null;
            root.style.flexGrow = 1;
            root.style.alignItems = Align.Center;
            root.style.justifyContent = Justify.Center;
            var panel = new VisualElement { name = "offline-panel" };
            panel.style.width = new Length(90, LengthUnit.Percent);
            panel.style.maxWidth = 480;
            panel.style.paddingLeft = 24;
            panel.style.paddingRight = 24;
            panel.style.paddingTop = 24;
            panel.style.paddingBottom = 24;
            panel.style.backgroundColor = new Color(0.08f, 0.13f, 0.10f, 0.95f);
            panel.style.color = Color.white;
            var header = new Label(title);
            header.style.fontSize = 32;
            header.style.unityFontStyleAndWeight = FontStyle.Bold;
            panel.Add(header);
            var description = new Label(subtitle);
            description.style.whiteSpace = WhiteSpace.Normal;
            description.style.marginBottom = 18;
            panel.Add(description);
            root.Add(panel);
            return panel;
        }

        private static Button AddButton(VisualElement parent, string name, string text, Action callback)
        {
            var button = new Button(callback) { name = name, text = text };
            button.style.minHeight = 38;
            button.style.marginTop = 6;
            parent.Add(button);
            return button;
        }

        private static Label AddError(VisualElement panel)
        {
            var label = new Label { name = "screen-error" };
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.color = new Color(1f, 0.55f, 0.45f);
            panel.Add(label);
            return label;
        }
    }
}
