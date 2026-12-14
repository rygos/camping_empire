# P04-03 – Rezeption und Reservierungs-UI

Issue [#78](https://github.com/rygos/camping_empire/issues/78). Start auf
dem geprüften P04-02-Stand `797921c`. [Rezeption](adr/ADR-033-reception-desk.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter ReceptionDeskTests \
  --output /tmp/editmode-p04-03-filter.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p04-03-filter.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p04-03.xml --timeout 900 -- -nographics -logFile /tmp/editmode-p04-03.log
unity test . --editor-version 6000.7.0f1 --mode PlayMode \
  --output /tmp/playmode-p04-03.xml --timeout 600 -- -nographics -logFile /tmp/playmode-p04-03.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p04-03-reception
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p04-03-reception
```

## Abnahme

Drei Nächte vom 1. bis 4. April nehmen die Anzahlung, lesen die Zähler und
stellen die Schlussrechnung. Eine zweite Buchung derselben Nächte wirft die
bestehende Überlappung und bucht nichts. Der Abreisetag ist frei und nimmt
die nächste Nacht. Die Abreise nimmt den Schlüssel und verschmutzt den
Sanitär. Der Haushaltsbeutel bleibt bei null. Das Welt-Save-Schema bleibt 2.
Der Spieler hat keinen Hunger, keinen Durst und keinen Schlaf.

## Prüfergebnisse

Implementierung `5a9f5c98e211a06053d34c2569d166fb07b2e81a`,
[PR #79](https://github.com/rygos/camping_empire/pull/79). Unity 6000.7.0f1
bestand im frischen Checkout EditMode 289/289 und PlayMode 1/1 jeweils mit
Exit 0. Die Status-IDs sind 61584266717 und 61584348119. XML-SHA-256
`2346aaa99007263e465c7e77f99fe72997a9cd7e9532e4df08cdbf69141b6dc6` und
`36b2ec8103bdfaae627dcb01e93266fe809c70d10ccbd6ca978224d84b68a59c`.
[Push-CI 49422498375](https://github.com/rygos/camping_empire/actions/runs/49422498375)
und [PR-CI 49422505834](https://github.com/rygos/camping_empire/actions/runs/49422505834)
bestanden. Der Repository-Validator meldete 0 Fehler und Python bestand 52/52
in 0.105s und 0.174s.

Im Arbeitsbaum bestand `ReceptionDeskTests` 2/2 mit Exit 0, danach die
Gesamtsuite EditMode 289/289 und PlayMode 1/1 jeweils mit Exit 0. Python
bestand 52/52 in 0.100s. Private Berichte:
`TestResults/local-ci/5a9f5c98e211a06053d34c2569d166fb07b2e81a/`.
