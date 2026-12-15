using System;
using System.Globalization;
using System.IO;
using CampingEmpire.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace CampingEmpire.UI
{
    /// <summary>Claim, remaining work and the visible reason. The board remains the authority.</summary>
    public sealed class WorkScreen : MonoBehaviour
    {
        public const string PanelName = "work-panel";
        public const int StepMinutes = 10;

        private WorkOrderBoard board;
        private string orderId;
        private string armedActorId;
        private GameLanguage language;
        private Label error;

        public void Show(WorkOrderBoard source, string id, GameLanguage spoken)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            if (spoken != GameLanguage.German && spoken != GameLanguage.English)
                throw new ArgumentOutOfRangeException(nameof(spoken));

            board = source;
            orderId = id;
            language = spoken;
            armedActorId = board.Find(orderId).ActorId;
            Rebuild();
        }

        public void Arm(string actorId)
        {
            if (actorId == null)
                throw new ArgumentNullException(nameof(actorId));
            armedActorId = actorId;
            if (board != null)
                Rebuild();
        }

        public void UseLanguage(GameLanguage spoken)
        {
            if (spoken != GameLanguage.German && spoken != GameLanguage.English)
                throw new ArgumentOutOfRangeException(nameof(spoken));
            language = spoken;
            Rebuild();
        }

        public void Claim() => Run(() => board.Claim(orderId, armedActorId));

        public void Work() => Run(() =>
        {
            if (board.Paused)
                throw new InvalidDataException("Work is paused.");
            WorkOrder order = board.Find(orderId);
            if (order.Status == WorkStatus.Claimed)
                board.Start(orderId);
            board.Tick(StepMinutes);
        });

        public void Release() => Run(() => board.Release(orderId));

        public void TogglePause() => Run(() =>
        {
            if (board.Paused)
                board.Resume();
            else
                board.Pause();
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
            WorkOrder order = board.Find(orderId);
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
            var title = new Label(Text("Arbeit", "Work")) { name = "work-title" };
            title.style.fontSize = 32;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            panel.Add(title);

            panel.Add(Caption("status-caption", "Status", "Status"));
            panel.Add(new Label(StatusText(order.Status)) { name = "status-value" });
            panel.Add(Caption("actor-caption", "Akteur", "Actor"));
            panel.Add(new Label(order.ActorId ?? Text("niemand", "nobody")) { name = "actor-id" });
            panel.Add(Caption("progress-caption", "Rest", "Remaining"));
            panel.Add(Amount("progress-value", order.RemainingMinutes));
            panel.Add(Caption("priority-caption", "Priorität", "Priority"));
            panel.Add(Amount("priority-value", order.Priority));
            panel.Add(Caption("result-caption", "Ausgabe", "Output"));
            panel.Add(Amount("result-value", ResultCount(order.Id)));

            AddButton(panel, "claim", Text("Übernehmen", "Claim"), Claim);
            AddButton(panel, "work", Text("Arbeiten", "Work"), Work);
            AddButton(panel, "release", Text("Abgeben", "Release"), Release);
            AddButton(panel, "toggle-pause", board.Paused ? Text("Weiter", "Resume") : Text("Pause", "Pause"), TogglePause);
            AddButton(panel, "toggle-language", Text("Sprache: Deutsch", "Language: English"),
                () => UseLanguage(language == GameLanguage.German ? GameLanguage.English : GameLanguage.German));
            error = new Label(string.Empty) { name = "screen-error" };
            error.style.whiteSpace = WhiteSpace.Normal;
            error.style.color = new Color(1f, 0.55f, 0.45f);
            panel.Add(error);
            root.Add(panel);
        }

        private int ResultCount(string id)
        {
            int count = 0;
            var results = board.Results;
            for (int i = 0; i < results.Count; i++)
            {
                if (string.Equals(results[i].OrderId, id, StringComparison.Ordinal))
                    count++;
            }

            return count;
        }

        private string StatusText(WorkStatus status)
        {
            if (status == WorkStatus.Pending)
                return Text("offen", "pending");
            if (status == WorkStatus.Claimed)
                return Text("übernommen", "claimed");
            if (status == WorkStatus.InProgress)
                return Text("in Arbeit", "in progress");
            if (status == WorkStatus.Completed)
                return Text("fertig", "complete");
            if (status == WorkStatus.Cancelled)
                return Text("abgebrochen", "cancelled");
            throw new InvalidDataException("Unknown work status.");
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
