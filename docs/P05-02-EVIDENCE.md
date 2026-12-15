# P05-02 – Mähen und Heckenpflege

Issue [#88](https://github.com/rygos/camping_empire/issues/88). Start auf
dem geprüften P05-01-Stand `d4f8a99`. [Pflege](adr/ADR-038-ground-care.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter GroundCareTests \
  --output /tmp/editmode-p05-02-filter.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p05-02-filter.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p05-02-full.xml --timeout 900 -- -nographics -logFile /tmp/editmode-p05-02-full.log
unity test . --editor-version 6000.7.0f1 --mode PlayMode \
  --output /tmp/playmode-p05-02.xml --timeout 600 -- -nographics -logFile /tmp/playmode-p05-02.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p05-02-grounds
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p05-02-grounds
```

## Abnahme

Die gemähte Fläche ist sichtbar kürzer. Zeit und Verbrauch folgen der Fläche.
Nur die bearbeitete Fläche ändert die Höhe. Spieler und Mitarbeiter erzielen
dieselbe Endhöhe. Das Welt-Save-Schema bleibt 2. Der Spieler hat keinen
Hunger, keinen Durst und keinen Schlaf.

## Bisherige lokale Ergebnisse

Im Arbeitsbaum bestand `GroundCareTests` 2/2 mit Exit 0, danach die
Gesamtsuite EditMode 300/300 mit Exit 0 und PlayMode 1/1 mit Exit 0. Python
bestand 52/52 in 0.096s. Berichte: `/tmp/editmode-p05-02-filter.xml`,
`/tmp/editmode-p05-02-full.xml`, `/tmp/playmode-p05-02.xml`. Die frische
Checkout-Prüfung ist NOT RUN.
