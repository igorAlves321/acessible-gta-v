using System;

namespace GtaAcessivel
{
    /// <summary>
    /// Uma parte do trabalho de cada tick que, se der erro, não cala as outras. O
    /// erro é falado e logado uma vez só: repetido todo frame, encheria o log.
    /// </summary>
    public sealed class ParteDoTick
    {
        private readonly string _onde;
        private readonly Action _rodar;
        private bool _avisouErro;

        /// <param name="onde">Completa a frase "Erro ...", por exemplo "no radar".</param>
        public ParteDoTick(string onde, Action rodar)
        {
            _onde = onde;
            _rodar = rodar;
        }

        public void Rodar()
        {
            try
            {
                _rodar();
            }
            catch (Exception ex)
            {
                if (_avisouErro)
                    return;

                _avisouErro = true;
                Log.Erro("Erro " + _onde + ".", ex);
                Fala.Pedir(Texto.De("Erro {0}. Veja o log.", Texto.De(_onde)), PrioridadeDaFala.Critica);
            }
        }
    }
}
