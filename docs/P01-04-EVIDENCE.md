# P01-04 – Headless Szenario-Harness

Issue [#44](https://github.com/rygos/camping_empire/issues/44). Start auf
dem geprüften P01-03-Stand `6304ba1`. [Fixture- und Hash-Vertrag](adr/ADR-016-headless-fixtures.md)

## CLI und Prüfbefehle

Im Projektverzeichnis mit dem gepinnten Unity-Editor starten.

```sh
"$UNITY_EDITOR" -batchmode -nographics -quit -projectPath "$PWD" \
  -executeMethod CampingEmpire.Editor.HeadlessScenarioBatch.Run \
  -cePitches 8 -ceSeed 417 -ceMinutes 16 -ceBudgetMs 10000 \
  -ceReport example-8 -ceTrace -logFile "$PWD/TestResults/headless-8.log"
```

`-cePitches` nimmt 8, 150 oder 1000 an. `-ceSeed` und `-ceReport` sind
Pflicht. `-ceMinutes` erlaubt 1 bis 43200 und ist auf 120 voreingestellt.
`-ceBudgetMs` überschreibt das Standardbudget von 10000 ms. Der erfolgreiche
Lauf schreibt `TestResults/HeadlessScenarios/example-8/summary.csv` und mit
`-ceTrace` auch `trace.csv`. Für einen Replay einen anderen Reportnamen
angeben. Seed und Parameter können sonst gleich bleiben. Die CSVs lassen
sich dann byteweise vergleichen. Der Laufzeitwert steht im Log.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p01-04-headless-scenarios
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p01-04-headless-scenarios
```

Die EditMode-Tests greifen auf `HeadlessScenario` und den echten Core zu.
Sie prüfen alle Größen mit unabhängig berechneten Referenz-Hashes, einen
zweiten Seed, die Befehlsfolge, CLI-Grenzfälle und Abbruch ohne Teilbericht.
Die reale Batch-Abnahme führt alle Größen ohne Grafikgerät aus und
vergleicht zwei eigenständige Aufrufe. Die Prüfung deckt vorhandene
Ausgabeziele und ein absichtlich unterschrittenes Zeitbudget ab. Native
Builds und Sichtabnahme für P01-04 sind NOT RUN. Das Paket ist Editor- und
Core-Testwerkzeug ohne Änderungen an der Laufzeitszene.
