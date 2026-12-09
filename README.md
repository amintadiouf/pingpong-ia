# Ping-Pong IA — tennis de table 3D sous Unity

Projet du cours *Intelligence artificielle et apprentissage par renforcement*
(ENSISA 2A, 2026-2027). Un jeu de tennis de table en 3D, écrit en C# sous
Unity 2022.3.12f1 (URP), dans lequel des intelligences artificielles **sans
modèle** (*model-free*) apprennent seules à jouer, par essais et erreurs.

- **L'IA la plus performante** : la **Brute** (`brutevision`), Q(λ) entraîné en
  ligue, avec une mémoire du rebond. Elle est choisie par un tournoi entre sept
  candidates (score 0,750, 64,3 % des points gagnés).
- **L'IA forte dans certaines situations** : l'**Attaquante**, spécialisée par
  sa seule récompense. C'est la meilleure contre un joueur au style humain
  (79,5 % des points).
- Les résultats complets (tournoi, courbes d'apprentissage, profilage) sont dans `ResultatsIA/`.

![Un match IA contre IA : la Brute contre l'Attaquante](Captures/ia_contre_ia.jpg)

## 1. Lancer le jeu

Le jeu est déjà construit : **Unity n'est pas nécessaire pour jouer.**

| Système | Comment lancer |
| --- | --- |
| **Linux** | Ouvrir un terminal dans le dossier du projet, puis : `./Build/Linux/PingPongIA.x86_64` |
| **Windows** | Double-cliquer sur `Build\Windows\PingPongIA.exe`. Si Windows SmartScreen bloque le lancement : *Informations complémentaires*, puis *Exécuter quand même*. |

Le dossier `Build/` est dans le dépôt Git : il suffit de cloner le dépôt (ou
*Code › Download ZIP*) et de lancer le jeu. Sous Linux, si le fichier a perdu
son droit d'exécution après un téléchargement en ZIP :
`chmod +x Build/Linux/PingPongIA.x86_64`. Le jeu est aussi dans la page
**Releases** du dépôt GitHub : décompresser `PingPongIA_Linux.zip` ou
`PingPongIA_Windows.zip`, puis lancer `./PingPongIA.x86_64` ou `PingPongIA.exe`.

**Avec Unity** (pour lire ou modifier le code) : installer Unity 2022.3.12f1
depuis Unity Hub, *Add project from disk*, choisir le dossier
`pingpong_ia_unity`, ouvrir la scène `Assets/Scenes/JeuPingPong.unity` et
appuyer sur ▶. Pour reconstruire le jeu : `bash build_linux.sh tous` (Linux et
Windows, dans `Build/`) ; sous Windows, *File › Build Settings › Build*.

## 2. Guide du jeu

### Le menu principal

![Le menu principal](Captures/menu.jpg)

| Bouton | Ce qu'il fait |
| --- | --- |
| **MATCH** | Ouvre l'écran de sélection : on choisit les deux joueurs, puis JOUER. |
| **DÉMONSTRATION IA** | Lance directement un match **IA contre IA** avec les IA choisies (par défaut : la Brute contre l'Attaquante). |
| **OPTIONS** | Les réglages (voir plus bas). |
| **AIDE** | Les règles, toutes les touches (dont l'amorti et l'ace) et la liste des IA. |
| **QUITTER** | Ferme le jeu. |

Tout se pilote à la souris, au clavier (flèches, `Entrée`, `Échap`) ou à la
manette. Dans une ligne de réglage, gauche et droite changent la valeur.

### Choisir les joueurs et les IA

![L'écran de sélection : personnage, pilote (joueur ou IA) et couleur de chaque côté](Captures/selection.jpg)

L'écran **MATCH** a une carte par côté (gauche et droite) :

- **PERSONNAGE** : l'un des six joueurs 3D (Mina, Mamadou, Becker, Sofia, Léa, Léo) ;
- **PILOTE** : **Joueur** (un humain) ou l'une des **quatre IA du jeu** :
  **Brute** (la plus performante), **Attaquante** (la spécialisée), **Réactive**
  et **Tempête calme**. Sous le pilote, une phrase décrit l'IA choisie ; la
  plus performante est marquée « La plus performante » ;
- **COULEUR** : huit couleurs (raquette, anneau au sol, néons, tableau de score).

En bas : **FORMAT** (Éclair : 5 points ; Court : 11 points ; Rapide : 2 manches ;
Officiel : 3 manches ; Championnat : 4 manches gagnantes) et **OBSTACLES**
(deux sphères au-dessus du filet qui dévient la balle). Puis **JOUER**.

Les deux pilotes donnent le mode : IA contre IA, joueur contre IA ou joueur
contre joueur. **Quand un côté devient « Joueur », l'IA d'en face devient
automatiquement la plus performante (la Brute).** Pendant le match, `F1`
change de mode.

### Affronter l'IA la plus performante

![Un joueur contre la Brute, vue joueur](Captures/joueur_contre_ia.jpg)

1. MATCH ;
2. côté gauche : PILOTE = **Joueur** (l'IA de droite passe à **Brute**) ;
3. JOUER.

Pour la voir jouer contre l'IA spécialisée : **DÉMONSTRATION IA** (Brute contre
Attaquante), ou en ligne de commande
`./Build/Linux/PingPongIA.x86_64 -auto -mode 0 -ia brutevision,attaquante`.

### Les commandes

| Touche | Effet |
| --- | --- |
| Flèches ou `ZQSD` (ou souris) | Joueur contre IA : déplacer la raquette dans les quatre directions. À la souris, la raquette suit le pointeur (même vitesse qu'au clavier) ; un petit geste juste avant la frappe oriente le coup |
| `Espace` ou `Entrée` | Servir, puis frapper la balle quand elle arrive (la direction tenue oriente le coup) |
| `Maj` ou `X` | Smash |
| `S` ou flèche bas tenu + `Espace` | Amorti : balle lente et courte, juste derrière le filet (vers le filet, `Z` ou flèche haut : coup appuyé) |
| Au service : `S` ou flèche bas + gauche ou droite, puis `Espace` | Service court, coupé et sur le côté : le meilleur pour faire un ace |
| `ZQSD`, `Espace`, `Maj gauche` | Joueur 1 (joueur contre joueur) |
| Flèches, `Entrée`, `Maj droite` | Joueur 2 (joueur contre joueur) |
| Manette : stick ou croix, `A`/`X`, `B`, `Start` | Déplacer, servir et frapper, smasher, pause (manette 1 = joueur 1, manette 2 = joueur 2) |
| Menus : flèches, `Entrée`, `Échap` | Se déplacer, valider (gauche/droite change un réglage), revenir en arrière ; pareil à la manette |
| `F1` | Changer de mode |
| `C` | Changer de caméra (diffusion, dynamique, joueur, dessus) |
| `T` | Vitesse du temps (x1, x2, x4) |
| `O` | Obstacles |
| `Tab` | Afficher ou masquer les mesures |
| `Échap` | Pause |

Seule la hauteur de la raquette suit la balle automatiquement ; le joueur la
déplace lui-même sur la largeur et en profondeur, et la direction du coup
dépend de l'endroit où la balle touche la raquette.

### Les options

![L'écran des options](Captures/options.jpg)

| Réglage | Valeurs | Effet |
| --- | --- | --- |
| SON | Oui / Non | Sons et speaker. |
| VITESSE DU JEU | x1, x2, x4 | Accélère le match (aussi la touche `T` en jeu). |
| CAMÉRA DE DÉPART | Automatique, Diffusion, Dynamique, Joueur, Dessus | La vue au début du match (la touche `C` change de vue en jeu). |
| MESURES À L'ÉCRAN | Oui / Non | Affiche le profilage dès le début du match (sinon : touche `Tab`). |
| PLEIN ÉCRAN | Oui / Non | Plein écran ou fenêtre. |
| FRAPPE | À la touche / Automatique | À la touche : le joueur frappe avec `Espace`. Automatique : la raquette frappe dès que la balle est à portée, après le rebond. |

### L'aide dans le jeu

![L'écran d'aide : règles, commandes et IA](Captures/aide.jpg)

Le bouton **AIDE** du menu affiche trois colonnes : **les règles** (service,
let, rebond, volée, ace, amorti), **les commandes** (clavier, souris, deux
joueurs, manette, menus, touches du match) et **les IA libres** (chaque IA du
jeu et son rôle, la plus performante en premier). Pendant le match, une ligne
en bas de l'écran rappelle les touches.

### Le profilage (mémoire, processeur, images par seconde, temps de décision)

![Les mesures pendant un match (touche Tab) : en haut à droite, le profilage ; en haut à gauche, les statistiques du match](Captures/mesures.jpg)

- **Pendant un match**, appuyer sur **`Tab`** (ou mettre MESURES À L'ÉCRAN à
  Oui dans les options). En haut à droite s'affichent :
  - les **images par seconde** ;
  - le **processeur** utilisé par le jeu (en % d'un cœur) ;
  - la **mémoire vive** du jeu et son pic ;
  - pour chaque IA : son **temps de décision** (moyen et maximum), son **temps
    de réaction**, la taille de son cerveau et son expérience.

  En haut à gauche : les statistiques du match (coups gagnants, fautes,
  échange moyen et le plus long).
- **À la fin de chaque match**, une ligne est ajoutée à
  `~/.config/unity3d/DefaultCompany/PingPongIA/matchs.csv` sous Linux
  (`%USERPROFILE%\AppData\LocalLow\DefaultCompany\PingPongIA\matchs.csv` sous
  Windows) : vainqueur, score, coups gagnants, fautes, échange moyen, temps de
  décision, pic de mémoire, images par seconde.
- **Les mesures de référence** d'un vrai match (Brute contre Attaquante, 05/12/2026)
  sont dans `ResultatsIA/profilage.txt` : 54 images par seconde, 155 % d'un cœur
  pour tout le jeu, 332 Mo de mémoire vive au plus, 0,017 ms par décision de
  l'IA en moyenne (une image dure 19 ms).
- **Le temps de décision mesuré sans rendu 3D** est dans le tournoi
  (`ResultatsIA/tournoi_ia.csv`, colonnes `decision_ms_moy` et `decision_ms_max`).

### Le tournoi et l'entraînement (ligne de commande)

Le jeu contient aussi l'environnement d'entraînement et le tournoi, sans
image :

```bash
# Le tournoi entre les sept IA (3 000 points par rencontre, environ 6 min) :
./Build/Linux/PingPongIA.x86_64 -batchmode -nographics -tournoi 3000 -sortie tournoi_ia.csv
# Entraîner une IA (ici la Brute, 1 000 000 de points) et sa courbe d'apprentissage :
./Build/Linux/PingPongIA.x86_64 -batchmode -nographics -entrainer 1000000 -profil brutevision \
    -sortie cerveau.txt -courbe courbe.csv
```

Le tournoi écrit le classement, le score de chaque IA et
`# plus_performante;brutevision`. Sous Windows, remplacer
`./Build/Linux/PingPongIA.x86_64` par `Build\Windows\PingPongIA.exe`.

Autres options de lancement :

| Option | Effet |
| --- | --- |
| `-auto` | Lance le match tout de suite, sans menu. |
| `-mode 0\|1\|2` | IA contre IA, joueur contre IA, joueur contre joueur. |
| `-ia gauche,droite` | Les IA de chaque côté : `brutevision`, `attaquante`, `reactive`, `tempetecalme` (et les candidates de l'étude : `brute`, `polyvalente`, `prudente`). |
| `-points N`, `-manches N` | Points par manche, manches gagnantes. |
| `-vitesse x` | Vitesse du jeu (1, 2, 4…). |
| `-obstacles` | Active les obstacles. |
| `-vue 0\|1\|2\|3` | Caméra : diffusion, dynamique, joueur, dessus. |
| `-personnages G,D` | Personnages de gauche et de droite (0 à 5). |
| `-sansgenerique` | Passe le générique d'ouverture. |
| `-quitter` | Ferme le jeu à la fin du match. |
| `-sansmesures` | Masque les mesures et les statistiques au départ (pour filmer ; `Tab` les raffiche). |
| `-cerveauneuf` | L'IA part d'un cerveau vide (pour montrer une IA débutante). |

Exemple : `./Build/Linux/PingPongIA.x86_64 -auto -mode 0 -ia brutevision,attaquante -vitesse 4 -points 11 -manches 3 -quitter`.

## 3. Les IA : comment elles apprennent

Les IA du jeu sont des **IA Libres**, *model-free* au sens
confirmé par l'encadrant : elles apprennent seules par essais et erreurs, ne
connaissent ni la physique, ni les règles, ni les dimensions de la table, mais
ont accès à **toutes les actions** (`IALibre.cs`).

Elle ne reçoit que :
- ce qu'elle voit : la position et la vitesse de la balle, toutes les 0,1 s (0,05 s pour
  les IA du jeu, entraînées en ligue) ;
- son propre corps : son côté et sa raquette ;
- la récompense de l'arbitre : +1 point gagné, −1 point perdu.

Elle agit en plaçant sa raquette et en donnant directement une vitesse et un
effet à la balle (aucune visée assistée). **Aucune règle ni aucun comportement
écrit à la main** : on ne lui dit pas à qui c'est le tour, ni où se placer, ni
qu'il faut laisser rebondir la balle. Sa raquette touche la balle dès qu'elle
est à portée ; une volée est une faute que l'arbitre sanctionne, et elle
apprend seule à l'éviter. Tout est appris par **Q(λ)** : à la fin du point,
la récompense remonte toutes les décisions du point par le retour λ
(G = r + γ [(1 − λ) max Q(s′,·) + λ G′], λ = 0,6 et γ = 0,8 par seconde de
jeu ; exploration ε de 100 % à 3 %). Toutes les cases sont des grilles régulières,
aucune n'est tirée de la table ou des règles :

| Quoi | Situations × actions |
| --- | --- |
| Se placer (à chaque regard sur la balle) | 8 640 situations (où est la balle sur la longueur, sa vitesse vers elle, monte ou descend, part à gauche ou à droite, et où est sa raquette par rapport à la balle) × 45 poussées de raquette, comme à la manette (recule, reste ou avance × 5 sur la largeur × descend, reste ou monte). |
| Frapper | 432 situations (hauteur, largeur, distance, monte ou descend, vitesse d'arrivée < 4, 4-8 ou ≥ 8 m/s) × 432 coups bruts (vers l'avant de 2 à 10 m/s, ou vers l'arrière, × 6 vers le haut ou le bas × 3 sur le côté × coupé, sans effet ou lifté). |
| Servir | 5 situations × les mêmes 432 coups. |

### Quatre IA dans le jeu, sept candidates au tournoi

Le jeu propose **quatre IA** pour le mode IA contre IA : **la plus performante**
(la Brute, `brutevision`), **l'Attaquante** (forte dans certaines situations :
c'est elle qui bat le mieux un joueur au style humain, 80 % des points), la **Réactive** et
**Tempête calme**.

Pour désigner **l'IA la plus performante**, sept variantes, toutes sans modèle
(mêmes observations, mêmes coups, récompense de l'arbitre), s'affrontent dans un
tournoi. Polyvalente et Prudente sont entraînées 600 000 points contre
elles-mêmes (regard toutes les 0,1 s). Attaquante, Réactive, Brute, Brute
vision et Tempête calme sont entraînées 1 000 000 de points (regard toutes les
0,05 s), Tempête calme 600 000 points de plus. La ligue démarre au quart de l'entraînement et monte progressivement
jusqu'à la moitié des points. Elle contient les IA déjà entraînées, figées, et
deux fois le partenaire « style humain ». L'Attaquante a sa propre ligue, sans
elle-même : seule sa récompense la distingue.
Le partenaire « style humain » sert comme un joueur au clavier : court et coupé,
mi-long ou long et lifté, sur toute la largeur (avant le 05/12/2026, il servait
toujours mi-long, et un joueur gagnait des points faciles avec un service court
et coupé). L'Attaquante, la Réactive et Tempête calme ont été réentraînées avec
ces services. La Brute garde son cerveau entraîné avant ce changement : elle
gagne 68,6 % des points contre le nouveau partenaire (tournoi du 08/12/2026).
Le 08/12/2026, trois corrections ont été ajoutées, toutes sans règle de jeu :
- **en match**, si l'IA tombe sur une situation qu'elle n'a jamais vue, elle
  reprend la meilleure action qu'elle a apprise dans la situation déjà vue la plus
  proche (avant : un coup tiré au hasard parmi les 432) ;
- **le partenaire « style humain »** smashe surtout les balles hautes et vise
  jusqu'au bord de la table (±0,58 m au lieu de ±0,45 m) ;
- **pour les prochains entraînements**, le serveur se décale avant de servir
  (positions variées), la ligue démarre à 10 % de l'entraînement au lieu du quart,
  et l'exploration décroît plus lentement. Les cerveaux livrés ont été entraînés
  avant ce changement (ligue au quart).

Sans réentraînement, leur effet mesuré est faible : la Brute passe de 0,748 à
0,750. Tournoi du 08/12/2026 (score) : Brute 0,750, Réactive 0,709, Tempête calme
0,707, Brute sans vision 0,699, Attaquante 0,670, Prudente 0,416, Polyvalente
0,298. La Brute du jeu gagne 64,3 % de ses points et bat en face à face la
Réactive (56,0 %), Tempête calme (55,6 %) et la Brute sans vision (56,1 %).

| IA | Méthode | Particularité |
| --- | --- | --- |
| Polyvalente | Q(λ) | la référence (regard toutes les 0,1 s) |
| Attaquante | Q(λ) + bonus + ligue | spécialisée, tous les coups permis : un point joué sur un coup rapide ou lifté compte plus, gagné ou perdu (bonus 0,6, `-bonus x`) ; la meilleure contre le style humain (80 %) |
| Prudente | SARSA(λ) | apprend du coup réellement joué : un peu moins de fautes par frappe que la Polyvalente (4,1 % contre 4,6 %), qu'elle bat (54 %) |
| Réactive | Q(λ) + ligue | regard toutes les 0,05 s, et entraînée contre elle-même puis aussi contre les trois IA ci-dessus figées et un partenaire « style humain » (robot lanceur de l'environnement qui frappe comme le joueur du jeu) |
| Brute sans vision | Q(λ) + ligue | étude : enjeu du point plus fort après un coup agressif ou un service (symétrique), sauf si l'adversaire a renvoyé la balle |
| Brute | Q(λ) + ligue | la Brute, qui voit aussi la vitesse de la balle et se souvient si elle a rebondi de son côté |
| Tempête calme | Q(λ) + ligue | bonus d'ace au service et de finition propre en échange (symétriques) |

Le classement suit le compromis demandé entre taux de victoire et temps de
réaction : `score = 0,7 × taux de victoire + 0,3 × (réaction la plus rapide / sa réaction)`.
Résultats du tournoi (`ResultatsIA/tournoi_ia.csv`, 3 000 points par rencontre) :

| Rang | IA | Points gagnés | Réaction | Score | Contre le style humain |
| ---: | --- | ---: | ---: | ---: | ---: |
| 1 | **Brute** (la plus performante) | 64,3 % | 50 ms | **0,750** | 68,6 % |
| 2 | Réactive | 58,4 % | 50 ms | 0,709 | 66,7 % |
| 3 | Tempête calme | 58,2 % | 50 ms | 0,707 | 68,0 % |
| 4 | Brute sans vision (étude) | 57,1 % | 50 ms | 0,699 | 73,2 % |
| 5 | **Attaquante** (la spécialisée) | 52,8 % | 50 ms | 0,670 | **79,5 %** |
| 6 | Prudente | 38,0 % | 100 ms | 0,416 | 14,3 % |
| 7 | Polyvalente | 21,2 % | 100 ms | 0,298 | 22,1 % |

Le même fichier donne les face-à-face, et le bloc `# situations` donne les
coups gagnants et les fautes selon la hauteur de la balle. Pour refaire le
tournoi ou entraîner une IA :

```bash
./Build/Linux/PingPongIA.x86_64 -batchmode -nographics -tournoi 3000 -sortie tournoi_ia.csv
./Build/Linux/PingPongIA.x86_64 -batchmode -nographics -entrainer 1000000 -profil attaquante -bonus 0.6 -sortie cerveau.txt
./Build/Linux/PingPongIA.x86_64 -batchmode -nographics -entrainer 1000000 -profil reactive -sortie cerveau.txt   # ligue dès 10 %, progressive
```

**Entraînement.** Un environnement d'entraînement (comme un « gym »)
rejoue très vite, sans image, des dizaines de milliers de points de l'IA
contre elle-même, avec la même physique, les mêmes règles et le même
mouvement de raquette que le jeu :

```bash
./Build/Linux/PingPongIA.x86_64 -batchmode -nographics -entrainer 300000 \
    -sortie cerveau.txt -courbe courbe.csv
```

Le cerveau entraîné est livré avec le jeu (`Assets/Resources/CerveauIALibre.txt`)
et la courbe d'apprentissage est dans `ResultatsIA/courbe_polyvalente.csv`.
En match, l'IA joue ce qu'elle a appris à l'entraînement, sans exploration au
hasard et sans modifier son cerveau (comme au tournoi) ; `-cerveauneuf` la fait
partir d'un cerveau vide (pour montrer un débutant).

**Résultats** (Polyvalente, 600 000 points contre elle-même, environ 20 minutes
sur un PC ordinaire, moyennes par tranche de 1 000 points) :

| Points joués | Exploration | Services réussis | Balles touchées | Coups dans la table | Volées |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 10 000 | 84 % | 17 % | 32 % | 10 % | 2,7 % |
| 50 000 | 43 % | 56 % | 64 % | 53 % | 3,0 % |
| 100 000 | 18 % | 75 % | 63 % | 68 % | 5,0 % |
| 200 000 | 3 % | 97 % | 79 % | 81 % | 4,7 % |
| 300 000 | 3 % | 97 % | 96 % | 92 % | 3,0 % |
| 600 000 | 3 % | 97 % | 96 % | 93 % | 4,1 % |

Au début, l'IA joue au hasard : elle rate ses services et presque tous ses
coups. À la fin, elle a découvert seule les règles qui comptent pour elle :
services valables, balle laissée rebondir, coups dans la table. Selon le
profil, elle touche de 96 à 99 % des balles en fin d'entraînement. Les
chiffres ne comptent que les coups de l'IA qui apprend, pas ceux des
adversaires figés de la ligue.

## 4. Ce que fait le jeu

- Table, filet et balle aux dimensions officielles ; arène, gradins, public
  animé, néons, post-traitement (bloom), traînée de balle, étincelles, ondes
  de choc, ralenti sur les points, sons synthétisés.
- Physique en unités SI : gravité, frottement de l'air, effet Magnus,
  rebonds sur la table, le filet et le sol.
- Règles du tennis de table (ITTF) : premier serveur tiré au sort ; service
  lancé verticalement d'au moins 16 cm (environ 20 cm) depuis derrière la
  ligne de fond, frappé en redescendant, avec deux rebonds ; « let » ; un seul
  rebond par camp ; pas de volée ; deux services chacun, puis un seul à partir
  de 10-10 ; deux points d'écart ; celui qui a servi en premier une manche
  reçoit en premier la suivante ; formats officiels (2, 3 ou 4 manches
  gagnantes).
- **Annonce de chaque point** : « Ace ! » (service que l'adversaire ne touche
  pas), « Amorti gagnant ! » (balle courte, premier rebond à moins de 45 cm du
  filet, que l'adversaire ne reprend pas), « Coup gagnant », ou la faute
  (« Balle dehors », « Dans le filet », « Volée », « Faute de service »).
- **Changement de côté** : après chaque manche (après la serviette), et dans
  la manche décisive dès qu'un joueur atteint 5 points, les deux joueurs
  traversent à pied jusqu'à l'autre bout de la table, chacun dans son couloir.
  Chacun garde son score, ses manches, ses statistiques, sa couleur, ses
  touches ou son IA (avec ce qu'elle a appris) et son tour de service.
- Menu complet : Match, Démonstration IA, Options, Aide, Quitter.
- Écran de sélection : pour chaque côté, on choisit le personnage (six
  joueurs de légende, modèles 3D humains réalistes et animés), le pilote
  (joueur ou IA Libre) et la couleur (huit couleurs ; elle teinte
  la raquette, l'anneau au sol, les néons de l'arène et le tableau de score).
  Le personnage choisi fait son numéro : danse sous un projecteur, gros plan
  de la caméra, ses supporters se lèvent.
- Public réaliste d'environ 300 supporters. Chaque moitié de salle soutient
  le joueur de son côté : elle se lève et agite ses bâtons lumineux quand
  son favori marque, et fait la fête quand il gagne le match.
- Trois modes : IA contre IA, joueur contre IA, joueur contre joueur.
- Option « obstacles » : deux sphères flottent au-dessus du filet et
  dévient la balle (règle ajoutée pour compliquer le jeu).

  ![Les obstacles : deux sphères au-dessus du filet](Captures/obstacles.jpg)

- Mesures affichées en direct : images par seconde, processeur, mémoire vive du
  processus (et son pic), temps de décision et de réaction de l'IA, son expérience
  (points vécus, taux d'exploration, placements essayés), statistiques
  du match.
- **Le joueur a la main** : c'est lui qui sert (`Espace`) et qui frappe. Dans
  OPTIONS, la ligne FRAPPE permet de revenir à la frappe automatique. Dans les
  deux cas, la balle ne touche sa raquette qu'après avoir rebondi de son côté :
  pas de volée involontaire.
- **Tout se pilote au clavier ou à la manette**, menus compris (cadre doré
  autour du bouton sélectionné).
- **Générique d'ouverture** (`Generique.cs`) après le logo Unity : projet
  ENSISA, étudiants et encadrant. Une touche le passe ; `-sansgenerique` le
  supprime.
- **Shows** (`EffetsShow.cs`) : chaque personnage a ses effets quand on le
  choisit et quand il gagne (cœurs, flammes, orage, étoiles, virtualisation).
- **Speaker** (`AnnonceurVocal.cs`, clips dans `Resources/Voix`) : il annonce
  le service, le score de chaque manche et le vainqueur. Voix de synthèse
  hors ligne (Piper, `fr_FR-siwis-medium`, 44,1 kHz). Le match attend la fin
  d'une annonce avant de servir. Entre deux manches, chaque joueur va à sa
  chaise et s'essuie le visage avec sa serviette (`Personnage.Pause`).
- **Un seul mode de jeu, le même pour tous** : il n'y a plus de difficulté
  Facile / Normal / Difficile. Le joueur humain et l'IA ont **la même
  raquette** (portée 0,30 m, vitesse 5 m/s, accélération 60 m/s², balle
  limitée à 10 m/s, voir `ConfigJeu.cs`) et **les mêmes règles** (une volée
  est une faute pour tout le monde). Le joueur déplace lui-même sa raquette
  (seule la hauteur suit la balle) ; le jeu ne joue jamais à sa place.
- **Caméras** (touche C, ou `-vue 0|1|2|3`) : diffusion, dynamique, joueur,
  dessus. Toutes en plongée pour voir la profondeur de la table.
- **Pas d'aide au joueur** : plus d'anneau qui montre où va la balle, plus
  de frappe tardive. `-essaihumain` simule un joueur humain imparfait et
  affiche la part de balles renvoyées (`ESSAI_HUMAIN` dans le journal).
- **Tenues de tennis** : tous les joueurs portent une tenue de tennis
  (haut technique, short ou jupe, chaussettes blanches, baskets, poignets
  éponge), sans aucune marque ; Mina et Sofia en débardeur dos nageur.
  Becker, Sofia et Léo portent une visière de tennis (dessus ouvert), et
  Mina et Sofia, dont les modèles ont des talons ou des ballerines, des
  baskets modelées sur leur pied : visières et baskets sont fabriquées et
  ajustées à chaque joueur par `Personnage.cs` (`AvecVisiere`, `AvecBaskets`).
  Les modèles en pantalon long (Mamadou, Becker, Sofia) ont les jambes
  affinées en jambes nues sous l'ourlet du short (`AvecShort`), et le haut de
  Mina n'a plus sa lanière de taille (`SansCeinture`). Les textures des
  tenues sont dans `Assets/Humains/Textures/`.
- **Fluidité** : si l'affichage passe sous 50 images/s, la finesse du rendu
  3D baisse automatiquement (l'interface reste nette).

## 5. Organisation du projet

| Dossier ou fichier | Ce qu'il contient |
|---|---|
| `README.md` | Ce fichier. |
| `Build/` | Le jeu construit, prêt à lancer (`Linux/`, `Windows/`). |
| `build_linux.sh` | Reconstruit le jeu (`bash build_linux.sh tous` : Linux et Windows, dans `Build/`). |
| `Assets/Scripts/ENSISA/Jeu/` | Les règles, l'arbitre, la physique de la balle, les raquettes, les commandes du joueur, le point d'entrée (`AssembleurJeu.cs`). |
| `Assets/Scripts/ENSISA/IA/` | Les IA : `JoueurIA.cs` (ce que toute IA doit faire), `IALibre.cs` (Q(λ), profils, entraînement, tournoi), `IABrute.cs`, `IABruteVision.cs`, `IATempeteCalme.cs`, `ControleurIA.cs` (branche une IA sur une raquette), `IAModele.cs` (modèle pour ajouter une IA). |
| `Assets/Scripts/ENSISA/Decor/`, `Son/`, `Interface/` | L'arène, la caméra, les personnages, les sons, les menus et l'affichage. |
| `Assets/Editor/` | Les outils de l'éditeur : construction, fenêtre « Entraîner et comparer les IA », préparation des humains. |
| `Assets/Resources/` | Les cerveaux entraînés des IA (`CerveauIA*.txt`), les voix et les humains préparés. |
| `Assets/Humains/` | Les modèles 3D, animations et textures des joueurs (Rocketbox). |
| `Assets/Scenes/JeuPingPong.unity` | La scène du jeu. |
| `Packages/`, `ProjectSettings/`, `Assets/Settings/` | Les réglages Unity et du rendu (URP). |
| `ResultatsIA/` | Le tournoi, les courbes d'apprentissage, le profilage et les journaux d'entraînement. |
| `Captures/` | Les captures d'écran de ce fichier. |

Chaque dossier contient un fichier `LISEZMOI.md` qui détaille son contenu.

## 6. Architecture

Tout est construit par le code, dans `Assets/Scripts/ENSISA/`. Les scripts sont rangés
en `Jeu/`, `IA/`, `Decor/`, `Son/` et `Interface/`. La scène Unity ne contient
qu'un objet, `AssembleurJeu`.

| Fichier | Rôle |
| --- | --- |
| `ConfigJeu.cs` | Constantes (dimensions, physique, règles) et réglages de la partie. |
| `SimulateurBalle.cs` | Modèle physique pur : pas de temps, collisions, prévision d'interception, calcul de tir et de service. |
| `PhysiqueBalle.cs` | La balle du jeu : avance avec le simulateur, détecte frappes et obstacles. |
| `Raquette.cs` | Déplacement à vitesse limitée, visuel, animation. |
| `IALibre.cs` | L'IA Libre : son cerveau (Q(λ) : placement, frappe, service ; sauvegarde), le joueur qui l'incarne, et l'environnement d'entraînement. |
| `ControleurIA.cs` | Branche l'IA Libre sur une raquette : observations, coups, récompenses, temps de décision. |
| `ControleurJoueur.cs` | Commandes clavier et souris. |
| `GestionnaireMatch.cs` | L'arbitre : règles, score, manches, statistiques. |
| `ObstacleFlottant.cs` | Les obstacles. |
| `ConstructeurScene.cs` | Table, arène, public, lumières, post-traitement. |
| `ControleurCamera.cs` | Vues, suivi de la balle, tremblement. |
| `EffetsSecondaires.cs` | Particules, ralenti, sons synthétisés. |
| `Personnage.cs` | Les six joueurs (Mina, Mamadou, Becker, Sofia, Léa, Léo) : modèle 3D animé, raquette tenue dans la main droite (doigts refermés sur le manche, bras guidé par cinématique inverse), position de garde, réactions, numéro de présentation. |
| `Editor/PreparationHumains.cs` | Import des modèles humains, matériaux, animations, poses figées et allégées des supporters. |
| `OutilsUI.cs`, `InterfaceJeu.cs`, `MenuAccueil.cs` | Interface. |
| `FabriqueMateriau.cs` | Matériaux et textures générés. |
| `AssembleurJeu.cs` | Point d'entrée : crée et relie tout. |

## 7. Licence et provenance

Code sous licence MIT. Le projet Unity de départ est
[re-xandria/cyberpunk-pong](https://github.com/re-xandria/cyberpunk-pong)
(MIT) : il ne reste de lui que le réglage URP du projet (`Assets/Settings/`). La police Comfortaa est sous licence SIL Open Font
License. Tout le reste (décor, effets, sons, interface) est généré par le
code de ce dépôt.

## 8. Modèles humains

Les joueurs et les supporters viennent de la bibliothèque
[Microsoft Rocketbox](https://github.com/microsoft/Microsoft-Rocketbox)
(licence MIT, copie dans `Assets/Humains/LICENCE-Rocketbox.md`). Les textures
ont été réduites et converties en JPG/PNG. Les animations (attente, joie,
danse, position assise) viennent de la même bibliothèque.
