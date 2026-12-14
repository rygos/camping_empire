# ADR-032 – Gäste-Navigation und Tagesplan

Status: technische Festlegung für P04-02. Die Weiterentwicklung läuft auf dem geprüften P04-01-Stand `90c708b`. Diese Festlegung steht nicht in der Entscheidungstabelle.

- Ein Haushalt hat einen Fußgänger, die erste Person. Der Standplatz liegt auf einem bestehenden Fußweg. Pro Minute geht der Gast 9.000 cm, das sind 150 cm in der Sekunde. Mobilität verlangt den rollstuhlgerechten Weg. Der Wegfortschritt bleibt auf der Probenlinie. Eine fehlende Route versetzt niemanden.
- Duschen zählt 1.000.000 minus Weglänge. Ruhe zählt 500.000 minus Weglänge und kommt erst nach der Dusche, weil jeder erlaubte Weg kürzer ist als diese Differenz. Ein Sanitär hat einen Platz. Ist der bessere Platz voll, wartet der Gast dort. Ein Defekt ist eine Sperre und fällt aus der Wahl. Der nächste erreichbare offene Sanitär ist die Alternative. Schmutz bleibt nutzbar. Die Dusche dauert 10 Minuten, die Ruhe 10 Minuten.
- Die Ankunftsminute stellt den Gast nur an den Stand. Davor gibt es keinen Weg, keine Dusche und keine Ruhe. Die Graybox liest Ort und Tätigkeit beim Zeichnen. Sie ist kein Prefab und nicht das Release-Aussehen. Der Spielstart bleibt unverändert.
- Das Welt-Save-Schema bleibt 2. Der Tag bucht kein Geld und vermindert den Haushaltsbeutel nicht. Keine neue Zufallsstrom-Kennung, kein NavMesh und keine Änderung von Weg, Gebäude oder Gästebuch. Der Spieler hat keinen Hunger, keinen Durst und keinen Schlaf.
