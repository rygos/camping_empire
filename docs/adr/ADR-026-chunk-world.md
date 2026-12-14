# ADR-026 – Chunk-Welt und Graybox

Status: technische Festlegung für P03-02. Die Weiterentwicklung läuft auf dem geprüften P03-01-Stand `0be3605`. Diese Festlegung steht nicht in der Entscheidungstabelle.

- Die Karte ist eine flache Graybox von 2048 m × 2048 m, also 32 × 32 Chunks zu 64 m. Das ist die vorläufige Größe „etwa 2 km“. Positionen sind Zentimeter. +X zeigt nach Osten, +Z nach Norden, dieselbe Richtung wie die First-Person-Präsenz. Der Ursprung liegt an der Südwestecke. Ein Chunk ist das halboffene Intervall ab seinem Ursprung. Der Punkt auf der Kante gehört zum Chunk mit dem kleineren Index.
- Die Flächen sind `base.access-road`, `base.meadow`, `base.forest` und `base.lake`. Wasser geht vor der Straße, die Straße vor der Wiese, der Wald ist der Rest. Intervalle sind halboffen. Der Start `marker.start` steht auf der Wiese bei x 80000 cm und z 52000 cm. Es gibt keine realen Ortsnamen.
- Wasser und je ein Stamm in der Mitte eines Wald-Chunks sind achsparallele Körper in denselben Zentimetern. Der Körperradius der Präsenz bleibt 30 cm. Die Sichtobjekte tragen keine eigenen Collider. Der bestehende Development Ground bleibt für den Szenenstart stehen.
- Laden und Entladen ändern nur, welche Chunks eine Ansicht haben. Datensätze, Kennungen und Zustand bleiben. Ein erneutes Laden liefert dieselbe Kennung, dieselbe Position und denselben Zustand. Die Welt-IDs hängen nicht an Szenen-GUIDs.
- Das Welt-Save-Schema bleibt 2. Bau, NavMesh, Wetter und fotoreale Landschaft bleiben spätere Pakete. Der Spieler hat keinen Hunger, keinen Durst und keinen Schlaf.

Keine Änderung der Referenzkarriere und keine zweite Kollisionsinstanz.
