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

## Prüfergebnisse

Implementierung `5d3853985e854140a2757a0feeed6f1a97d2b409`,
[PR #61](https://github.com/rygos/camping_empire/pull/61). Unity 6000.7.0f1
bestand im frischen Checkout EditMode 239/239 und PlayMode 1/1 jeweils mit
Exit 0. Die Status-IDs sind 61516670475 und 61516768275. XML-SHA-256
`97457869115e814a0e13f68d5e683ad5250176bc22d652bfa9455c6944d99e9e` und
`41e7f0cccbe72a6f5a9db978d91f509839cd8855f5ccf24b1f962a4bde8b99f7`.
[Push-CI 49287398850](https://github.com/rygos/camping_empire/actions/runs/49287398850)
und [PR-CI 49287440244](https://github.com/rygos/camping_empire/actions/runs/49287440244)
bestanden. Der Repository-Validator meldete 0 Fehler und Python bestand 52/52
in 0.112s und 0.106s.

Im Arbeitsbaum bestand `CareerRunTests` 4/4 mit Exit 0, danach die Gesamtsuite
239/239 mit Exit 0. Python bestand 52/52 in 0.098s. Private Berichte:
`TestResults/local-ci/5d3853985e854140a2757a0feeed6f1a97d2b409/`.
