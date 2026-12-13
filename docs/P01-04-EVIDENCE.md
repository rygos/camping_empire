# P01-04 – Headless Szenario-Harness

Issue [#44](https://github.com/rygos/camping_empire/issues/44). Start auf
dem geprüften P01-03-Stand `6304ba1`. [Fixture- und Hash-Vertrag](adr/ADR-016-headless-fixtures.md)

## CLI und Prüfbefehle

Im Projektverzeichnis starten. `UNITY_EDITOR` enthält den Pfad zur
ausführbaren Datei des gepinnten Unity-Editors.

```sh
mkdir -p TestResults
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

## Prüfergebnisse

Implementierung `7739b4da8361fd06ee6d1e568becbafd811f9f57`,
[PR #45](https://github.com/rygos/camping_empire/pull/45). Unity 6000.7.0f1
bestand EditMode 175/175 und PlayMode 1/1 jeweils mit Exit 0. Die lokalen
Status-IDs sind 61472415793 und 61472453642.
[PR-CI 49178080850](https://github.com/rygos/camping_empire/actions/runs/49178080850)
und [Push-CI 49178028013](https://github.com/rygos/camping_empire/actions/runs/49178028013)
bestanden ebenso. Der Repository-Validator meldete 0 Fehler und Python
bestand 52/52. In einem privaten .NET-Nachweis unter `Temp/p01-04-probe`
schlug der Referenz-Hash-Test beim gezielten Maskieren der Transfermengen
im Journal wie erwartet fehl. Die Störung betraf nur eine temporäre Kopie.

Sieben CLI-Aufrufe auf der Implementierungs-SHA im separaten Checkout
`Temp/p01-04-cli-7739b4d` mit `bash Temp/p01-04-cli-proof.sh "$PWD/Temp/p01-04-cli-7739b4d"`.
Alle Erfolgsläufe meldeten `graphics=Null`, das Fixture v1 und Seed 417.
Die CSV-Zeilen wurden unabhängig auf Seed, Version, Entitätszahl, Minuten,
Commands, Revision und Referenz-Hash geprüft.

| Lauf | Spielminuten | Commands | Exit | Zustands-SHA-256 |
|---|---:|---:|---:|---|
| 8 Stellplätze | 16 | 16 | 0 | `5a9c9a415f03df12a84f497361481642ae9bcf0177f61005d73fe746b6b878a0` |
| 150 Stellplätze | 16 | 16 | 0 | `ba16e9a104e2911ba0a607e14b8adb96e50dd29a21e77674e2f63f2a045da61e` |
| 1.000 Stellplätze, zwei Prozesse | 16 | 16 je Lauf | 0 je Lauf | `e489b1cb20af1ae9de3688022bc3f6f90929aaa0a7cedec0b4e54b21636af231` |
| 1.000 Stellplätze, 30 Spieltage | 43.200 | 43.200 | 0 | `dc70ec899e98cf6cc71f93bf3fe257cb1e937fe58852ee545ca2be5ac069f4c2` |

Die beiden 16-Minuten-Läufe mit 1.000 Stellplätzen lieferten bytegleiche
Berichte und Spuren. Die SHA-256 der `summary.csv` ist
`21fc5b7876ecbef000fdcd24a9fcbe6141e8fe1e227b6d43dca01f57a5d36e5d`, die der
`trace.csv` ist `343aa551937bbfb7f7f000291b6ac70048960a0bfe0a22b9b27fe666c1a548a8`.
Beim vorhandenen Ausgabeziel und beim 1-ms-Zeitbudget beendete Unity
den Lauf mit Exit 1. Die vorhandenen CSVs blieben bytegleich, der
abgebrochene Lauf veröffentlichte keinen Bericht. Der 30-Tage-Lauf
benötigte 148,473 ms ab Batch-Einstieg auf der lokalen Referenzmaschine.
Dieser Wert misst die synthetische Fixture ohne vollständige Spiellast.

Private CLI-Logs und Berichte bleiben im separaten Checkout unter
`TestResults/cli-logs` und `TestResults/HeadlessScenarios`. Die Unity-
Testberichte liegen unter `TestResults/local-ci/<SHA>/` im Hauptcheckout.
Folgestände werden mit ihrer eigenen SHA geprüft. [Aktuelle PR-Prüfungen](https://github.com/rygos/camping_empire/pull/45/checks)

Der Nachweiscommit `237d316265a413f6f3da5ac386cdf2d6b13fc3e6` bestand
PlayMode 1/1 mit Exit 0, Status 61472644995. Der erste EditMode-Prozess
schrieb 175/175 bestandene XML-Fälle und endete danach mit SIGSEGV, CLI-Exit
6, Status 61472609571. Die Wiederholung bestand EditMode 175/175 mit Exit 0.
XML-SHA-256 `2e43fc633bd7bb4b17f71a212874cd1627248f4ba1d756ed27201afe2dbecdf8`,
Status 61473117142. Privater Bericht:
`TestResults/local-ci/237d316265a413f6f3da5ac386cdf2d6b13fc3e6/20261213T233902017297Z`.
