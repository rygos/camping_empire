# ADR-012 – Universal Render Pipeline für die weitere Entwicklung

Status: vom Betreiber am 13.12.2026 freigegeben. Entscheidet ADR-002.

Die Hauptanwendung verwendet URP 17.7.0 mit Unity 6000.7.0f1. HDRP dient als isolierte Referenz des abgeschlossenen Vergleichs. Die vorhandenen zwölf nativen Linux-Langzeitläufe auf Ryzen 5 7500F und Radeon RX 6800 ergeben für die Referenzszene einen GPU-p95-Median von 1,47 ms (URP) zu 4,02 ms (HDRP) bei 2560×1440 und 2,00 ms zu 5,35 ms bei 3440×1440. Auch die gemessenen RAM- und VRAM-Spitzen sind bei URP niedriger. [Messwerte und Grenzen](../P00-04-FULL-BENCHMARK.md)

Der Betreiber hat entschieden, die zwölf Langzeitläufe nach der Pufferkorrektur auszulassen und mit URP weiterzubauen. Die kurzen nativen Läufe prüfen die Pufferreservierung und Telemetrie der neuen Player. Sie decken die alte Wachstumsschwelle von 65.536 Zeilen nicht ab. Der Wegfall der damaligen Allokationsspitze über die volle Messdauer ist deshalb unbestätigt. [Nachweis zur Pufferkorrektur](../P00-04-GC-BUFFER.md)

Die Weiterentwicklung beginnt mit P01-01. G00 bleibt bis zur Betreiber-Sichtprüfung und zum verschobenen nativen Windows-Nachweis offen. Die Grafikziele für die Produktion, die Windows-Cross-Builds und die native Windows-Abnahme nach ADR-011 gelten weiterhin.
