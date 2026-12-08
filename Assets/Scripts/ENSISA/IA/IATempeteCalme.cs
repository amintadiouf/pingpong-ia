using System.Collections.Generic;
using UnityEngine;

namespace PingPongIA
{
    /// <summary>
    /// Tempête calme : IA sans modèle (Q(λ)) qui conserve les services incisifs
    /// (bonus sur ace / service gagnant direct) tout en privilégiant la régularité
    /// en échange (aucun bonus sur frappe intermédiaire, bonus modéré en conclusion)
    /// pour éviter les sorties de balle excessives sur smash.
    ///
    /// Reste 100 % model-free : n'utilise ni SimulateurBalle, ni ConfigJeu,
    /// ni GestionnaireMatch, et aucune action n'est interdite ou filtrée.
    /// </summary>
    public class IATempeteCalme : JoueurIA
    {
        // Mémoire partagée entre les deux côtés pendant l'entraînement.
        private static CerveauIA _cerveau = new CerveauIA();
        private static string _texteCharge;

        // CerveauIA.Oublier (éditeur, entraînement) vide aussi cette mémoire statique.
        static IATempeteCalme() { CerveauIA.SurOubli += () => { _cerveau = new CerveauIA(); _texteCharge = null; }; }

        // Les points sont maintenant comptés une fois par point (avant : deux fois
        // en auto-jeu, une fois en ligue, soit ~1,5 par point avec 120 000) :
        // 80 000 garde la même vitesse de décroissance de l'exploration.
        private const float DECROISSANCE_EPISODES = 110000f;

        // Bonus d'ace sur la décision SERVICE + léger bonus de finition sur la
        // décision FRAPPE de son dernier coup, actifs dès le début de
        // l'entraînement. (Avant : ils ne s'activaient qu'à 500 000 « épisodes »,
        // quand l'exploration était déjà au plancher de 3 % : changer la
        // récompense à ce moment-là déstabilisait la politique sans lui laisser
        // le temps de réexplorer — effondrement de la courbe en fin d'entraînement.)
        // Ces bonus sont SYMÉTRIQUES : le même montant est retiré si le point est
        // perdu après ce service ou ce coup. Un coup agressif ne vaut donc plus
        // que s'il gagne plus de points qu'il n'en perd (avant, un smash raté ne
        // coûtait que −1 alors qu'un smash réussi rapportait plus).
        private const float BONUS_ACE = 0.70f;
        private const float BONUS_FINITION = 0.15f;

        private readonly List<DecisionIA> _fil = new List<DecisionIA>(256);
        private bool _aServi;
        private int _frappesDansPoint;
        private CoupIA _dernierCoup;
        // Index dans le fil de la décision FRAPPE de son dernier coup : -1 si aucune.
        private int _indexCoup = -1;
        // Depuis son dernier coup : la balle est passée chez l'adversaire, puis revenue (voir IABrute.enjeuApresRenvoi).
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

        private static float Agressivite(CoupIA c)
        {
            float puissance = Mathf.Clamp01(c.avant / VITESSE_COUP_MAX);
            float smash = c.haut < 0f ? 0.30f : 0f;
            float lift = c.lift > 0f ? 0.20f : 0f;
            float angle = Mathf.Abs(c.cote) > 0.5f ? 0.20f : 0f;
            return puissance * (1f + smash + lift + angle);
        }

        protected override Vector3 Placer(Vector3 balle, Vector3 vitesse, Vector3 raquette)
        {
            IABrute.SuivreRenvoi(balle, vitesse, ref _passee, ref _renvoyee);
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

            int a = Decider(CerveauIA.SERVICE, CerveauIA.EtatService(balle), Exploration);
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
                // Signe donné par l'arbitre (gagné ou perdu), enjeu fixé par son
                // propre geste : le même montant dans les deux sens.
                float signe = gagne ? 1f : -1f;
                float agr = Agressivite(_dernierCoup);
                // ±1 de l'arbitre sur la dernière décision (la fin du point).
                Recevoir(signe);
                if (_renvoyee && !IABrute.enjeuApresRenvoi)
                {
                    // L'adversaire avait renvoyé son coup : pas d'enjeu sur ce coup.
                }
                else if (_aServi && _frappesDansPoint == 0)
                {
                    // Point joué sur son service : l'enjeu va à _fil[0] (le service,
                    // le fil est vidé à chaque service).
                    CerveauIA.RecevoirA(_fil, 0, signe * (BONUS_ACE + 0.25f * agr));
                }
                else if (_frappesDansPoint > 0)
                {
                    // Point joué après une de ses frappes : le bonus de finition va
                    // à la décision FRAPPE de ce coup, pas au dernier déplacement.
                    CerveauIA.RecevoirA(_fil, _indexCoup, signe * BONUS_FINITION * agr);
                }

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
