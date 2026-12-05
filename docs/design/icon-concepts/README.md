# App icon concepts (2026-12-04)

Three text-free 1024x1024 concepts, because the game's name may change. Drawn in code (`tools/art/make_icon_concepts.ps1`, GDI+): no image model, no downloads, nothing to disclose beyond "drawn by an AI assistant as code". Nothing is wired into PlayerSettings; the owner picks first. Full-bleed squares with no rounded corners (the stores apply their own mask). `contact-sheet.png` shows each at 180, 120 and 60 px inside an iOS-style rounded mask.

| Concept | File | Idea | At 60 px |
|---|---|---|---|
| A. Shield and hex | `concept-a-shield-hex.png` | A bronze hoplite shield carrying the game's own mark: a strategy hex with a gold and a red counter joined by an order line. Closest to the current icon, so it keeps recognition. Says "ancient" and "tactics" together. | Reads as a red and gold medallion; the counters merge into dots. Safest. |
| B. Plumed helmet | `concept-b-plumed-helmet.png` | A bronze Corinthian-style helmet with a red crest on slate blue. The strongest "ancient battle" signal and the most distinctive silhouette on a home screen full of flat glyphs. Says nothing about hexes or tactics. | Still a clear helmet; the crest stripes vanish. Needs the colour to stand out. |
| C. Laurel and hex | `concept-c-laurel-hex.png` | A laurel wreath (victory, "beat the real commander") around a gold hex with a sword. Red ground, so it stands apart from the blue and green icons nearby. Reads as "history" and "victory". | The wreath turns into a green ring; the sword is lost. Least legible small. |

Recommendation: A if the owner wants continuity, B if the new name should lead with the ancient-warfare feel. Accuracy note: B is a Greek-style helmet; the game also has Roman and Persian armies, so it suggests Greece more than the whole game. Laurel (C) is Roman-flavoured. A is neutral.

To use one: run the BrandTool (see `../brand.md`) with the chosen PNG as the source, once the owner has decided. Adaptive Android layers will need the figure on its own layer.
