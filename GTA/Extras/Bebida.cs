using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Refrigerante recupera um pouco da vida. Cerveja embriaga: cada uma soma um
    /// minuto de efeito, até três, e o nível cai sozinho com o tempo. O nível sai
    /// só do tempo que falta, então o efeito sempre acaba.
    /// </summary>
    public sealed class Bebida
    {
        private const int VidaDoRefrigerante = 25;
        private const int EfeitoPorCervejaMs = 60000;
        private const int IntervaloMs = 250;

        private readonly Intervalo _conferencia = new Intervalo(IntervaloMs);
        private readonly Interrupcao _interrupcao = new Interrupcao();
        private readonly AndarDeBebado _andar = new AndarDeBebado();

        private int _acabaEm;
        private int _nivel;

        public void TomarRefrigerante()
        {
            string motivo = MomentoDoJogo.MotivoPraNaoAgir();
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            Ped eu = Game.Player.Character;
            if (eu.Health >= eu.MaxHealth)
            {
                Fala.Pedir("Sua vida já está cheia.");
                return;
            }

            eu.Health = Math.Min(eu.MaxHealth, eu.Health + VidaDoRefrigerante);
            Fala.Pedir("Refrigerante. Vida: " + MenuDoJogador.Vida() + ".");
        }

        public void TomarCerveja()
        {
            string motivo = Game.IsMissionActive
                ? "Agora não dá, você está numa missão."
                : MomentoDoJogo.MotivoPraNaoAgir();
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            int agora = Game.GameTime;
            if (_nivel == 0)
            {
                _interrupcao.Comecar();
                _acabaEm = agora;
            }

            int maximo = agora + AndarDeBebado.NivelMaximo * EfeitoPorCervejaMs;
            _acabaEm = Math.Min(_acabaEm + EfeitoPorCervejaMs, maximo);
            MudarNivel(NivelEm(agora));
            Fala.Pedir("Cerveja. Você está " + Embriaguez() + ".");
        }

        public void CortarEfeito()
        {
            bool tinha = _nivel > 0;
            Desfazer();
            Fala.Pedir(tinha ? "Efeito da bebida cortado." : "Você já está sóbrio.");
        }

        /// <summary>"sóbrio", ou o nível e quanto falta pra passar.</summary>
        public string Embriaguez()
        {
            if (_nivel == 0)
                return "sóbrio";

            int segundos = Math.Max(0, (_acabaEm - Game.GameTime) / 1000);
            return NomeDoNivel() + ", passa em " + segundos + " segundos";
        }

        /// <summary>Chamado a cada tick.</summary>
        public void Tick()
        {
            if (_nivel == 0 || Game.IsPaused || !_conferencia.Passou(Game.GameTime))
                return;

            int nivel = _interrupcao.Motivo() == null ? NivelEm(Game.GameTime) : 0;
            if (nivel == 0)
            {
                Desfazer();
                Fala.Pedir("O efeito da bebida passou.");
                return;
            }

            if (nivel != _nivel)
            {
                MudarNivel(nivel);
                Fala.Pedir("A bebida está passando. Você está " + NomeDoNivel() + ".");
            }

            if (!_andar.Continuar())
                DesistirDoEfeito();
        }

        /// <summary>Tira o efeito sem falar.</summary>
        public void Desfazer()
        {
            _nivel = 0;
            _andar.Desfazer();
        }

        private void DesistirDoEfeito()
        {
            Desfazer();
            Log.Erro("O jogo não carregou o andar de bêbado.");
            Fala.Pedir("O jogo não carregou o efeito da bebida.", PrioridadeDaFala.Critica);
        }

        private void MudarNivel(int nivel)
        {
            _nivel = nivel;
            _andar.Pedir(Game.Player.Character, nivel);
        }

        /// <summary>Um nível por minuto que falta, contando o minuto começado.</summary>
        private int NivelEm(int agora)
        {
            int falta = _acabaEm - agora;
            return falta <= 0 ? 0 : (falta + EfeitoPorCervejaMs - 1) / EfeitoPorCervejaMs;
        }

        private string NomeDoNivel()
        {
            switch (_nivel)
            {
                case 1: return "alegre";
                case 2: return "bêbado";
                default: return "muito bêbado";
            }
        }
    }
}
