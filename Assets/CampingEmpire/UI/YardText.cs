using System;
using CampingEmpire.Core;

namespace CampingEmpire.UI
{
    internal readonly struct YardText
    {
        private readonly GameLanguage language;

        public YardText(GameLanguage language)
        {
            if (language != GameLanguage.German && language != GameLanguage.English)
                throw new ArgumentOutOfRangeException(nameof(language));
            this.language = language;
        }

        public GameLanguage OtherLanguage => language == GameLanguage.German ? GameLanguage.English : GameLanguage.German;

        public string Text(string german, string english) => language == GameLanguage.German ? german : english;

        public string Kind(MachineKind kind) => kind switch
        {
            MachineKind.Rider => Text("Aufsitzmäher", "Rider"),
            MachineKind.Trimmer => Text("Motorsense", "Trimmer"),
            MachineKind.Washer => Text("Hochdruckreiniger", "Washer"),
            MachineKind.Cart => Text("Golfcart", "Golf cart"),
            MachineKind.Tractor => Text("Traktor", "Tractor"),
            MachineKind.Van => Text("Transporter", "Van"),
            MachineKind.Trailer => Text("Anhänger", "Trailer"),
            MachineKind.Plow => Text("Schneepflug", "Snow plow"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        public string Band(DetailBand band) => band switch
        {
            DetailBand.Near => Text("Nah", "Near"),
            DetailBand.Mid => Text("Mittel", "Mid"),
            DetailBand.Far => Text("Fern", "Far"),
            _ => throw new ArgumentOutOfRangeException(nameof(band))
        };

        public string Status(WorkMachine machine)
        {
            if (machine.Fuel == 0)
                return machine.Holder == null ? Text("Tank leer", "Empty") : Text("Reserviert", "Reserved");
            if (machine.InUse)
                return Text("Im Einsatz", "In use");
            return machine.Holder == null ? Text("Frei", "Free") : Text("Reserviert", "Reserved");
        }

        public string Guidance(WorkMachine machine, bool paused)
        {
            if (paused)
                return Text("Die Zeit steht. Mit 1× oder 10× geht es weiter.",
                    "Time is paused. Select 1× or 10× to continue.");
            if (machine.Fuel == 0)
                return machine.Holder == null ? Text("Der Tank ist leer.", "The tank is empty.")
                    : Text("Tank leer. Du kannst das Gerät zurückgeben.", "Out of fuel. You can return the machine.");
            if (machine.Occupant != null)
                return Text("Der Motor läuft. Beim Aussteigen bleibt das Fahrzeug für dich reserviert.",
                    "The engine is running. Exiting keeps your reservation.");
            if (machine.CanBoard)
                return Text("Beim Einsteigen startet der Motor. Er verbraucht eine Einheit pro Spielminute.",
                    "Board to start the engine. It uses one unit of fuel per game minute.");
            if (machine.Carried)
                return machine.InUse ? Text("Das Gerät läuft bis zur Rückgabe oder bis der Tank leer ist.",
                    "The machine runs until you return it or its fuel runs out.")
                    : Text("Das Gerät läuft ab der Aufnahme und verbraucht Kraftstoff.",
                        "Picking up the machine starts it and uses fuel.");
            return Text("Das Anbaugerät hat keinen eigenen Antrieb. Du kannst es reservieren und umstellen.",
                "This attachment has no engine. You can reserve it and move it.");
        }

        public string Problem(string reason) => reason switch
        {
            "Actor already holds a machine." => Text("Gib zuerst dein anderes Gerät zurück.", "Return your other machine first."),
            "Machine is reserved." or "Machine is occupied." => Text("Das Gerät ist bereits belegt.", "This machine is taken."),
            "Actor does not hold the machine." => Text("Reserviere zuerst dieses Gerät.", "Reserve this machine first."),
            "Actor is not aboard." or "Machine is idle." => Text("Steige zuerst ein.", "Board the vehicle first."),
            "Machines overlap." => Text("Der Zielplatz ist belegt.", "The destination is occupied."),
            "Fuel is short." => Text("Zu wenig Kraftstoff.", "Not enough fuel."),
            "Yard is paused." => Text("Die Zeit steht.", "Time is paused."),
            _ => Text("Aktion nicht möglich. Prüfe die Auswahl.", "Action unavailable. Check your selection.")
        };
    }
}
