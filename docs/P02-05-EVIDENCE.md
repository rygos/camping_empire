# P02-05 – Nachfrage und Konkurrenz-Basis

Issue [#58](https://github.com/rygos/camping_empire/issues/58). Start auf
dem geprüften P02-04-Stand `51534f2`. [Nachfragevertrag](adr/ADR-023-demand-and-competition.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter DemandTests \
  --output /tmp/demand-results.xml --timeout 600 -- -nographics -logFile /tmp/demand-editor.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p02-05.xml --timeout 900 -- -nographics -logFile /tmp/editmode-p02-05.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p02-05-demand
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p02-05-demand
```

## Abnahme

EditMode prüft 30 Seeds: der eigene Platz zu 12.300 Cent wird 215-mal gewählt,
derselbe Platz zu 49.200 Cent 10-mal. Beide Preise liegen im Haushaltsbudget.
Kein Gast zahlt mehr als sein Budget, auch wenn das Budget je Kandidat aus
einem Intervall gezogen wird. Ein billigerer Platz ohne passende Größe, Hund,
Barrierefreiheit, Kapazität oder Verfügbarkeit wird nicht gewählt. Die
Kandidatenzahl folgt aus Basis, Saison und Standort, nicht aus der Zahl der
Plätze. Die Provision der Quote bleibt 1.230 Cent und erhöht den Gastpreis
nicht. Der Strom ist `GuestDemand`. Save-Schema, Referenzkatalog, Quote und
Reservierung bleiben unverändert. Die Nachfrage reserviert keinen Platz und
bucht kein Geld. Die 30-Tage-Karriere ist für dieses Paket NOT RUN.

## Bisherige lokale Ergebnisse

Im Arbeitsbaum bestand `DemandTests` 7/7 mit Exit 0, danach die Gesamtsuite
235/235 mit Exit 0. Python bestand 52/52 in 0.113s. Die frische
Checkout-Prüfung folgt. Die 30-Tage-Karriere bleibt NOT RUN.
