# Entscheidungen

## Bestätigt durch Marcel am 12.12.2026
D01 Unity 6/C#; D02 fotorealistischer Grafikstil; D03 sehr umfangreiche und realistische Wirtschaft; D04 freies Bauen mit optionalem Raster; D05 Deutschland/Mitteleuropa; D06 keine persönlichen Bedürfnisse des Spielercharakters; D07 realistische, spielerisch vereinfachte Bürokratie; D08 Insolvenz mit Rettungsoptionen; D09 Singleplayer zuerst, Koop später; D10 Modding von Beginn an architektonisch vorsehen; D11 alle im Konzept beschriebenen Kernsysteme schrittweise entwickeln.

## Planungsvorschläge (umkehrbar; keine eigenständige Betreiberfreigabe behaupten)
| ID | Vorschlag | Validierung |
|---|---|---|
| ADR-001 | Unity 6.7 LTS, zunächst 6000.7.0f1 oder neuer qualifizierter Patch derselben Linie; exakt pinnen | P00-01 Editor-/Paket-/CI-Smoke; bei Inkompatibilität 6.3 LTS als begründete Alternative |
| ADR-002 | URP als Ausgangspunkt, HDRP-Vergleich für Fotorealismus; Entscheidung vor Content-Produktion | P00-04 gleiche Szene, Kameras, Assets, Hardware; dokumentierte visuelle Bewertung + GPU/CPU/RAM; Betreiber G0 |
| ADR-003 | Reiner deterministischer C#-Kern, Unity als Adapter, integer Geld und Minuten | P01-01/02/03 |
| ADR-004 | Native Windows/Linux x86-64, lokal/offline; GitHub Actions mit lizenziertem Runner | P00-02/03; keine Zugangsdaten im Repo |
| ADR-005 | Ein fiktiver mitteleuropäischer Landkreis, Euro, konfigurierbare Regeln | P02-01; keine exakte Rechtsberatung oder reale Marken |
| ADR-006 | Lokale versionierte JSON-Saves, atomare Speicherung, stabile IDs | P01-05 |
| ADR-007 | Datengesteuerte Mods ohne ausführbaren Fremdcode; spätere Koop-Host-Autorität | P01-06/P12-01 |
| ADR-008 | Zeitmaßstab 1 reale Sekunde = 1 Spielminute bei 1x, konfigurierbar; 2/5/10x, Winter-Skip | P01-01/P03-04, Spieltest und Tuning |
| ADR-009 | Startkapital/Preise/Anlagengrößen als Szenario-Daten, keine Freischaltung per XP | P02-01/P02-05 |
| ADR-010 | Kein Cloud-Save, keine Telemetrie, keine Online-Abhängigkeit, keine In-App-Käufe für 1.0 | P00-02/P13-03; Änderungen freigabepflichtig |

Offen bis jeweiligem Gate: konkrete Assetbudgets, Vertriebsplattform, Titel-/Markenprüfung, minimal unterstützte Hardware, finale Renderpipeline, Lizenz der eigenen Quellen, Veröffentlichungspreis, Koop-Protokoll. Kein Hindernis für kostenlose Graybox-Entwicklung; keine kommerzielle Veröffentlichung ohne Klärung.

## Betreiberentscheidung 12.12.2026 – CI vor P00-02
Marcel genehmigt öffentliches Repository und Push. CI wird zuerst eingerichtet. Abhängigkeitsausnahme: ausschließlich der unabhängige Infrastrukturteil von P00-03 (Repository-Validator, Testberichtprüfung und Remote-EditMode für P00-01) darf vor P00-02 umgesetzt werden; Szenen/Build- und PlayMode-Abnahmen bleiben in den regulären Paketen. Kein Gate als bestanden behandeln. Keine Lizenzkäufe und keine Registrierung des Betreiber-PCs als Runner für das öffentliche Repository. Hosted CI benötigt eine zulässige unbeaufsichtigte Editorlizenz; Alternativen erfordern separate Betreiberentscheidung.

## Betreiberentscheidung 13.12.2026 – Hybrid-CI
Marcel wählt GitHub-hosted Repository-Prüfung plus lokale Unity-Tests mit vertrauenswürdigem Statusnachweis. Der nicht nutzbare Hosted-Unity-Job wird durch den authentifizierten, SHA-gebundenen lokalen Status `camping-empire/local-unity-editmode` ersetzt. Dieser ist ein Betreiber-Nachweis, keine unabhängige Hardware-Attestierung; Remote-Repository-Prüfung und lokale Unity-Prüfung sind beide erforderlich. Keine privaten Lizenzdaten in GitHub, kein Self-hosted Runner am öffentlichen Repository, keine automatisierte Ausführung fremder PRs. Die CI-Vorziehung bleibt auf unabhängige Infrastruktur begrenzt. PlayMode und native Build-/Smoke-Nachweise werden später nach demselben Prinzip ergänzt. P00-01 kann erst nach bestätigten Prüfungen der freigegebenen Variante DONE werden.


## ADR-011 – Linux-first / verschobene Windows-Laufzeitnachweise
Betreiberfreigabe 13.12.2026: [verbindliche Entscheidung](adr/ADR-011-linux-first-windows-runtime-deferral.md). Windows bleibt Pflichtziel; nur native Windows-Hostnachweise sind verschiebbar. Abhängigkeitserlaubnis bei sonst vollständig nachgewiesenen Kriterien, keine vorgetäuschte Abnahme. Keine Veröffentlichung vor vollständiger Windows-Abnahme.

## ADR-012 – URP für die weitere Entwicklung

Betreiberfreigabe 13.12.2026: URP 17.7.0 auf Basis des nativen Referenzvergleichs. Die Wiederholung der vollen Matrix nach der Pufferkorrektur entfällt, P01-01 ist freigegeben. Die Betreiber-Sichtprüfung und der native Windows-Nachweis bleiben offen. [Entscheidung und Messgrundlage](adr/ADR-012-urp-selection.md)
