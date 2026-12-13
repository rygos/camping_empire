# Teststrategie und CI

## Ebenen
Core/Unit: Geld, Zeit, Pricing, Reservierung, Zustandsmaschinen, Zufall, Kapazität, Inventar, Aufgaben. NUnit/Unity EditMode oder standalone Testhost mit exakt gleichem Core; jedes Regelmodul hat Positiv-, Negativ-, Grenz- und Regressionsfälle. Property-/seeded Tests für Ledger-Saldo, Überbuchung, Ressourcen, Save/Load, 1x/10x und Reihenfolge. Integration: Szenario mit mehreren Systemen, fehlerhafte Eingaben, Ereignisse über Tage/Jahre, IDs und Transaktionen. PlayMode: Interaktion, Input, Navigation, Prefabs, UI, Save-Neustart und Szenenstreaming. Visuell: Referenzszenen/Screenshots/Video plus menschliche Abnahme; keine Pixelgleichheit als alleiniger Nachweis. Plattform: native Windows und Linux Player starten, Laden/Speichern, Steuerung, Auflösung, Audio; nicht nur Editor.

## CI (P00-03 einrichten)
PR: (1) repository validation (Meta/GUID, JSON schemas, whitespace, secret/license checks); (2) Core/EditMode batch tests (JUnit/XML, logs); (3) PlayMode batch tests (ggf. Grafik-Runner mit Display); (4) native Windows/Linux build + smoke tests auf geeigneten Hosts. Getrennte Jobs/Artifacts, Pflichtchecks branch protection, exact Editor hash/version, package lock, cache keyed by OS/editor/manifest. Nightly bzw. manuell vor Gates: long-run economy, load/stress, migration fixtures, visual GPU test. GitHub Actions Runner benötigt legitime Unity-Lizenz/Activation; keine unautorisierte Aktivierung, keine falschen Resultate. Falls CI nicht eingerichtet werden kann, lokales Resultat nur VERIFY; Betreiber muss Runner bereitstellen. Keine Annahme, dass Unity 6.7 bereits von einem Drittanbieter-Runner unterstützt wird. Logs/XML/Build SHA und Runtime-Version archivieren. Unit-Tests für neue Core-Zweige; Ziel ≥80 % Line Coverage in geschäftskritischen Core-Modulen sofern Toolchain unterstützt, nicht Ersatz für Invariantentests.

Beispielbefehle nach Verifikation der Flags für 6.7 (UNITY_EDITOR als lokaler Pfad; Skripte und tatsächliche CI im P00-03 erstellen):
```sh
"$UNITY_EDITOR" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform EditMode -testResults TestResults/edit.xml -logFile TestResults/edit.log
"$UNITY_EDITOR" -batchmode -projectPath "$PWD" -runTests -testPlatform PlayMode -testResults TestResults/play.xml -logFile TestResults/play.log
```
Testprozesse nicht mit ungeprüftem `-quit` vor Testabschluss beenden; Build via versioniertem Editor-Entrypoint, Exitcodes und XML prüfen. Keine echten Lizenzen in Commands/Logs. Exact command, version, fixture seed, count, failures und Artifact-Pfad in Issue festhalten.

## Benchmarks und Zielwerte
Referenz: Ryzen 5 7500F, RX 6800 16 GB, 32 GB RAM, 3440×1440 (Betreiber-PC); zusätzlich 1920×1080 und 2560×1440. Vorgeschlagene Zielwerte, G0 messen und mit Betreiber bestätigen; keine behaupteten Ergebnisse.
| Fixture | Größe | Budget |
|---|---|---|
| Small | 15 Plätze, 45 Gäste, 3 Mitarbeiter | p95 frame ≤16,7 ms bei 1440p High, ≤22 ms Ultrawide High |
| Medium | 150 Plätze, 450 Gäste, 25 Mitarbeiter | p95 ≤22 ms bei 1440p High, ≤33,3 ms Ultrawide High |
| Resort | 1.000 Plätze, 3.000 Gäste, 150 Mitarbeiter | p95 ≤33,3 ms Ultrawide Balanced, RAM ≤16 GB, VRAM ≤12 GB |
| Core resort | identische logische Fixture ohne Renderer | p95 minute tick ≤15 ms; 1 Spieljahr bei 30 Seeds einzeln je Seed Ziel ≤15 min auf Referenz-CPU; Langlauf getrennt von PR |
| Save resort | kompletter Zustand | Save ≤5 s, Load ≤15 s, ≤100 MB, kein Datenverlust; UI reagiert bei I/O |

Pro Messung: Release/Development kennzeichnen, 60 s Warmup + 120 s Messung, 3 Wiederholungen, gleiche Kameraroute/Seed/Wetter/Settings; CPU/GPU getrennt, frame p50/p95/p99, GC allocations, peaks, Anzahl sichtbarer/logischer NPCs, Tick backlog. 10x muss ohne verlorene Minuten funktionieren; wenn frame budget überschritten wird, sichtbar drosseln. Keine optimierten Dummy-NPCs als endgültige Resortabnahme. Zieländerung nur mit Messung/ADR/Betreiber bei Gate. Keine pauschale FPS-Garantie auf nicht getesteter Hardware.

## Regressionen und Save-Fälle
Same seed+commands bei 1x/10x/headless: kanonischer Hash nach 30 Spieltagen identisch. Save/Reload mitten in Buchung, Anzahlung, Bau, Aufgabe, Schicht, Fahrzeugfahrt, Lieferung, Kredit, Zeitwechsel; Fortsetzung identisch. Crash beim Speichern simulieren, beschädigter Hauptsave → Backup, zukünftiges Schema → Warnung/kein Überschreiben, erforderlicher Mod fehlt → Block. Fehlerfälle: doppelte IDs, überlaufende Cent-Werte, ungültige Flächen, negative Waren, abgelaufene Holds, Mehrfachzahlung, fehlender Anschluss, geschlossene Wege, fehlende Qualifikation. 30 Seeds × 3 Jahre wirtschaftlicher Test in eigener Gate-Suite. UI Lokalisierung, Tastatur, Ultrawide, hohe Skalierung. Release: frische Installation ohne Internet und ohne Dev-Dateien, Upgrade von vorigem unterstützten Save, keine Asset-/Secret-/Lizenzprobleme.

## Bestätigte Hybrid-CI-Ausnahme (13.12.2026)
Die Betreiberentscheidung in DECISIONS.md ersetzt die Anforderung eines lizenzierten GitHub-hosted Unity-Editors durch zwei erforderliche Nachweise auf identischer SHA: gehosteter Repository-Check und authentifizierter lokaler Unity-Status. Lokal nur ausdrücklich geprüfte Origin-Commits ausführen; kein öffentlicher Desktop-Runner. Automatisierte Statusbrücke siehe P00-03-CI.md, vorübergehend dokumentierter manueller Nachweis mit identischen Prüfungen zulässig. Keine Rohlogs oder Lizenzdaten öffentlich. Die vollständigen PlayMode-, Plattform-, PR- und Gate-Kriterien bleiben unverändert.


## ADR-011 – Plattformnachweise
Linux ist primäre Testplattform. Windows-Cross-Builds bei plattformrelevanten Paketen und Gates verpflichtend. Native Windows-Tests bei fehlendem Host explizit NOT RUN; Nachweise je Issue nachholen. Keine Gleichsetzung von Wine, Cross-Build oder Editor-PlayMode mit nativem Windows. Nachfolgende Arbeit nach [ADR-011](adr/ADR-011-linux-first-windows-runtime-deferral.md) zulässig, kein Abnahmeverzicht.


## Operational hybrid CI (P00-03)
Protected main requires repository-validation, camping-empire/local-unity-editmode and camping-empire/local-unity-playmode on each reviewed PR head. After a squash merge, new SHA is distinct; repeat relevant checks for the new revision. Platform-affecting changes and gates require clean-source Linux and Windows builds and native Linux smoke; native Windows smoke deferred only under ADR-011. No false Windows status. For private local Unity jobs use fresh clones and installed package cache, not shared Library cache or artifacts from public PRs. Hosted jobs have no Unity license or binaries; local XML/log/build evidence is archived privately with hashes and fixed authenticated statuses. Manual equivalent evidence validation is permitted as documented; automated test bridge proven on 2b8c39e. The standalone build checker CLI is supplemental and its real local CLI invocation remains to be verified; actual build evidence independently validated.
