# Changelog

## Unreleased
- P03-04: Kalender mit Saison, Ferienprofil, Tag und Nacht, wiederholbarem Wetter und Tempoanzeige. Licht folgt der Probe und rückt die Uhr nicht vor. Das Save-Schema bleibt 2.
- P03-03: Freies Bauen mit Polygon, 17°-Drehung, optionalem Raster und Planerkamera. Überlappung, fremdes Land und fehlendes Bankguthaben buchen nicht. Das Save-Schema bleibt 2.
- P03-02: Mitteleuropäische Graybox mit Straße, Wiese, Wald und See, stabilen World-IDs und Chunk-Streaming. Kollision bleibt der Kern. Das Save-Schema bleibt 2.
- P03-01: First-Person-Bewegung, Blick, Kollision, Interaktionsprompt und Action Maps. Keine Spielerbedürfnisse. Das Save-Schema bleibt 2.
- P02-06: Pacht, Energie- und Wassergrundkosten, Wartungsbudget und 30-Tage-Harness mit Check-in und Check-out. Tagessummen bleiben das Journal.
- P02-05: Nachfrage mit Segmenten, Seeds, Alternativen und Preisempfindlichkeit. Höhere Preise senken die aggregierte Nachfrage.
- P02-04: Reservierung mit Intervallindex, Hold, Gruppe, Warteliste, Umbuchung und Anzahlung. Die Stornogebühr ersetzt den Übernachtungsumsatz.
- P02-03: Tarife und fixierte Quotes für Saison, Personen, Fahrzeug, Hund, Zähler, Rabatt, Kanal und Storno. 123 EUR bleiben der Übernachtungspreis vor Abgaben.
- P02-02: Doppelte Buchführung mit Journal, Kostenstellen, Rechnung, Zahlung, Gegenbuchung und Tages-/Monatsabschluss. Startgeld bleibt die Opening-Buchung.
- P02-01: Referenzkarriere mit Pacht, Tarifen, Parzellen, Startversorgung und Opening-Entries. Kontostand und Anlagen entstehen nur aus diesen Buchungen.
- P01-06: Datenmod-Manifeste mit Versions- und Abhängigkeitsprüfung, abgelehnten Fremdcodepfaden und einer versionierten Modliste in Save-Schema 2 ergänzt.
- P01-05: versionierte JSON-Spielstände mit Prüfsumme, atomaren Slots, Autosave, einer Backup-Generation und Schema-0-Migration ergänzt.
- P01-04: Headless-Harness für 8, 150 und 1.000 Stellplätze mit Seed, Zustands-Hash, reproduzierbaren CSV-Berichten und Laufzeitbudget im Unity-Batchmodus ergänzt.
- P01-03: Entity Registry mit fortsetzbaren IDs und ein versionierter Content-Katalog mit JSON- und ScriptableObject-Import, Referenzprüfung und kanonischem SHA-256-Hash.
- P01-02: deterministische Command-Warteschlange mit Versions- und Doppelprüfung, atomaren Ressourcentransfers, Snapshots und Ereignisjournal ergänzt.
- P01-01: Minutenuhr mit Kalender, Pause und 1×/2×/5×/10×, reproduzierbare Zufallsströme sowie fortsetzbare weltlokale IDs für den Simulationskern ergänzt.
- P00-04: URP 17.7.0 nach nativem Vergleich als Produktionspipeline gewählt. Reservierte Messpuffer in vier kurzen nativen Läufen verifiziert. Betreiber-Sichtprüfung und Windows-Laufzeitabnahme offen.
- P00-04: Bodennormalmaps nativ qualifiziert; separater nativer Capture-only-Modus und Bildmanifestprüfung implementiert, Laufzeitabnahme offen.
- P00-04: Sanitärraumreferenz nativ qualifiziert; gemeinsame prozedurale Normalmaps für Gras, Kies und Asphalt ergänzt.
- P00-04: Gäste- und Wohnwagenreferenz nativ qualifiziert; gemeinsame Waschbecken-, Armaturen- und Spiegelrahmengeometrie für Sanitärraum ergänzt.
- P00-04: Wasserreferenz nativ qualifiziert; statische Gäste- und Wohnwagendetails mit begrenztem Meshbudget, variierter Kleidung und neuen Detailkameras ergänzt.
- P00-04: Vegetationsreferenz nativ qualifiziert; gemeinsame statische Wasserwellen-Geometrie und Wasser-Nahaufnahmen ergänzt.
- P00-04: GC-Telemetrie nativ qualifiziert; reproduzierbare Vegetationsgeometrie mit begrenztem Meshbudget, Ästen und variierter Kronen-/Heckenpalette ergänzt.
- P00-04: Wetterreferenz nativ qualifiziert; verwaltete GC-Frame-Allokationen und separate Harness-Telemetrie ergänzt, native Abnahme offen.
- P00-04: erste Lichtkalibrierung nativ qualifiziert; reproduzierbare Regenpartikel, nasse Oberflächen, drei prozedurale Bodentexturen und Vier-Segment-Benchmarkroute ergänzt.
- P00-04: vier native Messqualifikationen nachgewiesen; erste gemeinsame feste Referenzbeleuchtung und Bildhelligkeitsstatistik ergänzt.
- P00-04: dedizierter nativer Development-Benchmark-Runner mit separater CPU/GPU-Zeit und Linux-DRM-Speichererfassung, Laufzeitqualifikation offen.
- P00-04: reale URP/HDRP-Referenzaufnahmen in 1440p und Ultrawide, Capture-Provenienz und deterministisches Benchmark-Protokoll mit Tests.
- P00-04: gemeinsame reproduzierbare Render-Referenzszene in URP/HDRP 17.7.0 und maschinenlesbarer Gleichheitsnachweis, keine Pipelineentscheidung.
- P00-03: Betreiber-Automatisierung auf main nachgewiesen, tatsächliche Build-Provenienz erneut verifiziert, Hybrid-CI abgenommen.
- P00-03: geschützter main-Branch, erfolgreicher PR-Recovery-Nachweis und private Build-Provenienz-/Log-Prüfungen.
- P00-03: getrennte EditMode-/PlayMode-Statusnachweise und reale PR-Negativprüfung mit fehlender Meta-Datei.
- ADR-011: Linux primär; Windows-Builds verpflichtend; Windows-Laufzeitnachweise verschoben, Folgearbeit eng begrenzt freigegeben.
- P00-02: nativer Linux-Development-Player erfolgreich getestet; Windows-Laufzeitabnahme mangels Host offen.
- P00-02: Assembly-Grenzen, editorerzeugte Szenen, Offline-Menü, DE/EN-Einstellungen, native Buildprofile und Development-Smoke-Einstieg; Plattformabnahme offen.
- P00-01: Hybrid-CI und Fresh-Clone-Unity-Smoke erfolgreich auf identischer SHA; Toolchain-Paket technisch abgenommen.
- P00-03: freigegebene Hybrid-CI mit GitHub-hosted Repository-Checks und SHA-gebundenem lokalem Unity-Nachweis statt Hosted-Lizenzierung.
- P00-03: CI-Infrastruktur auf Betreiberfreigabe vorgezogen; GitHub-Workflow, Repository- und NUnit-Validator mit Negativtests. Lizenzierte Remote-Ausführung offen.
- P00-01: tatsächliches Unity-6.7-Projekt erstellt; Projektimport und 5/5 EditMode-Smoke-Tests bestanden. Status VERIFY bis CI/Freigabe.
- P00-01: Git-Regeln und lokaler Toolchain-Nachweis; Editor- und CI-Abnahme BLOCKED.
- P00-01: Unity CLI 1.3.0, beide Buildmodule, .NET und Git LFS verifiziert; erneuter Editorstart scheitert weiterhin an fehlendem HOME.

## 1.0.0-plan – 2026-12-12
- Freigegebenes Spielkonzept in Entwicklungsdokumentation, Architektur, Datenmodell, Wirtschaft, KI-Verhalten, UX, Assets und Abnahmeregeln überführt.
- Phasenabhängigkeiten und Arbeitspakete mit individuellen Prüfkriterien definiert.
- Unity 6.7 LTS als zu qualifizierende Ausgangsversion; fotorealistische Pipeline-Abnahme und Linux-/Windows-Builds eingeplant.
- Keine Spielimplementierung vorhanden. Erste Entwicklung beginnt bei P00-01.
