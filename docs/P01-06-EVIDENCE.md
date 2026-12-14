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

## Prüfergebnisse

Implementierung `4bbc894145124f88045395562b90c24260b1743e`,
[PR #49](https://github.com/rygos/camping_empire/pull/49). Unity 6000.7.0f1
bestand im frischen Checkout EditMode 198/198 und PlayMode 1/1 jeweils mit
Exit 0. Die Status-IDs sind 61475118598 und 61475163839. XML-SHA-256
`05aa3393ce638fc7250d003cfdd5b23bde34bff47a5efaafa6139231f3a7200a` und
`8eddd87c7405d4435588fce52086ea827363812ff332a7169d188eaf4ba9892e`.
[Push-CI 49185327675](https://github.com/rygos/camping_empire/actions/runs/49185327675)
und [PR-CI 49185627633](https://github.com/rygos/camping_empire/actions/runs/49185627633)
bestanden. Der Repository-Validator meldete 0 Fehler und Python bestand 52/52.

Im Arbeitsbaum fiel `ManifestRejectsForeignFieldsCodeAndBrokenDependencies`
zuerst an, weil die Fixture eine doppelte Selbstabhängigkeit als
Selbstabhängigkeit ablehnte. Die korrigierte Fixture prüft zwei gleiche
Fremdabhängigkeiten. Danach bestand EditMode 198/198 mit Exit 0. Der
Symlink-Fall nutzt `libc` und lief auf dem Linux-Editor. Private Berichte:
`TestResults/local-ci/4bbc894145124f88045395562b90c24260b1743e/`.
Native Builds, eine Mod-Oberfläche und das Entpacken von Archiven bleiben NOT RUN.
