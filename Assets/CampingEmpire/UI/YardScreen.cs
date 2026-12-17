using System;
using System.Collections.Generic;
using System.IO;
using CampingEmpire.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace CampingEmpire.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class YardScreen : MonoBehaviour
    {
        public const string PanelName = "yard-panel";
        public const int RunMinutes = 10;

        private readonly List<YardRow> rows = new List<YardRow>();
        private MachineYard yard;
        private string machineId;
        private string armedActorId;
        private YardText copy;
        private Action close;
        private VisualElement panel;
        private Label error;
        private Label selectedName;
        private Label location;
        private Label guidance;
        private Button board;
        private Button reserve;
        private Button leave;
        private Button move;
        private Button giveBack;
        private Button pause;

        public bool IsOpen => panel?.parent != null;

        public void ShowWorld(MachineYard source, GameLanguage language, Action onClose)
        {
            close = onClose ?? throw new ArgumentNullException(nameof(onClose));
            Open(source, machineId ?? MachineYard.RiderId, language);
        }

        public void Show(MachineYard source, string id, GameLanguage spoken)
        {
            close = null;
            Open(source, id, spoken);
        }

        private void Open(MachineYard source, string id, GameLanguage language)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            source.Find(id);
            copy = new YardText(language);
            yard = source;
            machineId = id;
            armedActorId = MachineYard.PlayerId;
            Build();
        }

        public void Hide()
        {
            panel?.RemoveFromHierarchy();
            panel = null;
            rows.Clear();
        }

        public void Arm(string actorId)
        {
            armedActorId = actorId ?? throw new ArgumentNullException(nameof(actorId));
            if (IsOpen)
                Select(machineId);
        }

        public void UseLanguage(GameLanguage spoken)
        {
            copy = new YardText(spoken);
            if (IsOpen)
                Build();
        }

        public void Board() => Run(() => yard.Board(machineId, armedActorId));
        public void Leave() => Run(() => yard.Disembark(machineId, armedActorId));
        public void Drive() => RunManualClock(() => yard.Run(machineId, armedActorId, RunMinutes));
        public void GiveBack() => Run(() => yard.ReturnMachine(machineId, armedActorId));

        public void TogglePause() => RunManualClock(() =>
        {
            if (yard.Paused)
                yard.Resume();
            else
                yard.Pause();
        });

        private void RunManualClock(Action action)
        {
            if (close != null)
                throw new InvalidOperationException("The world clock controls the yard.");
            Run(action);
        }

        private void Run(Action action)
        {
            try
            {
                action();
                error.text = string.Empty;
                RefreshState();
            }
            catch (InvalidDataException exception)
            {
                error.text = close == null ? exception.Message : copy.Problem(exception.Message);
            }
        }

        private void Select(string id)
        {
            machineId = id;
            error.text = string.Empty;
            RefreshState();
            panel.Q<Button>("select-" + machineId).Focus();
        }

        public void RefreshState()
        {
            foreach (var row in rows)
            {
                WorkMachine machine = yard.Find(row.Id);
                bool selected = machine.Id == machineId;
                row.Present(machine, selected, close == null);
                if (selected)
                    PresentSelection(machine);
            }

            if (pause != null)
                pause.text = yard.Paused ? copy.Text("Weiter", "Resume") : "Pause";
        }

        private void PresentSelection(WorkMachine machine)
        {
            bool held = machine.Holder == armedActorId;
            bool aboard = machine.Occupant == armedActorId;
            bool atBay = machine.Place == MachineYard.WorkBayCentimeters;
            selectedName.text = copy.Kind(machine.Kind);
            location.text = machine.Place == machine.Home ? copy.Text("Stellplatz", "Home bay")
                : atBay ? copy.Text("Einsatzplatz", "Work bay") : copy.Text("Unterwegs", "Away");
            guidance.text = copy.Guidance(machine, yard.Paused);
            board.style.display = machine.CanBoard && !aboard ? DisplayStyle.Flex : DisplayStyle.None;
            leave.style.display = aboard ? DisplayStyle.Flex : DisplayStyle.None;
            reserve.text = machine.Carried ? copy.Text("Aufnehmen", "Pick up") : copy.Text("Reservieren", "Reserve");
            reserve.style.display = held ? DisplayStyle.None : DisplayStyle.Flex;
            board.SetEnabled(!yard.Paused && machine.Fuel > 0);
            reserve.SetEnabled(!yard.Paused && (!machine.Carried || machine.Fuel > 0));
            leave.SetEnabled(!yard.Paused);
            move.SetEnabled(!yard.Paused && held && !atBay && (!machine.CanBoard || (aboard && machine.Fuel > 0)));
            giveBack.SetEnabled(!yard.Paused && held);
        }

        private void Build()
        {
            Hide();
            var root = GetComponent<UIDocument>().rootVisualElement;
            panel = new VisualElement { name = PanelName };
            var header = new VisualElement { name = "yard-header" };
            header.Add(new Label(copy.Text("Gerätehof", "Machine yard")) { name = "point-caption" });
            if (close != null)
                header.Add(ActionButton("close-yard", copy.Text("Zurück   Esc", "Back   Esc"), close));
            else
                header.Add(new Label(MachineYard.PointId) { name = "point-id" });
            panel.Add(header);

            var content = new VisualElement { name = "yard-body" };
            var table = new VisualElement { name = "yard-table" };
            table.Add(YardRow.Header(copy));
            var list = new ScrollView(ScrollViewMode.Vertical) { name = "yard-list" };
            foreach (WorkMachine machine in yard.Machines())
            {
                var row = new YardRow(machine, copy, Select);
                rows.Add(row);
                list.Add(row);
            }
            table.Add(list);
            content.Add(table);
            content.Add(Details());
            panel.Add(content);
            root.Add(panel);
            Select(machineId);
        }

        private VisualElement Details()
        {
            var details = new ScrollView(ScrollViewMode.Vertical) { name = "yard-details" };
            location = new Label { name = "yard-location" };
            selectedName = new Label { name = "selected-name" };
            guidance = new Label { name = "yard-guidance" };
            details.Add(location);
            details.Add(selectedName);
            details.Add(guidance);
            board = ActionButton("board", copy.Text("Einsteigen", "Board"), Board);
            board.AddToClassList("primary-action");
            details.Add(board);
            leave = ActionButton("leave", copy.Text("Aussteigen", "Exit"), Leave);
            details.Add(leave);
            reserve = ActionButton("reserve", string.Empty,
                () => Run(() => yard.Reserve(machineId, armedActorId)));
            details.Add(reserve);
            move = ActionButton("move-machine", copy.Text("Zum Einsatzplatz", "Move to work bay"),
                () => Run(() => yard.Move(machineId, armedActorId, MachineYard.WorkBayCentimeters)));
            details.Add(move);
            giveBack = ActionButton("give-back", copy.Text("Zurückgeben", "Return"), GiveBack);
            details.Add(giveBack);
            pause = null;
            if (close == null)
            {
                details.Add(ActionButton("drive", copy.Text("Laufen", "Run"), Drive));
                pause = ActionButton("toggle-pause", "Pause", TogglePause);
                details.Add(pause);
                details.Add(ActionButton("toggle-language", copy.Text("Sprache: Deutsch", "Language: English"),
                    () => UseLanguage(copy.OtherLanguage)));
            }
            error = new Label { name = "screen-error" };
            details.Add(error);
            return details;
        }

        private static Button ActionButton(string name, string text, Action action)
        {
            var button = new Button(action) { name = name, text = text };
            button.AddToClassList("yard-action");
            return button;
        }
    }
}
