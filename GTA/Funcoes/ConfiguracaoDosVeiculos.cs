using System;

namespace GtaAcessivel
{
    /// <summary>Opções do criar veículo e do veículo em que você está, dentro do gtaAcessivel.json.</summary>
    public class ConfiguracaoDosVeiculos
    {
        /// <summary>Muda uma destas opções na configuração em uso e grava o arquivo. Pros menus.</summary>
        public static void Gravar(Action<ConfiguracaoDosVeiculos> mudar)
        {
            mudar(Configuracao.Atual.Veiculo);
            Configuracao.Atual.Salvar();
        }

        /// <summary>Criar veículo: põe você no banco do motorista assim que ele aparece.</summary>
        public bool EntrarNoVeiculoCriado { get; set; } = true;

        /// <summary>Criar veículo: em vez de aparecer perto de você, o mordomo traz o modelo escolhido.</summary>
        public bool MordomoTrazOVeiculoCriado { get; set; }

        /// <summary>Desliga o rádio ao entrar em qualquer veículo. Depois, ligar de novo é com você.</summary>
        public bool RadioSempreDesligado { get; set; }

        /// <summary>O veículo em que você está não leva dano. Em pausa durante missão e cena.</summary>
        public bool VeiculoIndestrutivel { get; set; }
    }
}
