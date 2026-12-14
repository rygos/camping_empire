# ADR-019 – Karriere-Szenario und Opening-Entries

Status: technische Festlegung für P02-01. Die Weiterentwicklung läuft auf dem geprüften P01-06-Stand `9c873ef`. ADR-005 und ADR-009 bleiben die fachlichen Vorschläge. ADR-013 bleibt der Kalendervertrag, ADR-015 der Katalog. Diese Festlegung steht nicht in der Entscheidungstabelle. Das Save-Schema bleibt unverändert. Die Szenario-Persistenz folgt mit dem Ledger in P02-02.

- Schema 1 akzeptiert nur das Schwierigkeitsprofil `career`. `sandbox` und weitere Profile bleiben bis P11 abgelehnt.
- Der Kalenderstart ist eine minutengenaue gregorianische Zeit ohne Zeitzone. Die Referenzkarriere beginnt am 1. April im Jahr 1 (`0001-04-01T00:00:00`).
- Geld und Anlagen entstehen ausschließlich als Opening-Entries. Es gibt genau eine Bankbuchung mit Ziel 0 und positivem Cent-Betrag. Jede Parzelle und jede Versorgung hat genau eine Buchung mit Betrag 0 und der zugehörigen ID. Der geöffnete Kontostand ist dieser eine Bankbetrag. Ein zweites Öffnen verändert ihn nicht. Der Kern legt keine Weltentitäten an und schreibt keine Ressourcen in den Simulationshost.
- Die Referenzdaten sind Tuning und nicht die einzige zulässige Karriere: 8 Parzellen `base:pitch`, 2.500.000 Cent, Pacht 60.000 Cent im Monat, 10.000 m², Gemeinde `meadow-county`, Standardtarife und Saisonfaktoren als Basispunkte je 10.000. Die Werte stehen in der Szenario-Datei. Der Code prägt kein zweites Startkapital.
- Parzellen-IDs, Versorgungs-IDs und Buchungs-IDs sind je für sich streng aufsteigend und positiv. Parzellen und Versorgung teilen keine ID. Höchstens 64 Parzellen, 32 Versorgungsanlagen und 97 Opening-Entries. Das Dokument hat höchstens 256 KiB.
- `Open` prüft jede referenzierte Definition gegen den übergebenen Katalog. Eine fehlende Definition scheitert dort. Der Hash-Bereich ist `CampingEmpire.Scenario`. Er bindet Seed, Schema, Profil, Epochenticks, Pacht, Tarife inklusive Saison-Basispunkte, Parzellen, Versorgung, Opening-Entries und den Katalog-Hash. Gleicher Seed und gleicher Katalog ergeben denselben Hash. Ein anderer Seed ändert die Wirtschaftszahlen nicht.
- Unbekannte Felder, Gleitkommazahlen, führende Nullen, negative Beträge, ein anderes Schema und fremde Buchungsarten werden abgelehnt.

Keine doppelte Buchführung, keine Angebotsberechnung, keine Reservierung und keine Karte. Das bleibt P02-02, P02-03, P02-04 und P03.
