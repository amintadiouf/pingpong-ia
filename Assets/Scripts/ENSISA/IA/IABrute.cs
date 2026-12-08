using System.Collections.Generic;
using UnityEngine;

namespace PingPongIA
{
    /// <summary>
    /// La Brute : IA sans modèle (Q(λ)) spécialisée dans les points gagnés
    /// de façon agressive (smashes, frappes rapides, angles, lift) et les aces
    /// sur service.
    ///
    /// Reste 100 % model-free : n'utilise ni SimulateurBalle, ni ConfigJeu,
    /// ni GestionnaireMatch, et aucune action n'est interdite ou filtrée.
    /// </summary>
    public class IABrute : JoueurIA
    {
        // Mémoire partagée entre les deux côtés pendant l'entraînement.
        private static CerveauIA _cerveau = new CerveauIA();
        private static string _texteCharge;

        // CerveauIA.Oublier (éditeur, entraînement) vide aussi cette mémoire statique.
        static IABrute() { CerveauIA.SurOubli += () => { _cerveau = new CerveauIA(); _texteCharge = null; }; }

        // Les points sont maintenant comptés une fois par point (avant : deux fois
        // en auto-jeu, une fois en ligue, soit ~1,5 par point avec 120 000) :
        // 80 000 garde la même vitesse de décroissance de l'exploration.
        private const float DECROISSANCE_EPISODES = 110000f;

        // Spécialisation Brute : uniquement via la récompense, et SYMÉTRIQUE.
        // Un coup agressif fait monter l'enjeu du point dans les deux sens :
        //   point gagné après lui : +(1 + bonus) ; point perdu après lui : −(1 + bonus).
        // Avant, un smash réussi rapportait jusqu'à +2,5 alors qu'un smash raté
        // ne coûtait que −1 : elle apprenait à tenter des smashs qui perdaient
        // le point 70 % du temps. Avec des enjeux symétriques, un coup n'a une
        // valeur positive que s'il fait gagner le point plus souvent qu'il ne
        // le fait perdre : elle reste agressive, mais seulement quand ça paie.
        private const float BONUS_VICTOIRE_AGRESSIVE = 0.85f;
        private const float BONUS_ACE = 1.10f;
        /// <summary>
        /// Si vrai, l'enjeu de son dernier coup compte même quand l'adversaire a
        /// renvoyé la balle (ancien comportement, gardé pour les essais A/B).
        /// Faux : un point perdu APRÈS un renvoi adverse (elle rate la balle
        /// suivante) ne punit plus son coup d'avant, qui avait fait son travail ;
        /// seul le ±1 de l'arbitre remonte, par le retour λ, à ses déplacements.
        /// « Renvoyée » est tiré de ses seules observations : depuis son coup, la
        /// balle est passée de l'autre côté (x &lt; 0 dans son repère) puis revient
        /// vers elle (vitesse x &gt; 0).
        /// </summary>
        public static bool enjeuApresRenvoi = false;

        private readonly List<DecisionIA> _fil = new List<DecisionIA>(256);
        private bool _aServi;
        private int _frappesDansPoint;
        private CoupIA _dernierCoup;
        // Index dans le fil de la décision (FRAPPE ou SERVICE) de son dernier coup : -1 si aucune.
        private int _indexCoup = -1;
        // Depuis son dernier coup : la balle est passée chez l'adversaire, puis revenue vers elle.
        private bool _passee, _renvoyee;

        public override float TailleKo { get { return _cerveau.TailleKo; } }

        public override float Exploration
        {
            get
            {
                return Mathf.Max(CerveauIA.EPSILON_MIN, Mathf.Exp(-_cerveau.points / DECROISSANCE_EPISODES));
            }
        }

        public override string Experience
        {
            get
            {
                return _cerveau.points + " points · exploration " + (Exploration * 100f).ToString("F0") +
                       " % · " + _cerveau.Placements + " déplacements appris";
            }
        }

        public override void CompterPoint() { _cerveau.points++; }
        public override long Placements { get { return _cerveau.Placements; } }

        public override string Sauvegarder()
        {
            return _cerveau.EnTexte();
        }

        public override void Charger(string texte)
        {
            if (string.IsNullOrEmpty(texte) || texte == _texteCharge) return;
            CerveauIA charge = CerveauIA.DepuisTexte(texte);
            if (charge != null)
            {
                _cerveau = charge;
                _texteCharge = texte;
            }
        }

        private float Gamma
        {
            get { return CerveauIA.GammaPour(profil != null ? profil.reaction : 0.05f); }
        }

        private int Decider(int table, int etat, float epsilon)
        {
            bool exploree;
            int a = _cerveau.Choisir(table, etat, apprendre, epsilon, out exploree);
            if (apprendre &&
                CerveauIA.Retenir(_fil, new DecisionIA { table = table, etat = etat, action = a, exploree = exploree }) &&
                _indexCoup >= 0)
                _indexCoup--;
            return a;
        }

        private void Recevoir(float r) { CerveauIA.Recevoir(_fil, r); }

        /// <summary>
        /// Mesure purement liée à l'action choisie (sans information du jeu) :
        /// vitesse vers l'adversaire, smash vers le bas, effet lifté et angle latéral.
        /// </summary>
        private static float Agressivite(CoupIA c)
        {
            float puissance = Mathf.Clamp01(c.avant / VITESSE_COUP_MAX);
            float smash = c.haut < 0f ? 0.35f : 0f;
            float lift = c.lift > 0f ? 0.25f : 0f;
            float angle = Mathf.Abs(c.cote) > 0.5f ? 0.20f : 0f;
            return puissance * (1f + smash + lift + angle);
        }

        /// <summary>Suit, d'après ce qu'elle voit, si son dernier coup a été renvoyé.</summary>
        public static void SuivreRenvoi(Vector3 balle, Vector3 vitesse, ref bool passee, ref bool renvoyee)
        {
            if (balle.x < 0f) passee = true;
            else if (passee && vitesse.x > 0f) renvoyee = true;
        }

        protected override Vector3 Placer(Vector3 balle, Vector3 vitesse, Vector3 raquette)
        {
            SuivreRenvoi(balle, vitesse, ref _passee, ref _renvoyee);
            int a = Decider(CerveauIA.MOUVEMENT, CerveauIA.EtatMouvement(balle, vitesse, raquette), Exploration / 3f);
            return CerveauIA.DecoderMouvement(a, raquette, profil != null ? profil.reaction : 0.05f);
        }

        protected override CoupIA ChoisirCoup(Vector3 balle, Vector3 vitesse)
        {
            int a = Decider(CerveauIA.FRAPPE, CerveauIA.EtatFrappe(balle, vitesse), Exploration);
            _indexCoup = apprendre ? _fil.Count - 1 : -1;
            CoupIA c = CerveauIA.DecoderCoup(a);
            _cerveau.coups++;
            _frappesDansPoint++;
            _dernierCoup = c;
            _passee = _renvoyee = false;
            return c;
        }

        protected override CoupIA ChoisirService(Vector3 balle)
        {
            _fil.Clear();
            _aServi = true;
            _frappesDansPoint = 0;

            _indexCoup = -1;
            int a = Decider(CerveauIA.SERVICE, CerveauIA.EtatService(balle), Exploration);
            _indexCoup = apprendre ? _fil.Count - 1 : -1;
            CoupIA c = CerveauIA.DecoderCoup(a);
            _cerveau.coups++;
            _dernierCoup = c;
            _passee = _renvoyee = false;
            return c;
        }

        protected override void Recompense(bool gagne)
        {
            if (apprendre && _fil.Count > 0)
            {
                // Enjeu du point, fixé par SON dernier coup (son geste, pas une
                // règle du jeu), puis le signe donné par l'arbitre : gagné ou perdu.
                float agr = Agressivite(_dernierCoup);
                float enjeu;
                if (_aServi && _frappesDansPoint == 0)
                    enjeu = 1f + BONUS_ACE + 0.4f * agr;            // point joué sur son service
                else if (_frappesDansPoint > 0)
                    enjeu = 1f + BONUS_VICTOIRE_AGRESSIVE * agr;    // point joué après une de ses frappes
                else
                    enjeu = 1f;                                     // elle n'a pas encore frappé
                if (_renvoyee && !enjeuApresRenvoi) enjeu = 1f;     // l'adversaire avait renvoyé son coup
                float signe = gagne ? 1f : -1f;

                // ±1 de l'arbitre sur la dernière décision (la fin du point) ;
                // le supplément d'enjeu sur la décision qui a produit SON dernier
                // coup (FRAPPE ou SERVICE), pas sur le dernier déplacement.
                Recevoir(signe);
                CerveauIA.RecevoirA(_fil, _indexCoup, signe * (enjeu - 1f));

                CerveauIA.RetourLambda(_cerveau, _fil, Gamma, CerveauIA.LambdaPour(profil != null ? profil.reaction : 0.05f), false);
            }
            ReinitialiserEpisode();
        }

        protected override void Rejouer()
        {
            ReinitialiserEpisode();
        }

        private void ReinitialiserEpisode()
        {
            _fil.Clear();
            _aServi = false;
            _frappesDansPoint = 0;
            _dernierCoup = default(CoupIA);
            _indexCoup = -1;
            _passee = _renvoyee = false;
        }
    }
}
