using System;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Tempo que falta na missão.
    ///
    /// O jogo não deixa ler a barra de tempo que ele desenha na tela. O que dá pra
    /// ler é o prazo escrito no objetivo ou na caixa de ajuda ("Volte em 2:00",
    /// "você tem 1 minuto"): o mod conta a partir de quando o texto apareceu. Por
    /// isso a fala diz "cerca de".
    ///
    /// - Sozinho: avisa quando faltam 1 minuto, 30 e 10 segundos.
    /// - Ctrl+NumPad 3: quanto falta. Sem prazo lido, diz há quanto tempo o objetivo
    ///   de agora apareceu.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDoCronometroMs = 250;

        // Avisos antes do fim, em segundos, do maior pro menor.
        private static readonly int[] AvisosDoCronometroS = { 60, 30, 10 };

        private const int MsPorSegundo = 1000;

        private readonly Intervalo _leituraDoCronometro = new Intervalo(IntervaloDoCronometroMs);
        private string _ultimoTextoDoCronometro;
        private string _ultimaAjudaDoCronometro;
        private int _objetivoDesde = -1;

        /// <summary>Game.GameTime em que o prazo acaba, ou -1 sem prazo. O tempo do jogo para com a pausa, como o da missão.</summary>
        private int _prazoAcabaEm = -1;
        private int _avisoDoPrazo;
        private bool _avisouFimDoPrazo;

        private void TickCronometro()
        {
            if (!_leituraDoCronometro.Passou(Relogio.Agora) || MenuDePausaAberto)
                return;

            if (!Game.IsMissionActive || Game.Player.IsDead)
            {
                EsquecerPrazo();
                _objetivoDesde = -1;
                return;
            }

            if (TextosNaTela.DaPraLer)
                LerTextosDoCronometro();
            AvisarPrazo(Game.GameTime);
        }

        private void LerTextosDoCronometro()
        {
            string legenda = TextosNaTela.Legenda;
            if (legenda != _ultimoTextoDoCronometro)
            {
                _ultimoTextoDoCronometro = legenda;
                if (!string.IsNullOrEmpty(legenda) && TextoCruDoJogo.EhObjetivo(legenda))
                {
                    _objetivoDesde = Game.GameTime;
                    ProcurarPrazo(legenda, "objetivo");
                }
            }

            string ajuda = Function.Call<bool>(Hash.IS_HELP_MESSAGE_BEING_DISPLAYED) ? TextosNaTela.Ajuda : null;
            if (ajuda != _ultimaAjudaDoCronometro)
            {
                _ultimaAjudaDoCronometro = ajuda;
                if (!string.IsNullOrEmpty(ajuda))
                    ProcurarPrazo(ajuda, "ajuda");
            }
        }

        private void ProcurarPrazo(string cru, string deOnde)
        {
            string texto = TextoCruDoJogo.Limpar(cru);
            if (!TempoNoTexto.TentarLer(texto, out int segundos))
                return;

            // Fica no log pra conferir no jogo se o prazo lido era mesmo o da barra de tempo.
            Log.Info("Cronômetro: " + segundos + " s lidos na " + deOnde + ": " + texto);
            _prazoAcabaEm = Game.GameTime + segundos * MsPorSegundo;
            _avisouFimDoPrazo = false;
            _avisoDoPrazo = 0;
            while (_avisoDoPrazo < AvisosDoCronometroS.Length && AvisosDoCronometroS[_avisoDoPrazo] >= segundos)
                _avisoDoPrazo++;
        }

        private void AvisarPrazo(int agora)
        {
            if (_prazoAcabaEm < 0)
                return;

            int faltaS = (_prazoAcabaEm - agora) / MsPorSegundo;
            if (_avisoDoPrazo < AvisosDoCronometroS.Length && faltaS <= AvisosDoCronometroS[_avisoDoPrazo])
            {
                Fala.Pedir(Texto.De("Faltam cerca de {0}.", TextoDoPrazo(AvisosDoCronometroS[_avisoDoPrazo])),
                    AvisosDoCronometroS[_avisoDoPrazo] <= 10 ? PrioridadeDaFala.Critica : PrioridadeDaFala.Informativa);
                _avisoDoPrazo++;
            }

            if (faltaS <= 0 && !_avisouFimDoPrazo)
            {
                _avisouFimDoPrazo = true;
                Fala.Pedir(Texto.De("Acabou o tempo que o jogo deu."), PrioridadeDaFala.Critica);
            }
        }

        private void EsquecerPrazo()
        {
            _prazoAcabaEm = -1;
            _avisouFimDoPrazo = false;
        }

        /// <summary>Ctrl+NumPad 3: quanto tempo falta.</summary>
        private void FalarTempoQueFalta()
        {
            int agora = Game.GameTime;
            if (_prazoAcabaEm >= 0 && _prazoAcabaEm > agora)
            {
                Fala.Pedir(Texto.De("Faltam cerca de {0}, pelo prazo escrito na missão.",
                    TextoDoPrazo((_prazoAcabaEm - agora) / MsPorSegundo)));
                return;
            }

            if (_prazoAcabaEm >= 0)
            {
                Fala.Pedir(Texto.De("O prazo escrito na missão já acabou."));
                return;
            }

            string semPrazo = Texto.De("Nenhum prazo escrito que eu consiga ler.");
            if (_objetivoDesde >= 0 && Game.IsMissionActive)
                semPrazo += " " + Texto.De("O objetivo de agora apareceu há {0}.",
                    TextoDoPrazo((agora - _objetivoDesde) / MsPorSegundo));
            Fala.Pedir(semPrazo);
        }

        /// <summary>
        /// "25 segundos", "1 minuto e 30 segundos". O TextoDeTempo arredonda de 10 em 10
        /// segundos e pra minutos cheios: largo demais pro fim de um prazo.
        /// </summary>
        private static string TextoDoPrazo(int segundos)
        {
            const int passoCurto = 5;
            const int passoLongo = 10;
            if (segundos < 60)
                return Texto.De("{0} segundos", Math.Max(passoCurto, (segundos + passoCurto / 2) / passoCurto * passoCurto));

            int arredondado = (segundos + passoLongo / 2) / passoLongo * passoLongo;
            int minutos = arredondado / 60;
            int resto = arredondado % 60;
            string textoDosMinutos = minutos == 1 ? Texto.De("1 minuto") : Texto.De("{0} minutos", minutos);
            return resto == 0 ? textoDosMinutos : Texto.De("{0} e {1} segundos", textoDosMinutos, resto);
        }
    }
}
