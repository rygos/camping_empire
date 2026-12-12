# Camping Empire – From Grass to Resort

**Entwicklungsauftrag v1.0 | 12.12.2026 | Konzept freigegeben, Implementierung noch nicht begonnen**

Singleplayer-PC-Spiel: eine tiefgreifende Wirtschaftssimulation mit frei begehbarem, fotorealistischem Campingplatz und vollständig delegierbaren Betriebsarbeiten. Von einer kleinen Wiese bis zur Ferienanlage mit mehreren Pools, Restaurants und hunderten Parzellen. Arbeitstitel, keine Markenfreigabe.

## Einstieg für den Betreiber
1. ZIP entpacken und den Inhalt in ein neues, leeres Git-Repository übernehmen. Noch kein Unity-Projekt enthalten.
2. Coding-Agent im Repository starten (mit Zugriff auf Dateien, Terminal und nach Möglichkeit Unity Editor). `AGENTS.md` verbindlich lesen lassen und `START_PROMPT.md` als erste Anweisung verwenden.
3. P00-01 beginnen. Unity-Lizenz/Editor und CI-Runner müssen verfügbar sein; der Agent darf fehlende Rechte nicht vortäuschen. Alle Ergebnisse als Commits, Tests und Nachweise festhalten.
4. Regelmäßig spielbare Builds lokal abnehmen; Rückmeldungen über Issues. Keine kostenpflichtigen Assets ohne Zustimmung kaufen.

## Verbindliche Dokumente
- [AGENTS.md](AGENTS.md): Regeln für jede KI-Arbeitssitzung.
- [START_PROMPT.md](START_PROMPT.md): Startauftrag zum Kopieren.
- [GAME_DESIGN.md](docs/GAME_DESIGN.md): Spielmechaniken und Umfang.
- [ARCHITECTURE.md](docs/ARCHITECTURE.md): technische Entscheidungen, Schnittstellen.
- [DATA_MODEL.md](docs/DATA_MODEL.md): Daten, Zustände, Invarianten.
- [ECONOMY.md](docs/ECONOMY.md): Berechnungen und Startparameter.
- [AI_SYSTEMS.md](docs/AI_SYSTEMS.md): Gäste, Mitarbeiter, Aufgaben.
- [UI_UX.md](docs/UI_UX.md): Fenster, Bedienung und UX.
- [ASSETS.md](docs/ASSETS.md): Fotorealismus, Asset-Produktion, Lizenzen.
- [ROADMAP.md](docs/ROADMAP.md): Entwicklungsphasen und Gates.
- [BACKLOG.md](docs/BACKLOG.md): verbindliche Reihenfolge und Abnahmekriterien der 84 Arbeitspakete; [CSV](docs/BACKLOG.csv) und [JSON](docs/BACKLOG.json) sind abgeleitete maschinenlesbare Fassungen. Bei Statusänderungen synchron halten (Markdown ist führend).
- [TESTING.md](docs/TESTING.md): Tests, CI und Leistungsbudgets.
- [ACCEPTANCE.md](docs/ACCEPTANCE.md): Gesamtprodukt-Abnahme und Rückverfolgung.
- [SECURITY.md](docs/SECURITY.md): Datenschutz, Lieferkette, Mods, Dateisicherheit.
- [DECISIONS.md](docs/DECISIONS.md): bestätigte und vorgeschlagene Entscheidungen.
- [SOURCES.md](docs/SOURCES.md): technische Quellen und Versionsstand.
- [STATUS.md](STATUS.md): Ausgangsstatus / Sitzungsübergabe.
- [CHANGELOG.md](CHANGELOG.md): Änderungen der Projektplanung und später des Codes.
- [templates/](templates/): Vorlagen für Issues, ADR, Abnahme und Assets.

Bei Widerspruch: explizite Betreiberfreigabe > DECISIONS (bestätigt) > AGENTS (Arbeitsprozess) > GAME_DESIGN / ACCEPTANCE > Architektur und übrige Detaildokumente > Backlog. Widersprüche nicht stillschweigend übergehen. Keine behauptete Fertigstellung ohne Nachweis.
