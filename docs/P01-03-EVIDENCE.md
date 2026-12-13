# P01-03 – Entity Registry und Content

Issue [#42](https://github.com/rygos/camping_empire/issues/42). Entwicklung auf
dem geprüften P01-02-Stand `9aaf8bd`. [Katalog- und ID-Vertrag](adr/ADR-015-content-catalog.md)

## Akzeptanz und betroffene Dateien

- `EntityRegistry.cs` verwendet die bereits vorhandene `EntityIdSequence`.
  Die Tests prüfen Wiederaufbau mit Einfügelücken, stabile numerische
  Reihenfolge, Ablehnung doppelter und außerhalb des gespeicherten Bereichs
  liegender IDs sowie fehlender Definitionen. Eine kurze Probe misst
  10.000 Registry-Lookups ohne zeitliche Bestehensgrenze.
- `ContentDefinition.cs` und `ContentCatalog.cs` prüfen IDs, Versionen,
  Referenzen und Duplikate. Die EditMode-Fixture prüft den unabhängig
  berechneten SHA-256-Hash des eingecheckten `ReferenceCatalog.json` und
  liest zusätzlich dieselben Daten in abweichender Reihenfolge ein.
- `ContentCatalogJson.cs` prüft die Eingabeform v1. Negative Tests decken
  fehlerhaftes JSON, falsche Typen und unbekannte oder wiederholte Felder ab.
  `ContentCatalogAsset.cs` übernimmt die Unity-Authoring-Felder in den
  gemeinsamen Katalog. Der EditMode-Test erstellt und speichert ein
  temporäres Unity-Asset, prüft den gleichen Hash und vergleicht gespeicherte
  Bytes, serialisierte Felder und den Dirty-Status vor und nach dem Import.

## Prüfablauf

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p01-03-entity-content
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p01-03-entity-content
```

Zwei getrennte EditMode-Editorprozesse prüfen den gleichen Referenzhash.
PlayMode deckt den bisherigen Offline-Menüfluss ab. Native Builds,
Plattform-Smokes und Sichtabnahme für P01-03 sind NOT RUN. Der Adapter nutzt
ein ScriptableObject für Daten ohne Änderung an Plattformcode, Szenen oder UI.

## Prüfergebnisse

Implementierung `53656d74245a5edc683324d5332f69d0f04e29ae`, Prüffix
`2638abf8897fe697cba2db22c75643dd884d6635`, [PR #43](https://github.com/rygos/camping_empire/pull/43).
Der erste Unity-EditMode-Lauf meldete 156/157 mit Exit 8 und Fehlerstatus
61471579556. Der JSON-Reader akzeptierte ein zweites Objekt nach dem
gültigen Katalog. Der Prüffix prüft zusätzlich den Abschluss des einzigen
Wurzelobjekts und deckt leere Eingabe sowie UTF-8-BOM und abschließenden
Leerraum ab. Das gespeicherte ScriptableObject blieb im Test unverändert.

Auf dem Prüffix bestanden Unity 6000.7.0f1 EditMode 159/159 und PlayMode
1/1 jeweils mit Exit 0 (Status 61471707227 und 61471744733).
[PR-CI 49176102127](https://github.com/rygos/camping_empire/actions/runs/49176102127)
und [Push-CI 49176097992](https://github.com/rygos/camping_empire/actions/runs/49176097992)
waren grün. Der Repository-Validator meldete 0 Fehler und Python bestand
52/52. Der Draft-2020-12-Validator der vorhandenen Python-Umgebung unter
`/opt/anaconda/bin/python` prüfte Schema und Referenzkatalog erfolgreich.

Zwei getrennte Unity-Prozesse auf Implementierung und Prüffix protokollierten
denselben Referenzhash `0d7ed93caa586211df0f0c3d9bdd13e3044b4612040d37de93bf8f576b8e7c95`.
Der Wert stimmt mit der unabhängigen Berechnung anhand des Binärformats aus
ADR-015 überein. 10.000 Registry-Lookups der EditMode-Probe dauerten auf dem
Prüffix 0,801 ms. Die Messung enthält keine volle Spiellast. In einem
privaten .NET-Nachweis unter `Temp/p01-03-probe` schlug der Duplicate-ID-Test
bei gezielt zugelassenen doppelten Einträgen wie erwartet fehl. Die
Störung betraf nur eine temporäre Kopie.

Private Unity-Berichte und Logs liegen unter `TestResults/local-ci/<SHA>/`.
Folgestände werden mit ihrer eigenen SHA geprüft. [Aktuelle PR-Prüfungen](https://github.com/rygos/camping_empire/pull/43/checks)
