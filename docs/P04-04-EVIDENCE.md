# P04-04 – Anreise und Fahrzeuge

Issue [#80](https://github.com/rygos/camping_empire/issues/80). Start auf
dem geprüften P04-03-Stand `b4c2bd3`. [Anreise](adr/ADR-034-arrival-yard.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter ArrivalYardTests \
  --output /tmp/editmode-p04-04-filter.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p04-04-filter.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p04-04.xml --timeout 900 -- -nographics -logFile /tmp/editmode-p04-04.log
unity test . --editor-version 6000.7.0f1 --mode PlayMode \
  --output /tmp/playmode-p04-04.xml --timeout 600 -- -nographics -logFile /tmp/playmode-p04-04.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p04-04-arrivals
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p04-04-arrivals
```

## Abnahme

Zwei Wohnwagen teilen sich die Zufahrt. Der zweite wartet am Tor, solange
sein Intervall den ersten schneiden würde. Die Ausreise räumt die Spur. Ein
Wohnwagen auf einem Zeltplatz und ein Wohnmobil auf der 250-cm-Spur bleiben
draußen. Wer bis zur Abreise nicht vorfährt, ist No-show. Eine spätere Minute
vor der Abreise bleibt eine Anreise. Der Haushaltsbeutel bleibt bei null. Das
Welt-Save-Schema bleibt 2. Der Spieler hat keinen Hunger, keinen Durst und
keinen Schlaf.

## Bisherige lokale Ergebnisse

Im Arbeitsbaum bestand `ArrivalYardTests` 3/3 mit Exit 0, danach die
Gesamtsuite EditMode 292/292 mit Exit 0 und PlayMode 1/1 mit Exit 0. Python
bestand 52/52 in 0.102s. Berichte: `/tmp/editmode-p04-04-filter.xml`,
`/tmp/editmode-p04-04.xml`, `/tmp/playmode-p04-04.xml`. Die frische
Checkout-Prüfung ist NOT RUN.
