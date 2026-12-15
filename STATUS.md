# Status – 15.12.2026

Konzept bestätigt. Unity-Projekt real erstellt. 57 Pakete TODO, P00-01 und P00-03 DONE, P00-02, P00-04, P01-01 bis P01-06, P02-01 bis P02-06, P03-01 bis P03-06, P04-01 bis P04-05 VERIFY. G00–G13 offen.

| Feld | Wert |
|---|---|
| Branch / SHA | main (protected); Nachweis-Commit siehe git log |
| Editor / Pipeline | 6000.7.0f1 (ea2b73bb28cf); URP 17.7.0 nach Betreiberfreigabe in ADR-012 |
| Aktives Paket | P04-05 Zugang und Gästeverwaltung VERIFY (#82), Weiterentwicklung auf dem geprüften P04-04-Stand `948631d` |
| Nächstes Paket | P04-06 Zufriedenheit, Beschwerde, Review nach Abnahme von P04-05 |
| Blocker | G00 wartet auf Betreiber-Sichtprüfung und nativen Windows-Nachweis (ADR-011). Sporadische Unity-Exit-SIGSEGV/SIGILL dokumentiert. |
| Letzte Abnahme | P00-03: 2b8c39e, CI 49044819538, automatisierte Status 61427711372 / 61427764564 grün; kein G00 |

## Sitzungsjournal
- 12.12.2026 | P00-01 | BLOCKED | 4157ca0, 86e3db3, 354a48a | Editorstart FAIL (HOME) | [Nachweis](docs/P00-01-EVIDENCE.md).
- 12.12.2026 | P00-01 | VERIFY | aktueller Nachweis-Commit siehe git log | EditMode 5/5 PASS, ein Exit-SIGSEGV, Bestätigungslauf erfolgreich; CI NOT RUN | [Nachweis](docs/P00-01-EVIDENCE.md); TestResults/edit-retest.xml | Betreiberfreigabe: CI zuerst, öffentlicher Push erlaubt; unabhängiger CI-Teil P00-03 vorgezogen.

- 12.12.2026 | P00-03 Infrastruktur | BLOCKED | eb639b3 + Nachweis-Folgecommit | Python NOT RUN (Shell-Policy), Push abgelehnt (workflow-Scope), CI NOT RUN | [CI-Nachweis](docs/P00-03-CI.md), Issues #1/#2 | OAuth-Scope klären; P00-02 nicht begonnen.

- 13.12.2026 | P00-03 Infrastruktur | BLOCKED | a3ab870 + Nachweis-Folgecommit | Fresh-clone EditMode 5/5 PASS (a3ab870), Python/Remote-CI NOT RUN, Push workflow-Scope fehlt | [Hybrid-CI](docs/P00-03-CI.md) | P00-02 erst nach P00-01 DONE.

- 13.12.2026 | P00-01 | DONE | ecf09cc | GitHub Validator 0 Fehler, Python 22/22, Unity 5/5 Exit 0 (Fresh Clone), Status 61426117554 | [CI](https://github.com/rygos/camping_empire/actions/runs/49040198202), [Nachweis](docs/P00-01-EVIDENCE.md) | P00-02 als Nächstes.

- 13.12.2026 | P00-02 | VERIFY | Implementierungscommit siehe git log | 23/23 EditMode, 1/1 grafischer PlayMode, zwei vorläufige PC-Builds; native Starttests noch offen | [Nachweis](docs/P00-02-EVIDENCE.md), Issue #3 | Plattformnachweise und exakte Commit-CI ausstehend.

- 13.12.2026 | P00-02 | VERIFY | b83be8e | GitHub CI 49041937625 success, Fresh Clone EditMode 23/23 und PlayMode 1/1, Status 61426678853, beide Development-Builds erfolgreich mit sauberer Commit-Provenienz | [Nachweis](docs/P00-02-EVIDENCE.md) | Linux-Player durch Allowlist blockiert, nativer Windows-Host erforderlich. Beide Laufzeitnachweise NOT RUN; kein G00.

- 13.12.2026 | P00-02 | VERIFY | b83be8e | nativer Linux-Player 1/1 PASS, Exit 0, Commit-Status 61426973945; Windows NOT RUN | [Nachweis](docs/P00-02-EVIDENCE.md) | Betreiberentscheidung zur Verschiebung des Windows-Gates oder Windows-Host erforderlich. P00-03 und G00 nicht abgeschlossen.


- 13.12.2026 | ADR-011 | ACCEPTED | Betreiberfreigabe | Linux primär; Windows-Builds Pflicht, native Windows-Tests deferred/NOT RUN | [ADR](docs/adr/ADR-011-linux-first-windows-runtime-deferral.md) | P00-03 freigegeben, P00-02 bleibt VERIFY.


- 13.12.2026 | P00-03 | IN_PROGRESS | e22f9ec | hosted CI 49043473241 success, 29/29 Python, Fresh Clone EditMode 23/23 / PlayMode 1/1, authenticated statuses 61427238459 / 61427239635 | [CI-Nachweis](docs/P00-03-CI.md) | PR #4 absichtlich fehlgeschlagene Fixture, Run 49043789703 rot wie erwartet. Fixture entfernt. Branchschutz und lokale Automatisierung offen. Windows-Laufzeitnachweise verschoben (ADR-011).


- 13.12.2026 | P00-03 | IN_PROGRESS | PR #4, 87290a9 -> 9dc4dd4 | PR 49043888034 und Push 49043884629 grün, EditMode 23/23 und PlayMode 1/1, Status 61427415551 / 61427416831, main CI 49044258214 grün | Branchschutz aktiv, Merge ohne Bypass. Build-Provenienz-/Log-Validatoren ergänzt; lokale automatisierte E2E-Ausführung noch offen.


- 13.12.2026 | P00-03 | DONE | 2b8c39e | hosted CI 49044819538, 41/41 Python; tatsächliche Betreiber-Automatisierung EditMode 23/23 und PlayMode 1/1, Status 61427711372 / 61427764564; beide realen Build-Provenienzen manuell verifiziert | [CI-Nachweis](docs/P00-03-CI.md) | P00-04 zulässig nach ADR-011, Windows-Hostnachweis bleibt offen. Standalone Build-Checker CLI lokal NOT RUN, tatsächliche Build-Nachweise geprüft.


- 13.12.2026 | P00-04a | VERIFY | Implementierungscommit siehe git log | URP/HDRP 17.7.0: gemeinsame Editor-generierte Szene, 222 identische Snapshot-Zeilen, 26/26 EditMode und 1/1 PlayMode vor Commit | [Nachweis](docs/P00-04-EVIDENCE.md), Issues #7/#8 | PR-CI und Commitregression offen. Keine Pipelinewahl/Visuallauf/BENCHMARK behauptet.


- 13.12.2026 | P00-04a | DONE (Subissue #8) | 11f29c3 -> 4c8f1e6 | PR #9 49046756060 und main 49046968527 grün, Fresh Clone EditMode 26/26, PlayMode 1/1 | gemeinsamer Snapshot 222/222.
- 13.12.2026 | P00-04b | VERIFY | Implementierungscommit siehe git log | 12 reale Vulkan-PNGs, SHA256 geprüft, 48/48 EditMode, 1/1 PlayMode vor Commit, reine Benchmark-Protokolltests | [Nachweis](docs/P00-04-EVIDENCE.md), Issue #10 | PR-CI offen. HDRP Nacht überbelichtet, Kalibrierung nötig; native Performance-Messung NOT RUN.


- 13.12.2026 | P00-04b | DONE (Subissue #10) | 418bb52 -> 1d0018a | PR #11 49047912302 und main 49048169770 grün, 48/48 EditMode Wiederholung, 1/1 PlayMode. Erster HID-SIGSEGV korrekt rot. 12 echte PNGs; Kalibrierung offen.
- 13.12.2026 | P00-04c | IN_PROGRESS | Implementierungscommit siehe git log | 61/61 EditMode vor Commit, vorläufiger URP Linux Benchmark-Build erstellt | [Nachweis](docs/P00-04-EVIDENCE.md), Issue #12 | native Player-Start wegen Allowlist noch nicht erfolgt; Clean Builds, CI, Messqualifikation offen.


- 13.12.2026 | P00-04c | DONE (Subissue #12) | 8d8ea66 -> a6772ab | PR #13, main 49050685705 grün, alle vier Builds, vier native Linux-Messqualifikationen PASS, CSV unabhängig geprüft | Windows native verschoben, volle Benchmarks offen.
- 13.12.2026 | P00-04d | IN_PROGRESS | Implementierungscommit siehe git log | zwölf echte v2-Aufnahmen, Hashes geprüft, 63/63 EditMode und 1/1 PlayMode vor Commit | Issue #14, weitere Kalibrierung und neue native Builds/Qualifikation offen.


- 13.12.2026 | P00-04d | DONE (Subissue #14) | bca4958 -> 0a7e495 | PR #15, main 49053646035 success, vier neue Builds und vier native Linux-Messqualifikationen Betreiber/CSV verifiziert | Keine finale Pipelinewahl, Windows runtime verschoben.
- 13.12.2026 | P00-04e | DONE (Subissue #16) | 3f5c594 -> b822961 | PR #17, main 49056297177 success, vier neue Builds und vier native Linux-Messqualifikationen verifiziert | Keine finale Pipelinewahl, Windows runtime verschoben.
- 13.12.2026 | P00-04f | IN_PROGRESS | ebbdebc | PR #19, 82/82 EditMode (retry), 1/1 PlayMode, vier Builds, vier native Qualifikationen INCOMPLETE (GC-Bytes vollständig, Mono-Harness-Byteprobe fehlgeschlagen) | Issue #18.
- 13.12.2026 | P00-04f | DONE (Subissue #18) | 5819e04 -> 94f60b9 | PR #19, main 49135255638 success, 90/90 EditMode und 1/1 PlayMode, vier Builds, vier native v2-Qualifikationen PASS mit 33995 vollständigen Frames | Keine isolierten Harness-Bytes, kein Gate.
- 13.12.2026 | P00-04g | IN_PROGRESS | Issue #20, Implementierungscommit siehe git log | 20 Vulkan-PNGs verifiziert, 20 kombinierte Renderer, 151540 Vertices, 222912 Dreiecke, 94/94 EditMode und 1/1 PlayMode vor Commit | Fresh-Clone-, Build-/Native-Nachweise und weitere visuelle Abnahme offen.
- 13.12.2026 | P00-04g | DONE (Subissue #20) | 579d0b8 -> fe410c0 | PR #21, main CI 49146109693, 94/94 EditMode and 1/1 PlayMode, four builds and four native qualifications PASS, 31014 frames | [Nachweis](docs/P00-04-EVIDENCE.md), kein G00.
- 13.12.2026 | P00-04h | IN_PROGRESS | Issue #22, Implementierungscommit siehe git log | 97/97 EditMode, 1/1 PlayMode, 24/24 Vulkan-PNGs verifiziert, 6321 Vertices und 12296 Dreiecke | Fresh Clone, Builds und native Qualifikation offen; statische Wasserreferenz, keine finale Wasserphysik.
- 13.12.2026 | P00-04h | DONE (Subissue #22) | bd12cb5 -> 6174586 | PR #23, main CI 49149675713, 97/97 EditMode, 1/1 PlayMode, vier Builds, vier native Qualifikationen PASS, 30533 Frames | [Nachweis](docs/P00-04-EVIDENCE.md), kein G00.
- 13.12.2026 | P00-04i | IN_PROGRESS | Issue #24, Implementierungscommit siehe git log | 99/99 EditMode, 1/1 PlayMode, 32/32 Vulkan-PNGs verifiziert, 12 Renderer, 77056 Vertices, 114792 Dreiecke | Fresh Clone, Builds und native Qualifikation offen; statische Referenzmodelle.
- 13.12.2026 | P00-04i | DONE (Subissue #24) | e2d5354 -> 6d78a41 | PR #25, main CI 49152732237, 99/99 EditMode, 1/1 PlayMode, vier Builds, vier native Qualifikationen PASS, 29933 Frames | [Nachweis](docs/P00-04-EVIDENCE.md), kein G00.
- 13.12.2026 | P00-04j | IN_PROGRESS | Issue #26, Implementierungscommit siehe git log | 101/101 EditMode, 1/1 PlayMode, 32/32 Vulkan-PNGs verifiziert, 6 Renderer, 2637 Vertices, 2928 Dreiecke | Fresh Clone, Builds und native Qualifikation offen; statische Referenzmodelle.
- 13.12.2026 | P00-04j | DONE (Subissue #26) | ee809cd -> aae2874 | PR #27, main CI 49157351351, Fresh Clone 101/101 EditMode und 1/1 PlayMode, vier Builds, vier native Qualifikationen PASS, 29896 Frames | [Nachweis](docs/P00-04-EVIDENCE.md), kein G00.
- 13.12.2026 | P00-04k | IN_PROGRESS | Issue #28, Implementierungscommit siehe git log | 105/105 EditMode, 1/1 PlayMode, drei identische generierte Normalmap-PNGs, 32/32 Vulkan-Aufnahmen verifiziert | Sichtprüfung, Fresh Clone, Builds und native Qualifikation offen.

- 13.12.2026 | P00-04k | DONE (Subissue #28) | f66c515 -> 03da0fa | PR #29, main CI 49161567998 success, 105/105 EditMode, 1/1 PlayMode, vier Builds, vier native Qualifikationen PASS, 28437 Frames, 1224 Dateihashes | [Nachweis](docs/P00-04-EVIDENCE.md), kein G00.
- 13.12.2026 | P00-04l | IN_PROGRESS | Issue #30, Implementierungscommit siehe git log | Capture-only-Modus und Manifestprüfer implementiert, lokale Tests NOT RUN (MCP-Policy) | Fresh Clone, CI, vier Builds, native Aufnahmen und Sichtprüfung offen.
- 13.12.2026 | P00-04l | DONE (Subissue #30) | 8e943dc -> ef26ea2 | PR #31, main CI 49163710946 success, 107/107 EditMode, 1/1 PlayMode, 49/49 Python, vier Builds, 1224 Dateihashes, 20/20 native PNGs | [Nachweis](docs/P00-04-EVIDENCE.md), kein G00.
- 13.12.2026 | CI-Preflight | DONE (#32) | e96a7ea -> 5e0d559 | PR #33, main CI 49164812180 success, beide lokalen Unity-Status grün | keine Validierungsumgehung.
- 13.12.2026 | P00-04m | VERIFY (#34) | Player 8e943dc | 12/12 volle native Messungen, 835303 Frames, 1440 Speichersamples, CSV unabhängig nachgerechnet, 36 Dateihashes | [Nachweis](docs/P00-04-FULL-BENCHMARK.md); PR-Nachweise, visuelle Abnahme und Pipelinewahl offen.

- 13.12.2026 | P00-04m | DONE (Subissue #34) | 8068a73 -> 54edeb9 | PR #35, main CI 49170029911 success, EditMode 107/107, PlayMode 1/1 | Historischer v2-Messnachweis bleibt erhalten; GC-Pufferkorrektur in #36.
- 13.12.2026 | P00-04n | IN_PROGRESS (#36) | Implementierungscommit siehe git log | GC-Spitze in allen sechs URP-Läufen bei CSV-Zeile 65539, Messpuffer vor Warmup reserviert, Wachstum macht Telemetrie unvollständig | Unity-Tests, neue Builds und native Wiederholungen offen.
- 13.12.2026 | P00-04n | VERIFY (#36, PR #37) | 6ba1b95 | Python 52/52, EditMode 108/108 nach zwei Editor-Abstürzen, PlayMode 1/1, GitHub CI 49170286668 und 49170294124, vier Builds, vier kurze native Läufe mit 27751 Messframes ohne Pufferwachstum, 20/20 PNGs | [Nachweis und Befehle](docs/P00-04-GC-BUFFER.md). V3-Langzeitwiederholung auf Betreiberentscheidung ausgelassen, natives Windows NOT RUN.
- 13.12.2026 | P00-04 | VERIFY (#7) | Betreiberfreigabe URP 17.7.0 und Fortsetzung mit P01-01 | [ADR-012](docs/adr/ADR-012-urp-selection.md), [native Vergleichsbasis](docs/P00-04-FULL-BENCHMARK.md) | Betreiber-Sichtprüfung und nativer Windows-Nachweis offen.
- 13.12.2026 | P01-01 | VERIFY (#38) | Implementierungscommit siehe git log | Kalender, Echtzeitakkumulator, fünf Zufallsströme und weltlokale IDs implementiert | [Testplan und Nachweis](docs/P01-01-EVIDENCE.md), [ADR-013](docs/adr/ADR-013-simulation-time-and-random-state.md) | Weltanbindung folgt mit dem Simulationshost.
- 13.12.2026 | P01-01 | VERIFY (#38, PR #39) | 5a2fdae | GitHub CI 49172692062 und 49172729479, Python 52/52, EditMode 120/120 nach Editor-Exit-Absturz, PlayMode 1/1, identischer 30-Tage-Hash bei 1×/2×/5×/10× | [Befehle und Nachweise](docs/P01-01-EVIDENCE.md) | PR #39 hängt an #37. Nächste ID P01-02.
- 13.12.2026 | P01-02 | VERIFY (#40) | Implementierungscommit siehe git log | Command-Reihenfolge, Versionsprüfung, Idempotenz, atomare Ressourcentransfers, Snapshots und Ereignisjournal | [Akzeptanz und Prüfablauf](docs/P01-02-EVIDENCE.md), [ADR-014](docs/adr/ADR-014-command-transactions.md) | Entwicklung auf geprüftem P01-01-Stand `c7115c4` fortgesetzt. G00 bleibt offen. Nächste ID P01-03.
- 13.12.2026 | P01-02 | VERIFY (#40, PR #41) | `5879a00` | GitHub CI 49174421282 und 49174458542, Python 52/52, EditMode 134/134, PlayMode 1/1. Gezielte Störungen bestätigen Rollback- und Reihenfolgentests. | [Befehle und Nachweise](docs/P01-02-EVIDENCE.md) | PR #41 hängt an #39. Spielanbindung und Persistenz folgen in späteren Paketen. Nächste ID P01-03.
- 13.12.2026 | P01-03 | VERIFY (#42) | Implementierungscommit siehe git log | Entity Registry, JSON-Konfigschema v1, unveränderlicher Content-Katalog mit Referenzprüfung und ScriptableObject-Adapter | [Akzeptanz und Prüfablauf](docs/P01-03-EVIDENCE.md), [ADR-015](docs/adr/ADR-015-content-catalog.md) | Entwicklung auf geprüftem P01-02-Stand `9aaf8bd` fortgesetzt. G00 bleibt offen. Nächste ID P01-04.
- 14.12.2026 | P01-03 | VERIFY (#42, PR #43) | `2638abf` | EditMode 159/159, PlayMode 1/1, beide Exit 0. GitHub CI 49176102127 und 49176097992, Python 52/52. Stabiles Referenz-SHA-256 über getrennte Editorprozesse, gespeichertes ScriptableObject unverändert. | [Befehle und Nachweise](docs/P01-03-EVIDENCE.md) | PR #43 hängt an #41. Nächste ID P01-04.
- 14.12.2026 | P01-04 | VERIFY (#44) | Implementierungscommit siehe git log | Feste Headless-Fixtures, echte Core-Commands, kanonischer Hash und CSV mit optionaler Spur, Zeitbudget | [Testplan und CLI](docs/P01-04-EVIDENCE.md), [ADR-016](docs/adr/ADR-016-headless-fixtures.md) | Entwicklung auf geprüftem P01-03-Stand `6304ba1` fortgesetzt. G00 bleibt offen. Nächste ID P01-05.
- 14.12.2026 | P01-04 | VERIFY (#44, PR #45) | `7739b4d` | EditMode 175/175, PlayMode 1/1, beide Exit 0. GitHub CI 49178080850 und 49178028013, Python 52/52. Fünf erfolgreiche Headless-Läufe und zwei erwartete Fehlerfälle, Replay mit bytegleichen CSVs. | [Befehle und Nachweise](docs/P01-04-EVIDENCE.md) | PR #45 hängt an #43. Synthetische Last. Nächste ID P01-05.
- 14.12.2026 | P01-04 | VERIFY (#44, PR #45) | `237d316` | Nachweiscommit: erster EditMode nach 175/175 XML mit SIGSEGV, CLI-Exit 6. Wiederholung 175/175 Exit 0, Status 61473117142. PlayMode 1/1 blieb grün. | [Befehle und Nachweise](docs/P01-04-EVIDENCE.md) | Nächste ID P01-05.
- 14.12.2026 | P01-05 | VERIFY (#46, PR #47) | `777475f` | EditMode 185/185, PlayMode 1/1, beide Exit 0. GitHub CI 49182631007 und 49182635636, Python 52/52. Schema 0 bleibt beim Laden unverändert. | [Vertrag](docs/adr/ADR-017-versioned-saves.md), [Nachweis](docs/P01-05-EVIDENCE.md) | PR #47 hängt an #45. Keine Save-Oberfläche. Nächste ID P01-06.
- 14.12.2026 | P01-06 | VERIFY (#48, PR #49) | `4bbc894` | EditMode 198/198, PlayMode 1/1, beide Exit 0. GitHub CI 49185327675 und 49185627633, Python 52/52. Schema 1 bleibt beim Laden unverändert. | [Vertrag](docs/adr/ADR-018-mod-boundaries.md), [Nachweis](docs/P01-06-EVIDENCE.md) | PR #49 hängt an #47. Keine Mod-Oberfläche. Nächste ID P02-01.
- 14.12.2026 | P02-01 | VERIFY (#50, PR #51) | `876ffc8` | EditMode 205/205, PlayMode 1/1, beide Exit 0. GitHub CI 49188488262 und 49188512516, Python 52/52. Kontostand kommt nur aus der Bankbuchung. | [Vertrag](docs/adr/ADR-019-career-scenario.md), [Nachweis](docs/P02-01-EVIDENCE.md) | PR #51 hängt an #49. Keine Buchhaltung. Nächste ID P02-02.
- 14.12.2026 | P02-02 | VERIFY (#52, PR #53) | `19dadcc` | EditMode 213/213, PlayMode 1/1, beide Exit 0. GitHub CI 49235946347 und 49235951390, Python 52/52. Startgeld bleibt die Opening-Buchung. | [Vertrag](docs/adr/ADR-020-double-entry-ledger.md), [Nachweis](docs/P02-02-EVIDENCE.md) | PR #53 hängt an #51. Save-Schema unverändert. Nächste ID P02-03.
- 14.12.2026 | P02-03 | VERIFY (#54, PR #55) | `722f67a` | EditMode 219/219, PlayMode 1/1, beide Exit 0. GitHub CI 49254902524 und 49254912750, Python 52/52. 12.300 Cent bleiben der Preis vor Abgaben. | [Vertrag](docs/adr/ADR-021-tariffs-and-quotes.md), [Nachweis](docs/P02-03-EVIDENCE.md) | PR #55 hängt an #53. Save-Schema unverändert. Nächste ID P02-04.
- 14.12.2026 | P02-04 | VERIFY (#56, PR #57) | `6ca6b80` | EditMode 228/228, PlayMode 1/1, beide Exit 0. GitHub CI 49262744274 und 49262826759, Python 52/52. Die Stornogebühr ersetzt den Übernachtungsumsatz. | [Vertrag](docs/adr/ADR-022-reservations-and-capacity.md), [Nachweis](docs/P02-04-EVIDENCE.md) | PR #57 hängt an #55. Save-Schema unverändert. Nächste ID P02-05.
- 14.12.2026 | P02-05 | VERIFY (#58, PR #59) | `30d1172` | EditMode 235/235, PlayMode 1/1, beide Exit 0. GitHub CI 49268650262 und 49268660383, Python 52/52. Höhere Preise senken die aggregierte Nachfrage. | [Vertrag](docs/adr/ADR-023-demand-and-competition.md), [Nachweis](docs/P02-05-EVIDENCE.md) | PR #59 hängt an #57. Save-Schema unverändert. Nächste ID P02-06.
- 14.12.2026 | P02-06 | VERIFY (#60, PR #61) | `5d38539` | EditMode 239/239, PlayMode 1/1, beide Exit 0. GitHub CI 49287398850 und 49287440244, Python 52/52. Tagessummen bleiben das Journal. | [Vertrag](docs/adr/ADR-024-operating-career.md), [Nachweis](docs/P02-06-EVIDENCE.md) | PR #61 hängt an #59. Save-Schema unverändert. Nächste ID P03-01.
- 14.12.2026 | P03-01 | VERIFY (#62, PR #63) | `0a0b6b2` | EditMode 252/252, PlayMode 1/1, beide Exit 0. GitHub CI 49295615376 und 49295660748, Python 52/52. Keine Spielerbedürfnisse. | [Vertrag](docs/adr/ADR-025-first-person-presence.md), [Nachweis](docs/P03-01-EVIDENCE.md) | PR #63 hängt an #61. Save-Schema unverändert. Nächste ID P03-02.
- 14.12.2026 | P03-02 | VERIFY (#64, PR #65) | `a3e3990` | EditMode 257/257, PlayMode 1/1, beide Exit 0. GitHub CI 49299623105 und 49299684628, Python 52/52. Kollision bleibt der Kern. | [Vertrag](docs/adr/ADR-026-chunk-world.md), [Nachweis](docs/P03-02-EVIDENCE.md) | PR #65 hängt an #63. Save-Schema unverändert. Nächste ID P03-03.
- 14.12.2026 | P03-03 | VERIFY (#66, PR #67) | `89e87c2` | EditMode 262/262, PlayMode 1/1, beide Exit 0. GitHub CI 49305229384 und 49305241753, Python 52/52. Fehlende Mittel buchen nicht. | [Vertrag](docs/adr/ADR-027-parcel-editor.md), [Nachweis](docs/P03-03-EVIDENCE.md) | PR #67 hängt an #65. Save-Schema unverändert. Nächste ID P03-04.
- 14.12.2026 | P03-04 | VERIFY (#68, PR #69) | `bbeb32c` | EditMode 266/266, PlayMode 1/1, beide Exit 0. GitHub CI 49403803156 und 49403828764, Python 52/52. Licht rückt die Uhr nicht vor. | [Vertrag](docs/adr/ADR-028-sky-calendar.md), [Nachweis](docs/P03-04-EVIDENCE.md) | PR #69 hängt an #67. Save-Schema unverändert. Nächste ID P03-05.
- 14.12.2026 | P03-05 | VERIFY (#70, PR #71) | `c950430` | EditMode 275/275, PlayMode 1/1, beide Exit 0. GitHub CI 49409565899 und 49409600716, Python 52/52. Eine fehlende Route versetzt niemanden. | [Vertrag](docs/adr/ADR-029-path-network.md), [Nachweis](docs/P03-05-EVIDENCE.md) | PR #71 hängt an #69. Save-Schema unverändert. Nächste ID P03-06.
- 14.12.2026 | P03-06 | VERIFY (#72, PR #73) | `9607cb4` | EditMode 278/278, PlayMode 1/1, beide Exit 0. GitHub CI 49411449720 und 49411460254, Python 52/52. Schmutz bleibt beim Chunkwechsel. | [Vertrag](docs/adr/ADR-030-facility-condition.md), [Nachweis](docs/P03-06-EVIDENCE.md) | PR #73 hängt an #71. Save-Schema unverändert. Nächste ID P04-01.
- 14.12.2026 | P04-01 | VERIFY (#74, PR #75) | `66d0e47` | EditMode 283/283, PlayMode 1/1, beide Exit 0. GitHub CI 49416204884 und 49416211520, Python 52/52. Checkout schreibt eine Erinnerung. | [Vertrag](docs/adr/ADR-031-guest-lifecycle.md), [Nachweis](docs/P04-01-EVIDENCE.md) | PR #75 hängt an #73. Save-Schema unverändert. Nächste ID P04-02.
- 15.12.2026 | P04-02 | VERIFY (#76, PR #77) | `906c10b` | EditMode 287/287, PlayMode 1/1, beide Exit 0. GitHub CI 49420001965 und 49420009424, Python 52/52. Vor der Ankunft gibt es keine Leistung. | [Vertrag](docs/adr/ADR-032-guest-day.md), [Nachweis](docs/P04-02-EVIDENCE.md) | PR #77 hängt an #75. Save-Schema unverändert. Nächste ID P04-03.
- 15.12.2026 | P04-03 | VERIFY (#78, PR #79) | `5a9f5c9` | EditMode 289/289, PlayMode 1/1, beide Exit 0. GitHub CI 49422498375 und 49422505834, Python 52/52. Die Abreise nimmt den Schlüssel. | [Vertrag](docs/adr/ADR-033-reception-desk.md), [Nachweis](docs/P04-03-EVIDENCE.md) | PR #79 hängt an #77. Save-Schema unverändert. Nächste ID P04-04.
- 15.12.2026 | P04-04 | VERIFY (#80, PR #81) | `dedd089` | EditMode 292/292, PlayMode 1/1, beide Exit 0. GitHub CI 49424318650 und 49424325185, Python 52/52. Der zweite Wagen wartet am Tor. | [Vertrag](docs/adr/ADR-034-arrival-yard.md), [Nachweis](docs/P04-04-EVIDENCE.md) | PR #81 hängt an #79. Save-Schema unverändert. Nächste ID P04-05.
- 15.12.2026 | P04-05 | VERIFY (#82, PR #83) | `dc2bd22` | EditMode 294/294, PlayMode 1/1, beide Exit 0. GitHub CI 49426857161 und 49426864401, Python 52/52. Ein Tagesgast kommt nur in die gebuchte Zone. | [Vertrag](docs/adr/ADR-035-access-gate.md), [Nachweis](docs/P04-05-EVIDENCE.md) | PR #83 hängt an #81. Save-Schema unverändert. Nächste ID P04-06.
