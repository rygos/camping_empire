# P02-06 – Betriebsaufwand und Headless-Karriere

Issue [#60](https://github.com/rygos/camping_empire/issues/60). Start auf
dem geprüften P02-05-Stand `53d7e50`. [Betriebsvertrag](adr/ADR-024-operating-career.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter CareerRunTests \
  --output /tmp/careerrun-results.xml --timeout 600 -- -nographics -logFile /tmp/careerrun-editor.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p02-06.xml --timeout 900 -- -nographics -logFile /tmp/editmode-p02-06.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p02-06-operations
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p02-06-operations
```

## Abnahme

EditMode prüft 30 Tage der Referenzkarriere mit Seed 417. Es gibt Buchungen,
Anreisen, Abreisen und belegte Platznächte. Die April-Übernachtung für zwei
Erwachsene, einen Hund und drei Nächte bleibt 9.360 Cent. Pacht, Energie,
Wasser und Wartung stehen im Journal. Jede Tagessumme entspricht den
Journalzeilen dieses Tages. Bank und offene Posten werden nicht negativ. Der
Prüfpunkt `CampingEmpire.CareerRun` spielt denselben Lauf erneut und weist
eine Abweichung ab. Das Welt-Save-Schema bleibt 2. Referenzkarriere und
Referenzkatalog bleiben unverändert. Der Headless-Harness aus P01-04 bleibt
unverändert.

## Bisherige lokale Ergebnisse

Im Arbeitsbaum bestand `CareerRunTests` 4/4 mit Exit 0, danach die Gesamtsuite
EditMode 239/239 mit Exit 0. Python bestand 52/52 in 0.098s. Berichte:
`/tmp/careerrun-results.xml`, `/tmp/editmode-p02-06.xml`. Die frische
Checkout-Prüfung ist NOT RUN.
