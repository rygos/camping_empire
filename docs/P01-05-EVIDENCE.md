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

## Prüfergebnisse

Implementierung `777475fafc595ebfed93aba57d707da61f1a263d`,
[PR #47](https://github.com/rygos/camping_empire/pull/47). Unity 6000.7.0f1
bestand im frischen Checkout EditMode 185/185 und PlayMode 1/1 jeweils mit
Exit 0. Die Status-IDs sind 61474107554 und 61474148847. XML-SHA-256
`c8f0bbac156a3e5f547dbbbff0106cb5c2891fee3ce42f5b0ee6be43a07b1d1a` und
`bd08e0b06f3eec82c26cd869aa073ba13db9581499cca12f0f93ff9fe98a378f`.
[Push-CI 49182631007](https://github.com/rygos/camping_empire/actions/runs/49182631007)
und [PR-CI 49182635636](https://github.com/rygos/camping_empire/actions/runs/49182635636)
bestanden. Der Repository-Validator meldete 0 Fehler und Python bestand 52/52.

Im Arbeitsbaum dauerte der 1.000-Einträge-Roundtrip 8,126 ms und ergab
112.505 Bytes. Der Symlink-Fall nutzt `libc` und lief auf dem Linux-Editor.
Private Berichte:
`TestResults/local-ci/777475fafc595ebfed93aba57d707da61f1a263d/`.
Native Builds und eine Save-Oberfläche bleiben NOT RUN.
