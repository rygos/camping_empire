# Backlog – ausführbare Arbeitspakete

**84 initiale Arbeitspakete**, Status siehe jeweiliges Paket. Reihenfolge verbindlich, Abhängigkeiten sind Mindestvoraussetzungen; zusätzlich muss das vorherige Phasengate bestanden sein. Einzige plattformbezogene Ausnahme: [ADR-011](adr/ADR-011-linux-first-windows-runtime-deferral.md) erlaubt Folgearbeit bei ausschließlich verschobenen Windows-Hostnachweisen; keine DONE-Fiktion. Ein Paket = ein Issue; L-Pakete in kleinere Subissues mit eigenen Tests/Commits zerlegen, Eltern erst schließen wenn alle Kriterien erfüllt sind. Größen S/M/L sind relative Komplexität, keine Zeitangabe. Jede Zeile hat eine spezifische Abnahme; zusätzlich gilt AGENTS.md/Definition of Done.

Testpflicht: automatisiere alle deterministischen Kriterien; visuelle, physische und Plattformkriterien zusätzlich mit realen Builds/Screenshots/Profiler-Messungen belegen. Falls eine Prüfung extern blockiert ist, Status BLOCKED/VERIFY, nie DONE.

## P00 – Gate G00

### P00-01 – Repository und Unity-Toolchain
**Status:** DONE · **Größe:** M · **Abhängigkeiten:** —

**Umsetzung:** Git initialisieren, Unity 6.7 LTS Patch und Module prüfen, .gitignore/.gitattributes/Meta-Regeln und Projekt erstellen; Windows/Linux-Editorpfad und Lizenzstatus dokumentieren.

**Tests und Abnahme:** Leeres Projekt importiert ohne Compilefehler, EditMode-Smoke läuft, ProjectVersion und Package Lock vorhanden; Garuda-Smoke oder verifizierter Fallback; keine Secrets.

### P00-02 – Projektstruktur und Build-Skeleton
**Status:** VERIFY · **Größe:** S · **Abhängigkeiten:** P00-01

**Umsetzung:** Assembly-Grenzen, Bootstrap/MainMenu/World-Szene per Editor, Build-Profile, offline Start, Einstellungen-Grundlage.

**Tests und Abnahme:** Fresh clone importiert; Bootstrap lädt Menü/Welt, native Windows/Linux Smoke starten; Core referenziert Unity nicht.

### P00-03 – CI und Tests
**Status:** DONE · **Größe:** M · **Abhängigkeiten:** P00-02

**Umsetzung:** GitHub Actions Pflichtjobs, Lizenz/Runner, XML/Logs/Builds, Validator und Statusworkflow konfigurieren.

**Tests und Abnahme:** Positiver Testlauf und absichtlich fehlschlagender Fixture-Test weisen Fail-Gate nach; beide Plattformbuilds, keine Token im Log; PR-Checks nachweisbar.

### P00-04 – URP/HDRP Fotorealismus-Spike
**Status:** VERIFY · **Größe:** L · **Abhängigkeiten:** P00-03

**Umsetzung:** Identische Referenzszene, Assets, Licht, Wetter, NPCs; Pipeline-Messung, Plattformen, ADR; G0 Betreiberentscheidung.

**Tests und Abnahme:** Screenshots Tag/Nacht/Innenraum, p95 CPU/GPU/RAM/VRAM, native Builds, dokumentierter Vergleich und tatsächliche Auswahl; kein Kauf ohne Freigabe.

## P01 – Gate G01

### P01-01 – SimClock und RNG
**Status:** VERIFY · **Größe:** M · **Abhängigkeiten:** P00-04

**Umsetzung:** Integer-Ticks, Kalender, Pause/Speed, Subsystem-RNG, deterministische IDs/Iteration.

**Tests und Abnahme:** 30 Tage gleiche Hashes bei 1/2/5/10x; Pause tickt nicht; Monats-/Jahresgrenzen und Seed-Replay geprüft.

Die Betreiberfreigabe zur Fortsetzung ist in [ADR-012](adr/ADR-012-urp-selection.md) dokumentiert.

### P01-02 – Commands und Transaktionen
**Status:** VERIFY · **Größe:** M · **Abhängigkeiten:** P01-01

**Umsetzung:** CommandQueue, Result/ErrorCode, Version, Idempotenz, EventJournal, Snapshots, Rollback.

**Tests und Abnahme:** Doppelcommand, stale revision, ungültige Ressource und absichtlicher Fehler ändern keinen Teilzustand; Reihenfolge stabil.

### P01-03 – Entity Registry und Content
**Status:** VERIFY · **Größe:** M · **Abhängigkeiten:** P01-02

**Umsetzung:** IDs, Definitionen, Katalog, SO-Adapter, Konfigschema, Referenzprüfung.

**Tests und Abnahme:** Duplikat und fehlende Referenz abgelehnt; SO bleibt unverändert; identischer Kataloghash nach Neustart.

### P01-04 – Headless Szenario-Harness
**Status:** VERIFY · **Größe:** M · **Abhängigkeiten:** P01-03

**Umsetzung:** Seeded Fixture Generator, CLI/Editor-Testentry, Hash/CSV, Debug-Trace und Zeitbudget.

**Tests und Abnahme:** 8/150/1000-Platz-Dummyfixture reproduzierbar; ohne Kamera; Hash vergleichbar; Report enthält Seed und Version.

### P01-05 – Save, Load und Migration
**Status:** VERIFY · **Größe:** L · **Abhängigkeiten:** P01-04

**Umsetzung:** Header, DTO, atomic temp/backup, Slots, Autosave, Migrationskette, Integritätscheck.

**Tests und Abnahme:** Roundtrip Hash; simulierte Unterbrechung beim Schreiben rettet Backup; Zukunftsschema/defekter Save ohne Überschreibung; Slot-Isolation.

### P01-06 – Mod- und Inhaltsgrenzen
**Status:** VERIFY · **Größe:** M · **Abhängigkeiten:** P01-05

**Umsetzung:** Namespaced IDs, Manifest, Version/Dependency, Datenvalidator, deaktivierte Fremdcodepfade.

**Tests und Abnahme:** Beispieldefinition über Registry; Konflikt/fehlende Abhängigkeit/Traversal abgelehnt; Save dokumentiert Modliste.

## P02 – Gate G02

### P02-01 – Karriere-Szenario und Grundstücksdaten
**Status:** VERIFY · **Größe:** M · **Abhängigkeiten:** P01-06

**Umsetzung:** 8 Parzellen, 25k Startgeld, Pacht, fiktiver Kalender, Startversorgung, Standardtarife, Schwierigkeitsprofil.

**Tests und Abnahme:** Seed generiert identische Startdaten; Geld/Anlagen werden nur durch Opening-Entries erzeugt; ungültige Szenariodaten abgelehnt.

### P02-02 – Doppelte Buchführung
**Status:** VERIFY · **Größe:** L · **Abhängigkeiten:** P02-01

**Umsetzung:** Konten, Journal, Kostenstellen, Rechnung, Payment, Gegenbuchung, Periodenabschluss.

**Tests und Abnahme:** Jede Buchung saldiert null; Rechnung/Teilzahlung/Refund/Anzahlung/Kurtaxe/Steuer-Beispiele aus ECONOMY; Überlauf und doppelte Zahlung abgelehnt.

### P02-03 – Tarife und Quotes
**Status:** VERIFY · **Größe:** M · **Abhängigkeiten:** P02-02

**Umsetzung:** Saison-, Personen-, Fahrzeug-, Hund-, Strom-, Rabatt- und Kanalregeln, Fixpreis, Storno.

**Tests und Abnahme:** 3-Nächte-Beispiel 123 EUR vor Abgaben; Datumsgrenzen/Rabattkappung; bestätigte Quote bleibt nach Preiswechsel unverändert.

### P02-04 – Reservierung und Kapazität
**Status:** VERIFY · **Größe:** L · **Abhängigkeiten:** P02-03

**Umsetzung:** Intervallindex, Hold/Expiry, Gruppe, Waitlist, Buchung/Storno/Umbuchung, Anzahlungen.

**Tests und Abnahme:** Nebeneinanderliegende Intervalle erlaubt, Überlappungen abgelehnt; Gruppenänderung atomar; abgelaufener Hold frei; keine Doppelzahlung.

### P02-05 – Nachfrage und Konkurrenz-Basis
**Status:** VERIFY · **Größe:** M · **Abhängigkeiten:** P02-04

**Umsetzung:** Segmente, seeded Kandidaten, Alternativen, Standort/Saison/Preis, Kanalprovision.

**Tests und Abnahme:** 30 Seeds: höhere Preise senken aggregierte Nachfrage; Gäste überschreiten kein Budget; inkompatible Plätze ausgeschlossen.

### P02-06 – Betriebsaufwand und Headless-Karriere
**Status:** VERIFY · **Größe:** M · **Abhängigkeiten:** P02-05

**Umsetzung:** Pacht, Energie-/Wassergrundkosten, Wartungsbudget, Tagesumsatz, offene Posten; einfache Check-in/out-Automatik im Harness.

**Tests und Abnahme:** 30 Tage mit echten Belegungen, Buchungen und ausgeglichener Bilanz; Tagessummen = Journal; kein negativer Bestand; Save/Replays gleich.

## P03 – Gate G03

### P03-01 – FPS-Controller und Interaktionssystem
**Status:** VERIFY · **Größe:** M · **Abhängigkeiten:** P02-06

**Umsetzung:** Bewegung, Kamera, Kollision, Interaktionsprompt, Action Maps; keine Spielerbedürfnisse.

**Tests und Abnahme:** Gehen/Run/Umsehen, FOV/Rebind; Interaktion nur in Reichweite; kein Durchklicken bei UI; kein Hunger-/Schlafsystem.

### P03-02 – Terrain und Chunk-Welt
**Status:** VERIFY · **Größe:** L · **Abhängigkeiten:** P03-01

**Umsetzung:** Mitteleuropäischer Graybox, Straße/Wiese/Wald/See, stabile World-IDs, Streaming-Basis.

**Tests und Abnahme:** Startplatz begehbar; Chunk unload/reload erhält Entitäten/Zustand; Kollision und Koordinaten konsistent.

### P03-03 – Freies Bauen und Parzelleneditor
**Status:** VERIFY · **Größe:** L · **Abhängigkeiten:** P03-02

**Umsetzung:** Planner-Kamera, Ghost/Rotation, optionales Raster, Polygon, Land-/Footprint-/Kostenvalidierung.

**Tests und Abnahme:** Freie 17° Rotation und Rastermodus; Überlappung/außerhalb Land/fehlende Mittel blockiert ohne Abbuchung; gültiger Bau per Command.

### P03-04 – Kalender, Licht und Wetter
**Status:** VERIFY · **Größe:** M · **Abhängigkeiten:** P03-03

**Umsetzung:** Saison, Ferien/Feiertagsprofil, Tag/Nacht, seeded Regen/Hitze/Frost/Sturm, Speed UI.

**Tests und Abnahme:** Jahreswechsel und Wetter-Replay identisch; Pause und 10x sichtbar; Rendering wechselt ohne Simulationseffekt; Winterdaten vorhanden.

### P03-05 – Wege, Navigation und Zugriff
**Status:** VERIFY · **Größe:** L · **Abhängigkeiten:** P03-03

**Umsetzung:** Fuß-/Fahrzeuggraph, Splines, dynamischer NavMesh, gesperrte/rollstuhlgerechte Wege.

**Tests und Abnahme:** Neuer Weg verbindet, Abriss sperrt; unerreichbar wird erkannt, kein Teleport; validierter Rettungs-/Fahrzeugzugang.

### P03-06 – Weltzustände und Gebäude-Basis
**Status:** VERIFY · **Größe:** M · **Abhängigkeiten:** P03-04,P03-05

**Umsetzung:** Betriebsfähige Rezeption, Sanitär, Stellplatzanschlüsse als Definition, Schmutz/Defekt/Pflege-Adapter.

**Tests und Abnahme:** Zustandswechsel im Core sichtbar in Szene; Chunkwechsel bewahrt Zustand; kein Prefab als zweite Wahrheit.

## P04 – Gate G04

### P04-01 – Gästeprofile und Lebenszyklus
**Status:** VERIFY · **Größe:** L · **Abhängigkeiten:** P03-06

**Umsetzung:** Gruppen, individuelle Bedürfnisse, Budget, Erinnerungen, Arrival/Departure-Plan.

**Tests und Abnahme:** Familie, Naturcamper, Mobilitätsbedarf und Hund passende Angebote; Budgetgrenze; einmalige Identitäten und Checkout.

### P04-02 – Gäste-Navigation und Tagesplan
**Status:** VERIFY · **Größe:** L · **Abhängigkeiten:** P04-01

**Umsetzung:** Utility-Scoring, Ziele, Wegfortschritt, Queue/Slots, Animation-Graybox.

**Tests und Abnahme:** Gast duscht/ruht, wartet bei voller Kapazität, wählt Alternative bei Sperre; keine Leistung vor Ankunft.

### P04-03 – Rezeption und Reservierungs-UI
**Status:** VERIFY · **Größe:** L · **Abhängigkeiten:** P04-02

**Umsetzung:** Kalender, Quote, Gruppen, Check-in/out, Zähler, Anzahlung, Schlüssel und Rechnungen.

**Tests und Abnahme:** E2E drei Nächte, Anzahlung, Zähler und Schlussrechnung; Doppelbelegung abgelehnt; Abreise räumt Berechtigungen und stößt Reinigung an.

### P04-04 – Anreise und Fahrzeuge
**Status:** VERIFY · **Größe:** M · **Abhängigkeiten:** P04-03

**Umsetzung:** Zufahrt, Parkplatz/Parzelle, Wohnwagen/Wohnmobil/Zelt, Route, Stau und Ausreise.

**Tests und Abnahme:** Zwei Anreisen konkurrieren um Zufahrt ohne Überlappung; falsche Fahrzeuggröße blockiert; No-show und verspätete Anreise korrekt.

### P04-05 – Zugang und Gästeverwaltung
**Status:** VERIFY · **Größe:** M · **Abhängigkeiten:** P04-03

**Umsetzung:** Gästekarten, RFID, Zonen, Besucher, Öffnungszeiten, Credential-Expiry, Gastdetail.

**Tests und Abnahme:** Tagesgast nur gebuchte Zone; Checkout widerruft Karte; abgelaufene Karte abgelehnt; sichtbarer Grund.

### P04-06 – Zufriedenheit, Beschwerde, Review
**Status:** VERIFY · **Größe:** M · **Abhängigkeiten:** P04-04,P04-05

**Umsetzung:** Erlebnisse, Erwartungen, Wartezeit, Hygiene/Lärm/WLAN, Kommentare, Wiederkehr.

**Tests und Abnahme:** Schlechter Service senkt Wert im Paarvergleich; genau ein Review je Aufenthalt; Beschwerde verlinkt betroffenen Gast/Ort.

## P05 – Gate G05

### P05-01 – WorkOrder-Kern
**Status:** VERIFY · **Größe:** L · **Abhängigkeiten:** P04-06

**Umsetzung:** Generator, Claim, Progress, Skill, Tools/Material, Priorität, Completion, Abbruch/Lease.

**Tests und Abnahme:** Spieler/NPC Race genau ein Claim; Pause und Save mitten in Arbeit; Reassign bewahrt Progress; keine doppelte Ausgabe.

### P05-02 – Mähen und Heckenpflege
**Status:** VERIFY · **Größe:** L · **Abhängigkeiten:** P05-01

**Umsetzung:** Gras-/Heckenwachstum, Flächenarbeit, Handmäher/Heckenschere, Laub/Gießen, Zustandsvisualisierung.

**Tests und Abnahme:** Gemähte Fläche sichtbar kürzer, Zeit/Verbrauch proportional; nur bearbeitete Fläche ändert sich; gleiches Ergebnis NPC/Spieler.

### P05-03 – Reinigung und Müll
**Status:** VERIFY · **Größe:** M · **Abhängigkeiten:** P05-01

**Umsetzung:** WC/Dusche/Unterkunft, Schmutz, Verbrauch, Müll, Reinigungspunkt/Material.

**Tests und Abnahme:** Schmutz sinkt messbar; ohne Material blockiert; volle Müllkapazität erzeugt Auftrag; keine Doppelreinigungskosten.

### P05-04 – Reparatur und Werkzeuge
**Status:** VERIFY · **Größe:** M · **Abhängigkeiten:** P05-01

**Umsetzung:** Lampen, Sicherung, Wasser, Zäune/Wege, Teile und Zustand, sichere Reparaturabstraktion.

**Tests und Abnahme:** Defekt sichtbar, repariert mit Teil und Zeit; falsches Tool blockiert; keine Reparatur auf Distanz ohne Task.

### P05-05 – Arbeitsgeräte und Fahrzeuge
**Status:** VERIFY · **Größe:** L · **Abhängigkeiten:** P05-02,P05-03,P05-04

**Umsetzung:** Aufsitzmäher, Motorsense, Hochdruckreiniger, Golfcart, Traktor, Transporter, Anhänger, Schneepflug-Basis.

**Tests und Abnahme:** Ein-/Aussteigen, Besitz/Reservierung, Verbrauch, Laufzeit, Kollision und Rückgabe; kein doppeltes Tool; LOD/Save-Roundtrip.

### P05-06 – Mitarbeiter und Schichten
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P05-01

**Umsetzung:** Bewerber, Verträge, Rollen, Qualifikation, Schichten, Stundenlohn, Krankheit/Urlaub/Pausen.

**Tests und Abnahme:** Nur qualifizierte verfügbare Kraft arbeitet; doppelte Schicht/Task blockiert; Lohn aus tatsächlichen/vertraglichen Stunden; Ausfall erzeugt Ersatzbedarf.

### P05-07 – Arbeits-KI und Delegation
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P05-05,P05-06

**Umsetzung:** Dispatch, Skill, Navigation, Material, Regeln, Spielerübernahme, Rezeption delegieren.

**Tests und Abnahme:** Mitarbeiter mäht/reinigt/repariert/checkt ein, Spieler beobachtet; keine doppelten Claims; fehlender Weg/Tool erklärt; 7 Tage ohne Pflicht-Handarbeit.

### P05-08 – Vertical Slice und Tutorial
**Status:** TODO · **Größe:** M · **Abhängigkeiten:** P05-07

**Umsetzung:** HUD, Aufgabenliste, erste Buchung/Rechnung/Mähen/Reinigung/Mitarbeiter, Save, erste Spielschleife.

**Tests und Abnahme:** Betreiber spielt neuen Start 30 reale Minuten mit Guide; aktive Steuerung/Managementwechsel; Tutorial überspringbar; G5 Video und Build.

## P06 – Gate G06

### P06-01 – Landkauf/Pacht und Bauaufträge
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P05-08

**Umsetzung:** Grenzen, Verträge, Angebote, Abschläge, Lieferungen, Baufortschritt, Abriss, Inspektion-Hooks.

**Tests und Abnahme:** Kauf/Pacht nur bei Mitteln; Gebäude erst nach Bau/Anschluss bereit; Storno und Abriss mit Ressourcen-/Gästeprüfung; keine Gratis-Rückerstattung.

### P06-02 – Stromnetz und Zähler
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P06-01

**Umsetzung:** Knoten/Leitungen, Leistungskapazität, Anschluss, Lastpriorität, Wh, Abschaltung, Kosten.

**Tests und Abnahme:** Isolierter Verbraucher ohne Strom; overload priorisiert deterministisch; kWh-/Tarif-Rechnung stimmt; keine Übertragung über getrennte Knoten.

### P06-03 – Wasser, Abwasser und Müll
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P06-02

**Umsetzung:** Netze/Volumen, Abwasserstation, Durchfluss, Verbrauch, Müllabfuhrvertrag.

**Tests und Abnahme:** Verbrauch=Zählerdifferenz, Kapazität begrenzt, fehlendes Abwasser verhindert Betrieb; Müllabholung bucht einmalig.

### P06-04 – PV, Speicher, Generator, Wärmepumpe
**Status:** TODO · **Größe:** M · **Abhängigkeiten:** P06-03

**Umsetzung:** Wetterabhängige Energie, Lade-/Entladeverluste, Brennstoff, COP, Regenwasser, Ladestationen.

**Tests und Abnahme:** Energieerhaltung mit Verlusten; kein negativer Tank; Regenwasser nur kompatibel; Ladepunkt konkurriert um Leistung.

### P06-05 – Internet/WLAN und Versorgungs-UI
**Status:** TODO · **Größe:** M · **Abhängigkeiten:** P06-03

**Umsetzung:** Abdeckung, Kapazität, APs, Störungen, Netzoverlay und Verbrauchsdrilldown.

**Tests und Abnahme:** Überlast/Entfernung senkt Qualität; neuer AP verbessert Testzone; Kosten je Einheit stimmen mit Ledger; UI verbindet Störung zu Knoten.

### P06-06 – Wartung, Winter und Ereignisse
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P06-04,P06-05

**Umsetzung:** Verschleiß, Wartungsplan, Schnee/Streuen, Frostschutz, Sturm, Rohrbruch, Hitze, Geräteschäden.

**Tests und Abnahme:** Ungewarteter Zustand erhöht Risiko im Seedvergleich; Winterfest verhindert definierten Frostschaden; Schneepflug räumt; Rettung/Repair Auftrag.

### P06-07 – Zeit-Skip und Saisonbetrieb
**Status:** TODO · **Größe:** M · **Abhängigkeiten:** P06-06

**Umsetzung:** Öffnungsperioden, kritische Stopps, Winter-Skip, zusammengefasste Ereignisse.

**Tests und Abnahme:** Skip vs Minutenlauf gleicher Hash in Fixture; kritische Störung unterbricht, Buchungen und Fälligkeiten bleiben erhalten.

## P07 – Gate G07

### P07-01 – Personal vertieft
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P06-07

**Umsetzung:** Urlaub/Krankheit, Überstunden/Ruhezeit, Saisonarbeit, Kündigung, Fortbildung/Beförderung, Sozialräume.

**Tests und Abnahme:** Schichtregelverletzung sichtbar/verhindert je Profil; Krankheit pausiert Claims; Training erweitert Skill; Lohn und Kündigung korrekt.

### P07-02 – Abteilungen und Leitung
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P07-01

**Umsetzung:** Abteilungsleiter/Geschäftsführer, Budgets, Schicht- und Aufgabenautomatik, Overrides, Audit.

**Tests und Abnahme:** Leiter delegiert nur Bereich/Budget; keine ungefragten Kredite; Regeln erzeugen deduplizierte Tasks; Override/Abschalten wirksam.

### P07-03 – Lieferanten und Beschaffung
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P07-02

**Umsetzung:** Angebote, Verträge, Preis/Qualität/ETA, Bestellungen, Teillieferung, Lieferengpass, Lagerannahme.

**Tests und Abnahme:** Teilmenge einmalig einlagern/abrechnen; verspätete Ware erzeugt Meldung; Lieferantenwechsel respektiert Vertragslaufzeit.

### P07-04 – Inventar und Verderb
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P07-03

**Umsetzung:** Lager/Chargen/Reservierung, FEFO, MHD, Transfer, Mindestbestand, Nachbestellung.

**Tests und Abnahme:** FEFO Reihenfolge, Verderb als Aufwand; concurrent Reservierung verhindert negative Ware; Transfer und Einkauf saldieren.

### P07-05 – Kredite, Steuern, Abschreibung
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P07-04

**Umsetzung:** Kreditangebote/Bonität, Zins/Tilgung, Gebühren, Steuerabführung, Abschreibung, Forderungen/Verbindlichkeiten.

**Tests und Abnahme:** Zahlungsplan bis Null inkl. Schlussrate; Kurtaxe nicht Umsatz; Abschreibung nicht Cash; Fälligkeit einmal pro Periode.

### P07-06 – Insolvenz und Rettungsoptionen
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P07-05

**Umsetzung:** Liquiditätsprognose, Warnungen, Stundung, Notkredit, Verkauf, Sanierung, Scheitern/Abwicklung.

**Tests und Abnahme:** Unterfinanziertes Profil gerät in Verzug; mindestens ein reproduzierbarer Rettungspfad und Scheitern; kein negatives unautorisiertes Konto.

### P07-07 – Managementfenster-System
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P07-06

**Umsetzung:** Docking/Resize/Filter, Fokus, Dashboard, Finanz-, Preis-, Personal-, Aufgaben-, Wartungs- und Lieferantenansichten.

**Tests und Abnahme:** Jede Aktion über Command; Drilldown auf korrekte Entity; Sort/Filter und Input-Fokus bei 1080p/Ultrawide; leere Tabelle und Fehlerzustände.

### P07-08 – Reporting und Buchhaltungspersonal
**Status:** TODO · **Größe:** M · **Abhängigkeiten:** P07-07

**Umsetzung:** GuV/Bilanz/Cashflow, Kostenstellen, CSV, Prognose, Buchhalterdelegation.

**Tests und Abnahme:** Bilanzgleichheit und Reportsumme = Ledger; exportierte Werte korrekt; Prognose kennzeichnet Schätzung; Buchhalter kein Geldgenerator.

## P08 – Gate G08

### P08-01 – Shop/Kiosk/Supermarkt
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P07-08

**Umsetzung:** Regal, Ware, Preisschild, Einkauf, Kasse, Bäckerei/Campingzubehör, Verkäufer, Nachschub.

**Tests und Abnahme:** Gast kauft aus Lager bei Budget, Ware sinkt; Kasse und Zahlung atomar; Laden geschlossen/ausverkauft verweigert korrekt.

### P08-02 – Gastronomie
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P08-01

**Umsetzung:** Rezept, Zutaten, Küche/Service, Tisch, Bestellung, Zubereitung, Ausgabe, Kasse; Imbiss/Restaurant/Pizzeria/Bar/Biergarten/Eisdiele.

**Tests und Abnahme:** Rezeptverbrauch + Zahlung exakt; fehlende Zutat blockiert; Queue/Personal begrenzen Durchsatz; Spieler und Koch/Service delegierbar.

### P08-03 – Pool und Bademeister
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P08-02

**Umsetzung:** Außen-/Hallen-/Kinderpool, Whirlpool, Rutschen, Wasserqualität, Filter, Kapazität, Zugang, Reinigung.

**Tests und Abnahme:** Pool ohne Aufsicht/bei schlechter Qualität geschlossen; Reinigung/Wartung stellt Betrieb wieder her; Wasser/Energie/Kasse korrekt; mehrere Pools unabhängig.

### P08-04 – Unterkünfte und Vermietung
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P08-03

**Umsetzung:** Mobilheim, Ferienhaus, Glamping, Schlaffass, Bungalow, Schlüssel, Ausstattung, Reinigung, Buchung.

**Tests und Abnahme:** Buchung schützt Zeit/Einheit; ungeputzte Unterkunft nicht bezugsbereit; Kaution/Checkout/Reinigung einmalig.

### P08-05 – Sanitär-Sonderangebote
**Status:** TODO · **Größe:** M · **Abhängigkeiten:** P08-04

**Umsetzung:** Familienbad, Hundedusche, barrierefrei, Wäsche/Trockner, Entsorgungsstation.

**Tests und Abnahme:** Kapazität, Zugang, Wasser/Strom und Preis stimmen; Besucher mit Zugangsbedarf findet geeignete Einheit; Task-Reinigung.

### P08-06 – Sport, Freizeit und Verleih
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P08-05

**Umsetzung:** Spielplatz, Minigolf, Fußball, Tennis, Beachvolleyball, Hundewiese, Fahrräder/Boote, Equipment/Kaution.

**Tests und Abnahme:** Kapazität und Reservierung je Session; Mietobjekt nicht doppelt verliehen; Rückgabe/Schaden/Kaution korrekt; Wetter sperrt Outdoor.

### P08-07 – Wellness und Veranstaltungen
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P08-06

**Umsetzung:** Sauna/Spa/Massage, Animation, Bühne, Festzelt, Veranstaltungsraum, Kino, Eventkalender, Nachfrage/Lärm.

**Tests und Abnahme:** Session braucht Personal/Ressourcen, Eintritt bucht einmal; Nachtlärm-Beschwerde; Event bei Unwetter storniert/erstattet korrekt.

### P08-08 – Facility-UI und Betriebsintegration
**Status:** TODO · **Größe:** M · **Abhängigkeiten:** P08-07

**Umsetzung:** Gebäudeübersicht, Öffnungszeiten, Kapazitäten, Rezepte, Personal, Ware, Preise, Auslastung und Ergebnis.

**Tests und Abnahme:** Zwei Restaurants/Pools und Unterkünfte betreiben; Schließung leitet Gäste um; Versorgung, Personal, Einnahmen und Kosten verlinkt; kein manuelles Pflichtmikromanagement.

## P09 – Gate G09

### P09-01 – Zugangskontrolle und Sicherheitsdienst
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P08-08

**Umsetzung:** Schranke, Kennzeichen, RFID, Zonen, Rundgänge, Nachtregeln, Gäste anspechen/registrieren/verweisen, Vorfall/Audit.

**Tests und Abnahme:** Nicht registrierter Besucher erkannt, erlaubter nicht bestraft; NPC übernimmt Rundgang; Verwarnung/Abhilfe ohne doppelte Gebühr oder Gewalt.

### P09-02 – Dauercamping und Vertragsverwaltung
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P09-01

**Umsetzung:** Jahres-/Saisonvertrag, Kündigung, Stellplatz-/Besucherrecht, Nebenkosten, Verlängerung.

**Tests und Abnahme:** Vertragsende und Kündigungsfrist; keine kurzfristige Doppelvermietung; wiederkehrende Gebühren einmal; korrekte Endabrechnung.

### P09-03 – Genehmigungen und Inspektionen
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P09-02

**Umsetzung:** Bau, Brand, Hygiene, Arbeit, Wasser, Lärm, Umwelt, Barriere, Frist/Verwarnung/Bußgeld/Schließung.

**Tests und Abnahme:** Fixture erfüllt/violiert je Regelgruppe; fristgerechte Abhilfe verhindert Sanktion; Sperre wirkt auf Betrieb, Reinspektion öffnet.

### P09-04 – Versicherung
**Status:** TODO · **Größe:** M · **Abhängigkeiten:** P09-03

**Umsetzung:** Policen, Prämie, Deckung, Ausschluss, Selbstbehalt, Antrag/Regulierung.

**Tests und Abnahme:** Gedeckter Schaden zahlt abzüglich Selbstbehalt; ausgeschlossener abgelehnt; kein doppelter Antrag; Ledger nachvollziehbar.

### P09-05 – Marketing, Konkurrenz und Sterne
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P09-04

**Umsetzung:** Portale/Website/Messe, Budget, Touristikpartner, dynamische Wettbewerber, Qualitätsklassifikation.

**Tests und Abnahme:** Kampagnenkosten einmal; kontrollierter Nachfrageeffekt über Seeds; Sterne nur bei Kriterien; Konkurrenzpreise wirken auf Auswahl.

### P09-06 – Gebrauchtmarkt, Konzession und Nebengeschäfte
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P09-05

**Umsetzung:** Kauf/Verkauf Geräte, Pacht Restaurant/Shop, Winterlager, Wohnwagenvermietung, Selbst-Check-in/Automatikschranke.

**Tests und Abnahme:** Kauf/Verkauf kein Arbitrage-Loophole; Konzession nur Pacht/Anteil statt Doppelumsatz; Reservierung Winterlager/Vermietung; Auto-Check-in validiert.

### P09-07 – Ökologie, Natur und dynamische Vorfälle
**Status:** TODO · **Größe:** M · **Abhängigkeiten:** P09-06

**Umsetzung:** Tiere/Schädlinge, Mülltrennung, Energie-/Umweltbewertung, Nachbarn, Sonderwünsche, Preisschock, lokale Events.

**Tests und Abnahme:** Umweltkennzahl reagiert auf gemessenen Verbrauch; Seed-Vorfälle nachvollziehbar; Aufgaben/Abhilfe; kein Effekt auf echte Daten.

### P09-08 – Betriebsverwaltung komplett
**Status:** TODO · **Größe:** M · **Abhängigkeiten:** P09-07

**Umsetzung:** Verträge/Sicherheit/Behörden/Versicherung/Marketing/Reviews/Ökologie UI, Filter und Meldungen.

**Tests und Abnahme:** Alle Module öffnen und vollziehen gültige/ungültige Aktionen; Vorfälle, Fristen, Verträge verlinkt; Lärm- und Hygiene-Problem E2E.

## P10 – Gate G10

### P10-01 – Skalierung des Simulationskerns
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P09-08

**Umsetzung:** Indizes, Event-Scheduling, Profiling, Speicher/GC, Stressgenerator mit realen Systemen.

**Tests und Abnahme:** 1.000/3.000/150 Fixture, Tickbudget TESTING, identischer Hash bei Replay; keine Vollscan-Hotpaths ohne Begründung.

### P10-02 – Near/Far und Navigation-LOD
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P10-01

**Umsetzung:** Pooling, Hysterese, Chunk, logische Pfade, sichtbare NPCs/Verkehr, Replan.

**Tests und Abnahme:** Agent 100x Tierwechsel ohne Identitäts-/Claim-/Geldverlust; keine doppelte Darstellung; Resort-Benchmark.

### P10-03 – Fotorealistische Kernassets
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P10-02

**Umsetzung:** Alle P0/P1-Assets, PBR, reale Maße, Interieurs, Pflege-/Schmutzvarianten, Lizenzregister.

**Tests und Abnahme:** Keine Graybox in Kernpalette; LOD/Collider/Interaction validiert; Tag/Nacht/Innenraum menschlich geprüft; Herkunft vollständig.

### P10-04 – Fotorealistische Resortpalette
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P10-03

**Umsetzung:** P2 Freizeit/Wellness/Wasserpark, Glamping, zusätzliche Fahrzeuge und Dekor, Wasser, Vegetation.

**Tests und Abnahme:** Jede Kategorie aus GAME_DESIGN visuell und funktional; Pool/Rutsche/Restaurant ohne Platzhalter; Lizenz/LOD/Performance-Nachweis.

### P10-05 – Menschen, Animation und Audio
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P10-04

**Umsetzung:** Gast-/Mitarbeitervarianten, Arbeitsanimationen, Fahrzeuge, Umgebung, Geräte, Wetter, Mixer/Untertitel.

**Tests und Abnahme:** Keine T-Poses/fehlende Animation bei Kernaufgaben; Audio-Settings wirksam; lizenzierte Sounds; visuelle Sichtprüfung.

### P10-06 – Resort-Performance-Gate
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P10-05

**Umsetzung:** Referenzroute, GPU/CPU/RAM/VRAM, Wetter, Nähe/Ferne, Asset-Streaming, Grafikpresets.

**Tests und Abnahme:** TESTING-Ziele oder ausdrücklich bestätigter ADR; 3 Wiederholungen, echte Contentdichte; keine verlorenen Ticks; G10 Betreiberabnahme.

## P11 – Gate G11

### P11-01 – Spielmodi und Szenarien
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P10-06

**Umsetzung:** Karriere, Sandbox, Hardcore/entspannt, Sanierung/Insolvenz/Sterne, Tutorials, Regelprofil-Speicherung.

**Tests und Abnahme:** Jeder Modus spielbar, Sandboxoptionen explizit, kein Gratisgeld außerhalb Modus; Szenarioziele und Neustart; kein Spielerbedürfnis.

### P11-02 – Karten und Regionen
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P11-01

**Umsetzung:** Erste Karte final, Varianten Land/See/Wald/Gebirge/Küste/Stadt/Fluss über Daten/Content; regionale Wetter/Nachfrage/Risiken.

**Tests und Abnahme:** Jede Region ladbar mit Land/Wege/Versorgung; unterschiedliche Profile messbar; keine echten Adressen; Save kennt Karte.

### P11-03 – DE/EN und Accessibility
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P11-02

**Umsetzung:** Alle Fenster, Tooltip/Fehler, skalierbare Schrift, Kontrast, Tastatur/Rebind, Untertitel, FOV, Ultrawide.

**Tests und Abnahme:** Keine fehlenden Locale-Keys; 1080p/3440x1440/150% ohne abgeschnittene Pflichtaktionen; Tastaturfokus; Controller optional nicht Pflicht.

### P11-04 – Balancing und Langzeitsimulation
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P11-03

**Umsetzung:** 30 Seeds × 3 Jahre, Naturplatz/Resort, Preis-/Qualitätssensitivität, Insolvenz, Exploit-Prüfung.

**Tests und Abnahme:** ECONOMY-Gates mit CSV/Seeds; keine unendliche Arbitrage; nachvollziehbare Tuning-Änderungen und Regressionen.

### P11-05 – Onboarding und Beta
**Status:** TODO · **Größe:** M · **Abhängigkeiten:** P11-04

**Umsetzung:** Spielerleitfaden, Hilfefenster, Tutorial, Warnungspriorität, Kampagne/Feedback, Beta-Build.

**Tests und Abnahme:** Betreiber spielt kleine Karriere und Resortfixture; Tasks verständlich, keine blockierende UI; dokumentierte Beta-Fehlertriage G11.

## P12 – Gate G12

### P12-01 – Modding-SDK für Daten
**Status:** TODO · **Größe:** M · **Abhängigkeiten:** P11-05

**Umsetzung:** Schemas, Beispielmod (Preis/Gegenstand), Validierungstool, Anleitung, Versionen, Konflikte, Load-Reihenfolge.

**Tests und Abnahme:** Installieren/Deaktivieren Beispiel, deterministischer Katalog, fehlende Definition verhindert Load ohne Überschreiben; kein DLL-Pfad.

### P12-02 – Save-Migration und Mod-Sicherheit
**Status:** TODO · **Größe:** M · **Abhängigkeiten:** P12-01

**Umsetzung:** Alte Fixtures, Content-ID-Mapping, Fuzzing, Path-/Size-Limits, Backup/Restore.

**Tests und Abnahme:** Alte Saves aktualisieren mit Geld/Task/Booking-Erhalt; bösartige Pfade/JSON abgelehnt; korrupte Datei fallback; Security-Tests grün.

### P12-03 – Koop- und Ketten-Architektur
**Status:** TODO · **Größe:** S · **Abhängigkeiten:** P12-02

**Umsetzung:** ADR für Host-Autorität, actor IDs, command DTOs/snapshots, Multi-Site-Grenze; kein produktiver Netzwerkcode.

**Tests und Abnahme:** Architekturreview, zwei lokale Actor-Commands validiert, keine Unity-Physics-Lockstep-Annahme; Folgebacklog separat.

## P13 – Gate G13

### P13-01 – Vollständige Produktabnahme
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P12-03

**Umsetzung:** A01–A25 integrieren, E2E neue Karriere, Save/Load, Betrieb und Resort, Fehlertriage.

**Tests und Abnahme:** Matrix vollständig mit Build SHA/CI/Belegen; keine P0/P1; visuelle Checks aus G10 wiederholen; keine stillen Ausnahmen.

### P13-02 – Release-Build und Plattformtest
**Status:** TODO · **Größe:** L · **Abhängigkeiten:** P13-01

**Umsetzung:** Native Windows/Linux, fresh install offline, Settings, Crash/Log/Savepfade, Upgrade, Buildmanifest.

**Tests und Abnahme:** Beide Builds starten und spielen ohne Netzwerk, Save-Upgrade, kein Dev-/Secret-/unlizenzierter Content; SHA256 und Installguide.

### P13-03 – Lizenz, Sicherheit und Betreiberfreigabe
**Status:** TODO · **Größe:** M · **Abhängigkeiten:** P13-02

**Umsetzung:** ThirdPartyNotices, SBOM, Engine-/Titel-/Assetrechte, Security-Review, Release Notes, bekannte Fehler, finale Entscheidung.

**Tests und Abnahme:** Keine ungeklärten Rechte, kein P0/P1; Betreiber bestätigt G13 ausdrücklich; keine Veröffentlichung oder Kosten ohne Freigabe.
