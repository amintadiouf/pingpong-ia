using UnityEngine;

namespace PingPongIA
{
    /// <summary>Un coup du joueur humain : où viser, à quelle vitesse, avec quel effet.</summary>
    public struct Coup
    {
        /// <summary>Profondeur visée dans le camp adverse (0 = près du filet, 1 = fond de table).</summary>
        public float profondeur;
        /// <summary>Position visée sur la largeur de la table, en mètres.</summary>
        public float z;
        /// <summary>Vitesse horizontale de la balle, en m/s.</summary>
        public float vitesse;
        /// <summary>Effet lifté, en rad/s.</summary>
        public float lift;
        /// <summary>Effet latéral, en rad/s.</summary>
        public float effetCote;
    }

    /// <summary>
    /// Pilote une raquette au clavier, à la souris ou à la manette (voir
    /// <see cref="Entrees"/>). Le joueur a la main sur tout :
    ///   - il déplace sa raquette dans les deux directions (les touches
    ///     suivent ce qu'on voit à l'écran, quelle que soit la caméra) ;
    ///   - il sert quand il le décide (touche de frappe) ;
    ///   - il frappe en appuyant sur la touche de frappe, ou de smash, au
    ///     moment où la balle arrive ; la direction tenue à cet instant
    ///     oriente le coup.
    /// AIDES propres au joueur humain (l'IA n'en a aucune, c'est voulu : elle
    /// est « sans modèle » et apprend tout) :
    ///   - la hauteur de la raquette suit la balle automatiquement (simulateur) ;
    ///   - la visée est assistée : il choisit une direction, le jeu calcule la
    ///     vitesse qui envoie la balle sur la table adverse (voir Tirer/Servir).
    /// En échange, il doit appuyer au bon moment pour frapper (sauf option
    /// « frappe automatique »), alors que l'IA frappe dès que la balle est à portée.
    /// </summary>
    public class ControleurJoueur : MonoBehaviour, IPiloteRaquette
    {
        public enum Commandes
        {
            Solo,      // flèches ou ZQSD, souris, Espace, toutes les manettes
            Gauche,    // ZQSD, Espace, Maj gauche, manette 1
            Droite     // flèches, Entrée, Maj droite, manette 2
        }

        /// <summary>Vitesse de déplacement de la raquette (m/s) et accélération (m/s²) : les mêmes que l'IA.</summary>
        private const float VITESSE = ConfigJeu.VITESSE_RAQUETTE;
        private const float ACCELERATION = ConfigJeu.ACCELERATION_RAQUETTE;
        /// <summary>Durée pendant laquelle un appui « frappe » reste valable (s).</summary>
        private const float FENETRE_FRAPPE = 0.42f;
        /// <summary>Imprécision du coup humain (multiplie la dispersion de base). Le partenaire d'entraînement utilise la même.</summary>
        public const float FACTEUR_DISPERSION = 2.0f;
        /// <summary>Portée de la raquette : la même que l'IA, à toutes les difficultés.</summary>
        private const float PORTEE = ConfigJeu.PORTEE_RAQUETTE;

        /// <summary>Essai automatique (option -essaifrappe) : la raquette se place seule, on ne teste que la touche de frappe.</summary>
        public static bool essaiPlacement;

        /// <summary>
        /// Essai automatique (option -essaihumain) : un joueur humain simulé,
        /// avec ses défauts (réaction 0,25 s, erreur de jugement, vitesse du
        /// clavier, frappe imprécise de ±0,12 s). Sert à mesurer la part des
        /// balles qu'un humain arrive à renvoyer.
        /// </summary>
        public static bool essaiHumain;
        /// <summary>
        /// Démonstration (option -essaidemo, pour la vidéo) : le joueur simulé
        /// utilise tour à tour toutes les commandes du clavier. Au service :
        /// court et coupé sur un côté (pour l'ace), long, puis de l'autre côté.
        /// En échange : coup normal, coup appuyé (vers le filet), amorti (vers
        /// soi), sur les côtés, et smash (touche Maj) sur les balles hautes. Il
        /// tient la direction jusqu'à la frappe, comme au clavier, et note chaque
        /// coup dans le journal (DEMO_COUP) avec l'heure, pour les sous-titres.
        /// </summary>
        public static bool essaiDemo;
        /// <summary>
        /// Niveau du joueur simulé (options -joueurfort = 1 ou -niveaujoueur 0..1, pour la vidéo) :
        /// 0 = joueur normal (réaction 0,25 s, jugement ±15-20 cm, frappe ±0,12 s) ;
        /// 1 = joueur appliqué (réaction 0,12 s, jugement ±4-5 cm, frappe ±0,03 s).
        /// </summary>
        public static float niveauJoueur;
        private static float Niv(float normal, float fort) => Mathf.Lerp(normal, fort, niveauJoueur);
        private static float ReactionEssai => Niv(0.25f, 0.12f);
        private static readonly Vector2[] DEMO_SERVICES =
            { new Vector2(-0.7f, -0.7f), new Vector2(0f, 1f), new Vector2(0.7f, -0.7f), Vector2.zero };
        private static readonly string[] DEMO_NOMS_SERVICES =
            { "service court coupé à gauche", "service long", "service court coupé à droite", "service mi-long" };
        private static readonly Vector2[] DEMO_COUPS =
            { Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, -1f), new Vector2(-0.7f, 0.7f), new Vector2(0.7f, -0.7f) };
        private static readonly string[] DEMO_NOMS_COUPS =
            { "coup normal", "coup appuyé", "amorti", "coup appuyé à gauche", "amorti à droite" };
        private int _demoService, _demoCoup;
        private Vector2 _demoIntention;
        private float _demoTenue;
        private bool _demoSmash;
        private static int _essaiBalles, _essaiRenvois;
        private System.Random _essaiAlea = new System.Random(12);
        private float _essaiChrono, _essaiZ, _essaiX, _essaiMoment;
        private bool _essaiSuivi, _essaiArme;
        private float _essaiDmin = 9f, _essaiDy, _essaiDz, _essaiDx;
        private float _essaiImpact = -1f;   // instant prévu de l'impact (Time.time)
        private bool _essaiPret;
        private int _essaiRenvoisAvant;

        public Raquette raquette;
        public PhysiqueBalle balle;
        public GestionnaireMatch arbitre;
        public Commandes commandes = Commandes.Solo;

        private Vector3 _position;     // x et z voulus de la raquette
        private Vector3 _vitesse;
        private Vector3 _visee;        // direction tenue, dans le repère du terrain
        private bool _smash;
        private bool _souris;
        private Vector3 _positionSouris;
        private Camera _camera;
        // Dernière prédiction valable. Après le rebond dans notre camp, le
        // simulateur ne trouve plus de point d'interception (il attend un
        // rebond qui a déjà eu lieu) : on garde alors la dernière, sinon la
        // raquette perdait sa hauteur et l'aide juste avant la frappe.
        private Vector3 _dernierPoint;
        private float _dernierInstant = -1f, _dernierTemps;
        // Direction donnée à la souris (déplacement récent du curseur, sur le terrain).
        private Vector3 _viseeSouris;
        // Déplacement récent du curseur (pixels), qui s'efface en 0,15 s.
        private Vector2 _gesteSouris;
        // Direction tenue au moment où il a demandé le service.
        private Vector3 _viseeService;

        public int Profil
        {
            get
            {
                return commandes == Commandes.Gauche ? Entrees.JOUEUR_1
                     : commandes == Commandes.Droite ? Entrees.JOUEUR_2 : Entrees.SOLO;
            }
        }

        private void OnEnable()
        {
            _positionSouris = Input.mousePosition;
            _souris = false;
            Recentrer();
        }

        /// <summary>
        /// Réaligne la position voulue sur la raquette (début de partie,
        /// changement de côté) : sans cela, un contrôleur resté actif ramènerait
        /// la raquette là où elle était avant.
        /// </summary>
        public void Recentrer()
        {
            _vitesse = Vector3.zero;
            _viseeSouris = Vector3.zero;
            _gesteSouris = Vector2.zero;
            _dernierInstant = -1f;
            if (raquette != null) _position = raquette.transform.position;
        }

        private void OnDisable()
        {
            if (raquette == null) return;
            raquette.frappeManuelle = false;
            raquette.attendRebond = false;
            raquette.serviceManuel = false;
            raquette.portee = ConfigJeu.PORTEE_RAQUETTE;
        }

        /// <summary>Convertit la direction de l'écran en direction sur le terrain.</summary>
        private Vector3 DirectionTerrain(Vector2 d)
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return new Vector3(d.y, 0f, -d.x);

            Vector3 avant = _camera.transform.forward;
            avant.y = 0f;
            if (avant.sqrMagnitude < 0.05f)
            {
                // Caméra à la verticale : le haut de l'écran sert d'« avant ».
                avant = _camera.transform.up;
                avant.y = 0f;
            }
            // « Haut » suit l'axe de la table le plus proche de ce que montre la
            // caméra (longueur ou largeur) : il pousse tout droit vers le filet ou
            // le long de la table, même quand la caméra tourne un peu (vue joueur
            // qui suit la raquette). Avant, les axes tournaient avec la caméra.
            avant = Mathf.Abs(avant.x) >= Mathf.Abs(avant.z)
                ? new Vector3(Mathf.Sign(avant.x), 0f, 0f)
                : new Vector3(0f, 0f, Mathf.Sign(avant.z));
            Vector3 droite = Vector3.Cross(Vector3.up, avant);
            return droite * d.x + avant * d.y;
        }

        private void Update()
        {
            if (raquette == null || balle == null || arbitre == null) return;
            if (Time.timeScale <= 0f) return;   // pause

            int profil = Profil;
            float s = ConfigJeu.Signe(raquette.cote);
            // Temps du jeu (comme la balle, la raquette et l'IA, en FixedUpdate) :
            // en vitesse x2 / x4 ou au ralenti, sa raquette suit le même temps.
            float dt = Time.deltaTime;

            // Même raquette que l'IA (vitesse, accélération, portée). Le joueur
            // la déplace lui-même sur la table ; la hauteur et la visée sont aidées
            // (voir le résumé de la classe).
            raquette.vitesseMax = ConfigJeu.VITESSE_RAQUETTE;
            raquette.acceleration = ConfigJeu.ACCELERATION_RAQUETTE;
            raquette.portee = ConfigJeu.PORTEE_RAQUETTE;
            raquette.frappeManuelle = !ReglagesPartie.frappeAuto;
            raquette.attendRebond = true;
            raquette.serviceManuel = true;

            // --- Déplacement : accélération franche, arrêt net -----------------
            Vector2 d = Entrees.Direction(profil);
            _visee = DirectionTerrain(d);
            if (essaiHumain) _visee = EssaiDirection(dt, s);
            if (essaiDemo && _demoTenue > 0f)
            {
                // Direction tenue jusqu'à la frappe, comme un joueur au clavier.
                _visee = DirectionTerrain(_demoIntention);
                _demoTenue -= dt;
            }
            if (d.sqrMagnitude > 0.01f) _souris = false;

            // Au service, le serveur reste derrière sa ligne de fond ; pendant le
            // lancer, sa raquette ne bouge plus (la balle part du point de lancer).
            bool auService = arbitre.etat == EtatMatch.AttenteService && arbitre.serveur == raquette.cote;
            bool lancer = auService && arbitre.LancerEnCours;

            // Souris : elle montre l'endroit du terrain où mettre la raquette
            // (largeur ET profondeur), quelle que soit la vue : le point visé sur
            // le plan de la table, ramené dans son camp plus bas.
            Vector3 vitesseVoulue = _visee * VITESSE;
            bool solo = commandes == Commandes.Solo && d.sqrMagnitude <= 0.01f;
            Vector2 deplacement = (Vector2)Input.mousePosition - (Vector2)_positionSouris;
            if (solo && deplacement.sqrMagnitude > 9f) _souris = true;
            if (solo && _souris && !lancer)
            {
                if (_camera == null) _camera = Camera.main;
                if (_camera != null)
                {
                    Ray rayon = _camera.ScreenPointToRay(Input.mousePosition);
                    if (rayon.direction.y < -1e-3f)
                    {
                        // La raquette va vers le point montré avec la MÊME vitesse et la
                        // même accélération qu'au clavier (et que l'IA). Avant, la
                        // position voulue sautait au curseur sans limite : elle n'était
                        // plus celle de la raquette (limitée à 5 m/s), et l'avance de
                        // la cible (_vitesse / 14) valait zéro.
                        Vector3 sol = rayon.origin + rayon.direction * ((ConfigJeu.HAUTEUR_TABLE - rayon.origin.y) / rayon.direction.y);
                        Vector3 versSol = new Vector3(sol.x - _position.x, 0f, sol.z - _position.z);
                        vitesseVoulue = Vector3.ClampMagnitude(versSol * 14f, VITESSE);
                    }
                }
                // La souris oriente aussi les coups : un petit geste du curseur JUSTE
                // avant la frappe (son déplacement des 0,15 dernières secondes). Avant,
                // la direction du dernier déplacement restait gardée jusqu'au coup :
                // reculer pour aller chercher une balle longue donnait un amorti, suivre
                // la balle sur le côté visait la ligne de côté.
                _gesteSouris = _gesteSouris * Mathf.Exp(-dt / 0.15f) + deplacement;
                _viseeSouris = _gesteSouris.sqrMagnitude > 30f * 30f
                    ? DirectionTerrain(_gesteSouris.normalized) : Vector3.zero;
            }
            _positionSouris = Input.mousePosition;

            if (lancer) _vitesse = Vector3.zero;
            else
            {
                _vitesse = Vector3.MoveTowards(_vitesse, vitesseVoulue, ACCELERATION * dt);
                _position += _vitesse * dt;
            }
            float xMin = auService ? ConfigJeu.DEMI_LONGUEUR + 0.12f : ConfigJeu.X_RAQUETTE_MIN;
            Vector3 voulue = _position;
            _position.x = s * Mathf.Clamp(_position.x * s, xMin, ConfigJeu.X_RAQUETTE_MAX);
            _position.z = Mathf.Clamp(_position.z, -ConfigJeu.Z_RAQUETTE_MAX, ConfigJeu.Z_RAQUETTE_MAX);
            // Contre un bord, la vitesse vers ce bord tombe à zéro : avant, elle
            // restait à 5 m/s (demi-tour retardé, cible poussée hors limites).
            if (voulue.x != _position.x) _vitesse.x = 0f;
            if (voulue.z != _position.z) _vitesse.z = 0f;

            // --- Hauteur : elle suit la balle qui arrive -------------------------
            Vector3 cible = _position;
            cible.y = ConfigJeu.Y_RAQUETTE_REPOS;
            bool pourMoi = arbitre.etat == EtatMatch.EnCours && !balle.Tenue &&
                           arbitre.DernierFrappeur != raquette.cote;
            bool vue = false;
            Vector3 point = Vector3.zero;
            float temps = 0f;
            if (pourMoi && SimulateurBalle.PredireInterception(balle.Etat, raquette.cote, Mathf.Abs(_position.x),
                                                               out point, out temps, arbitre.ARebondiChez(raquette.cote)))
            {
                vue = true;
                _dernierPoint = point;
                _dernierTemps = temps;
                _dernierInstant = Time.time;
            }
            else if (pourMoi && _dernierInstant >= 0f && Time.time - _dernierInstant < _dernierTemps + 0.15f)
            {
                vue = true;
                point = _dernierPoint;
                temps = Mathf.Max(0f, _dernierTemps - (Time.time - _dernierInstant));
            }
            if (!pourMoi) _dernierInstant = -1f;
            if (!vue && pourMoi && arbitre.ARebondiChez(raquette.cote))
            {
                // Après le rebond chez lui (ou un obstacle), si la prédiction ne
                // trouve plus de point : la raquette suit la hauteur de la balle
                // au lieu de retomber au repos.
                vue = true;
                point = new Vector3(_position.x, Mathf.Clamp(balle.Position.y, ConfigJeu.Y_RAQUETTE_MIN, ConfigJeu.Y_RAQUETTE_MAX), balle.Position.z);
                temps = 0f;
            }
            if (vue)
            {
                cible.y = point.y;
                // Le joueur place lui-même sa raquette ; aucun anneau ne lui
                // montre où va la balle (l'IA n'a pas cette information non plus).
                if (essaiPlacement) { _position.z = point.z; cible.z = point.z; }
            }
            // Anticipation : la raquette (Raquette.FixedUpdate) suit sa cible avec
            // un gain de 14 /s ; sans cette avance, elle traînait v / 14 derrière la
            // position voulue (36 cm à 5 m/s), un retard que l'IA n'a pas.
            cible.x += _vitesse.x / 14f;
            cible.z += _vitesse.z / 14f;
            raquette.Cible = cible;

            // --- Frappe et service ----------------------------------------------
            bool frappe = Entrees.Frappe(profil);
            bool smash = Entrees.Smash(profil);
            // Maj tenu + Espace : smash (avant, l'appui sur Espace remettait le smash à faux).
            bool smashTenu = !essaiHumain && Entrees.SmashMaintenu(profil);
            if (essaiHumain) frappe = EssaiFrappe(auService, vue, temps);
            if (essaiDemo && frappe && _demoSmash) { smash = true; _demoSmash = false; }
            if (frappe || smash)
            {
                if (auService)
                {
                    if (!arbitre.LancerEnCours) _viseeService = Visee;   // direction tenue à l'appui
                    raquette.serviceDemande = true;
                }
                else
                {
                    _smash = smash || smashTenu;
                    // Plus de « frappe tardive » à 0,45-0,60 m : elle donnait au joueur
                    // une portée plus grande que celle de l'IA. La balle n'est touchée
                    // que si elle passe à portée de raquette, comme pour l'IA.
                    raquette.Armer(FENETRE_FRAPPE);
                }
            }
        }

        /// <summary>Direction qui oriente le coup : celle tenue au clavier/manette, sinon celle de la souris.</summary>
        private Vector3 Visee
        {
            get { return _visee.sqrMagnitude > 0.01f || !_souris ? _visee : _viseeSouris; }
        }

        private float Gauss()
        {
            double u = 1.0 - _essaiAlea.NextDouble(), v = _essaiAlea.NextDouble();
            return (float)(System.Math.Sqrt(-2.0 * System.Math.Log(u)) * System.Math.Cos(2.0 * System.Math.PI * v));
        }

        /// <summary>Le joueur simulé va vers l'endroit où il croit que la balle arrive.</summary>
        private Vector3 EssaiDirection(float dt, float s)
        {
            bool pourMoi = arbitre.etat == EtatMatch.EnCours && !balle.Tenue && arbitre.DernierFrappeur != raquette.cote;
            if (!pourMoi)
            {
                if (_essaiSuivi && raquette != null)
                {
                    _essaiSuivi = false;
                    Debug.Log("ESSAI_BALLE renvoyee=" + (_essaiRenvois > _essaiRenvoisAvant) +
                              " dmin=" + _essaiDmin.ToString("F2") + " dx=" + _essaiDx.ToString("F2") +
                              " dy=" + _essaiDy.ToString("F2") + " dz=" + _essaiDz.ToString("F2") +
                              " arme=" + _essaiPret + " appui=" + _essaiArme + " moment=" + _essaiMoment.ToString("F2"));
                }
                _essaiChrono = 0f;
                // Entre deux balles, il revient au centre de sa largeur, comme un joueur.
                return Mathf.Abs(_position.z) > 0.12f ? new Vector3(0f, 0f, -Mathf.Sign(_position.z)) : Vector3.zero;
            }
            // Mesure : au plus près, où était la balle par rapport à la raquette ?
            Vector3 ecart = balle.Position - raquette.transform.position;
            if (ecart.magnitude < _essaiDmin)
            {
                _essaiDmin = ecart.magnitude;
                _essaiDx = ecart.x; _essaiDy = ecart.y; _essaiDz = ecart.z;
                _essaiPret = raquette.PretAFrapper;
            }
            if (!_essaiSuivi)
            {
                _essaiSuivi = true;
                _essaiArme = false;
                _essaiDmin = 9f;
                _essaiImpact = -1f;
                _essaiRenvoisAvant = _essaiRenvois;
                _essaiBalles++;
                _essaiMoment = Niv(0.12f, 0.06f) + Gauss() * Niv(0.12f, 0.03f);   // instant de frappe visé (avant l'impact)
            }
            _essaiChrono += dt;
            if (_essaiChrono < ReactionEssai) return Vector3.zero;   // temps de réaction

            // Il réévalue sa cible 4 fois par seconde, avec une erreur de jugement.
            Vector3 point; float temps;
            if (Mathf.Repeat(_essaiChrono, Niv(0.25f, 0.1f)) < dt &&
                SimulateurBalle.PredireInterception(balle.Etat, raquette.cote, Mathf.Abs(_position.x), out point, out temps))
            {
                _essaiZ = point.z + Gauss() * Niv(0.15f, 0.04f);
                _essaiX = point.x + Gauss() * Niv(0.20f, 0.05f);
            }
            Vector3 dir = Vector3.zero;
            if (Mathf.Abs(_essaiZ - _position.z) > 0.04f) dir.z = Mathf.Sign(_essaiZ - _position.z);
            if (Mathf.Abs(_essaiX - _position.x) > 0.06f) dir.x = Mathf.Sign(_essaiX - _position.x);
            return dir.normalized;
        }

        /// <summary>Le joueur simulé appuie sur « frappe » un peu avant ou après le bon moment.</summary>
        private bool EssaiFrappe(bool auService, bool vue, float temps)
        {
            if (auService)
            {
                if (Random.value >= 0.02f) return false;
                if (essaiDemo)
                {
                    int k = _demoService++ % DEMO_SERVICES.Length;
                    _visee = DirectionTerrain(DEMO_SERVICES[k]);   // direction tenue à l'appui
                    Debug.Log("DEMO_COUP " + DEMO_NOMS_SERVICES[k] + " heure=" + System.DateTime.Now.ToString("HH:mm:ss.fff"));
                }
                return true;
            }
            if (!_essaiSuivi || _essaiArme || _essaiChrono < ReactionEssai) return false;
            // Instant prévu de l'impact (gardé même quand la balle a passé la raquette).
            if (vue && temps > 0.02f) _essaiImpact = Time.time + temps;
            if (_essaiImpact < 0f) return false;
            // Il appuie à « impact - moment » : avant si moment > 0, après s'il est en retard.
            if (Time.time >= _essaiImpact - _essaiMoment)
            {
                _essaiArme = true;
                if (essaiDemo)
                {
                    // Balle haute : smash ; sinon, le coup suivant de la liste.
                    _demoSmash = balle.Position.y > ConfigJeu.HAUTEUR_TABLE + 0.38f;
                    int k = _demoCoup++ % DEMO_COUPS.Length;
                    _demoIntention = _demoSmash ? new Vector2(0f, 1f) : DEMO_COUPS[k];
                    _demoTenue = FENETRE_FRAPPE + 0.1f;
                    Debug.Log("DEMO_COUP " + (_demoSmash ? "smash" : DEMO_NOMS_COUPS[k]) +
                              " heure=" + System.DateTime.Now.ToString("HH:mm:ss.fff"));
                }
                return true;
            }
            return false;
        }

        /// <summary>Compte les renvois réussis du joueur simulé.</summary>
        public static void EssaiCompterRenvoi() { if (essaiHumain) _essaiRenvois++; }

        public static string EssaiBilan()
        {
            return "ESSAI_HUMAIN balles=" + _essaiBalles + " renvois=" + _essaiRenvois +
                   " taux=" + (_essaiBalles > 0 ? (100f * _essaiRenvois / _essaiBalles).ToString("F0") : "-") + "%";
        }

        public void CalculerFrappe(EtatBalle etat, out Vector3 v, out Vector3 w)
        {
            // La direction tenue oriente le coup ; une balle prise sur le bord
            // de la raquette part un peu de ce côté.
            float ecart = etat.p.z - raquette.transform.position.z;
            float s = ConfigJeu.Signe(raquette.cote);
            Vector3 visee = Visee;
            // Smash : touche de smash, en frappe manuelle comme en frappe automatique.
            bool smash = _smash;
            float pousse = Mathf.Clamp(-visee.x * s, -1f, 1f);
            float dispersionBase;
            Coup coup = CoupHumain(pousse, smash, etat.v.magnitude, out dispersionBase);
            // Visée latérale modérée : courir vers le bord en frappant ne doit pas
            // envoyer la balle dehors. L'écart (balle prise sur le bord de la
            // raquette) ne pousse plus qu'un peu de son côté : il s'ajoutait à la
            // direction tenue pour courir. (Avant : écart × 1,2 et ±0,55 m, et
            // encore avant écart × 2,2 ; mesuré en courant vers le bord : 87 % des
            // coups normaux dans la table, 96 % maintenant.)
            coup.z = Mathf.Clamp(visee.z * 0.45f + ecart * 0.6f, -0.50f, 0.50f);
            // Imprécision du coup : elle grandit quand la balle est prise loin du
            // centre de la raquette (on peut faire faute).
            float dispersion = (dispersionBase + Mathf.Abs(ecart) * 0.25f) * FACTEUR_DISPERSION;
            _smash = false;
            _viseeSouris = Vector3.zero;
            EssaiCompterRenvoi();

            // Tirer respecte déjà la limite de vitesse de balle de l'IA (10 m/s) en
            // recalculant l'angle ; la limite ci-dessous ne sert que de garde-fou.
            Tirer(etat.p, raquette.cote, coup, dispersion, out v, out w);
            v = Vector3.ClampMagnitude(v, ConfigJeu.VITESSE_COUP_MAX);
        }

        /// <summary>
        /// Le coup d'un joueur humain selon la direction tenue à la frappe
        /// (<paramref name="pousse"/> : −1 vers soi, +1 vers le filet), aussi
        /// utilisé par le partenaire « style humain » de l'entraînement :
        ///   nettement vers soi : amorti coupé, lent et court (4,2 à 5,5 m/s) ;
        ///   rien ou presque : coup normal lifté (6 à 7,5 m/s) ;
        ///   vers le filet : coup appuyé, long et plus lifté (7,5 à 8,5 m/s) ;
        ///   smash : aussi vite que permis (10 m/s), plus imprécis.
        /// Une balle qui arrive vite (> 8 m/s) et qu'on amortit repart encore
        /// plus lentement : la raquette « absorbe ». (Avant : 6,8 à 9,2 m/s
        /// quoi qu'on fasse ; on ne pouvait pas casser le rythme.)
        /// </summary>
        public static Coup CoupHumain(float pousse, bool smash, float vitesseArrivee, out float dispersionBase)
        {
            Coup coup = new Coup();
            dispersionBase = 0.03f;
            if (smash)
            {
                coup.profondeur = 0.80f;
                coup.vitesse = 12f;          // Tirer ramène à la limite de 10 m/s en recalculant l'angle
                coup.lift = 100f;
                dispersionBase = 0.05f;
            }
            else if (pousse < -0.3f)
            {
                float t = Mathf.InverseLerp(-1f, -0.3f, pousse);
                coup.profondeur = Mathf.Lerp(0.30f, 0.45f, t);
                coup.vitesse = Mathf.Lerp(4.2f, 5.5f, t);
                coup.lift = -100f;
            }
            else if (pousse <= 0.3f)
            {
                float t = Mathf.InverseLerp(-0.3f, 0.3f, pousse);
                coup.profondeur = Mathf.Lerp(0.60f, 0.72f, t);
                coup.vitesse = Mathf.Lerp(6.0f, 7.5f, t);
                coup.lift = 110f;
            }
            else
            {
                float t = Mathf.InverseLerp(0.3f, 1f, pousse);
                coup.profondeur = Mathf.Lerp(0.72f, 0.85f, t);
                coup.vitesse = Mathf.Lerp(7.5f, 8.5f, t);
                coup.lift = 140f;
            }
            if (!smash && pousse < 0f && vitesseArrivee > 8f) coup.vitesse *= 0.85f;
            return coup;
        }

        public void CalculerService(Vector3 depart, out Vector3 v, out Vector3 w)
        {
            // La direction tenue à l'appui choisit le service : vers le filet,
            // long et lifté ; vers soi, court et coupé ; rien : mi-long.
            float s = ConfigJeu.Signe(raquette.cote);
            float pousse = Mathf.Clamp(-_viseeService.x * s, -1f, 1f);
            Coup coup = new Coup();
            coup.z = Mathf.Clamp(_viseeService.z * 0.5f - depart.z * 0.3f, -0.5f, 0.5f);
            coup.profondeur = 0.6f + pousse * 0.3f;
            coup.lift = pousse < -0.5f ? -60f : 60f;
            Servir(depart, raquette.cote, coup, 0.03f, out v, out w);
            v = Vector3.ClampMagnitude(v, ConfigJeu.VITESSE_COUP_MAX);
        }
            // ------------------------------------------------------------------
        // Visée assistée du joueur humain : il choisit une direction, le jeu
        // calcule la vitesse qui envoie la balle au point visé. (L'IA Libre,
        // elle, n'a pas cette aide : elle donne directement une vitesse.)
        // ------------------------------------------------------------------

        /// <summary>Point de la table visé par un coup.</summary>
        public static Vector3 PointVise(int cote, Coup c)
        {
            float s = ConfigJeu.Signe(cote);
            float x = -s * Mathf.Lerp(0.25f, ConfigJeu.DEMI_LONGUEUR - 0.06f, Mathf.Clamp01(c.profondeur));
            return new Vector3(x, ConfigJeu.HAUTEUR_TABLE, c.z);
        }

        /// <summary>Transforme un coup en vitesse de balle ; <paramref name="sigma"/> est l'imprécision.</summary>
        public static void Tirer(Vector3 depart, int cote, Coup coup, float sigma, out Vector3 v, out Vector3 w)
        {
            Vector3 cible = PointVise(cote, coup);
            cible.z += ConfigJeu.Gauss() * sigma;
            cible.x += ConfigJeu.Gauss() * sigma * 1.3f;

            float vitesse = Mathf.Max(coup.vitesse, 3f);
            const float VMAX = ConfigJeu.VITESSE_COUP_MAX;
            ResultatTir tir = new ResultatTir();
            for (int essai = 0; essai < 8; essai++)
            {
                tir = SimulateurBalle.ResoudreTir(depart, cible, vitesse, coup.lift, coup.effetCote, SimulateurBalle.DT);
                if (tir.valide)
                {
                    float norme = tir.v.magnitude;
                    if (norme <= VMAX + 1e-3f) break;
                    // Trop rapide pour la limite de vitesse de balle : on ralentit et on
                    // RECALCULE la trajectoire (avant, la vitesse était tronquée après
                    // coup sans changer l'angle : le smash tombait court, dans le filet).
                    vitesse *= VMAX / norme * 0.98f;
                    continue;
                }
                vitesse *= 0.86f;   // trop tendu pour passer le filet : on lève la balle
            }
            v = tir.v;
            w = tir.w;
            if (v.sqrMagnitude < 1f)
            {
                Vector3 d = cible - depart;
                d.y = 0f;
                v = d.normalized * 6f + Vector3.up * 2f;
            }
            // Imprécision verticale, après le calcul du tir. (Avant : × 2 : elle
            // doublait l'erreur déjà donnée au point visé, et envoyait 6 % des coups
            // normaux bien centrés dans le filet ou dehors ; 1 % maintenant.)
            v.y += ConfigJeu.Gauss() * sigma;
        }

        public static void Servir(Vector3 depart, int cote, Coup coup, float sigma, out Vector3 v, out Vector3 w)
        {
            float z = Mathf.Clamp(coup.z + ConfigJeu.Gauss() * sigma, -0.6f, 0.6f);
            if (SimulateurBalle.ResoudreService(depart, cote, z, coup.profondeur, coup.lift, out v, out w)) return;
            if (!SimulateurBalle.ResoudreService(depart, cote, 0f, 0.6f, 0f, out v, out w))
            {
                v = new Vector3(-ConfigJeu.Signe(cote) * 4.5f, -0.8f, -depart.z);
                w = Vector3.zero;
            }
        }
    }
}
