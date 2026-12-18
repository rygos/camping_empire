# P05-05 – Arbeitsgeräte und Fahrzeuge

Issue [#94](https://github.com/rygos/camping_empire/issues/94). Start auf
dem geprüften P05-04-Stand `a476634`. [Gerätehof](adr/ADR-041-machine-yard.md)

## Weltbetrieb am 18.12.2026

**VERIFY** für [#94](https://github.com/rygos/camping_empire/issues/94) auf
[PR #95](https://github.com/rygos/camping_empire/pull/95). Der Stand ist auf
`core/p05-05-yard` prüfbar. Die Abhängigkeiten P05-02 bis P05-04 stehen
weiterhin auf VERIFY. P05-06 wurde nicht begonnen.

| Commit | Änderungen (Unity-Pfade unter `Assets/CampingEmpire/`) |
|---|---|
| `95d7fa3` | `Core/MachineYard.cs`, `MachineYard.Persistence.cs`, `WorkMachine.cs` und `Tests/EditMode/MachineYardIntegrityTests.cs` mit Metadaten. Version 1 prüft die acht festen Geräte, Halter, Sitz, Kollision, Tank und Laufzeiten. Ein Überlauf lässt den Hof unverändert. |
| `9657e00` | `Editor/ProjectSkeletonGenerator.cs` und die von Unity gespeicherten Szenen `MainMenu.unity` und `World.unity`. Beide Dokumente verwenden wieder `OfflinePanelSettings`. |
| `57cc05b` | `Application/SimulationClockDriver.cs`, `Core/MachineYard.cs`, `Core/WorkMachine.cs` und EditMode-Tests für den Hof und die Uhr. Der Weltbetrieb verbraucht eine Einheit je aktiver Spielminute. |
| `1ee2d36681c4344a8d6993d826a42a1148a99074` | `UI/OfflineScreen.cs`, `YardScreen.cs`, `YardText.cs`, `YardRow.cs`, `Yard.uss`, `RuntimeTheme.tss` mit Metadaten, `UnityAdapters/OfflineEntry.cs`, `FirstPersonPresence.cs`, `NativeSmokeProbe.cs`, `Tests/EditMode/YardTests.cs`, `Tests/PlayMode/OfflineFlowTests.cs` und PlayMode-Assembly. |
| `26a86d1` | `tools/ci/local_unity.py` und `tools/ci/test_local_unity.py` erfassen die CLI-Ausgabe beider Testmodi zuverlässig. |
| `9e224685f442fda629030417bb1c3ccfa4ea1bcf` | `Editor/ProjectSkeletonGenerator.cs`, `UI/OfflinePanelSettings.asset` und `Tests/EditMode/YardTests.cs` halten die gesamte Liste und den Fehlerhinweis auf Ultrawide sichtbar. |

### Bedienung und Grenzen

**Neues Spiel → Gerätehof** öffnet die Auswahl im Platzmenü. Die Liste
enthält acht Geräte. Ein Fahrzeug lässt sich reservieren oder direkt
besteigen. Wer aussteigt, behält die Reservierung. **Zum Einsatzplatz**
verschiebt das gehaltene Gerät an den gemeinsamen Arbeitsort. **Zurückgeben**
bringt es kostenfrei an den eigenen Stellplatz. Motorsense und
Hochdruckreiniger laufen ab der Aufnahme. Anhänger und Schneepflug haben
keinen eigenen Verbrauch. **Esc** schließt den Hof und wechselt zwischen
Platzmenü und Erkundung. **Pause**, **1×** und **10×** steuern die Weltuhr.

Zustand und Auswahl bleiben beim Schließen des Hofs in derselben Welt
erhalten. Ein neues Spiel legt einen neuen Hof an. Das getrennte Hofformat
bleibt Version 1, das Weltformat bleibt Version 2. Es gibt keine Übernahme
des Hofs ins Welt-Save, keine Betankung, keine 3D-Fahrmodelle und keinen
Mesh-Wechsel. Die Anzeige zeigt Entfernungsstufen des Hofmodells. Graybox,
Betreiber-Sichtprüfung und die verschobene native Windows-Prüfung bleiben
von einer Release-Abnahme getrennt.

### Reproduktion der behobenen Fehler

- Im ersten Zustand nahm der Lader unter anderem einen besetzten Anhänger
  und überzähligen Kraftstoff an. Der Vorabtest `p05-05-integrity-red.xml`
  hatte neun Fehler. Am maximalen Uhrstand sank der Kraftstoff bei einem
  abgelehnten Schritt von 40 auf 39. Jetzt bleiben Uhr, Kraftstoff und
  Laufzeit unverändert.
- Vor der Szenenreparatur fand die Abfrage im Speicher einen Startknopf
  ohne Panel. Im Player war nur der Hintergrund sichtbar
  (`yard-ui/before.png`). Der PlayMode-Test prüft jetzt Panel,
  sichtbare Fläche und das Trefferziel, sendet Zeigerereignisse und
  wartet auf den Klick. Der native Starttest prüft zusätzlich die
  Erreichbarkeit des Hofknopfs. Die Reparatur im Editor änderte nur
  die zwei Panelverweise. Der zweite Lauf ergab identische Szenen-Hashes
  (`p05-05-restore-panels*.log`).
- Bei 2.500 Bildschritten zu 0,4 ms ergab die bisherige Umrechnung auf
  Millisekunden null Spielminuten. Der isolierte Test schlug vor der
  Korrektur mit 9/10 bestandenen Fällen fehl
  (`p05-05-clock-subms-red.xml`). Die Anwendung rundet nun auf
  100-ns-Ticks. Bei 1×, Pause und 10× ergeben drei solche Sekunden
  insgesamt elf Betriebsminuten. Im Vorschau-Player zeigten die
  Aufnahmen `yard-ui/tempo-start.png` und `tempo-end.png` vor der
  Korrektur nur zwei Minuten in 10,92 s. Danach zeigten
  `tempo-fixed-start.png` und `tempo-fixed-end.png` sieben Minuten
  in 6,85 s und beim Golfcart 40 → 33 Kraftstoff.

Der separate Lauf `bash TestResults/yard-ui/9e22468-driver.sh` mit den
lokalen Core- und Application-Assemblies belegte acht Geräte, identischen
Zustand vor und nach zwei abgelehnten Kommandos (Kollision und fremder
Halter), Taktstände 1 → 1 → 11, 29 Einheiten Resttank sowie Laden,
Rückgabe und Ablehnung von zusätzlichem Kraftstoff. Das Protokoll liegt
unter `TestResults/yard-ui/9e22468-driver.log`.

### Leistung des Minutenschritts

Mono mit `csharp -r:Library/ScriptAssemblies/CampingEmpire.Core.dll`,
ein Aufwärmdurchlauf, dreimal 10.000 frische Höfe, je 40 Aufrufe von
`AdvanceMinute()` mit Aufsitzmäher und Motorsense. Zeit über
`Stopwatch.GetTimestamp()`, Speicher über
`GC.GetAllocatedBytesForCurrentThread()`. Aufbau, Einsteigen,
Reservieren und Prüfung des Endstands lagen außerhalb der Messung.
Der p95 der mittleren Dauer je Minute pro 40er-Gruppe lag bei
130 / 110 / 107,5 ns. Alle drei Läufe meldeten 0 zugewiesene Bytes
im gemessenen Abschnitt. Protokoll `TestResults/yard-ui/9e22468-benchmark.log`.
Diese Einzelmessung umfasst weder UI und Rendering noch die Gesamtsimulation.

### Nachweisweg

Die Prüfbefehle unten laufen aus dem Projektverzeichnis in sauberen Git-Klonen
mit eigenem `Library`-Ordner. Die CLI schreibt seit `26a86d1` in
`tools/ci/local_unity.py` zusätzlich eine maschinenlesbare Antwort mit
`unity --format json test`. Der Regressionstest in `tools/ci/test_local_unity.py`
prüft beide Modi. Der Wächter lehnt leere Protokolle, Fehler, eine andere
Revision und ungeplante Eingabeänderungen weiterhin ab.

Auf `1ee2d36` wurde der erste EditMode-Status 61938441339 trotz 330
bestandener XML-Fälle mit Recht abgelehnt. Die Standardausgabe war leer.
Bei einer separaten Reproduktion trat nach dem Testende ein SIGSEGV im
HID-Thread des Editors auf (`p05-05-json-replay.log`, Exit 6). Dieser
Lauf zählt nicht als Erfolg. Der erneute Lauf mit JSON lieferte einen
gültigen CLI-Bericht, 330 bestandene Fälle und Exit 0. Anschließend bestanden
auf `26a86d1` beide frischen Läufe mit Status 61938798707 und 61938885037.

Die Linux-Vorschau auf 3.440 × 1.440 zeigte einen nur teilweise sichtbaren
Fehlerhinweis. Vor dem Fix prüfte `p05-05-wide-red.xml` 4/5 erfolgreich.
Der Editor stellte das Projektpanel auf `PanelScreenMatchMode.Expand` um.
Zwei Läufe von `CampingEmpire.Editor.ProjectSkeletonGenerator.RestoreMissingPanels`
hinterließen dieselben Hashes für beide Szenen und das Panel. Der Hash
des Panels war `00ccfd62f3ff993f8e9bd4e5e2898f8d9ae24e9eb40c141054f08d34500f15b4`.
Die Protokolle liegen unter `TestResults/p05-05-panel-fit*.log`.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p05-05-yard
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p05-05-yard
```

Der lokale Prüfer veröffentlicht ausschließlich Statusangaben für den
jeweils aktuellen, geprüften Branch-Tipp. Die beiden
Development-Builds unten sind separat an den Code-Commit gebunden.

### Builds und Laufzeitprüfung

Aus dem Projektverzeichnis in getrennten frischen Checkouts von
`9e224685f442fda629030417bb1c3ccfa4ea1bcf`. Die folgenden Kurzvariablen
stehen für die tatsächlich genutzten Zielordner und Dateien. Bei einer
Wiederholung neue Verzeichnisse wählen.

```sh
set -e
root="$PWD"
sha=9e224685f442fda629030417bb1c3ccfa4ea1bcf
for os in Linux Windows
do
  tag="P05-05-$os-9e22468"
  src="$root/Builds/Source-$tag"
  out="$root/Builds/$tag"
  log="$root/TestResults/$tag-build.log"
  target="Standalone${os}64"
  ext=x86_64
  if [ "$os" = Windows ]
  then
    ext=exe
  fi
  git clone --quiet --no-local --no-hardlinks --no-checkout . "$src"
  git -C "$src" checkout --quiet --detach "$sha"
  test -z "$(git -C "$src" status --porcelain --untracked-files=all)"
  (cd "$src" && unity build . --editor-version 6000.7.0f1 --target "$target" \
    --execute-method CampingEmpire.Editor.DevelopmentBuildRunner.Build \
    --output "$out/CampingEmpire.$ext" --timeout 1500 --log-file "$log" --no-tail)
  python3 tools/ci/verify_build.py --commit "$sha" --target "$target" \
    --provenance "$out/CampingEmpire.provenance.json" \
    --executable "$out/CampingEmpire.$ext" --log "$log"
done
```

Der native Starttest nutzt eine eigene grafische Linux-Sitzung mit
Radeon RX 6800 und getrennten Spielpräferenzen.

```sh
Builds/P05-05-Linux-9e22468/CampingEmpire.x86_64 \
  -screen-fullscreen 0 -screen-width 1280 -screen-height 720 \
  --ce-smoke -logFile "$PWD/TestResults/yard-ui/9e22468-smoke.log"
```

### Ergebnisse des Spielcodes

Unity 6000.7.0f1 (ea2b73bb28cf), Linux x86-64, Code `9e224685f442fda629030417bb1c3ccfa4ea1bcf`.
Der Validator meldete 0 Fehler. Python bestand 53/53. Beide automatischen
GitHub-Prüfungen waren grün
([Push 50187786848](https://github.com/rygos/camping_empire/actions/runs/50187786848),
[PR 50187790449](https://github.com/rygos/camping_empire/actions/runs/50187790449)).
Die zwei veröffentlichten Unity-Prüfungen stammen aus frischen Klonen.
Die XML-Berichte weisen jeweils 0 Fehler und 0 übersprungene Tests aus.

| Modus | Ergebnis | Exit | GitHub-Status-ID | SHA-256 des XML-Berichts |
|---|---:|---:|---:|---|
| EditMode | 331/331 | 0 | 61939144554 | `84fc3c7cabe05ba0791d96e6850047a6ecc1e782217f9b196d4e9d18497985c1` |
| PlayMode | 3/3 | 0 | 61939306241 | `3f227f4ee635b79ff9dd843971bae783eae39dce89ef7442af6ec0117345931b` |

Die privaten Prüfberichte liegen in
`TestResults/local-ci/9e224685f442fda629030417bb1c3ccfa4ea1bcf/`.
Auch im Projektverzeichnis endeten EditMode 331/331 und grafischer
PlayMode 3/3 mit `Test run completed` und Exit 0
(`TestResults/p05-05-wide-{edit,play}.{xml,log}`).

Beide Builds meldeten `CE_DEVELOPMENT_BUILD_SUCCESS`, Exit 0.
`tools/ci/verify_build.py` bestätigte jeweils Commit, Plattform, Editor,
Programm und Protokoll. Lokale Ergebnisse ohne Veröffentlichung der Binärdateien.

| Ziel | Buildgröße laut Unity in Bytes | SHA-256 Programm | SHA-256 Herkunftsbeleg | SHA-256 Buildlog |
|---|---:|---|---|---|
| Linux x64 | 208110194 | `de3009bc2c3a8a7c25f347c0c0a098a1c49dbbb6ee6ec100562e61fb50cae261` | `8f1ceae315604efee627ac7bc686363aa4682b1d914d60a759a1f70f28be7126` | `3a6066ca2974b5d1ef09b13ec7bf01d91441f7aa7a5bef88c64b2ed09acacdf8` |
| Windows x64 | 178640649 | `729e4487c655a72b64e6c69e5bbacc3b61fc2b672497017d4f0b624d585eb3ab` | `55762d535cfd1e403ca57b03ef67332ad26b89c9a7de98efa6f55baec2047524` | `30d274cd636dcae5923e5f8c678ebf068621a1c534d0696d4c01a93776abd2b5` |

Der native Linux-Starttest bestand 1/1 mit Exit 0 und
`CE_NATIVE_SMOKE_PASS bootstrap-menu-world-menu`. Windows nativ bleibt
ohne Windows-Host **NOT RUN** gemäß [ADR-011](adr/ADR-011-linux-first-windows-runtime-deferral.md).
Der Windows-Crossbuild ist ausschließlich der Buildnachweis.

Bei der Einfuhr meldet der Editor weiterhin einen Parserfehler in
`ProjectSettings/TagManager.asset` (Zeile 41) und CS0618 in älteren
Tests. Beide Buildlogs enthalten nach dem Erfolgsmarker beim Beenden
des Paketmanagers `write EPIPE`. Diese Befunde bleiben offen.
Für API-Fragen dienten die lokalen XML-Referenzen des gepinnten Editors
und die realen Unity-Läufe als Kontrolle. Context7 war wegen des
ausgeschöpften Monatskontingents nicht verfügbar.

### Bedienprüfung im Linux-Player

Auf der RX 6800 lief der Player in einer isolierten Gamescope-Sitzung
mit eigener Konfiguration. Tastatur und Maus wurden über Xwayland
bedient. Die Aufnahmen stammen aus dem Compositor. Die Dateien unter
`TestResults/yard-ui/` sind lokal. Das Prüfprotokoll
`review-9e22468.md` enthält Eingaben und SHA-256 der Bilder.

| Sprache, Auflösung und Grafikmodus | Geprüfter Ablauf und Befund | Bildbelege im Prüfverzeichnis |
|---|---|---|
| DE 1.920 × 1.080, OpenGL 4.6 | Neues Spiel, Hof öffnen, Golfcart besteigen und umstellen. In Pause bleiben 08:03 Uhr, 39 Einheiten und 1 min Laufzeit unverändert. Die zwei Aufnahmen sind bytegleich. | `final-de-1920-cart.png`, `final-de-1920-pause.png`, `final-de-1920-still-paused.png` |
| DE 1.920 × 1.080, OpenGL 4.6 | Aussteigen, erkunden und Hof wieder öffnen. Die Reservierung sperrt das zweite Fahrzeug. Die Rückgabe gibt das Golfcart am Stellplatz frei. | `final-de-1920-explore.png`, `final-de-1920-conflict.png`, `final-de-1920-returned.png` |
| DE 1.920 × 1.080, OpenGL 4.6 | Motorsense bei 10× bis Tank 0 und 40 min. Die Uhr läuft weiter. Leeres Gerät zurückgegeben, Anhänger reserviert, umgestellt und zurückgegeben. | `final-de-1920-dry.png`, `final-de-1920-tool-returned.png`, `final-de-1920-trailer.png`, `final-de-1920-trailer-returned.png` |
| EN 2.560 × 1.440, Vulkan | Sprachwahl über Neustart erhalten. Alle acht Einträge, Verbrauch und „Return your other machine first.“ sichtbar. Zurück auf Deutsch, neues Spiel mit freiem Hof. | `final-en-2560-board.png`, `final-en-2560-conflict.png`, `final-de-2560-new-yard.png` |
| DE 3.440 × 1.440, OpenGL 4.6 und Vulkan nach Neustart | Alle acht Einträge und „Gib zuerst dein anderes Gerät zurück.“ passen vollständig ins Fenster. | `default-de-3440-conflict.png`, `second-de-3440-conflict.png` |

**Offener Grafikbefund.** Beim ersten Start mit `-force-vulkan` bei
3.440 × 1.440 fehlte der Text in Hauptmenü und Hof trotz bedienbarer
Flächen. Der Fehler blieb in derselben Sitzung sichtbar
(`final-de-3440-main.png`, `final-de-3440-conflict.png` und
`final-de-3440-recheck.png`). Das Playerlog `9e22468-de-3440.log` nennt
keine Ausnahme. Nach einem Neustart desselben Builds war der Text da.
Sechs weitere Vulkan-Starts zeigten dasselbe lesbare Menü, drei weitere
Starts im Standardmodus OpenGL ebenfalls. Die Aufnahmen je Grafikmodus
sind untereinander bytegleich (`9e22468-menu-vk-3440-*.png` und
`9e22468-menu-default-3440-*.png`). Sechs frühere Aufnahmen während
des Unity-Startlogos zählen nicht mit. Die Ursache bleibt ungeklärt.
Die technische Sichtprüfung ersetzt keine Abnahme durch den Betreiber.

## Frühere Prüfung des isolierten Hofs

Implementierung `0f28f6139b8841bc7473e0e77ab3b488274c6b5a`,
[PR #95](https://github.com/rygos/camping_empire/pull/95). Unity 6000.7.0f1
bestand im frischen Checkout EditMode 306/306 und PlayMode 1/1 jeweils mit
Exit 0. Die Status-IDs sind 61593081021 und 61593151533. XML-SHA-256
`d0901bc5db7d58ffc4f1fd4f3b25d9b324564ac03256bb9a645a9b7a7d133168` und
`d5e39e0b38c918bc3a9313c49900cebf00583fc7854ceba48c5406e6b94b6119`.
[Push-CI 49442191233](https://github.com/rygos/camping_empire/actions/runs/49442191233)
und [PR-CI 49442198090](https://github.com/rygos/camping_empire/actions/runs/49442198090)
bestanden. Der Repository-Validator meldete 0 Fehler und Python bestand 52/52
in 0.106s und 0.144s.

Im Arbeitsbaum bestand `YardTests` 2/2 mit Exit 0. Der Filtername traf
zusätzlich drei bestehende Anreise-Tests, ebenfalls grün. Danach die
Gesamtsuite EditMode 306/306 und PlayMode 1/1 jeweils mit Exit 0. Python
bestand 52/52 in 0.097s. Private Berichte:
`TestResults/local-ci/0f28f6139b8841bc7473e0e77ab3b488274c6b5a/`.
