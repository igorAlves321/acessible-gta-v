using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Comer, beber e fumar. Comida e bebida sem álcool devolvem um pouco da vida.
    /// Bebida alcoólica sobe o medidor de álcool, que desce sozinho com o tempo.
    /// O que mudou no personagem é desfeito na morte, prisão, troca, cena ou missão.
    /// </summary>
    public sealed class Consumo
    {
        /// <summary>Tempo de efeito que vale cada estágio de bebedeira.</summary>
        private const int MsPorEstagioDeAlcool = 120000;

        private const int IntervaloMs = 250;

        private readonly Intervalo _conferencia = new Intervalo(IntervaloMs);
        private readonly Interrupcao _interrupcao = new Interrupcao();

        public Consumo()
        {
            Alcool = new Intoxicacao(MsPorEstagioDeAlcool, new EfeitoDoAlcool(), new FalasDaIntoxicacao
            {
                Estagios = new[] { "alegre", "bêbado", "muito bêbado" },
                Nenhum = "sóbrio",
                Passando = "A bebida está passando. Você está {0}.",
                Passou = "O efeito da bebida passou.",
                Falhou = "O jogo não carregou o efeito da bebida.",
            });
        }

        public Intoxicacao Alcool { get; }

        private bool AlgumEfeito => Alcool.Ativa;

        public void Consumir(Consumivel item)
        {
            string motivo = MotivoPraNaoConsumir(item);
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            if (item.AlcoolMs > 0)
                Intoxicar(Alcool, item.AlcoolMs, item.Nome);
            else
                Recuperar(item);
        }

        public void CortarEfeitos()
        {
            bool tinha = AlgumEfeito;
            Desfazer();
            Fala.Pedir(tinha ? Texto.De("Efeitos cortados.") : Texto.De("Nada fazendo efeito agora."));
        }

        /// <summary>Chamado a cada tick.</summary>
        public void Tick()
        {
            if (!AlgumEfeito || Game.IsPaused || !_conferencia.Passou(Game.GameTime))
                return;

            if (_interrupcao.Motivo() != null)
            {
                Alcool.Encerrar();
                return;
            }

            Alcool.Tick();
        }

        /// <summary>Tira todos os efeitos sem falar.</summary>
        public void Desfazer()
        {
            Alcool.Desfazer();
        }

        private static string MotivoPraNaoConsumir(Consumivel item)
        {
            // Bebedeira numa missão atrapalharia o que o jogo pede, e a missão desfaria tudo na hora.
            if (item.AlcoolMs > 0 && Game.IsMissionActive)
                return Texto.De("Agora não dá, você está numa missão.");

            return MomentoDoJogo.MotivoPraNaoAgir();
        }

        private void Intoxicar(Intoxicacao intoxicacao, int efeitoMs, string nome)
        {
            if (!AlgumEfeito)
                _interrupcao.Comecar();

            intoxicacao.Somar(efeitoMs);
            Fala.Pedir(Texto.De("{0}. Você está {1}.", Texto.De(nome), intoxicacao.NomeDoEstagio));
        }

        private static void Recuperar(Consumivel item)
        {
            Ped eu = Game.Player.Character;
            if (eu.Health >= eu.MaxHealth)
            {
                Fala.Pedir(Texto.De("Sua vida já está cheia."));
                return;
            }

            eu.Health = Math.Min(eu.MaxHealth, eu.Health + item.Vida);
            Fala.Pedir(Texto.De("{0}. Vida: {1}.", Texto.De(item.Nome), Pessoas.Vida(eu)));
        }
    }
}
