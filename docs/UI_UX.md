# UI/UX Spezifikation

## Prinzipien
Management als Fenster über derselben Welt, kein zweites Spiel. Haupt-HUD: Datum/Uhrzeit, Speed, Bank, Auslastung, offene kritische Meldungen, Interaktionsprompt. Menüs per Maus/Tastatur, frei belegbare Hotkeys, Fokus/Reihenfolge, Escape priorisiert Dialog > Fenster > Pause. 3D-Input gesperrt, wenn Fenster Eingaben konsumiert; Zeitstatus immer sichtbar. Fenster verschiebbar, skalierbar, minimierbar, dockbar (Layout reset), Tabellen sortier-/filterbar und paginiert/virtualisiert. Detailansichten verlinken betroffene Entitäten und optional Kamera/Markierung. Tooltip mit Datenquelle/Einheit, keine alleinige Farbcodierung. Deutsch/Englisch, € und Datum nach Locale, keine hardcodierten Texte. 1080p, 1440p, 3440×1440, 100–150 % UI-Skalierung; kleine Auflösung scrollt statt abschneiden. Schrift, Kontrast, Textgröße, Untertitel, reduzierte Kameraeffekte, FOV, Mouse sensitivity, invert, Rebind. Keine personenbezogenen Spielerbedürfnisanzeigen.

| Fenster | Wesentliche Inhalte und Aktionen |
|---|---|
| Dashboard | KPIs, Trend, heute An-/Abreisen, offene Aufgaben, Warnungen mit Drill-down |
| Finanzen | Bank/Kasse, GuV, Bilanz, Cashflow, Forderungen, Rechnungen, Kostenstellen, Steuer/Abgaben, Kredite, Prognose, Rettungsoptionen; Zeitraum/CSV-Export |
| Reservierungen | Kalender/Gantt nach Einheit, Filter, Quote, Gruppen, Hold, Buchung, Umbuchung, Storno, Warteliste, Anzahlung |
| Rezeption/Gäste | Anreise, Zugang, Zahlungen, Zähler, Checkout, Beschwerde, Gastprofil ohne echte PII |
| Stellplätze/Unterkünfte | Fläche, Nummer, Kategorie, Größe, Zustand, Anschlüsse, Belegung, Preis, Kamera |
| Preisverwaltung | Tarifmatrix, Saison/Tag/Extras, Rabattregeln, Vorschau und Wirksamkeitsdatum, Quote geschützt |
| Personal | Bewerber, Vertrag, Rolle, Gehalt, Schichtkalender, Urlaub, Krankheit, Qualifikation, Entlassung/Beförderung |
| Aufgaben | Priorität, Blocker, Claim, Fortschritt, Filter/Zone, manuell übernehmen, delegieren, Regel erstellen |
| Bau/Land | Freie Kamera, Raster/Snap, Rotation, Footprints, Polygon-/Wegeeditor, Leitungen, Angebote, Kosten, Grundstück, Baufortschritt |
| Gebäude | Öffnungszeiten, Kapazität, Zustand, Personal, Anschlüsse, Kosten, temporäre Schließung, Pacht |
| Warenwirtschaft | Lager, Charge, MHD, Reservierungen, Rezept, Bestandsschwelle, Einkaufs-/Verkaufspreis |
| Lieferanten | Angebot, Vertrag, Bestellung, ETA, Teillieferung, Rechnung, Nachbestellregel |
| Versorgung | Strom/Wasser/Abwasser-/WLAN-Overlay, Kapazität, Last, Zähler, Kosten, Störung, Priorität |
| Wartung/Fuhrpark | Geräte, Zustand, Stunden, Kraftstoff, Material, Wartungsplan, Werkstatt, Gebrauchtmarkt |
| Sicherheit | Zonen, Berechtigungen, Schranke, Rundgang, Vorfall, Verwarnung/Abhilfe, Nachtruhe |
| Marketing/Bewertungen | Kampagne, Budget, Konkurrenzpreise/Segmente, Sterne, Reviewfilter, Rückmeldung, Partner |
| Behörden/Versicherung | Genehmigung, Inspektion, Auflage, Frist, Bußgeld, Police, Schadenstatus |
| Verträge | Dauercamping, Land, Konzession, Lieferant, Kredit, Laufzeit, Kündigungsfrist |
| Freizeit/Event | Session, Kapazität, Buchungen, Ressourcen, Preise, Ausfall/Wetter, Vermietung |
| Statistiken | Umsatz/Kosten/Auslastung/Service je Zeit/Kostenstelle/Segment, Vergleich, CSV |
| Einstellungen/Save | Slots/Autosave, Sprache, Grafik, Audio, Input, Mods, Regeln soweit Modus erlaubt |

## Interaktionen
Ego: Raycast + Reichweite + Zielzustand, Action-Verb und Grund bei Sperre. Interaktionsrad für Gerät/Objekt, halten oder toggeln konfigurierbar, Taskfortschritt und Werkzeugzustand. Fahrzeuge ein-/aussteigen, Kollision, Rückgabe, sichere Rücksetzung bei Feststecken (kein finanzieller Vorteil). Bau: Ghost grün/rot mit Textgrund, Preis und Anschlussbedarf vor Bestätigung; gültige Planung nicht mit Abbuchung verwechseln. Fensterwechsel erhält Auswahl und Filter. Destruktive Aktionen (Abriss, Kredit, Kündigung, Save überschreiben) bestätigen inklusive Folgeeffekt. Fehlerzustände: keine Daten, Filter ohne Treffer, Wartestatus, abgelehnte Transaktion, Save-Fehler, fehlende Mods; niemals stille Fehlschläge. Tutorial kontextsensitiv, jederzeit überspringbar. Kein zwingendes Pop-up für Routine; Warnungen nach Schwere bündeln.

## UI-Abnahme
Automatisiert: Fenster öffnen/schließen/fokus, Tastaturnavigation, Sortierung, Preisänderung und Quote, Reservierungskonflikt, Taskübergabe, mehrsprachige Strings, keine Input-Durchleitung. Visuell: Referenzscreenshots je Fenster bei 1080p und Ultrawide, lange DE-Texte, leere/große Tabellen, hohe Skalierung. Menschliche Prüfung für Lesbarkeit, Bedienwege und fotorealistische Welt. Keine statische Mockup-UI als DONE.
