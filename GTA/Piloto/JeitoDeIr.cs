using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>De onde vem o destino de um jeito de ir, e o que faz ele mudar.</summary>
    internal enum DestinoDoJeito
    {
        /// <summary>O waypoint do mapa: marcar outro troca o destino.</summary>
        Waypoint,

        /// <summary>Alguém que anda: escolher um marcador parado larga o alvo e vai até o marcador.</summary>
        Alvo,

        /// <summary>Um ponto que o próprio jeito achou, como uma vaga: o mapa não muda nada.</summary>
        Proprio,
    }

    /// <summary>
    /// Um jeito de o piloto automático levar o jogador: de carro, a pé, voando...
    /// O PilotoAutomatico.cs cuida do que é igual em todos (tecla, waypoint, motivo
    /// pra desligar). Cada jeito só sabe dar a tarefa dele ao jogo e conferir se ela
    /// anda. Jeito novo é uma classe e uma linha em _jeitosDeIr.
    /// </summary>
    internal abstract class JeitoDeIr
    {
        /// <summary>Quem recebeu a tarefa. Trocar de personagem não muda esta pessoa.</summary>
        public Ped Jogador { get; private set; }

        /// <summary>Se este jeito serve pro veículo. Null quer dizer a pé.</summary>
        public abstract bool Serve(Vehicle veiculo);

        public virtual DestinoDoJeito Destino => DestinoDoJeito.Waypoint;

        /// <summary>O modo do piloto que este jeito faz. O decisor escolhe o modo; o modo escolhe o jeito.</summary>
        public virtual ModoDoPiloto Modo => ModoDoPiloto.IrAoDestino;

        /// <summary>Guarda quem vai. É chamado antes das recusas e não dá tarefa nenhuma.</summary>
        public virtual void Preparar(Ped jogador, Vehicle veiculo) => Jogador = jogador;

        /// <summary>Por que não dá pra ligar agora, pronto pra falar, ou null.</summary>
        public virtual string RecusaParaLigar() => null;

        /// <summary>Por que não dá pra ir até lá, pronto pra falar, ou null. Destino null é sem waypoint.</summary>
        public virtual string RecusaDoDestino(Vector3? destino) => null;

        /// <summary>Dá a primeira tarefa e fala pra onde vai.</summary>
        public abstract void Partir(Vector3? destino);

        /// <summary>Começa a ir até o destino, ou troca de destino no meio do caminho.</summary>
        public abstract void IrPara(Vector3 destino);

        /// <summary>O que mudou na situação do jogador e impede de continuar, ou null.</summary>
        public abstract string MotivoPraParar();

        /// <summary>Chamado a cada meio segundo. Devolve null enquanto continua.</summary>
        public abstract FimDoPiloto Conferir();

        /// <summary>
        /// Algo mudou no jogo (estrelas, objetivo, alvo...), visto pelo leitor do piloto.
        /// O jeito reage só ao que é dele; o resto ignora.
        /// </summary>
        public virtual void AoEvento(EventoDoPiloto evento)
        {
        }

        /// <summary>Chamado todo frame: só pra ler tecla.</summary>
        public virtual FimDoPiloto ConferirTodoFrame() => null;

        /// <param name="sentido">1 pra mais rápido, -1 pra mais devagar.</param>
        public abstract void MudarVelocidade(int sentido);

        /// <summary>Se as setas pra cima e pra baixo fazem algo neste jeito.</summary>
        public virtual bool TemAltitude => false;

        /// <param name="sentido">1 pra mais alto, -1 pra mais baixo.</param>
        public virtual void MudarAltitude(int sentido)
        {
        }

        /// <summary>Soltar o controle agora deixaria o jogador caindo.</summary>
        public virtual bool EstaNoAr => false;

        /// <summary>Se a tarefa que o jogador está fazendo ainda é a que este jeito deu.</summary>
        public abstract bool TarefaAindaEhMinha();

        /// <summary>Desfaz o que este jeito mudou no jogador além da tarefa.</summary>
        public virtual void Encerrar()
        {
        }

        /// <summary>"300 metros, a nordeste".</summary>
        protected string AteLa(Vector3 destino)
        {
            Vector3 aqui = Jogador.Position;
            return TextoDeDistancia.MetrosOuQuilometros(Geometria.Distancia2D(aqui, destino))
                + ", " + Bussola.Direcao(destino - aqui);
        }
    }
}
