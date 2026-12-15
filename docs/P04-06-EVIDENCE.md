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

## Bisherige lokale Ergebnisse

Im Arbeitsbaum bestand `GuestOpinionTests` 2/2 mit Exit 0, danach die
Gesamtsuite EditMode 296/296 mit Exit 0 und PlayMode 1/1 mit Exit 0. Python
bestand 52/52 in 0.092s. Berichte: `/tmp/editmode-p04-06-filter.xml`,
`/tmp/editmode-p04-06.xml`, `/tmp/playmode-p04-06.xml`. Die frische
Checkout-Prüfung ist NOT RUN.
