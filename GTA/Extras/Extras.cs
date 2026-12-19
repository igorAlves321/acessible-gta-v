using System;

namespace GtaAcessivel
{
    /// <summary>
    /// Liga os extras ao ciclo do mod. Cada um tem os seus arquivos:
    /// - Tumulto.cs, FaseDoTumulto.cs, BrigasDeRua.cs, Briga.cs e EscolhaDeBrigoes.cs.
    /// - AvisoDeFogo.cs, VigiaDeFogo.cs, LeitorDeFogo.cs e ApagadorDeFogo.cs.
    /// - Bebida.cs e AndarDeBebado.cs.
    /// </summary>
    public partial class ModPrincipal
    {
        private readonly Tumulto _tumulto = new Tumulto(DescreverPosicao);
        private readonly Bebida _bebida = new Bebida();
        private readonly ApagadorDeFogo _apagador = new ApagadorDeFogo();
        private ParteDoTick _avisoDeFogo;

        private ParteDoTick AvisoDeFogo => _avisoDeFogo ??= new ParteDoTick("no aviso de fogo", TickAvisoDeFogo);

        /// <summary>Chamado a cada tick pelo ModPrincipal, antes do combate.</summary>
        private void TickExtras()
        {
            // No menu de pausa sem pausa o jogo continua, mas a fala é do menu.
            Proteger("no tumulto", () => _tumulto.Tick(MenuDePausaAberto), _tumulto.Desfazer);
            Proteger("no efeito da bebida", _bebida.Tick, _bebida.Desfazer);
            Proteger("ao apagar o fogo", _apagador.Tick, _apagador.Desistir);
            AvisoDeFogo.Rodar();
        }

        private void EncerrarExtras()
        {
            DesfazerAoEncerrar("o tumulto", _tumulto.Desfazer);
            DesfazerAoEncerrar("o efeito da bebida", _bebida.Desfazer);
        }

        /// <summary>O erro de um não pode deixar o outro sem desfazer.</summary>
        private static void DesfazerAoEncerrar(string oQue, Action desfazer)
        {
            try
            {
                desfazer();
            }
            catch (Exception ex)
            {
                Log.Erro("Erro ao desfazer " + oQue + ".", ex);
            }
        }
    }
}
