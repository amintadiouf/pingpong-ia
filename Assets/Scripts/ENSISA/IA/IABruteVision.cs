using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace PingPongIA
{
    /// <summary>
    /// Brute « vision » : la Brute (Q(λ) de Watkins, λ par seconde, récompense symétrique), qui voit
    /// mieux la balle. Candidate de l'étude : elle ne remplace la Brute que si
    /// elle fait mieux au tournoi.
    ///
    /// Ce qu'elle voit en plus, tiré UNIQUEMENT de ses observations :
    ///   1. une petite mémoire de ce qu'elle a vu (comme l'empilement d'images
    ///      d'un agent d'apprentissage par renforcement) : combien de fois,
    ///      depuis que la balle vient vers elle, elle l'a vue repartir vers le
    ///      haut d'un coup (sa vitesse verticale augmente de plus de 0,5 m/s
    ///      entre deux regards et elle monte), de son côté du filet : 0, ou 1 et plus.
    ///   (Elle voyait aussi, seule, la vitesse de la balle au moment de frapper :
    ///   depuis le 04/12/2026, toutes les IA la voient, voir CerveauIA.EtatFrappe.)
    /// On ne lui dit pas ce qu'est un rebond, ni qu'il faut l'attendre : elle
    /// apprend seule, par la récompense de l'arbitre, si ces observations
    /// comptent (par exemple pour éviter les volées).
    ///
    /// Reste 100 % model-free : n'utilise ni SimulateurBalle, ni ConfigJeu,
    /// ni GestionnaireMatch ; mêmes actions que les autres IA (45 mouvements,
    /// 432 coups), aucune n'est interdite ou filtrée.
    /// </summary>
    public class IABruteVision : JoueurIA
    {
        // =====================================================================
        //  Perception : celle de l'IA Libre, plus la mémoire et la vitesse
        // =====================================================================
        /// <summary>
        /// Remontées vues DE SON CÔTÉ du filet (x &gt; 0 dans son repère) depuis que
        /// la balle vient vers elle : 0 ou 1 et plus. (Avant : 0, 1, 2+, comptées
        /// partout : sur un service adverse, le rebond dans le camp du serveur
        /// comptait déjà, et « 1 » voulait dire tantôt « rebondi chez moi »,
        /// tantôt « pas encore ». Deux cases au lieu de trois : table plus petite.)
        /// </summary>
        private const int REMONTEES = 2;
        /// <summary>Hausse de vitesse verticale (m/s) entre deux regards au-delà de laquelle elle voit la balle « repartir vers le haut ».</summary>
        private const float SEUIL_REMONTEE = 0.40f;

        private const int ETATS_MOUVEMENT = CerveauIA.ETATS_MOUVEMENT * REMONTEES;
        // La vitesse d'arrivée (grille de 4 m/s), qu'elle était seule à voir, fait
        // maintenant partie de l'état de frappe de toutes les IA : plus de doublon.
        private const int ETATS_FRAPPE = CerveauIA.ETATS_FRAPPE;
        private const int ETATS_SERVICE = CerveauIA.ETATS_SERVICE;

        // =====================================================================
        //  Apprentissage : Q(λ), comme la Brute
        // =====================================================================
        // Les points sont maintenant comptés une fois par point (avant : deux fois
        // en auto-jeu, une fois en ligue, soit ~1,5 par point avec 120 000) :
        // 80 000 garde la même vitesse de décroissance de l'exploration.
        private const float DECROISSANCE_EPISODES = 110000f;
        // Récompense symétrique de la Brute : un coup agressif fait monter
        // l'enjeu du point dans les deux sens (gagné : +enjeu, perdu : −enjeu).
        private const float BONUS_VICTOIRE_AGRESSIVE = 0.85f;
        private const float BONUS_ACE = 1.10f;
        // Depuis son dernier coup : la balle est passée chez l'adversaire, puis revenue (voir IABrute.enjeuApresRenvoi).
        private bool _passee, _renvoyee;

        /// <summary>Ses trois tables (bouger, frapper, servir), partagées par les deux côtés à l'entraînement.</summary>
        private class Memoire : ITablesQ
        {
            public const int MOUVEMENT = 0, FRAPPE = 1, SERVICE = 2;
            public static readonly int[] ACTIONS = { CerveauIA.ACTIONS_MOUVEMENT, CerveauIA.ACTIONS_COUP, CerveauIA.ACTIONS_COUP };
            public static readonly int[] ETATS = { ETATS_MOUVEMENT, ETATS_FRAPPE, ETATS_SERVICE };
            public readonly float[][] q = new float[3][];
            public readonly int[][] n = new int[3][];
            public long points, coups;

            public Memoire()
            {
                for (int t = 0; t < 3; t++)
                {
                    q[t] = new float[ETATS[t] * ACTIONS[t]];
                    n[t] = new int[ETATS[t] * ACTIONS[t]];
                }
            }

            public float Valeur(int t, int etat, int action) { return q[t][etat * ACTIONS[t] + action]; }

            public int Choisir(int t, int etat, bool explorer, float epsilon, out bool exploree)
            {
                int na = ACTIONS[t];
                exploree = false;
                int debut = etat * na;
                if (explorer && Random.value < epsilon)
                {
                    int hasard = Random.Range(0, na);
                    exploree = n[t][debut + hasard] == 0 || Valeur(t, etat, hasard) < ValeurMax(t, etat);
                    return hasard;
                }
                // Glouton (entraînement et match) : parmi les actions déjà
                // essayées ici (piège du zéro), sinon voisin le plus proche en match.
                return CerveauIA.MeilleurGlouton(q[t], n[t], debut, na, t, etat, ETATS[t], !explorer);
            }

            /// <summary>max Q parmi les actions déjà essayées (voir CerveauIA.MaxEssayees).</summary>
            public float ValeurMax(int t, int etat)
            {
                int na = ACTIONS[t];
                return CerveauIA.MaxEssayees(q[t], n[t], etat * na, na);
            }

            public void Apprendre(int t, int etat, int action, float cible)
            {
                int i = etat * ACTIONS[t] + action;
                int nb = ++n[t][i];
                float alpha = Mathf.Max(CerveauIA.ALPHA_MIN, 1f / (1f + nb));
                q[t][i] += alpha * (cible - q[t][i]);
            }

            public long Placements
            {
                get { long s = 0; foreach (int v in n[MOUVEMENT]) s += v; return s; }
            }

            public float TailleKo
            {
                get { long s = 0; for (int t = 0; t < 3; t++) s += q[t].Length + n[t].Length; return s * 4L / 1024f; }
            }

            private const string ENTETE = "CERVEAU_IA_BRUTE_VISION 4";

            public string EnTexte()
            {
                CultureInfo c = CultureInfo.InvariantCulture;
                StringBuilder sb = new StringBuilder();
                sb.Append(ENTETE).Append('\n').Append(coups).Append(' ').Append(points).Append('\n');
                for (int t = 0; t < 3; t++)
                {
                    for (int i = 0; i < q[t].Length; i++) { if (i > 0) sb.Append(' '); sb.Append(q[t][i] == 0f ? "0" : q[t][i].ToString("0.####", c)); }
                    sb.Append('\n');
                    for (int i = 0; i < n[t].Length; i++) { if (i > 0) sb.Append(' '); sb.Append(n[t][i]); }
                    sb.Append('\n');
                }
                return sb.ToString();
            }

            public static Memoire DepuisTexte(string texte)
            {
                CultureInfo c = CultureInfo.InvariantCulture;
                string[] l = texte.Split('\n');
                if (l.Length < 8 || l[0].Trim() != ENTETE) return null;
                Memoire m = new Memoire();
                string[] e = l[1].Split(' ');
                m.coups = long.Parse(e[0], c);
                m.points = long.Parse(e[1], c);
                for (int t = 0; t < 3; t++)
                {
                    string[] vq = l[2 + 2 * t].Split(' '), vn = l[3 + 2 * t].Split(' ');
                    if (vq.Length != m.q[t].Length || vn.Length != m.n[t].Length) return null;
                    for (int i = 0; i < vq.Length; i++) m.q[t][i] = float.Parse(vq[i], c);
                    for (int i = 0; i < vn.Length; i++) m.n[t][i] = int.Parse(vn[i], c);
                }
                return m;
            }
        }

        private static Memoire _memoire = new Memoire();
        private static string _texteCharge;

        // CerveauIA.Oublier (éditeur, entraînement) vide aussi cette mémoire statique.
        static IABruteVision() { CerveauIA.SurOubli += () => { _memoire = new Memoire(); _texteCharge = null; }; }

        private readonly List<DecisionIA> _fil = new List<DecisionIA>(256);
        private bool _aServi;
        private int _frappesDansPoint;
        private CoupIA _dernierCoup;
        // Index dans le fil de la décision (FRAPPE ou SERVICE) de son dernier coup : -1 si aucune.
        private int _indexCoup = -1;

        // Sa mémoire de ce qu'elle a vu (remise à zéro à chaque point).
        private bool _vuAvant;
        private Vector3 _vitesseAvant;
        private int _remontees;

        public override float TailleKo { get { return _memoire.TailleKo; } }

        public override float Exploration
        {
            get { return Mathf.Max(CerveauIA.EPSILON_MIN, Mathf.Exp(-_memoire.points / DECROISSANCE_EPISODES)); }
        }

        public override string Experience
        {
            get
            {
                return _memoire.points + " points · exploration " + (Exploration * 100f).ToString("F0") +
                       " % · " + _memoire.Placements + " déplacements appris";
            }
        }

        public override string Sauvegarder() { return _memoire.EnTexte(); }
        public override void CompterPoint() { _memoire.points++; }
        public override long Placements { get { return _memoire.Placements; } }

        public override void Charger(string texte)
        {
            if (string.IsNullOrEmpty(texte) || texte == _texteCharge) return;
            Memoire m = Memoire.DepuisTexte(texte);
            if (m != null)
            {
                _memoire = m;
                _texteCharge = texte;
            }
        }

        private float Gamma
        {
            get { return CerveauIA.GammaPour(Reaction); }
        }

        private float Reaction
        {
            get { return profil != null ? profil.reaction : 0.05f; }
        }

        // ---------------------------------------------------------------------
        //  Perception
        // ---------------------------------------------------------------------

        /// <summary>Met à jour sa mémoire avec ce qu'elle voit maintenant.</summary>
        private void Memoriser(Vector3 balle, Vector3 vitesse)
        {
            if (_vuAvant)
            {
                // La balle se met à venir vers elle : nouvelle « arrivée », on recompte.
                if (_vitesseAvant.x <= 0f && vitesse.x > 0f) _remontees = 0;
                // De son côté du filet (son repère : x > 0), elle descendait et
                // remonte d'un coup. Ce qui se passe de l'autre côté (rebond chez
                // le serveur, filet) ne compte pas.
                // Critère : la vitesse verticale a AUGMENTÉ de plus de 0,5 m/s entre
                // deux regards (en vol libre elle ne fait que diminuer). Avant : il
                // fallait passer de « descend à plus de 0,5 m/s » à « monte à plus de
                // 0,5 m/s », ce qui pouvait manquer un rebond bas ou coupé.
                else if (balle.x > 0f && vitesse.y - _vitesseAvant.y > SEUIL_REMONTEE && vitesse.y > -0.25f &&
                         _remontees < REMONTEES - 1)
                    _remontees++;
            }
            _vitesseAvant = vitesse;
            _vuAvant = true;
        }

        private void Oublier()
        {
            _vuAvant = false;
            _remontees = 0;
        }

        private int EtatMouvement(Vector3 balle, Vector3 vitesse, Vector3 raquette)
        {
            return CerveauIA.EtatMouvement(balle, vitesse, raquette) * REMONTEES + _remontees;
        }

        private static int EtatFrappe(Vector3 balle, Vector3 vitesse)
        {
            return CerveauIA.EtatFrappe(balle, vitesse);
        }

        // ---------------------------------------------------------------------
        //  Décisions
        // ---------------------------------------------------------------------

        private int Decider(int table, int etat, float epsilon)
        {
            bool exploree;
            int a = _memoire.Choisir(table, etat, apprendre, epsilon, out exploree);
            if (apprendre &&
                CerveauIA.Retenir(_fil, new DecisionIA { table = table, etat = etat, action = a, exploree = exploree }) &&
                _indexCoup >= 0)
                _indexCoup--;
            return a;
        }

        private void Recevoir(float r) { CerveauIA.Recevoir(_fil, r); }

        private static float Agressivite(CoupIA c)
        {
            float puissance = Mathf.Clamp01(c.avant / VITESSE_COUP_MAX);
            float smash = c.haut < 0f ? 0.35f : 0f;
            float lift = c.lift > 0f ? 0.25f : 0f;
            float angle = Mathf.Abs(c.cote) > 0.5f ? 0.20f : 0f;
            return puissance * (1f + smash + lift + angle);
        }

        protected override Vector3 Placer(Vector3 balle, Vector3 vitesse, Vector3 raquette)
        {
            Memoriser(balle, vitesse);
            IABrute.SuivreRenvoi(balle, vitesse, ref _passee, ref _renvoyee);
            int a = Decider(Memoire.MOUVEMENT, EtatMouvement(balle, vitesse, raquette), Exploration / 3f);
            return CerveauIA.DecoderMouvement(a, raquette, Reaction);
        }

        protected override CoupIA ChoisirCoup(Vector3 balle, Vector3 vitesse)
        {
            int a = Decider(Memoire.FRAPPE, EtatFrappe(balle, vitesse), Exploration);
            _indexCoup = apprendre ? _fil.Count - 1 : -1;
            CoupIA c = CerveauIA.DecoderCoup(a);
            _memoire.coups++;
            _frappesDansPoint++;
            _dernierCoup = c;
            _passee = _renvoyee = false;
            return c;
        }

        protected override CoupIA ChoisirService(Vector3 balle)
        {
            _fil.Clear();
            Oublier();
            _aServi = true;
            _frappesDansPoint = 0;
            _indexCoup = -1;
            int a = Decider(Memoire.SERVICE, CerveauIA.EtatService(balle), Exploration);
            _indexCoup = apprendre ? _fil.Count - 1 : -1;
            CoupIA c = CerveauIA.DecoderCoup(a);
            _memoire.coups++;
            _dernierCoup = c;
            _passee = _renvoyee = false;
            return c;
        }

        protected override void Recompense(bool gagne)
        {
            if (apprendre && _fil.Count > 0)
            {
                // Enjeu fixé par son dernier coup, signe donné par l'arbitre.
                float agr = Agressivite(_dernierCoup);
                float enjeu;
                if (_aServi && _frappesDansPoint == 0) enjeu = 1f + BONUS_ACE + 0.4f * agr;
                else if (_frappesDansPoint > 0) enjeu = 1f + BONUS_VICTOIRE_AGRESSIVE * agr;
                else enjeu = 1f;
                if (_renvoyee && !IABrute.enjeuApresRenvoi) enjeu = 1f;   // l'adversaire avait renvoyé son coup
                float signe = gagne ? 1f : -1f;
                // ±1 sur la fin du point ; supplément d'enjeu sur la décision
                // (FRAPPE ou SERVICE) de son dernier coup, pas sur un déplacement.
                Recevoir(signe);
                CerveauIA.RecevoirA(_fil, _indexCoup, signe * (enjeu - 1f));

                CerveauIA.RetourLambda(_memoire, _fil, Gamma, CerveauIA.LambdaPour(Reaction), false);
            }
            NouveauPoint();
        }

        protected override void Rejouer() { NouveauPoint(); }

        private void NouveauPoint()
        {
            _fil.Clear();
            Oublier();
            _aServi = false;
            _frappesDansPoint = 0;
            _dernierCoup = default(CoupIA);
            _indexCoup = -1;
            _passee = _renvoyee = false;
        }
    }
}
