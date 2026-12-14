# P01-05 – Save, Load und Migration

Issue [#46](https://github.com/rygos/camping_empire/issues/46). Start auf
dem geprüften P01-04-Stand `00aa4f9`. [Spielstandvertrag](adr/ADR-017-versioned-saves.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter SaveLoadTests \
  --output /tmp/save-load-results.xml --timeout 600 -- -nographics -logFile /tmp/save-load-editor.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p01-05-save-migration
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p01-05-save-migration
```

## Abnahme

EditMode prüft den Zustands-Hash nach Speichern und Laden, die Fortsetzung
eines wartenden Commands, Bytegleichheit, Slot- und Autosave-Trennung, Abbruch
nach der Temp-Datei und nach der Backup-Rotation, Zukunftsschema, beschädigte
Datei, Katalogkonflikt, die feste Schema-0-Fixture, Pfadflucht und Symlinks.
Der 1.000-Einträge-Lauf misst die Kodierung. Native Builds und eine
Save-Oberfläche sind für dieses Paket NOT RUN.

## Bisherige lokale Ergebnisse

Im Arbeitsbaum bestand EditMode 185/185 mit Exit 0, darunter `SaveLoadTests`.
Der 1.000-Einträge-Roundtrip dauerte 8,126 ms und ergab 112.505 Bytes.
Repository-Validator 0 Fehler, Python 52/52. Die frische Checkout-Prüfung
folgt auf dem Commit. Der Symlink-Fall nutzt `libc` und läuft auf dem
Linux-Editor.
