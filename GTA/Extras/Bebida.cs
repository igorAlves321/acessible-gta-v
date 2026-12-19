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
                Fala.Pedir(Texto.De("Sua vida já está cheia."));
                return;
            }

            eu.Health = Math.Min(eu.MaxHealth, eu.Health + VidaDoRefrigerante);
            Fala.Pedir(Texto.De("Refrigerante. Vida: {0}.", Pessoas.Vida(eu)));
        }

        public void TomarCerveja()
        {
            string motivo = Game.IsMissionActive
                ? Texto.De("Agora não dá, você está numa missão.")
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
            Fala.Pedir(Texto.De("Cerveja. Você está {0}.", Embriaguez()));
        }

        public void CortarEfeito()
        {
            bool tinha = _nivel > 0;
            Desfazer();
            Fala.Pedir(tinha ? Texto.De("Efeito da bebida cortado.") : Texto.De("Você já está sóbrio."));
        }

        /// <summary>"sóbrio", ou o nível e quanto falta pra passar.</summary>
        public string Embriaguez()
        {
            if (_nivel == 0)
                return Texto.De("sóbrio");

            int segundos = Math.Max(0, (_acabaEm - Game.GameTime) / 1000);
            return Texto.De("{0}, passa em {1} segundos", NomeDoNivel(), segundos);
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
                Fala.Pedir(Texto.De("O efeito da bebida passou."));
                return;
            }

            if (nivel != _nivel)
            {
                MudarNivel(nivel);
                Fala.Pedir(Texto.De("A bebida está passando. Você está {0}.", NomeDoNivel()));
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
            Fala.Pedir(Texto.De("O jogo não carregou o efeito da bebida."), PrioridadeDaFala.Critica);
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
                case 1: return Texto.De("alegre");
                case 2: return Texto.De("bêbado");
                default: return Texto.De("muito bêbado");
            }
        }
    }
}
