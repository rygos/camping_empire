# ADR-034 – Anreise und Fahrzeuge

Status: technische Festlegung für P04-04. Die Weiterentwicklung läuft auf dem geprüften P04-03-Stand `b4c2bd3`. ADR-029 bleibt der Fahrzeuggraph, ADR-031 der Gast. Diese Festlegung steht nicht in der Entscheidungstabelle.

- Die Zufahrt liest eine Route vom Tor zum Platz. Sie baut keinen Weg und bucht nicht. Zelt, Wohnwagen und Wohnmobil haben feste Maße. Der Platz lehnt ein Fahrzeug ab, das breiter oder länger ist als seine Grenze. Ein Weg, der ein 250-cm-Fahrzeug trägt, dieses aber nicht, lehnt mit „Vehicle does not fit the drive.“ ab. Eine fehlende Route bleibt „Route is unreachable.“
- Zwei Anreisen teilen sich eine Spur. Der vordere Wagen rückt zuerst. Der nächste bleibt am Tor, solange sein Intervall die Spur schneiden würde. Intervalle sind halboffen und berühren sich ohne Überlappung. Niemand wird auf den Platz versetzt. 500 cm je Minute sind die Fahrt. Die Ausreise räumt die Spur in Richtung Tor.
- Wer bis zur Abreiseminute nicht vorfährt, ist No-show und steht nicht auf der Spur. Vor der Anreise gibt es keine Einfahrt. Eine spätere Minute vor der Abreise ist verspätet und bleibt eine Anreise. Das Save-Schema bleibt 2. Keine neue Zufallsstrom-Kennung, keine Änderung von Weg, Gast, Quote, Reservierung, Journal oder Karriere. Der Spieler hat keinen Hunger, keinen Durst und keinen Schlaf. Der Spielstart bleibt unverändert.
