using GTA;

namespace GtaAcessivel
{
    /// <summary>Do menos ao mais grave: a ordem decide quando a munição piorou.</summary>
    public enum AvisoDeMunicao
    {
        Nenhum,
        TrocouDeArma,
        PenteBaixo,
        PenteVazio,
        MunicaoAcabou,
    }

    /// <summary>Decide quando falar da arma: ao trocar, e uma vez por pente quando ele está acabando.</summary>
    public sealed class VigiaDeMunicao
    {
        private const float ParteBaixaDoPente = 0.25f;

        // Metralhadora giratória e afins têm a munição toda num "pente" de
        // milhares: 25% dele não quer dizer nada.
        private const int MaiorPenteDeVerdade = 250;

        private bool _temArma;
        private WeaponHash _arma;
        private WeaponHash _candidata;
        private AvisoDeMunicao _nivelAvisado;

        public AvisoDeMunicao Atualizar(Weapon arma)
        {
            if (!_temArma || arma.Hash != _arma)
                return ConferirTroca(arma);

            AvisoDeMunicao nivel = Nivel(arma);

            // Só piora vira fala: de vazio pra baixo é recarga, não aviso.
            bool piorou = nivel > _nivelAvisado;
            _nivelAvisado = nivel;
            return piorou ? nivel : AvisoDeMunicao.Nenhum;
        }

        /// <summary>A troca só vale na segunda leitura igual, pra não ler as armas que só passam pela mão.</summary>
        private AvisoDeMunicao ConferirTroca(Weapon arma)
        {
            if (_temArma && arma.Hash != _candidata)
            {
                _candidata = arma.Hash;
                return AvisoDeMunicao.Nenhum;
            }

            bool primeiraLeitura = !_temArma;
            _temArma = true;
            _arma = arma.Hash;
            _candidata = arma.Hash;

            // A fala da troca já diz quanto tem no pente.
            _nivelAvisado = Nivel(arma);
            return primeiraLeitura ? AvisoDeMunicao.Nenhum : AvisoDeMunicao.TrocouDeArma;
        }

        private static AvisoDeMunicao Nivel(Weapon arma)
        {
            if (!Armas.EhDeFogo(arma))
                return AvisoDeMunicao.Nenhum;
            if (arma.Ammo <= 0)
                return AvisoDeMunicao.MunicaoAcabou;

            int noPente = arma.AmmoInClip;
            if (noPente <= 0)
                return AvisoDeMunicao.PenteVazio;

            int cheio = arma.MaxAmmoInClip;
            bool baixo = cheio <= MaiorPenteDeVerdade && noPente <= cheio * ParteBaixaDoPente;
            return baixo ? AvisoDeMunicao.PenteBaixo : AvisoDeMunicao.Nenhum;
        }
    }
}
