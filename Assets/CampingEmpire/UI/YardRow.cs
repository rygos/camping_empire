using System;
using System.Globalization;
using CampingEmpire.Core;
using UnityEngine.UIElements;

namespace CampingEmpire.UI
{
    internal sealed class YardRow : Button
    {
        private readonly YardText copy;
        private readonly Label fuel;
        private readonly Label runtime;
        private readonly Label holder;
        private readonly Label detail;
        private readonly VisualElement bar;

        public string Id { get; }

        public YardRow(WorkMachine machine, YardText text, Action<string> select) : base(() => select(machine.Id))
        {
            copy = text;
            Id = machine.Id;
            name = "select-" + Id;
            AddToClassList("yard-row");
            Add(Cell("kind-" + Id, "yard-kind", copy.Kind(machine.Kind)));
            var gauge = new VisualElement { name = "gauge-" + Id, pickingMode = PickingMode.Ignore };
            gauge.AddToClassList("yard-gauge");
            bar = new VisualElement { name = "bar-" + Id, pickingMode = PickingMode.Ignore };
            bar.AddToClassList("yard-level");
            gauge.Add(bar);
            Add(gauge);
            fuel = Cell("fuel-" + Id, "yard-fuel");
            runtime = Cell("runtime-" + Id, "yard-runtime");
            holder = Cell("hold-" + Id, "yard-holder");
            detail = Cell("lod-" + Id, "yard-detail");
            Add(fuel);
            Add(runtime);
            Add(holder);
            Add(detail);
        }

        public void Present(WorkMachine machine, bool selected, bool diagnostic)
        {
            EnableInClassList("is-selected", selected);
            bool showMotor = diagnostic || machine.CanBoard || machine.Carried;
            fuel.text = showMotor ? machine.Fuel.ToString(CultureInfo.InvariantCulture) : "–";
            runtime.text = showMotor ? machine.Runtime.ToString(CultureInfo.InvariantCulture) + (diagnostic ? "" : " min") : "–";
            holder.text = diagnostic ? machine.Holder ?? "-" : copy.Status(machine);
            detail.text = copy.Band(machine.Detail);
            bar.parent.style.visibility = showMotor ? Visibility.Visible : Visibility.Hidden;
            bar.style.height = machine.Fuel;
            bar.EnableInClassList("low", machine.Fuel <= MachineYard.OpeningFuel / 4);
        }

        public static VisualElement Header(YardText text)
        {
            var header = new VisualElement { name = "yard-columns" };
            header.Add(Cell("yard-title", "yard-kind", text.Text("Geräte", "Machines")));
            header.Add(Cell("fuel-caption", "yard-fuel", text.Text("Kraftstoff", "Fuel")));
            header.Add(Cell("runtime-caption", "yard-runtime", text.Text("Laufzeit", "Runtime")));
            header.Add(Cell("status-caption", "yard-holder", "Status"));
            header.Add(Cell("detail-caption", "yard-detail", text.Text("Detailstufe", "Detail")));
            return header;
        }

        private static Label Cell(string id, string style, string value = "")
        {
            var label = new Label(value) { name = id, pickingMode = PickingMode.Ignore };
            label.AddToClassList(style);
            return label;
        }
    }
}
