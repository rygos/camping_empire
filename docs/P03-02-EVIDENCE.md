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

## Prüfergebnisse

Implementierung `a3e39906f4ae638a62660da350a34eea25b6a06a`,
[PR #65](https://github.com/rygos/camping_empire/pull/65). Unity 6000.7.0f1
bestand im frischen Checkout EditMode 257/257 und PlayMode 1/1 jeweils mit
Exit 0. Die Status-IDs sind 61522334212 und 61522472891. XML-SHA-256
`65fff1f3f92370d4c0571edf970490f25b1d2c947157c6c107af6a8977a1bbe3` und
`1f2a15c5f60a1da5e98a692d928d9bb3dd905d38667e507485fff33294f48a3f`.
[Push-CI 49299623105](https://github.com/rygos/camping_empire/actions/runs/49299623105)
und [PR-CI 49299684628](https://github.com/rygos/camping_empire/actions/runs/49299684628)
bestanden. Der Repository-Validator meldete 0 Fehler und Python bestand 52/52
in 0.178s und 0.108s.

Im Arbeitsbaum bestand `ChunkWorldTests` 5/5 mit Exit 0, danach die
Gesamtsuite EditMode 257/257 und PlayMode 1/1 jeweils mit Exit 0. Python
bestand 52/52 in 0.100s. Private Berichte:
`TestResults/local-ci/a3e39906f4ae638a62660da350a34eea25b6a06a/`.
