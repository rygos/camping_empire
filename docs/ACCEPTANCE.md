# Produktabnahme 1.0

Jede Zeile muss mit konkretem Build-SHA, Test-/CI-Referenz und ggf. menschlichem Nachweis belegt sein. Kein Status hier ist aktuell bestanden. Backlog prüft Einzelpakete; diese Matrix prüft die integrierte Spielerfahrung. Bei abweichenden Zielwerten ADR und Betreiberfreigabe, nicht still ändern.

| ID | Akzeptanzszenario | Phase |
|---|---|---|
| A01 | Auf Windows/Linux offline installieren, Karriere erstellen, Save laden, beenden; native Builds funktionieren | P00/P13 |
| A02 | 8-Platz-Start, ohne XP-Sperren frei bauen, kleine profitable Anlage über 3 Spieljahre betreiben | P02/P03/P11 |
| A03 | Parzelle frei drehen/zeichnen, Raster optional; Überlappung und fehlendes Land verweigern | P03 |
| A04 | Preisstaffel und Buchung, Anzahlung, Storno, Umbuchung, Zähler, Checkout; keine Doppelbelegung/-buchung | P02/P04 |
| A05 | Gäste laufen sichtbar, nutzen bedarfsgerecht Einrichtungen, zahlen, beschweren sich und bewerten | P04/P08 |
| A06 | Mähen/Reinigung/Reparatur manuell verändern dieselbe Welt; Mitarbeiter übernehmen, keine doppelte Erledigung | P05 |
| A07 | Fahrzeuge/Geräte, Verschleiß, Kraftstoff, Wartung; Bedienbarkeit und sichtbare Zustände | P05/P06 |
| A08 | Mitarbeiter aller Rollen, Lohn, Schicht, Krankheit/Urlaub, Abteilungen/Leitung, Automatik und Override | P05/P07/P08 |
| A09 | Bauen, Genehmigung, Zeit/Abschläge, Erschließung, Eröffnung/Schließung/Abriss ohne inkonsistente Gäste/Assets | P06/P09 |
| A10 | Strom-, Wasser-, Abwasser-/WLAN-Netze, Kapazität, PV/Speicher/Generator, Ladepunkte; Störung/Verbrauch/Kosten sichtbar | P06 |
| A11 | Winter, Hitze, Regen, Sturm/Frost, Ferien, Tageszeit; 10x und Skip ohne Regelverlust | P03/P06 |
| A12 | Shop/Gastro mit Rezept/Charge, Lieferungen, Verderb, Kasse; keine negativen Bestände | P07/P08 |
| A13 | Mehrere Pools, Restaurant, Unterkunft, Sport, Wellness, Events, Vermietung, Personal und Einnahmen funktional | P08/P10 |
| A14 | Zugangskontrolle, Nachtruhe, Vorfälle, Verwarnung/Abhilfe, Sicherheitsdelegation | P04/P09 |
| A15 | Dauercamping, Pacht, Verträge, Konzession, Winterlager, Gebrauchtmarkt und Marketing/Partner | P06/P09 |
| A16 | Behördenauflage/Frist/Bußgeld/Schließung, Versicherung mit Selbstbehalt; kontrollierbarer Wiederanlauf | P09 |
| A17 | Doppelte Buchführung, GuV/Bilanz/Cashflow konsistent, Kredit/Steuer/Abschreibung, Insolvenzrettung und Scheitern | P02/P07 |
| A18 | Dynamische Konkurrenz/Bewertung/Sterne, Umwelt und Naturereignisse, Nachfrage nachvollziehbar | P09/P11 |
| A19 | Resort mit 1.000+ möglichen Plätzen, Benchmark 1.000/3.000/150; kein Agenten-/Datenverlust, Leistung gemessen | P10 |
| A20 | Fotorealistische Kernpalette, Tag/Nacht, Wetter, Innenraum, Animation und Sound; manuelle Abnahme | P00/P10/P13 |
| A21 | Managementfenster mit allen UI_UX-Modulen; DE/EN, Ultrawide, Eingabefokus und Barriereoptionen | P07/P11 |
| A22 | Karriere/Sandbox/Szenarien/Hardcore/entspannt; erste Karte und Varianten, keine persönlichen Spielerbedürfnisse | P11 |
| A23 | Save-/Load deterministisch, Migration, Korruption, Mod-Abhängigkeiten; 1x/10x gleiche Simulation | P01/P12/P13 |
| A24 | Datenmod installiert, verändert Preis/Gegenstand, Konflikt korrekt gemeldet; keine DLL-Ausführung | P12 |
| A25 | Kein Onlinezwang/Telemetry/Secrets, vollständige Lizenznachweise, keine P0/P1-Fehler, Betreiberfreigabe | P13 |

Releaseblocker P0: Crash/Datenverlust/Save-Korruption/Sicherheitsproblem oder Start nicht möglich. P1: zentrale Spielschleife/Delegation/Buchhaltung/Buchung/visuelles Pflichtziel nicht erfüllt, schwerer Performance- oder Plattformfehler. P2: begrenzter Fehler mit Workaround, dokumentiert und vom Betreiber vor Release akzeptiert. P3: Kosmetik/Verbesserung. Kein Kernsystem als "später" aus 1.0 entfernen. Keine vorgetäuschte optische Abnahme.

## Rückverfolgung der Gates zu den Arbeitspaketen

| Gate | Pflichtpakete | Produktkriterien |
|---|---|---|
| G00 | P00-01 bis P00-04 (4) | A01, A20 |
| G01 | P01-01 bis P01-06 (6) | A23 |
| G02 | P02-01 bis P02-06 (6) | A02, A04, A17 |
| G03 | P03-01 bis P03-06 (6) | A03, A11 |
| G04 | P04-01 bis P04-06 (6) | A04, A05, A14 |
| G05 | P05-01 bis P05-08 (8) | A06, A07, A08 |
| G06 | P06-01 bis P06-07 (7) | A09, A10, A11, A15 |
| G07 | P07-01 bis P07-08 (8) | A08, A12, A17, A21 |
| G08 | P08-01 bis P08-08 (8) | A05, A12, A13 |
| G09 | P09-01 bis P09-08 (8) | A09, A14, A15, A16, A18 |
| G10 | P10-01 bis P10-06 (6) | A13, A19, A20 |
| G11 | P11-01 bis P11-05 (5) | A02, A18, A21, A22 |
| G12 | P12-01 bis P12-03 (3) | A23, A24 |
| G13 | P13-01 bis P13-03 (3) | A01–A25 |
