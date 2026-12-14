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

## Prüfergebnisse

Implementierung `876ffc8c0c7c97eae34f5d7d64fbc04f6c205623`,
[PR #51](https://github.com/rygos/camping_empire/pull/51). Unity 6000.7.0f1
bestand im frischen Checkout EditMode 205/205 und PlayMode 1/1 jeweils mit
Exit 0. Die Status-IDs sind 61476292527 und 61476346290. XML-SHA-256
`6f9578dfaaa8e6262a418e28242db9875aab0a43d992b3acbaf971fa1a7b401a` und
`6de4376fd1da607c8ca30b39cdaf30d9836862d36e6297cd4c1fe6263ec43dbd`.
[Push-CI 49188488262](https://github.com/rygos/camping_empire/actions/runs/49188488262)
und [PR-CI 49188512516](https://github.com/rygos/camping_empire/actions/runs/49188512516)
bestanden. Der Repository-Validator meldete 0 Fehler und Python bestand 52/52.

Im Arbeitsbaum fiel der erste Lauf an, weil `{` als unvollständiges Objekt
abgelehnt wird. Die Prüfung erwartet seitdem diese Meldung. Danach bestand
EditMode 205/205 mit Exit 0. Private Berichte:
`TestResults/local-ci/876ffc8c0c7c97eae34f5d7d64fbc04f6c205623/`.
Native Builds, Quotes, Reservierung und die Karte bleiben NOT RUN.
