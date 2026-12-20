using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// O que é igual em toda viagem que o mod faz pelo ar com o jogador (avião
    /// entre pistas, táxi de helicóptero): a tripulação e o jeito de acabar. A
    /// central dos voos só conhece esta classe.
    /// </summary>
    internal abstract class ViagemAerea
    {
        public TripulacaoDoVoo Tripulacao { get; } = new TripulacaoDoVoo();

        /// <summary>Pra consulta no menu: a fase e quanto falta.</summary>
        public abstract string Situacao { get; }

        /// <summary>O destino mudou por causa de um cancelamento no ar: o que vinha depois do pouso não vale mais.</summary>
        public bool Desviado { get; protected set; }

        /// <summary>Começa a viagem. A recusa (veículo, missão) é de quem chama.</summary>
        public abstract void Comecar();

        /// <summary>Chame a cada meio segundo, mais ou menos.</summary>
        public abstract AndamentoDoVoo Conferir();

        /// <summary>O jogador pediu pra parar. No ar, ninguém é largado caindo.</summary>
        public abstract AndamentoDoVoo Cancelar(PistasDoMapa pistas);

        /// <summary>Já em solo: o jogador desce e a aeronave some.</summary>
        public abstract void Desembarcar();

        /// <summary>Morte, prisão, troca, cena, missão, erro ou fim do mod: desfaz sem falar.</summary>
        public abstract void Largar();

        /// <summary>Desfaz tudo e fala o motivo, lembrando quem fica no ar sem pilotar.</summary>
        protected AndamentoDoVoo Acabar(string aviso, PrioridadeDaFala prioridade)
        {
            bool ficouNoAr = Tripulacao.NoAr && Tripulacao.JogadorABordo && !Tripulacao.JogadorPilota;
            Largar();
            Fala.Pedir(ficouNoAr ? aviso + " " + Texto.De("Você está no ar.") : aviso, prioridade);
            Log.Info("Voo: " + aviso);
            return AndamentoDoVoo.Acabou;
        }
    }

    /// <summary>Uma viagem pelo ar feita em etapas, com o relógio de cada etapa e quanto falta pro destino.</summary>
    internal abstract class ViagemAerea<TEtapa> : ViagemAerea where TEtapa : struct, Enum
    {
        /// <summary>Tempo pro jogador sair da aeronave parada antes de o mod tirar ele.</summary>
        protected const int LimiteParaDescerMs = 10000;

        private int _etapaDesde;

        protected TEtapa EtapaAtual { get; private set; }

        /// <summary>Onde a viagem termina, pra dizer quanto falta.</summary>
        protected abstract Vector3 PontoDeChegada { get; }

        protected void MudarEtapa(TEtapa etapa)
        {
            EtapaAtual = etapa;
            _etapaDesde = Game.GameTime;
        }

        protected bool PassouNaEtapa(int milissegundos) => Game.GameTime - _etapaDesde > milissegundos;

        /// <summary>"3 quilômetros", da aeronave ou, antes dela existir, do jogador.</summary>
        protected string Falta()
        {
            Vector3 aqui = Tripulacao.Existe ? Tripulacao.Aeronave.Position : Game.Player.Character.Position;
            return TextoDeDistancia.MetrosOuQuilometros(Geometria.Distancia2D(aqui, PontoDeChegada));
        }
    }
}
