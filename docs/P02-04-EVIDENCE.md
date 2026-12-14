# P02-04 – Reservierung und Kapazität

Issue [#56](https://github.com/rygos/camping_empire/issues/56). Start auf
dem geprüften P02-03-Stand `c56907a`. [Reservierungsvertrag](adr/ADR-022-reservations-and-capacity.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter ReservationTests \
  --output /tmp/reservation-results.xml --timeout 600 -- -nographics -logFile /tmp/reservation-editor.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p02-04.xml --timeout 900 -- -nographics -logFile /tmp/editmode-p02-04.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p02-04-reservations
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p02-04-reservations
```

## Abnahme

EditMode prüft halboffene Platzintervalle: die Abreise eines Aufenthalts darf
die Anreise des nächsten sein, eine Überlappung wird abgelehnt. Eine
Gruppenänderung, die einen belegten Platz enthält, lässt die alte Platzmenge
und das Journal stehen. Ein Hold ist zur Ablaufminute frei und hat die Bank
nicht bewegt. Die Anzahlung von 20 Prozent auf 12.300 Cent ist 2.460 Cent und
wird einmal gebucht. Die Stornogebühr ersetzt den Übernachtungsumsatz: 0 Cent,
6.150 Cent und 12.300 Cent bleiben jeweils der einzige Ertrag. Die Warteliste
macht aus dem ältesten passenden Eintrag einen Hold ohne Zahlung. Eine
Umbuchung bucht nur die Differenz der Anzahlung. Save-Schema, Referenzkatalog
und die Quote selbst bleiben unverändert. Nachfrage und die Karte sind für
dieses Paket NOT RUN.

## Prüfergebnisse

Implementierung `6ca6b8078f74543945350c274c3cadfb33a174e6`,
[PR #57](https://github.com/rygos/camping_empire/pull/57). Unity 6000.7.0f1
bestand im frischen Checkout EditMode 228/228 und PlayMode 1/1 jeweils mit
Exit 0. Die Status-IDs sind 61505440111 und 61505528297. XML-SHA-256
`6fc358bccd0ef22a30cf1bca9178bc9fed887e01b2bc2e39940eaecf8fd93cff` und
`adaeb97cc25a7efaab0edf1e1da1d467fe02c258804da8f9502c47936f0a7d3f`.
[Push-CI 49262744274](https://github.com/rygos/camping_empire/actions/runs/49262744274)
und [PR-CI 49262826759](https://github.com/rygos/camping_empire/actions/runs/49262826759)
bestanden. Der Repository-Validator meldete 0 Fehler und Python bestand 52/52.

Im Arbeitsbaum bestand `ReservationTests` 8/8 mit Exit 0, danach die
Gesamtsuite 228/228 mit Exit 0. Python bestand 52/52 in 0.114s. Private
Berichte: `TestResults/local-ci/6ca6b8078f74543945350c274c3cadfb33a174e6/`.
Nachfrage und die Karte bleiben NOT RUN.
