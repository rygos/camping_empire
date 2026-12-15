# P04-06 – Zufriedenheit, Beschwerde, Review

Issue [#84](https://github.com/rygos/camping_empire/issues/84). Start auf
dem geprüften P04-05-Stand `17f7ab8`. [Zufriedenheit](adr/ADR-036-guest-opinion.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter GuestOpinionTests \
  --output /tmp/editmode-p04-06-filter.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p04-06-filter.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p04-06.xml --timeout 900 -- -nographics -logFile /tmp/editmode-p04-06.log
unity test . --editor-version 6000.7.0f1 --mode PlayMode \
  --output /tmp/playmode-p04-06.xml --timeout 600 -- -nographics -logFile /tmp/playmode-p04-06.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p04-06-opinion
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p04-06-opinion
```

## Abnahme

Zwei gleiche Erwartungen unterscheiden sich nur im Service. Die längere
Wartezeit, der schmutzige Ort, der Lärm und das fehlende WLAN senken den Wert
und die Wiederkehr. Ein Aufenthalt erhält genau eine Bewertung. Die Beschwerde
nennt denselben Gast und den erlebten Ort. Der Haushaltsbeutel bleibt bei
null. Das Welt-Save-Schema bleibt 2. Der Spieler hat keinen Hunger, keinen
Durst und keinen Schlaf.

## Prüfergebnisse

Implementierung `fe1ddb0a1d6c1c40e958a47ae4cdde45e2f0f724`,
[PR #85](https://github.com/rygos/camping_empire/pull/85). Unity 6000.7.0f1
bestand im frischen Checkout EditMode 296/296 und PlayMode 1/1 jeweils mit
Exit 0. Die Status-IDs sind 61587007584 und 61587094745. XML-SHA-256
`7ed59a8914e77bea1a06262b16127d18e98388a31b78d46978c0c7623d94d2a8` und
`6982a9c078eb55a78b180bb098a64dcb7971acb1c6794c066224ba7d6cc15ea8`.
[Push-CI 49428455036](https://github.com/rygos/camping_empire/actions/runs/49428455036)
und [PR-CI 49428462284](https://github.com/rygos/camping_empire/actions/runs/49428462284)
bestanden. Der Repository-Validator meldete 0 Fehler und Python bestand 52/52
in 0.103s und 0.157s.

Im Arbeitsbaum bestand `GuestOpinionTests` 2/2 mit Exit 0, danach die
Gesamtsuite EditMode 296/296 und PlayMode 1/1 jeweils mit Exit 0. Python
bestand 52/52 in 0.092s. Private Berichte:
`TestResults/local-ci/fe1ddb0a1d6c1c40e958a47ae4cdde45e2f0f724/`.
