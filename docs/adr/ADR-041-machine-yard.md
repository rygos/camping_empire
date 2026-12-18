# ADR-041 – Arbeitsgeräte und Fahrzeuge

Status der technischen Festlegung für P05-05 am 18.12.2026 ist VERIFY.
Ausgangspunkt ist der geprüfte P05-04-Stand `a476634`. ADR-037 gilt für
Aufträge weiter. Die Simulation bleibt reines C#. Die Darstellung ist
eine Entwicklungsansicht.

## Belegung und Betrieb

Der Hof enthält Aufsitzmäher, Motorsense, Hochdruckreiniger, Golfcart,
Traktor, Transporter, Anhänger und Schneepflug. Spieler und Platzwart
verwenden dieselben Regeln. Ein Akteur kann nur ein Gerät halten. Beim
Einsteigen werden Halter und Sitz belegt. Aussteigen gibt nur den Sitz frei.
Die Reservierung endet mit der erfolgreichen Rückgabe.

Aufsitzmäher, Golfcart, Traktor und Transporter laufen bei besetztem Sitz.
Motorsense und Hochdruckreiniger laufen ab der Aufnahme. Jedes Gerät mit
Antrieb startet mit 40 Einheiten Kraftstoff. Jede aktive Spielminute kostet eine Einheit und erhöht
die Laufzeit um eine Minute. Anhänger und Schneepflug haben keinen eigenen
Antrieb. Das Format behält ihre festen Startwerte, die Oberfläche zeigt
für Tank und Laufzeit jeweils einen Strich.

Für jeden Weltzeitschritt ruft der Adapter genau einmal `AdvanceMinute()`
auf, auch bei geschlossenem Hof. Ein leerer Tank stoppt nur den betroffenen
Motor. Der gemeinsame Takt läuft weiter. Die manuelle Zeitsteuerung der
isolierten Prüfoberfläche bleibt in der Welt gesperrt. Dort gelten Pause,
1× und 10× der Weltuhr. Der Anwendungstreiber rechnet die Zeitanteile
mit einer Auflösung von 100 ns und begrenzt einen Bildschritt wie bisher auf eine
reale Sekunde. Eine explizit angeforderte Laufdauer über `Run` prüft
Halter und Betrieb. Der explizite Mehrminutenschritt `Tick` wird bei
fehlendem Kraftstoff oder Überlauf vollständig verworfen.

## Stellplätze und Detailstufen

Die Grundflächen in Zentimetern dürfen sich nicht schneiden. Der feste
Einsatzplatz der Entwicklungsansicht liegt bei 4.000 cm außerhalb der acht
Startplätze. Ein Fahrzeug ohne Kraftstoff kann dort nicht hinfahren.
Eine Rückgabe bleibt auch mit leerem Tank möglich. Sie stellt das Gerät an
seinen eigenen Platz, löst Sitz und Reservierung und kostet kein Geld.
Bei blockiertem Stellplatz bleibt der Zustand erhalten.

Die Entfernung zwischen Betrachter und Position im Hofmodell ergibt
Nah bis einschließlich 2.000 cm, Mittel bis einschließlich 8.000 cm und
sonst Fern. Die Stufen steuern noch keine 3D-Modelle.

## Welt und Speichergrenzen

Bootstrap führt weiter zum Hauptmenü. Die Platzverwaltung bietet den Hof
auf Abruf im bestehenden UI-Dokument der Welt an. Nur beim Erkunden nimmt
die Spielfigur Bewegungs- und Blickbefehle an. Esc schließt zuerst den Hof
und schaltet danach zwischen Menü und Erkundung um. Der Editor stellt
fehlende Panelverweise wieder her. Die Skalierung des Offline-Panels
behält für die unterstützten Seitenverhältnisse mindestens die logische
Referenzfläche von 1.920 × 1.080.

Die Auswahl gehört zur laufenden Ansicht. Der Hofzustand gilt für die
aktuelle Welt. Separates Speichern und Laden im Hofformat 1 erhält Uhr,
Pause, Betrachter, Position, Kraftstoff, Laufzeit, Halter und Sitz. Der
Lader prüft den vollständigen Gerätekatalog, eindeutige Belegung,
Kollisionen und die Energie- und Zeitbilanz. Eine Betankung ist im
Format 1 nicht vorgesehen. Das Welt-Save-Schema bleibt 2 und enthält
den Hof weiterhin nicht. Keine neuen Zufallsströme oder Buchungen.
Gastfahrzeuge bleiben getrennt. Es entstehen keine persönlichen
Bedürfnisse für den Spieler.
