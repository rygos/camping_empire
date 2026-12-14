# P02-02 – Doppelte Buchführung

Issue [#52](https://github.com/rygos/camping_empire/issues/52). Start auf
dem geprüften P02-01-Stand `7bbc0ad`. [Buchungsvertrag](adr/ADR-020-double-entry-ledger.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter LedgerTests \
  --output /tmp/ledger-results.xml --timeout 600 -- -nographics -logFile /tmp/ledger-editor.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p02-02.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p02-02.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p02-02-double-entry
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p02-02-double-entry
```

## Abnahme

EditMode prüft das Journal in Cent. Eine Karriere über 100 Cent bleibt bei
100 Cent Bank und −100 Cent Eigenkapital; ein zweites Öffnen verändert das
erste Journal nicht. Dieselbe Bank ergibt denselben Ledger-Hash, eine andere
Bank einen anderen. Anzahlung 10.000 Cent, Rechnung 15.000 Cent, Teilzahlung,
überhöhte Zahlung und doppelte Geschäftsvorfall-ID folgen den Beispielen aus
ECONOMY. Steuer auf 10.000 Cent bei 1.900 Basispunkten ist 1.900 Cent;
5 Cent ergibt 1, 1 Cent ergibt 0, −5 Cent ergibt −1. Kurtaxe bleibt
Verbindlichkeit und wird von der Bank abgeführt. Eine abgelehnte Zahlung
verbraucht die ID nicht. Gegenbuchungen lassen die Ursprungszeile stehen.
Darlehen ist kein Ertrag, Tilgung kein Aufwand, Abschreibung kein
Geldabfluss. Tages- und Monatsabschluss sperren nur die letzte Minute in
Kalenderreihenfolge. Überlauf, Negativbestand und unausgeglichene Buchungen
werden abgelehnt. Save-Schema und Referenzkatalog bleiben unverändert.
Quotes, Reservierung, Nachfrage und die Karte sind für dieses Paket NOT RUN.

## Prüfergebnisse

Implementierung `19dadcc747c56367bf371e710b64a2a9696e0577`,
[PR #53](https://github.com/rygos/camping_empire/pull/53). Unity 6000.7.0f1
bestand im frischen Checkout EditMode 213/213 und PlayMode 1/1 jeweils mit
Exit 0. Die Status-IDs sind 61494089313 und 61494150118. XML-SHA-256
`ec9f510efb460d7b5ea37d0d86667ab90840ed51b55f359592b64d7e1ccd353c` und
`959a984a7ddb50986ef319c007344785af98da36d643a6d03e2d08c15d0fd38b`.
[Push-CI 49235946347](https://github.com/rygos/camping_empire/actions/runs/49235946347)
und [PR-CI 49235951390](https://github.com/rygos/camping_empire/actions/runs/49235951390)
bestanden. Der Repository-Validator meldete 0 Fehler und Python bestand 52/52.

Im Arbeitsbaum fiel der erste Lauf mit 7/8 aus, weil die Ertragsprüfung die
Rechnung bereits enthielt. Der zweite Lauf fing eine wiederholte Zahlungs-ID
erst an der Betragsprüfung. Die ID wird seitdem zuerst geprüft. Danach
bestand EditMode 213/213 mit Exit 0. Private Berichte:
`TestResults/local-ci/19dadcc747c56367bf371e710b64a2a9696e0577/`.
Quotes, Reservierung, Nachfrage und die Karte bleiben NOT RUN.
