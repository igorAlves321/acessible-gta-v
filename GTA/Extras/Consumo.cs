using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Comer, beber e fumar. Comida e bebida sem álcool devolvem um pouco da vida.
    /// Bebida alcoólica e cannabis sobem cada uma o seu medidor, que desce sozinho
    /// com o tempo. Tabaco não tem efeito no jogo.
    /// O que mudou no personagem é desfeito na morte, prisão, troca, cena ou missão.
    /// </summary>
    public sealed class Consumo
    {
        /// <summary>Tempo de efeito que vale cada estágio de bebedeira.</summary>
        private const int MsPorEstagioDeAlcool = 120000;

        /// <summary>Tempo de efeito que vale cada estágio da cannabis.</summary>
        private const int MsPorEstagioDeCannabis = 120000;

        private const int IntervaloMs = 250;

        private readonly Intervalo _conferencia = new Intervalo(IntervaloMs);
        private readonly Interrupcao _interrupcao = new Interrupcao();
        private readonly GestoDeConsumo _gesto = new GestoDeConsumo();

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

            Cannabis = new Intoxicacao(MsPorEstagioDeCannabis, new EfeitoDaCannabis(), new FalasDaIntoxicacao
            {
                Estagios = new[] { "relaxado", "chapado", "muito chapado" },
                Nenhum = "nenhum",
                Passando = "A cannabis está passando. Você está {0}.",
                Passou = "O efeito da cannabis passou.",
                Falhou = "O jogo não carregou o efeito da cannabis.",
            });
        }

        public Intoxicacao Alcool { get; }

        public Intoxicacao Cannabis { get; }

        private bool AlgumEfeito => Alcool.Ativa || Cannabis.Ativa;

        public void Consumir(Consumivel item)
        {
            string motivo = MotivoPraNaoConsumir(item);
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            _gesto.Comecar(Game.Player.Character, item.Cena);
            if (item.AlcoolMs > 0)
                Intoxicar(Alcool, item.AlcoolMs, item.Nome);
            else if (item.CannabisMs > 0)
                Intoxicar(Cannabis, item.CannabisMs, item.Nome);
            else if (item.SemEfeito)
                Fala.Pedir(Texto.De("{0}. Sem efeito no jogo.", Texto.De(item.Nome)));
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
            _gesto.Tick();
            if (!AlgumEfeito || Game.IsPaused || !_conferencia.Passou(Game.GameTime))
                return;

            if (_interrupcao.Motivo() != null)
            {
                Alcool.Encerrar();
                Cannabis.Encerrar();
                return;
            }

            Alcool.Tick();
            Cannabis.Tick();
        }

        /// <summary>Tira todos os efeitos sem falar.</summary>
        public void Desfazer()
        {
            // Um erro num não pode deixar os outros ligados.
            Limpeza.Tentar("o gesto de beber ou fumar", _gesto.Parar);
            Limpeza.Tentar("o efeito do álcool", Alcool.Desfazer);
            Limpeza.Tentar("o efeito da cannabis", Cannabis.Desfazer);
        }

        private static string MotivoPraNaoConsumir(Consumivel item)
        {
            // Intoxicar numa missão atrapalharia o que o jogo pede, e a missão desfaria tudo na hora.
            if ((item.AlcoolMs > 0 || item.CannabisMs > 0) && Game.IsMissionActive)
                return Texto.De("Agora não dá, você está numa missão.");

            string motivo = MomentoDoJogo.MotivoPraNaoAgir();
            if (motivo != null)
                return motivo;

            Ped eu = Game.Player.Character;
            return item.Vida > 0 && eu.Health >= eu.MaxHealth ? Texto.De("Sua vida já está cheia.") : null;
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
            eu.Health = Math.Min(eu.MaxHealth, eu.Health + item.Vida);
            Fala.Pedir(Texto.De("{0}. Vida: {1}.", Texto.De(item.Nome), Pessoas.Vida(eu)));
        }
    }
}
