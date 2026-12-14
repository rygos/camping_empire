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

## Bisherige lokale Ergebnisse

Im Arbeitsbaum bestand `ReceptionDeskTests` 2/2 mit Exit 0, danach die
Gesamtsuite EditMode 289/289 mit Exit 0 und PlayMode 1/1 mit Exit 0. Python
bestand 52/52 in 0.100s. Berichte: `/tmp/editmode-p04-03-filter.xml`,
`/tmp/editmode-p04-03.xml`, `/tmp/playmode-p04-03.xml`. Die frische
Checkout-Prüfung ist NOT RUN.
