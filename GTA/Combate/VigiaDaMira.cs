using GTA;

namespace GtaAcessivel
{
    public enum AvisoDaMira
    {
        Nenhum,
        AlvoNovo,
        AlvoMorreu,
    }

    /// <summary>
    /// Decide quando falar de quem está na mira: uma vez por pessoa, e só depois
    /// de a mira parar nela, pra passar a mira numa multidão não virar uma lista.
    /// </summary>
    public sealed class VigiaDaMira
    {
        private const int ParadaNoAlvoMs = 150;
        private const int EsquecerMs = 2000;

        // Quem morre sai da mira ao cair; até aqui a morte ainda é assunto dela.
        private const int MorteDepoisDeSairMs = 1500;

        private Ped _candidato;
        private int _candidatoDesde;
        private Ped _falado;
        private bool _morteConhecida;
        private int _vistoEm;

        /// <param name="naMira">Quem está na mira agora, ou null.</param>
        public AvisoDaMira Atualizar(Ped naMira, int agora)
        {
            if (FaladoMorreu(agora))
            {
                _morteConhecida = true;
                return AvisoDaMira.AlvoMorreu;
            }

            if (_falado != null && agora - _vistoEm > EsquecerMs)
                _falado = null;

            if (naMira == null)
            {
                _candidato = null;
                return AvisoDaMira.Nenhum;
            }

            if (naMira == _falado)
            {
                _candidato = null;
                _vistoEm = agora;
                return AvisoDaMira.Nenhum;
            }

            if (_candidato == null || naMira != _candidato)
            {
                _candidato = naMira;
                _candidatoDesde = agora;
                return AvisoDaMira.Nenhum;
            }

            if (agora - _candidatoDesde < ParadaNoAlvoMs)
                return AvisoDaMira.Nenhum;

            JaFalou(naMira, agora);
            return AvisoDaMira.AlvoNovo;
        }

        /// <summary>Alguém já disse quem é: não repete.</summary>
        public void JaFalou(Ped pessoa, int agora)
        {
            _falado = pessoa;
            _morteConhecida = pessoa.IsDead;
            _vistoEm = agora;
            _candidato = null;
        }

        private bool FaladoMorreu(int agora)
        {
            return _falado != null
                && !_morteConhecida
                && agora - _vistoEm <= MorteDepoisDeSairMs
                && _falado.Exists()
                && _falado.IsDead;
        }
    }
}
