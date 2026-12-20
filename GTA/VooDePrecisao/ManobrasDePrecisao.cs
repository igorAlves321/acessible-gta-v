using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Ctrl+NumPad 9: a manobra de precisão que serve pra situação de agora. Com
    /// uma delas em andamento, a tecla cancela. Elas usam o ciclo do piloto
    /// automático (como as do menu Piloto), então NumPad asterisco também cancela
    /// e as setas mudam a altura e a velocidade.
    /// </summary>
    public partial class ModPrincipal
    {
        private readonly PairarNoPonto _pairar =
            new PairarNoPonto(LerAlvoDePrecisao, () => Configuracao.Atual.Voos.Precisao);

        private readonly EngatarComOGancho _engatarComGancho = new EngatarComOGancho(LerAlvoDePrecisao);

        private readonly EncostarNoAviao _encostarNoAviao = new EncostarNoAviao(LerAlvoDePrecisao);

        /// <summary>Uma opção da tecla: quando ela serve e o que faz. Ficam na ordem em que são testadas.</summary>
        private sealed class OpcaoDeManobra
        {
            public OpcaoDeManobra(Func<Ped, Vehicle, bool> serve, Action fazer)
            {
                Serve = serve;
                Fazer = fazer;
            }

            public Func<Ped, Vehicle, bool> Serve { get; }

            public Action Fazer { get; }
        }

        /// <summary>As manobras do voo de precisão. Manobra nova é uma linha aqui e uma em OpcoesDeManobra.</summary>
        private JeitoDeIr[] ManobrasDePrecisao => new JeitoDeIr[] { _pairar, _engatarComGancho, _encostarNoAviao };

        /// <summary>Do mais específico pro mais geral: a primeira que serve é a que roda.</summary>
        private OpcaoDeManobra[] OpcoesDeManobra() => new[]
        {
            new OpcaoDeManobra((eu, veiculo) => _pousoGuiado.Ativo || (veiculo == null && AlturaDeVoo.DeParaquedas(eu)),
                AlternarPousoGuiado),
            new OpcaoDeManobra((eu, veiculo) => Cargobob.Eh(veiculo) && Cargobob.Carga(veiculo) != null, SoltarCarga),
            new OpcaoDeManobra((eu, veiculo) => Cargobob.Eh(veiculo), () => LigarManobra(_engatarComGancho)),
            new OpcaoDeManobra((eu, veiculo) => veiculo != null && veiculo.Type == VehicleType.Helicopter,
                () => LigarManobra(_pairar)),
            new OpcaoDeManobra((eu, veiculo) => veiculo != null && veiculo.Type == VehicleType.Plane,
                () => LigarManobra(_encostarNoAviao)),
        };

        private bool ManobraDeVooLigada => _pilotoLigado && Array.IndexOf(ManobrasDePrecisao, _jeitoDoPiloto) >= 0;

        private void ManobraDeVooDePrecisao()
        {
            if (ManobraDeVooLigada)
            {
                LigarManobra(_jeitoDoPiloto);
                return;
            }

            Ped eu = Game.Player.Character;
            Vehicle veiculo = Veiculos.AtualDe(eu);
            OpcaoDeManobra opcao = Array.Find(OpcoesDeManobra(), o => o.Serve(eu, veiculo));
            if (opcao == null)
            {
                Fala.Pedir(Texto.De("Nenhuma manobra de precisão aqui. Use de helicóptero, de avião ou de paraquedas."));
                return;
            }

            opcao.Fazer();
        }

        /// <summary>Pelo menu: a manobra de helicóptero, sem depender da situação.</summary>
        private void PairarSobreOAlvo() => LigarManobra(_pairar);

        private void EngatarComOGancho() => LigarManobra(_engatarComGancho);

        private void EncostarNoAviaoAlvo() => LigarManobra(_encostarNoAviao);
    }
}
