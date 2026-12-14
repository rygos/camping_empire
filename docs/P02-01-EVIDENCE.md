# P02-01 – Karriere-Szenario und Grundstücksdaten

Issue [#50](https://github.com/rygos/camping_empire/issues/50). Start auf
dem geprüften P01-06-Stand `9c873ef`. [Szenariovertrag](adr/ADR-019-career-scenario.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter CareerScenarioTests \
  --output /tmp/career-scenario-results.xml --timeout 600 -- -nographics -logFile /tmp/career-scenario-editor.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p02-01.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p02-01.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p02-01-career-scenario
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p02-01-career-scenario
```

## Abnahme

EditMode prüft die Referenzkarriere: 8 Parzellen, 2.500.000 Cent, 60.000 Cent
Monatspacht, 10.000 m², Gemeinde `meadow-county`, Start am 1. April Jahr 1,
Standardtarife und Saison-Basispunkte. Derselbe Seed erzeugt denselben Hash
`d01a22eef74c3d0e720fa028867b88405dfd12f5a0f7618e753707bbaa39483c`, ein anderer
Seed nur einen anderen Hash. Kontostand und Anlagen kommen aus den
Opening-Entries; eine Buchung über 100 Cent bleibt 100 Cent. Ungültige
Dokumente, Profile, Beträge, Grenzen und fehlende Katalogdefinitionen werden
abgelehnt. Save-Schema, Referenzkatalog und Buchhaltung bleiben unverändert.
Native Builds, Quotes, Reservierung und die Karte sind für dieses Paket NOT RUN.

## Bisherige lokale Ergebnisse

Im Arbeitsbaum bestand `CareerScenarioTests` 7/7 und die Gesamtsuite EditMode
205/205, beide mit Exit 0. Der erste Lauf lehnte `{` als unvollständiges
Objekt ab; die Prüfung erwartet seitdem diese Meldung. Danach bestand die
Gesamtsuite 205/205 mit Exit 0. Python bestand 52/52. Die frische
Checkout-Prüfung folgt auf dem Commit.
