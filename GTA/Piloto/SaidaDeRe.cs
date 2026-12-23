using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Tira de ré um carro do piloto que empacou numa parede, e vai mudando o jeito
    /// a cada tentativa no mesmo lugar: ré reta, ré virando pros dois lados e uma ré
    /// mais longa. Num lugar apertado (uma garagem) a ré reta sozinha não basta, e
    /// repetir ela sem fim deixava o carro preso falando "dando ré" em loop.
    /// Fala só na primeira e na segunda tentativa; se nada der certo, desiste.
    /// </summary>
    internal sealed class SaidaDeRe
    {
        // Ações do TASK_VEHICLE_TEMP_ACTION.
        private const int ReReta = 22;
        private const int ReVirandoAEsquerda = 13;
        private const int ReVirandoADireita = 14;

        /// <summary>Andou mais que isso desde a última ré: é outro lugar, a conta recomeça.</summary>
        private const float DistanciaDeOutroLugar = 10f;

        private const int TentativasNoMesmoLugar = 4;

        private Vector3 _lugar;
        private int _feitas;

        /// <summary>Até quando a ré em andamento dura (Game.GameTime).</summary>
        public int Ate { get; private set; }

        public bool DandoRe(int agora) => agora < Ate;

        public void Reiniciar(Vector3 aqui)
        {
            _lugar = aqui;
            _feitas = 0;
            Ate = 0;
        }

        /// <summary>
        /// Começa a próxima ré. False quando todas as tentativas neste lugar já foram
        /// gastas: aí o piloto deve devolver o controle.
        /// </summary>
        /// <param name="alvo">Pra onde o carro quer ir: a ré virando aponta o nariz pra lá.</param>
        /// <param name="quem">Nome do piloto, só pro log.</param>
        public bool Tentar(Ped motorista, Vehicle carro, Vector3 alvo, int agora, string quem)
        {
            if (Geometria.Distancia2D(carro.Position, _lugar) > DistanciaDeOutroLugar)
            {
                _lugar = carro.Position;
                _feitas = 0;
            }

            _feitas++;
            if (_feitas > TentativasNoMesmoLugar)
            {
                Log.Info(quem + ": carro preso, " + TentativasNoMesmoLugar + " rés sem sair do lugar. Desistindo.");
                return false;
            }

            // De ré, a traseira vai pro lado do volante e o nariz pro outro.
            Vector3 frente = Geometria.DirecaoNoChao(carro.ForwardVector);
            Vector3 praOAlvo = Geometria.DirecaoNoChao(alvo - carro.Position);
            bool alvoADireita = Geometria.GrausPraDireita(frente, praOAlvo) >= 0f;
            int virandoProAlvo = alvoADireita ? ReVirandoAEsquerda : ReVirandoADireita;
            int virandoAoContrario = alvoADireita ? ReVirandoADireita : ReVirandoAEsquerda;

            int acao;
            int duracao;
            switch (_feitas)
            {
                case 1: acao = ReReta; duracao = 2000; break;
                case 2: acao = virandoProAlvo; duracao = 2500; break;
                case 3: acao = virandoAoContrario; duracao = 2500; break;
                default: acao = ReReta; duracao = 3500; break;
            }

            Ate = agora + duracao;
            Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, motorista, carro, acao, duracao);
            Log.Info(quem + ": carro preso, ré " + _feitas + " de " + TentativasNoMesmoLugar
                + " (ação " + acao + ", " + duracao + " ms).");

            if (_feitas == 1)
                Fala.Pedir(Texto.De("Preso. Dando ré."));
            else if (_feitas == 2)
                Fala.Pedir(Texto.De("Ainda preso. Dando ré virando."));

            return true;
        }

        /// <summary>O que falar ao desistir.</summary>
        public static FimDoPiloto Desistir() =>
            new FimDoPiloto(Texto.De("Não consegui sair daqui de ré. Você está no controle. Se não conseguir sair, escolha Levar o carro pra rua no menu Comandos."))
            {
                CarroPreso = true,
            };
    }
}
