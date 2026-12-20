using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Faz o personagem beber ou fumar com um cenário do próprio jogo, que já traz
    /// a garrafa ou o cigarro na mão. Só a pé e parado. Acaba sozinho depois de um
    /// tempo, ou quando o jogador mexe pra andar. O efeito no corpo não depende disto.
    /// </summary>
    public sealed class GestoDeConsumo
    {
        // Nomes de cenário do jogo. Conferidos no uso do gta11y-revo (só o nome, que é dado do jogo).
        private const string CenaDeBeber = "WORLD_HUMAN_DRINKING";
        private const string CenaDeFumar = "WORLD_HUMAN_SMOKING_POT";

        /// <summary>Tempo pro jogo mostrar o gesto algumas vezes antes de devolver o personagem.</summary>
        private const int DuracaoMs = 8000;

        /// <summary>Se o cenário não começou nesse tempo, o jogo recusou.</summary>
        private const int EsperaPeloJogoMs = 2000;

        private Ped _pessoa;
        private string _cena;
        private int _comecouEm;
        private bool _visto;

        /// <summary>O cenário de cada grupo, ou null se não tem.</summary>
        public static string CenaDo(TipoDeConsumo tipo)
        {
            switch (tipo)
            {
                case TipoDeConsumo.BebidaSemAlcool:
                case TipoDeConsumo.BebidaAlcoolica:
                    return CenaDeBeber;
                case TipoDeConsumo.Fumo:
                    return CenaDeFumar;
                default:
                    return null;
            }
        }

        /// <summary>Começa o gesto, se der. Se o mesmo já está rodando, só estica o tempo.</summary>
        public void Comecar(Ped pessoa, TipoDeConsumo tipo)
        {
            string cena = CenaDo(tipo);
            if (cena == null || !PodeGesticular(pessoa))
                return;

            if (cena == _cena && pessoa == _pessoa && Usando())
            {
                _comecouEm = Game.GameTime;
                return;
            }

            Parar();
            _pessoa = pessoa;
            _cena = cena;
            _comecouEm = Game.GameTime;
            _visto = false;

            // O último argumento faz o jogo tocar a entrada do cenário, em vez de começar no meio.
            Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, pessoa, cena, 0, true);
        }

        /// <summary>Chamado a cada tick enquanto há gesto.</summary>
        public void Tick()
        {
            if (_cena == null)
                return;

            if (!_pessoa.Exists() || _pessoa.IsDead || MomentoDoJogo.JogoNoControle)
            {
                // Morte, cena ou troca: o jogo já tirou o gesto, ou vai tirar.
                Esquecer();
                return;
            }

            int passou = Game.GameTime - _comecouEm;
            if (Usando())
                _visto = true;
            else if (_visto)
            {
                Esquecer();
                return;
            }
            else if (passou > EsperaPeloJogoMs)
            {
                // Pedido que chega atrasado prenderia o personagem na cena sem ninguém pra tirar.
                Log.Erro("O jogo não começou o cenário " + _cena + ". Ficou sem animação.");
                Parar();
                return;
            }

            if (passou > DuracaoMs || ControlesDoJogador.MexeuPraAndar())
                Parar();
        }

        /// <summary>Devolve o personagem, se ele está no gesto que o mod pediu ou se o pedido ainda não chegou.</summary>
        public void Parar()
        {
            if (_cena != null && _pessoa.Exists() && (!_visto || Usando()))
                _pessoa.Task.ClearAll();

            Esquecer();
        }

        private bool Usando() => Function.Call<bool>(Hash.IS_PED_USING_SCENARIO, _pessoa, _cena);

        private void Esquecer()
        {
            _pessoa = null;
            _cena = null;
        }

        private static bool PodeGesticular(Ped pessoa)
        {
            // Andando, o cenário pode começar depois e prender o personagem parado.
            return pessoa.IsOnFoot && pessoa.IsStopped && !ControlesDoJogador.MexeuPraAndar()
                && !pessoa.IsSwimming && !pessoa.IsRagdoll && !pessoa.IsFalling && !pessoa.IsClimbing && !pessoa.IsJumping && !pessoa.IsGettingUp && !pessoa.IsAiming;
        }
    }
}
