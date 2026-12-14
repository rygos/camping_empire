# P03-02 – Terrain und Chunk-Welt

Issue [#64](https://github.com/rygos/camping_empire/issues/64). Start auf
dem geprüften P03-01-Stand `0be3605`. [Chunkvertrag](adr/ADR-026-chunk-world.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter ChunkWorldTests \
  --output /tmp/editmode-p03-02-filter.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p03-02-filter.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p03-02.xml --timeout 900 -- -nographics -logFile /tmp/editmode-p03-02.log
unity test . --editor-version 6000.7.0f1 --mode PlayMode \
  --output /tmp/playmode-p03-02.xml --timeout 600 -- -nographics -logFile /tmp/playmode-p03-02.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p03-02-terrain
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p03-02-terrain
```

## Abnahme

Der Start steht auf der Wiese und fünf Gehschritte nach Norden bleiben begehbar.
See und Stamm stoppen an der dokumentierten Fläche. Ein entladener Chunk behält
Kennung, Position und Zustand; erneutes Laden zeigt denselben Datensatz. Chunk-
Grenzen, Außenkoordinaten und die Sicht an der Chunk-Ecke bleiben konsistent.
Das Welt-Save-Schema bleibt 2. Der Spieler hat keinen Hunger, keinen Durst und
keinen Schlaf. Referenzkarriere und Referenzkatalog bleiben unverändert.

## Bisherige lokale Ergebnisse

Im Arbeitsbaum bestand `ChunkWorldTests` 5/5 mit Exit 0, danach die Gesamtsuite
EditMode 257/257 mit Exit 0 und PlayMode 1/1 mit Exit 0. Python bestand 52/52
in 0.100s. Berichte: `/tmp/editmode-p03-02-filter.xml`,
`/tmp/editmode-p03-02.xml`, `/tmp/playmode-p03-02.xml`. Die frische
Checkout-Prüfung ist NOT RUN.
