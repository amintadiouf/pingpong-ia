# Résultats des IA

Ce dossier contient les données produites par l'entraînement et le tournoi.
Le tournoi (`tournoi_ia.csv`, `entrainement/log_tournoi.txt`) a été refait le 08/12/2026
avec le code actuel (repli sur la situation voisine en match, partenaire « style humain »
modifié), avec les mêmes cerveaux. Le reste a été régénéré le 05/12/2026 (mêmes cerveaux que
`Assets/Resources/CerveauIA*.txt`, même code que le jeu livré dans `Build/`).

| Fichier ou dossier | Contenu |
|---|---|
| `tournoi_ia.csv` | Le tournoi officiel (3 000 points par rencontre) : rencontres, score de chaque IA (victoires et réaction), situations par hauteur de balle, résultats contre le style humain et IA la plus performante. |
| `courbe_<ia>.csv` | La courbe d'apprentissage de chaque IA : polyvalente et prudente (600 000 points contre elles-mêmes) ; attaquante, reactive, brute, brutevision et tempetecalme (1 000 000 de points, ligue progressive à partir de 250 000) ; `courbe_tempetecalme_suite.csv` : 600 000 points de plus pour Tempête calme. |
| `profilage.txt` | Les mesures d'un vrai match : images par seconde, processeur, mémoire vive, temps de décision. |
| `entrainement/log_*.txt` | Les journaux de l'entraînement de chaque IA et du tournoi (le même tournoi que `tournoi_ia.csv`). |

Les cerveaux entraînés, utilisés par le jeu et par le tournoi, sont dans
`Assets/Resources/CerveauIA*.txt`.

Pour tout régénérer : entraîner chaque IA (`-entrainer N -profil id -cerveaux dossier
-sortie dossier/<ressource>.txt -courbe courbe_<id>.csv`), d'abord la Polyvalente et la
Prudente (en parallèle), puis l'Attaquante, puis les quatre IA de ligue (en parallèle),
puis `-tournoi 3000 -cerveaux dossier`.

Le 05/12/2026, le partenaire « style humain » s'est mis à servir comme un joueur
(court et coupé, mi-long ou long). L'Attaquante, la Réactive et Tempête calme ont été
réentraînées avec ces services (courbes et journaux de ce dossier). La Brute et la Brute
sans vision gardent leur cerveau entraîné avant ce changement. Leurs courbes sont celles
de cet entraînement.
