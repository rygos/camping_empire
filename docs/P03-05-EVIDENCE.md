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

## Bisherige lokale Ergebnisse

Im Arbeitsbaum bestand `PathNetworkTests` 9/9 mit Exit 0, danach die Gesamtsuite
EditMode 275/275 mit Exit 0 und PlayMode 1/1 mit Exit 0. Python bestand 52/52
in 0.101s. Berichte: `/tmp/editmode-p03-05-filter.xml`,
`/tmp/editmode-p03-05.xml`, `/tmp/playmode-p03-05.xml`. Die frische
Checkout-Prüfung ist NOT RUN.
