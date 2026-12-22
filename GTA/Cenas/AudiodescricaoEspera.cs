using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Decide quando a cena espera a audiodescrição: com a opção ligada, um trecho
    /// sendo falado e nenhum personagem falando. Quem mexe no tempo é a EsperaDaCena.
    /// </summary>
    public partial class ModPrincipal
    {
        private enum TrechoNoAr
        {
            Nenhum,
            NaVozGravada,
            PeloLeitor,
        }

        private readonly EsperaDaCena _esperaDaCena = new EsperaDaCena();
        private TrechoNoAr _trechoNoAr;

        private void TrechoComecou(bool gravada)
        {
            _trechoNoAr = gravada ? TrechoNoAr.NaVozGravada : TrechoNoAr.PeloLeitor;
            _esperaDaCena.TrechoNovo();
        }

        /// <summary>Todo frame da cena, e não só a cada olhada: a fala de um personagem não pode começar devagar.</summary>
        private void TickEsperaDaCena()
        {
            if (_trechoNoAr == TrechoNoAr.Nenhum)
                return;

            AnotarEspera(_esperaDaCena.Acompanhar(HoraDeEsperar(), Relogio.Agora, CenaDoJogo.Tempo));
        }

        private bool HoraDeEsperar()
        {
            bool falando = _trechoNoAr == TrechoNoAr.NaVozGravada ? VozGravada.Tocando : Fala.Ocupada;
            if (!falando || PulandoACena())
            {
                _trechoNoAr = TrechoNoAr.Nenhum;
                return false;
            }

            if (Function.Call<bool>(Hash.IS_MESSAGE_BEING_DISPLAYED))
            {
                // Daqui em diante o leitor pode estar lendo a legenda, e não mais o trecho.
                if (_trechoNoAr == TrechoNoAr.PeloLeitor)
                    _trechoNoAr = TrechoNoAr.Nenhum;
                return false;
            }

            // Sem as legendas do jogo não dá pra saber quando um personagem fala, e a voz dele sairia devagar.
            return Legendas.CenaEsperaAudiodescricao && LegendasDoJogoLigadas;
        }

        // Devagar, a tela levaria dez vezes mais pra escurecer.
        private static bool PulandoACena() =>
            Game.IsControlPressed(Control.SkipCutscene) || Function.Call<bool>(Hash.IS_SCREEN_FADING_OUT);

        /// <summary>A cena acabou, o menu abriu ou o mod fechou: o tempo tem que voltar ao normal.</summary>
        private void SoltarCena() => AnotarEspera(_esperaDaCena.Soltar(Relogio.Agora));

        private void AnotarEspera(EsperaFeita? espera)
        {
            if (espera.HasValue)
                _diarioDaCena.Esperou(espera.Value);
        }
    }
}
