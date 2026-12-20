using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Debaixo d'água, fala a que profundidade o jogador está, a cada poucos
    /// metros que ele desce ou sobe, e avisa quando ele volta à superfície.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDaProfundidadeMs = 500;

        /// <summary>Fala de novo só depois de mudar isso, em metros: nadando, a profundidade oscila o tempo todo.</summary>
        private const int MetrosEntreFalasDeProfundidade = 2;

        private const int SemProfundidadeFalada = -1;

        private readonly Intervalo _medicaoDaProfundidade = new Intervalo(IntervaloDaProfundidadeMs);
        private int _profundidadeFalada = SemProfundidadeFalada;
        private bool _estavaMergulhado;

        private void TickProfundidade()
        {
            if (!_config.Arredores.AvisarProfundidade || !_medicaoDaProfundidade.Passou(Game.GameTime))
                return;

            Ped eu = Game.Player.Character;
            bool mergulhado = eu.IsSwimmingUnderWater;
            if (!mergulhado)
            {
                // Quem só afundou a cabeça, sem ouvir profundidade nenhuma, não precisa ouvir que voltou.
                bool falouProfundidade = _profundidadeFalada != SemProfundidadeFalada;
                if (_estavaMergulhado && falouProfundidade && eu.IsSwimming)
                    Fala.Pedir(Texto.De("Na superfície."));
                _estavaMergulhado = false;
                _profundidadeFalada = SemProfundidadeFalada;
                return;
            }

            _estavaMergulhado = true;
            if (Agua.TentarNivelSemOndas(eu.Position, out float superficie))
                FalarProfundidadeSeMudou((int)Math.Round(superficie - eu.Position.Z));
        }

        private void FalarProfundidadeSeMudou(int metros)
        {
            bool primeira = _profundidadeFalada == SemProfundidadeFalada;
            bool mudou = Math.Abs(metros - _profundidadeFalada) >= MetrosEntreFalasDeProfundidade;
            if (metros < 1 || !(primeira || mudou))
                return;

            _profundidadeFalada = metros;
            Fala.Pedir(Texto.De("{0} de profundidade.", TextoDeDistancia.Metros(metros)));
        }
    }
}
