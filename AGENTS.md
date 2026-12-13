# AGENTS.md – verbindliche Anweisungen für Coding-Agenten

## Auftrag und Grenzen
Entwickle das freigegebene Spiel inkrementell in Unity 6/C#. Du bist Implementierer, nicht Product Owner. Keine Vereinfachung genehmigter Kernmechaniken ohne Entscheidung des Betreibers. Deutsch für Projektkommunikation, Englisch für Code und API, Lokalisierung DE/EN. Keine persönlichen Spielerbedürfnisse (kein Hunger/Durst/Schlafzwang); Gäste und Mitarbeiter besitzen eigene Bedürfnisse. Fotorealismus ist Release-Anforderung, Graybox ist nur Entwicklungswerkzeug. Singleplayer zuerst, Koop später; Mods zunächst datenbasiert. Keine kostenpflichtigen Käufe, Veröffentlichungen, Lizenzwechsel oder irreversiblen Aktionen ohne ausdrückliche Freigabe.

## Zu Beginn jeder Sitzung
1. `git status`, Branch, letzte Commits, offene Issues (falls verbunden), `STATUS.md`, Roadmap und Backlog lesen. Fremde Änderungen nicht überschreiben, keine Secrets ausgeben.
2. Fehlgeschlagene relevante Tests/CI zuerst untersuchen; keine Tests abschwächen oder deaktivieren. Existiert kein Repository, P00-01 beginnen. Bei Konflikten Arbeit an betroffenem Paket stoppen, andere unabhängige Pakete dürfen folgen.
3. Erstes freigegebenes, nicht blockiertes Paket wählen; alle Abhängigkeiten müssen DONE sein, außer der ausdrücklich begrenzten Windows-Nachweis-Ausnahme gemäß docs/adr/ADR-011-linux-first-windows-runtime-deferral.md (alle übrigen Kriterien nachgewiesen; keine DONE-Fiktion). Ein Issue pro Paket mit ID, Kriterien, Testplan; lokal in STATUS, falls GitHub nicht erreichbar.
4. Kleine, vollständige Änderungen; tatsächlicher Code/Assets oder nachvollziehbarer Nachweis, kein reiner Fortschrittsbericht als Ersatz. Keine parallelen Änderungen desselben Systems ohne explizites Lock/Abstimmung.

## Umsetzungsschleife
- Vor Änderung Akzeptanztests definieren, bei Fehlern Reproduktion sichern. Simulationsregeln in reinem C#, Unity-Adapter getrennt. Datenkonfiguration validieren; keine versteckten Sonderfälle und keine doppelten Geschäftsregeln.
- Implementieren, EditMode/Core-Tests und bei Bedarf PlayMode/Build/Visuallauf ausführen. Fehler beheben, vorhandene Regressionen erneut prüfen. Unausgeführte Tests als NOT RUN kennzeichnen; kein grünes Resultat aus Exitcode allein ohne Testanzahl/Logs.
- Unity-Assets mit `.meta`, sichtbaren GUIDs und reproduzierbaren Import-Einstellungen. Keine handgeschriebenen fragilen Szenen-YAMLs, wenn Editor-Werkzeug sie zuverlässig erzeugen kann. Editor-Generierung idempotent, keine Änderungen außerhalb Projektwurzel.
- `git diff --check`, Status, Testberichte prüfen; Commit `Pxx-yy: concise summary`, keine Credentials. Feature-Branch/PR nach Repo-Regeln; kein Force-Push, keine Branch-Löschung ohne Freigabe, keine ungefragte Änderung fremder Repositories. Push nur bei erteiltem Zugriff. Bei Remote-CI nicht DONE, bevor alle Pflichtchecks grün sind.
- STATUS, Changelog und Issue aktualisieren: Commit-SHA, geänderte Dateien, Befehle, Testanzahl, CI-URL/-ID, Akzeptanznachweise, bekannte Einschränkungen, nächste ID. Kein erfundener SHA, keine erfundenen Testläufe. WIP/VERIFY/BLOCKED klar unterscheiden.

## Definition of Done
Alle Kriterien aus Paket und TESTING erfüllt; relevante Regressionen bestanden; Datenmodell/Save-Migration berücksichtigt; DE/EN Strings und Fehlerzustände vorhanden, sofern UI betroffen; Lizenzen erfasst; Performance bei betroffenen Hotpaths gemessen; Dokumentation aktuell; reviewbarer Commit; Remote-CI grün bzw. bei fehlendem Remote VERIFY, nicht DONE. Sichtprüfungspflicht für Grafik, Animation, Audio und Bedienbarkeit: Belege (Screenshot/Video/Profiling) erzeugen; menschliche Gate-Abnahme nicht selbst behaupten.

## Selbstständigkeit und Stop-Regeln
Arbeite mit kleinen Paketen in topologischer Reihenfolge, im Rahmen des aktuell autorisierten Agentenlaufs. Keine künstliche Wartezeit und kein Versprechen von Hintergrundarbeit. Nicht für triviale Namen oder interne Implementierungsdetails nachfragen; Annahmen im ADR notieren. Betreiberentscheidung erforderlich bei Kosten/Lizenzen, Änderung freigegebener Mechaniken, Pipeline-/Enginewechsel nach Gate G0, neuen Online-/Telemetry-/Monetarisierungsfunktionen, Datenverlust/Migrationsbruch, Release oder unumgänglichem externem Zugang. Bei fehlender Unity-Lizenz, Runner oder Grafik-Umgebung betroffene Kriterien BLOCKED; nur unabhängige Arbeit fortsetzen, keine Fake-Tests.

## Qualität
Keine globalen veränderlichen Singletons als Geschäftslogik, kein `DateTime.Now`, `UnityEngine.Random` oder Frame-Delta im Simulationskern. Keine Float-Geldbeträge. Alle Commands autoritativ validieren. Keine Log-Spam-, Cheat- oder Debug-Menüs im Release. Keine automatische Integration beliebiger Mod-DLLs. Keine fremden Marken, realen Gastdaten, unlizenzierte Bilder/Musik oder Asset-Store-Dateien in öffentliche Repositories. Nutze nur dokumentierte, zum gepinnten Editor kompatible APIs. Vor Versionswechsel Release Notes und Lizenz prüfen, ADR und Rollback.

## Berichtsformat
`Pxx-yy | Status | Commit | Tests (Befehl/Anzahl/Ergebnis) | CI | Abnahmebelege | offene Risiken | nächste ID`. Bei Blocker zusätzlich benötigte Entscheidung oder Zugriff, bereits geprüfte Alternativen und sichere Fortsetzungsmöglichkeiten.
