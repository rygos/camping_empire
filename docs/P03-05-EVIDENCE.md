# P03-05 – Wege, Navigation und Zugriff

Issue [#70](https://github.com/rygos/camping_empire/issues/70). Start auf
dem geprüften P03-04-Stand `9a59b0e`. [Wegvertrag](adr/ADR-029-path-network.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter PathNetworkTests \
  --output /tmp/editmode-p03-05-filter.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p03-05-filter.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p03-05.xml --timeout 900 -- -nographics -logFile /tmp/editmode-p03-05.log
unity test . --editor-version 6000.7.0f1 --mode PlayMode \
  --output /tmp/playmode-p03-05.xml --timeout 600 -- -nographics -logFile /tmp/playmode-p03-05.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p03-05-paths
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p03-05-paths
```

## Abnahme

Ein neuer Fußweg verbindet seine Proben. Der zweite Punkt liegt 100 cm weiter
und ist nicht das Ziel. Der Abriss eines nicht kritischen Weges macht die
Route unerreichbar und versetzt niemanden. Der letzte Rettungsweg bleibt
stehen, die Bank unverändert. Eine Kreuzung ohne gemeinsamen Probenpunkt
verbindet nicht. Ein Angebot bucht nicht. Fehlendes Guthaben, Wasser und die
Kartengrenze buchen nicht. Das Welt-Save-Schema bleibt 2. Der Spieler hat
keinen Hunger, keinen Durst und keinen Schlaf. Das Band backt kein NavMesh.

## Prüfergebnisse

Implementierung `c950430d7565af892f00e210b5ca90d6eefd6074`,
[PR #71](https://github.com/rygos/camping_empire/pull/71). Unity 6000.7.0f1
bestand im frischen Checkout EditMode 275/275 und PlayMode 1/1 jeweils mit
Exit 0. Die Status-IDs sind 61578158569 und 61578269307. XML-SHA-256
`86c409c60228a506b21ebf5b0bc38ae888ca6f4f39e72dc374ac467b766c0ef8` und
`df4bd7dda8fce88537083e8182f1ed32323f1c538cd898a233f187a3471161c6`.
[Push-CI 49409565899](https://github.com/rygos/camping_empire/actions/runs/49409565899)
und [PR-CI 49409600716](https://github.com/rygos/camping_empire/actions/runs/49409600716)
bestanden. Der Repository-Validator meldete 0 Fehler und Python bestand 52/52
in 0.183s und 0.105s.

Im Arbeitsbaum bestand `PathNetworkTests` 9/9 mit Exit 0, danach die
Gesamtsuite EditMode 275/275 und PlayMode 1/1 jeweils mit Exit 0. Python
bestand 52/52 in 0.101s. Private Berichte:
`TestResults/local-ci/c950430d7565af892f00e210b5ca90d6eefd6074/`.
