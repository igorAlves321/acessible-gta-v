using System.Collections.Generic;
using System.IO;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Quem olha: lê do jogo tudo o que o decisor do piloto usa e monta um
    /// RetratoDoJogo. Não decide nem fala. Natives só aqui, na thread do script:
    /// por isso a leitura roda no tick, e não numa thread à parte.
    /// </summary>
    public partial class ModPrincipal
    {
        /// <summary>Procurar a missão nos scripts a cada leitura seria à toa: ela não muda tão rápido.</summary>
        private const int IntervaloDaFichaMs = 2000;

        private readonly Intervalo _vezDaFicha = new Intervalo(IntervaloDaFichaMs);
        private List<FichaDaMissao> _fichasDeMissao = new List<FichaDaMissao>();
        private FichaDaMissao _fichaAtual = FichaDaMissao.Padrao;

        private void CarregarFichasDeMissao()
        {
            _fichasDeMissao = FichasDeMissao.Carregar(Path.Combine(Caminhos.PastaDoMod, FichasDeMissao.NomeDoArquivo));
        }

        private RetratoDoJogo LerRetratoDoJogo()
        {
            bool naMissao = Game.IsMissionActive;
            int estrelas = Game.Player.WantedLevel;
            return new RetratoDoJogo
            {
                Estrelas = estrelas,
                EstrelasPiscando = estrelas > 0 && Function.Call<bool>(Hash.ARE_PLAYER_STARS_GREYED_OUT, Game.Player),
                NaMissao = naMissao,
                Objetivo = naMissao ? _textoDoObjetivo : null,
                ObjetivoMandaDespistar = naMissao && _objetivoDeDespistar,
                Destino = LerDestino(),
                Inimigos = naMissao ? MarcadoresDaCor(CorDoObjetivo.Vermelho).Count : 0,
                Alvo = LerAlvoQueAnda(Game.Player.Character),
                Ficha = FichaDaMissaoAtual(naMissao),
            };
        }

        /// <summary>O alvo marcado que anda: o carro de quem o marcador segue, ou a pessoa a pé a acompanhar.</summary>
        private AlvoNoRetrato LerAlvoQueAnda(Ped eu)
        {
            Vehicle carro = CarroDoMarcadorSeguido();
            Entity alvo = carro != null ? carro : (Entity)PessoaPraAcompanhar();
            if (alvo == null || !alvo.Exists())
                return null;

            return new AlvoNoRetrato
            {
                Posicao = alvo.Position,
                Distancia = Geometria.Distancia2D(eu.Position, alvo.Position),
                Velocidade = alvo.Speed,
                APe = carro == null,
                Visivel = Pessoas.TemLinhaDeVisao(eu, alvo),
            };
        }

        /// <summary>A ficha da missão que está rodando, ou a padrão.</summary>
        private FichaDaMissao FichaDaMissaoAtual(bool naMissao)
        {
            if (!naMissao || _fichasDeMissao.Count == 0)
                return _fichaAtual = FichaDaMissao.Padrao;
            if (!_vezDaFicha.Passou(Game.GameTime))
                return _fichaAtual;

            _fichaAtual = FichaDaMissao.Padrao;
            foreach (FichaDaMissao ficha in _fichasDeMissao)
            {
                // O jogo devolve o número de cópias rodando menos um: acima de zero, está rodando.
                bool rodando = Function.Call<int>(Hash.GET_NUMBER_OF_THREADS_RUNNING_THE_SCRIPT_WITH_THIS_HASH,
                    Game.GenerateHash(ficha.Script)) > 0;
                if (rodando)
                {
                    _fichaAtual = ficha;
                    break;
                }
            }

            return _fichaAtual;
        }
    }
}
