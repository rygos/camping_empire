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
        private VisualElement worldPanel;
        private VisualElement paceBar;
        private Label calendar;
        private Label menuHint;
        private Button yardButton;

        private static string Text(GameLanguage language, string german, string english)
            => language == GameLanguage.German ? german : english;

        public void ShowMenu(GameSettings settings, Action start, Action<GameLanguage, int> update)
        {
            var language = settings.Language;
            var panel = CreatePanel("Camping Empire", Text(language,
                "Offline spielen. Der Spielfortschritt gilt für diese Sitzung.",
                "Play offline. Progress lasts for this session."));
            navigation = AddButton(panel, "start-game", Text(language, "Neues Spiel", "New game"), start);
            navigation.AddToClassList("primary-action");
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
            navigation.Focus();
        }

        public void ShowWorld(GameSettings settings, Action returnToMenu)
        {
            var language = settings.Language;
            worldPanel = CreatePanel(Text(language, "Campingplatz", "Campsite"),
                Text(language, "Mit Esc öffnest und schließt du das Platzmenü.", "Press Esc to open or close the site menu."));
            controls = new VisualElement();
            worldPanel.Add(controls);
            navigation = AddButton(worldPanel, "return-menu", Text(language, "Zurück zum Hauptmenü", "Return to main menu"), returnToMenu);
            error = AddError(worldPanel);
            error.name = "world-error";
        }

        public void ShowSiteActions(GameLanguage language, Action openYard, Action explore)
        {
            yardButton = AddButton(controls, "open-yard", Text(language, "Gerätehof", "Machine yard"), openYard);
            yardButton.AddToClassList("primary-action");
            AddButton(controls, "explore", Text(language, "Platz erkunden", "Explore campsite"), explore);
            yardButton.Focus();
        }

        public void SetSiteMenu(bool visible, bool exploring)
        {
            worldPanel.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            menuHint.style.display = exploring ? DisplayStyle.Flex : DisplayStyle.None;
            paceBar.SetEnabled(!exploring);
            if (visible)
                yardButton.Focus();
        }

        public void ShowTime(DateTime instant, GameLanguage language)
        {
            string format = language == GameLanguage.German ? "dd.MM.yyyy   HH:mm" : "dd MMM yyyy   HH:mm";
            calendar.text = instant.ToString(format, System.Globalization.CultureInfo.InvariantCulture);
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

        public void ShowPace(GameLanguage language, SimulationSpeed speed, Action pause, Action tenfold, Action normal = null)
        {
            if (pause == null)
                throw new ArgumentNullException(nameof(pause));
            if (tenfold == null)
                throw new ArgumentNullException(nameof(tenfold));

            string caption = PaceText(language, speed);
            if (worldPanel?.parent == null)
                throw new InvalidOperationException("The world screen has no panel.");
            var root = worldPanel.parent;
            var hud = new VisualElement { name = "world-hud" };
            root.Add(hud);
            calendar = new Label { name = "world-clock" };
            hud.Add(calendar);
            hud.Add(new Label(caption) { name = "simulation-speed" });
            paceBar = new VisualElement { name = "pace-bar" };
            hud.Add(paceBar);
            AddButton(paceBar, "speed-pause", "Pause", pause);
            if (normal != null)
                AddButton(paceBar, "speed-normal", "1\u00d7", normal);
            AddButton(paceBar, "speed-tenfold", "10\u00d7", tenfold);
            menuHint = new Label(Text(language, "Esc   Platzmenü", "Esc   Site menu")) { name = "site-hint" };
            menuHint.style.display = DisplayStyle.None;
            hud.Add(menuHint);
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
            panel.AddToClassList("site-menu");
            panel.style.width = new Length(90, LengthUnit.Percent);
            panel.style.maxWidth = 480;
            panel.style.paddingLeft = 24;
            panel.style.paddingRight = 24;
            panel.style.paddingTop = 24;
            panel.style.paddingBottom = 24;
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
