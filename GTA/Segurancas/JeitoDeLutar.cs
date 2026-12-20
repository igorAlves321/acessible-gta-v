using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Põe o estilo de combate numa pessoa e sabe desfazer: guarda o movimento e a
    /// distância que o jogo deu a ela ao nascer, pra o equilibrado voltar exatamente a eles.
    /// </summary>
    internal sealed class JeitoDeLutar
    {
        // Raio, em metros, da área em volta do jogador de onde o segurança "colado" não sai pra lutar.
        private const float RaioColadoEmMim = 8f;

        private readonly Ped _pessoa;
        private readonly int _movimentoDoJogo;
        private readonly int _alcanceDoJogo;
        private bool _mudado;
        private bool _presoAoJogador;

        /// <summary>Crie logo depois de criar a pessoa, antes de qualquer estilo.</summary>
        public JeitoDeLutar(Ped pessoa)
        {
            _pessoa = pessoa;
            _movimentoDoJogo = AtributosDeCombate.LerMovimento(pessoa);
            _alcanceDoJogo = AtributosDeCombate.LerAlcance(pessoa);
        }

        /// <param name="seguindo">Só quem segue o jogador fica preso a ele; quem guarda um posto, não.</param>
        public void Aplicar(EstiloDeCombate estilo, bool seguindo)
        {
            if (EstilosDeCombate.MudaOJogo(estilo))
                Mudar(EstilosDeCombate.Movimento(estilo), EstilosDeCombate.Alcance(estilo));
            else
                VoltarAoDoJogo();

            PrenderAoJogador(seguindo && EstilosDeCombate.PrendeAoJogador(estilo));
        }

        private void Mudar(int movimento, int alcance)
        {
            AtributosDeCombate.MudarMovimento(_pessoa, movimento);
            AtributosDeCombate.MudarAlcance(_pessoa, alcance);
            _mudado = true;
        }

        private void VoltarAoDoJogo()
        {
            if (!_mudado)
                return;

            AtributosDeCombate.MudarMovimento(_pessoa, _movimentoDoJogo);
            AtributosDeCombate.MudarAlcance(_pessoa, _alcanceDoJogo);
            _mudado = false;
        }

        /// <summary>A área anda com o jogador. Só é tirada se foi o mod que pôs.</summary>
        private void PrenderAoJogador(bool preso)
        {
            if (preso)
                Function.Call(Hash.SET_PED_DEFENSIVE_SPHERE_ATTACHED_TO_PED, _pessoa, Game.Player.Character,
                    0f, 0f, 0f, RaioColadoEmMim, false);
            else if (_presoAoJogador)
                Function.Call(Hash.REMOVE_PED_DEFENSIVE_AREA, _pessoa, false);

            _presoAoJogador = preso;
        }
    }
}
