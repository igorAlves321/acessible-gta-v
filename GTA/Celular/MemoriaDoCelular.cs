using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Em que ponto o celular está, com os números que o jogo dá.</summary>
    internal enum EstadoDoCelular
    {
        Guardando = 3,
        NaLista = 7,
        DentroDaLinha = 8,

        // Tocando, conversando ou esperando uma resposta: quem separa é a ChamadaDoCelular.
        EmChamada = 9,
        Ligando = 10,
    }

    /// <summary>
    /// Os lugares da memória do celular. Vieram de
    /// github.com/calamity-inc/GTA-V-Decompiled-Scripts (cellphone_flashhand.c, os
    /// app*.c e o dialogue_handler.c) e valem só pra versão anotada aqui.
    /// </summary>
    internal static class MemoriaDoCelular
    {
        private const int VersaoConhecida = 3889;

        public const int Contatos = 2349;
        public const int Apps = 9509;
        public const int AppDoLugar = 10050;
        public const int LugarOcupado = 10087;
        public const int Ajustes = 10324;
        public const int Teclado = 9502;
        public const int OrdemDosContatos = 21655;
        public const int EmailsNaoLidos = 46158;
        public const int Emails = 46166;
        public const int ConversasDeEmail = 49491;
        public const int CaixasDeEmail = 55104;
        public const int EmailsMontados = 55466;
        private const int Contato = 8817;
        private const int Atividade = 44921;
        private const int Celular = 21649;
        private const int Salvo = 114963;
        private const int CampoDasMensagens = 14150;
        private const int CampoDosAparelhos = 14060;

        public static bool VersaoConhecidaDoJogo => MemoriaDoJogo.Versao == VersaoConhecida;

        /// <summary>0 Michael, 1 Franklin, 2 Trevor.</summary>
        public static int Dono => Global(Celular).Inteiro();

        public static bool DonoConhecido => Dono >= 0 && Dono <= 2;

        public static EstadoDoCelular Estado => (EstadoDoCelular)Global(Celular).Campo(1).Inteiro();

        /// <summary>O contato da chamada, ou o do menu aberto.</summary>
        public static int ContatoEscolhido => Global(Contato).Inteiro();

        /// <summary>Solto pela cidade, em missão, saindo com um amigo... com os números do jogo.</summary>
        /// <summary>O jogador está solto, sem missão nem atividade.</summary>
        public const int FazendoNada = 15;

        public static int OQueOJogadorFaz => Global(Atividade).Inteiro();

        public static GlobalVariable Mensagens => Salvos(CampoDasMensagens);

        public static GlobalVariable Aparelhos => Salvos(CampoDosAparelhos);

        /// <summary>Um campo do que vai no jogo salvo.</summary>
        public static GlobalVariable Salvos(int campo) => Global(Salvo).Campo(campo);

        public static GlobalVariable Global(int indice) => GlobalVariable.Get(indice);
    }
}
