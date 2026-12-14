# P03-01 – FPS-Controller und Interaktionssystem

Issue [#62](https://github.com/rygos/camping_empire/issues/62). Start auf
dem geprüften P02-06-Stand `8e6b139`. [Präsenzvertrag](adr/ADR-025-first-person-presence.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter PlayerPresenceTests \
  --output /tmp/editmode-p03-01-filter.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p03-01-filter.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p03-01.xml --timeout 900 -- -nographics -logFile /tmp/editmode-p03-01.log
unity test . --editor-version 6000.7.0f1 --mode PlayMode \
  --output /tmp/playmode-p03-01.xml --timeout 600 -- -nographics -logFile /tmp/playmode-p03-01.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p03-01-player
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p03-01-player
```

## Abnahme

Gehen ist 150 cm in einer Sekunde, Rennen 450 cm. Der Blick dreht um die Hochachse
und klemmt die Neigung auf ±89°. Das Sichtfeld liegt zwischen 60° und 110°.
Eine Belegung ersetzt den Pfad und lehnt einen zweiten Nutzer derselben Taste ab.
Interaktion trifft nur ein Ziel in Reichweite und vor dem Blick. Ein blockiertes
Ziel nennt den Grund und lässt sich nicht benutzen. Der UI-Kanal blockiert
Bewegung und Interaktion. Der Spieler hat keinen Hunger, keinen Durst und keinen
Schlaf. Das Welt-Save-Schema bleibt 2. Referenzkarriere und Referenzkatalog
bleiben unverändert.

## Prüfergebnisse

Implementierung `0a0b6b2a6581c34cf6c5643520ad4388a2c8371f`,
[PR #63](https://github.com/rygos/camping_empire/pull/63). Unity 6000.7.0f1
bestand im frischen Checkout EditMode 252/252 und PlayMode 1/1 jeweils mit
Exit 0. Die Status-IDs sind 61520429454 und 61520609832. XML-SHA-256
`604aee2f9118c1a30a73421ecfe6015b076ae942abf85534f04fdf0c8a8501a6` und
`6fb54746c2dbb1bbaf9f7b64766e63c31df35847e9b656fd9d471d19fa757db6`.
[Push-CI 49295615376](https://github.com/rygos/camping_empire/actions/runs/49295615376)
und [PR-CI 49295660748](https://github.com/rygos/camping_empire/actions/runs/49295660748)
bestanden. Der Repository-Validator meldete 0 Fehler und Python bestand 52/52
in 0.318s und 0.112s.

Im Arbeitsbaum bestand `PlayerPresenceTests` 13/13 mit Exit 0, danach die
Gesamtsuite EditMode 252/252 und PlayMode 1/1 jeweils mit Exit 0. Python
bestand 52/52 in 0.100s. Private Berichte:
`TestResults/local-ci/0a0b6b2a6581c34cf6c5643520ad4388a2c8371f/`.
