using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Em que ponto está a tela de falha de missão.</summary>
    internal enum EtapaDaFalha
    {
        /// <summary>Sem tela de falha.</summary>
        Nenhuma,

        /// <summary>O aviso grande com o motivo, ainda sem opções.</summary>
        Aviso,

        /// <summary>Tentar de novo, sair e, às vezes, pular.</summary>
        Opcoes,

        /// <summary>Missão sem saída por aqui: tentar do ponto de controle ou recomeçar, e às vezes pular.</summary>
        OpcoesSemSair,

        /// <summary>Uma pergunta de sim ou não, antes de sair.</summary>
        Confirmar,

        /// <summary>Uma pergunta de sim ou não, antes de pular.</summary>
        ConfirmarPular,
    }

    /// <summary>
    /// O que o jogo guarda na memória sobre a tela de falha de missão. Quem desenha a
    /// tela é o script replay_controller; o motivo é a chave de um texto, gravada pela
    /// missão antes de falhar. Os lugares vieram de github.com/calamity-inc/GTA-V-Decompiled-Scripts
    /// (replay_controller.c e armenian1.c, 1.73-3889.0) e valem só pra essa versão.
    /// </summary>
    internal static class MemoriaDaFalha
    {
        private const int VersaoConhecida = 3889;

        private static readonly int ScriptDaTela = Game.GenerateHash("replay_controller");

        // O estado da tela, e os campos dele que o mod usa.
        private const int Estado = 102486;
        private const int CampoDoPontoDeControle = 2;
        private const int CampoDoTipo = 11;

        // Os números do estado que mostram alguma coisa. Os outros (6 a 13) são o jogo
        // carregando, voltando ou saindo, sem nada na tela pra ler.
        private const int EstadoDoAviso = 0;
        private const int EstadoDasOpcoes = 1;
        private const int EstadoDasOpcoesSemSair = 2;
        private const int EstadoDeTemCerteza = 3;
        private const int EstadoDeConfirmarSaida = 4;
        private const int EstadoDeConfirmarPular = 5;
        private const int MaiorEstado = 13;

        // Do tipo depende a tela que vem depois do aviso.
        private const int TipoSemSair = 1;
        private const int TipoSemOpcoes = 2;

        // O bit 0 diz que a missão está sendo repetida pelo menu: aí dá pra sair.
        private const int RepetindoMissaoGlobal = 80586;

        // O tipo de tela que troca o título pelo de minijogo.
        private const int TipoMinijogo = 5;

        // A chave do motivo e a parte que entra na lacuna dele: textos de até 15 letras.
        private const int ChaveDoMotivo = 80570;
        private const int ParteDoMotivo = 80574;

        // Pular aparece quando o jogo oferece, depois de falhar algumas vezes; o outro diz se pula a missão toda.
        private const int PodePularGlobal = 96637;
        private const int PulaAMissaoGlobal = 96639;

        public static bool VersaoConhecidaDoJogo => MemoriaDoJogo.Versao == VersaoConhecida;

        /// <summary>A etapa de agora, ou Nenhuma. Só com VersaoConhecidaDoJogo.</summary>
        public static EtapaDaFalha Etapa
        {
            get
            {
                if (Function.Call<int>(Hash.GET_NUMBER_OF_THREADS_RUNNING_THE_SCRIPT_WITH_THIS_HASH, ScriptDaTela) <= 0)
                    return EtapaDaFalha.Nenhuma;

                switch (NumeroDoEstado)
                {
                    case EstadoDoAviso: return EtapaDaFalha.Aviso;
                    case EstadoDasOpcoes: return EtapaDaFalha.Opcoes;
                    case EstadoDasOpcoesSemSair: return EtapaDaFalha.OpcoesSemSair;
                    case EstadoDeTemCerteza:
                    case EstadoDeConfirmarSaida: return EtapaDaFalha.Confirmar;
                    case EstadoDeConfirmarPular: return EtapaDaFalha.ConfirmarPular;
                    default: return EtapaDaFalha.Nenhuma;
                }
            }
        }

        /// <summary>A tela de opções que o jogo vai mostrar quando o aviso acabar. Já está decidida durante o aviso.</summary>
        public static EtapaDaFalha DepoisDoAviso
        {
            get
            {
                switch (Global(Estado).Campo(CampoDoTipo).Inteiro())
                {
                    case TipoSemOpcoes: return EtapaDaFalha.Nenhuma;
                    case TipoSemSair:
                        return (Global(RepetindoMissaoGlobal).Inteiro() & 1) != 0 ? EtapaDaFalha.Opcoes : EtapaDaFalha.OpcoesSemSair;
                    default: return EtapaDaFalha.Opcoes;
                }
            }
        }

        /// <summary>O número cru do estado, pro log. Fora de 0 a 13, o lugar está errado.</summary>
        public static int NumeroDoEstado => Global(Estado).Inteiro();

        public static bool EstadoValido => NumeroDoEstado >= 0 && NumeroDoEstado <= MaiorEstado;

        /// <summary>A chave do texto do motivo ("AR1_FAILBUDDY"), ou vazio se a missão não deu um.</summary>
        public static string Motivo => Global(ChaveDoMotivo).Texto() ?? "";

        /// <summary>A chave do texto que entra na lacuna do motivo, ou vazio.</summary>
        public static string Parte => Global(ParteDoMotivo).Texto() ?? "";

        /// <summary>True com um ponto de controle pra tentar de novo dele, na tela sem sair.</summary>
        public static bool TemPontoDeControle => Global(Estado).Campo(CampoDoPontoDeControle).Inteiro() > 0;

        public static bool Minijogo => Global(Estado).Campo(CampoDoTipo).Inteiro() == TipoMinijogo;

        /// <summary>O jogo não oferece pular na pergunta "tem certeza", mesmo que ofereça nas opções.</summary>
        public static bool PodePular =>
            Global(PodePularGlobal).Inteiro() == 1 && NumeroDoEstado != EstadoDeTemCerteza;

        public static bool PulaAMissaoToda => Global(PulaAMissaoGlobal).Inteiro() == 1;

        /// <summary>Qual das duas perguntas de sair está na tela: a de "tem certeza" ou a outra.</summary>
        public static bool PerguntaTemCerteza => NumeroDoEstado == EstadoDeTemCerteza;

        private static GlobalVariable Global(int indice) => GlobalVariable.Get(indice);
    }
}
