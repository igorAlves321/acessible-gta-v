using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>O que o corpo do personagem faz em cada estágio de uma intoxicação.</summary>
    public interface IEfeitoNoCorpo
    {
        /// <summary>Quantos estágios o efeito sabe mostrar.</summary>
        int Estagios { get; }

        /// <param name="estagio">De 1 até o estágio mais alto.</param>
        void Aplicar(Ped pessoa, int estagio);

        /// <summary>Chamado no tick. False se o jogo não entregou o efeito a tempo.</summary>
        bool Continuar();

        /// <summary>Devolve o personagem ao normal, só no que foi mudado aqui.</summary>
        void Desfazer();
    }

    /// <summary>
    /// As frases de uma intoxicação, em português. São traduzidas na hora de falar.
    /// </summary>
    public sealed class FalasDaIntoxicacao
    {
        /// <summary>Um nome por estágio, do mais leve pro mais forte ("alegre").</summary>
        public string[] Estagios { get; set; }

        /// <summary>Sem efeito nenhum ("sóbrio").</summary>
        public string Nenhum { get; set; }

        /// <summary>Caiu um estágio, com {0} pro estágio novo.</summary>
        public string Passando { get; set; }

        /// <summary>O efeito acabou.</summary>
        public string Passou { get; set; }

        /// <summary>O jogo não entregou a animação ou o efeito de tela.</summary>
        public string Falhou { get; set; }
    }

    /// <summary>
    /// Um medidor (álcool ou cannabis) ligado ao efeito no corpo: sobe com cada
    /// dose, desce com o tempo e fala quando muda de estágio.
    /// </summary>
    public sealed class Intoxicacao
    {
        private readonly Medidor _medidor;
        private readonly IEfeitoNoCorpo _efeito;
        private readonly FalasDaIntoxicacao _falas;

        public Intoxicacao(int msPorEstagio, IEfeitoNoCorpo efeito, FalasDaIntoxicacao falas)
        {
            // Fica com o menor, pra nunca pedir um nome ou um efeito que não existe.
            int estagios = Math.Min(falas.Estagios.Length, efeito.Estagios);
            if (falas.Estagios.Length != efeito.Estagios)
                Log.Erro("Intoxicação com " + falas.Estagios.Length + " nomes e " + efeito.Estagios + " estágios: " + falas.Passou);

            _medidor = new Medidor(msPorEstagio, estagios);
            _efeito = efeito;
            _falas = falas;
        }

        public int Estagio { get; private set; }

        public bool Ativa => Estagio > 0;

        public string NomeDoEstagio => Estagio == 0 ? Texto.De(_falas.Nenhum) : Texto.De(_falas.Estagios[Estagio - 1]);

        public void Somar(int efeitoMs)
        {
            int agora = Game.GameTime;
            _medidor.Somar(efeitoMs, agora);
            Mudar(_medidor.EstagioEm(agora));
        }

        /// <summary>"sóbrio", ou o estágio e quanto falta pra passar.</summary>
        public string Descrever()
        {
            if (Estagio == 0)
                return NomeDoEstagio;

            return Texto.De("{0}, passa em {1} segundos", NomeDoEstagio, _medidor.SegundosPraPassar(Game.GameTime));
        }

        /// <summary>Chamado no tick, com o jogo andando. Fala a queda de estágio e o fim.</summary>
        public void Tick()
        {
            if (Estagio == 0)
                return;

            int estagio = _medidor.EstagioEm(Game.GameTime);
            if (estagio == 0)
            {
                Encerrar();
                return;
            }

            if (estagio != Estagio)
            {
                Mudar(estagio);
                Fala.Pedir(Texto.De(_falas.Passando, NomeDoEstagio));
            }

            if (!_efeito.Continuar())
            {
                Desfazer();
                Log.Erro("O jogo não carregou o efeito: " + _falas.Falhou);
                Fala.Pedir(Texto.De(_falas.Falhou), PrioridadeDaFala.Critica);
            }
        }

        /// <summary>Acaba com o efeito e fala que passou, se havia um.</summary>
        public void Encerrar()
        {
            if (Estagio == 0)
                return;

            Desfazer();
            Fala.Pedir(Texto.De(_falas.Passou));
        }

        /// <summary>Tira o efeito sem falar.</summary>
        public void Desfazer()
        {
            Estagio = 0;
            _medidor.Zerar();
            _efeito.Desfazer();
        }

        private void Mudar(int estagio)
        {
            Estagio = estagio;
            if (estagio > 0)
                _efeito.Aplicar(Game.Player.Character, estagio);
        }
    }
}
