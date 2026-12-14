# P01-06 – Mod- und Inhaltsgrenzen

Issue [#48](https://github.com/rygos/camping_empire/issues/48). Start auf
dem geprüften P01-05-Stand `e39f9a5`. [Modvertrag](adr/ADR-018-mod-boundaries.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter ModBoundaryTests \
  --output /tmp/mod-boundary-results.xml --timeout 600 -- -nographics -logFile /tmp/mod-boundary-editor.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p01-06.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p01-06.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p01-06-mod-boundaries
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p01-06-mod-boundaries
```

## Abnahme

EditMode prüft die Beispieldefinition `sample:lantern` über die Registry, den
dokumentierten Modsatz im Save, Konflikt, fehlende und zu niedrige
Abhängigkeit, Zyklus, fehlendes Fundament, nicht deklarierte Referenz,
Namensraumverletzung, Pfadflucht, DLL- und Archiv-Ablehnung, Symlinks,
Schema 1 ohne Umschreiben, Backup-Vorrang der neuesten Generation und
Schema 3 als Zukunftsschema. Native Builds, eine Mod-Oberfläche und das
Entpacken von Archiven sind für dieses Paket NOT RUN.

## Bisherige lokale Ergebnisse

Im Arbeitsbaum bestand EditMode 198/198 mit Exit 0, darunter `ModBoundaryTests`
13/13. Der erste Lauf von `ManifestRejectsForeignFieldsCodeAndBrokenDependencies`
lehnte eine doppelte Selbstabhängigkeit als Selbstabhängigkeit ab; die Fixture
prüft seitdem zwei gleiche Fremdabhängigkeiten und bestand danach. Die
Gesamtsuite lief danach 198/198 mit Exit 0. Repository-Validator 0 Fehler,
Python 52/52. Der Symlink-Fall nutzt `libc` und läuft auf dem Linux-Editor.
Die frische Checkout-Prüfung folgt auf dem Commit.
