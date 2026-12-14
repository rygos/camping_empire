# P03-03 – Freies Bauen und Parzelleneditor

Issue [#66](https://github.com/rygos/camping_empire/issues/66). Start auf
dem geprüften P03-02-Stand `79df644`. [Parzellenvertrag](adr/ADR-027-parcel-editor.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter SitePlanTests \
  --output /tmp/editmode-p03-03-filter.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p03-03-filter.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p03-03.xml --timeout 900 -- -nographics -logFile /tmp/editmode-p03-03.log
unity test . --editor-version 6000.7.0f1 --mode PlayMode \
  --output /tmp/playmode-p03-03.xml --timeout 600 -- -nographics -logFile /tmp/playmode-p03-03.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p03-03-parcels
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p03-03-parcels
```

## Abnahme

17° bleibt 17°. Das Raster setzt dieselbe Drehung auf 15° und den Drehpunkt auf
1 m. Eine überlappende Fläche, eine Fläche außerhalb des Pacht-Rechtecks und ein
Preis über dem Bankguthaben werfen, ohne die Bank zu verändern. Eine gültige
Platzierung bucht einmal manuell auf `build` und die Bank. Vorschau und Ghost
buchen nicht. Das Welt-Save-Schema bleibt 2. Der Spieler hat keinen Hunger,
keinen Durst und keinen Schlaf. Referenzkarriere und Referenzkatalog bleiben
unverändert.

## Prüfergebnisse

Implementierung `89e87c271d6ac592af0040a257bd27004dcf5b05`,
[PR #67](https://github.com/rygos/camping_empire/pull/67). Unity 6000.7.0f1
bestand im frischen Checkout EditMode 262/262 und PlayMode 1/1 jeweils mit
Exit 0. Die Status-IDs sind 61525060459 und 61525192202. XML-SHA-256
`c9c961a0dea04f98dcf160c5764bf7a0a3387c54134c7261b5816a197aea3a01` und
`919cf9b4955bd33de04ba57291aa9bf2b85331dd050cc995ed616815bf441f1d`.
[Push-CI 49305229384](https://github.com/rygos/camping_empire/actions/runs/49305229384)
und [PR-CI 49305241753](https://github.com/rygos/camping_empire/actions/runs/49305241753)
bestanden. Der Repository-Validator meldete 0 Fehler und Python bestand 52/52
in 0.111s und 0.103s.

Im Arbeitsbaum bestand `SitePlanTests` 5/5 mit Exit 0, danach die
Gesamtsuite EditMode 262/262 und PlayMode 1/1 jeweils mit Exit 0. Python
bestand 52/52 in 0.102s. Private Berichte:
`TestResults/local-ci/89e87c271d6ac592af0040a257bd27004dcf5b05/`.
