using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace GtaAcessivel
{
    /// <summary>Ajustes do combate, dentro do gtaAcessivel.json.</summary>
    public class ConfiguracaoDoCombate
    {
        /// <summary>Diz quantos inimigos tem por perto, onde está o mais próximo e quando o perigo acabou.</summary>
        public bool AvisarInimigos { get; set; } = true;

        /// <summary>Bipa do lado de cada um dos inimigos mais próximos.</summary>
        public bool BiparInimigos { get; set; } = true;

        /// <summary>Até onde procura inimigos, em metros.</summary>
        public float RaioDosInimigos { get; set; } = 80f;

        /// <summary>Com a arma apontada, diz quem está na mira e se morreu.</summary>
        public bool FalarNaMira { get; set; } = true;

        /// <summary>
        /// Com o botão de mirar apertado, vira a mira sozinha pro inimigo visível
        /// mais perto do centro e segura nele. Vem ligado: sem ela, quem não enxerga não acerta ninguém.
        /// </summary>
        public bool PrenderMira { get; set; } = true;

        /// <summary>
        /// Em missão, a mira presa vale mesmo com PrenderMira desligado, e vai primeiro em
        /// quem (ou no que) a missão marcou de vermelho.
        /// </summary>
        public bool TravarNoAlvoDaMissao { get; set; } = true;

        /// <summary>Em missão, o tiro não sai com um amigo na mira: matar ele falha a missão.</summary>
        public bool NaoAtirarEmAmigo { get; set; } = true;

        /// <summary>Quando a missão manda se proteger, ir até o ponto e encostar sem o jogador pedir.</summary>
        public bool ProtegerSozinho { get; set; } = true;

        /// <summary>Com o piloto a pé ligado, a mira vai sozinha pros inimigos, e o jogador só atira.</summary>
        public bool MirarNoPiloto { get; set; } = true;

        /// <summary>Com o piloto a pé ligado, ele vai sozinho pra proteção mais perto na luta.</summary>
        public bool ProtegerNoPiloto { get; set; } = true;

        /// <summary>Num tiroteio de mão vazia, em missão, empunha a arma que o jogador tem, ou avisa que não tem.</summary>
        public bool EmpunharArma { get; set; } = true;

        /// <summary>No que a mira presa segura: "Pessoas" (inimigos), "Veiculos" (com inimigo dentro ou marcados de vermelho) ou "Objetos" (marcados pela missão).</summary>
        [JsonConverter(typeof(StringEnumConverter))]
        public AlvoDaMira AlvoDaMira { get; set; } = AlvoDaMira.Pessoas;

        /// <summary>Até onde a mira presa procura veículos, em metros. Helicóptero costuma estar longe.</summary>
        public float RaioDosVeiculosNaMira { get; set; } = 250f;

        /// <summary>Até onde a mira presa procura objetos marcados pela missão, em metros.</summary>
        public float RaioDosObjetosNaMira { get; set; } = 80f;

        /// <summary>
        /// Com a mira presa ligada, ela também vale sentado num veículo: arma pela
        /// janela (segurando o botão de mirar do veículo) ou arma fixa, como a de um helicóptero.
        /// </summary>
        public bool PrenderMiraNoVeiculo { get; set; } = true;

        /// <summary>
        /// Com a mira presa, um puxão rápido do mouse ou do analógico direito pra
        /// esquerda sobe pelo corpo do alvo (até a cabeça) e pra direita desce (até as pernas).
        /// Num veículo, o mesmo puxão troca entre motorista, meio, motor e pneus.
        /// </summary>
        public bool TrocarParteDoCorpo { get; set; } = true;

        /// <summary>Numa luta a pé, bipa do lado da proteção mais perto contra o inimigo mais próximo e diz onde ela está.</summary>
        public bool AvisarCobertura { get; set; } = true;

        /// <summary>Sons de acerto, tiro na cabeça e morte causados por você.</summary>
        public bool TonsDeAcerto { get; set; } = true;

        /// <summary>Diz a arma e a munição ao trocar, e avisa quando o pente está acabando.</summary>
        public bool AvisarMunicao { get; set; } = true;

        /// <summary>
        /// Mirando a pé, um bipe curto quando a câmera passa pra outra faixa de inclinação:
        /// mais agudo pra cima, mais grave pra baixo. Vem desligado.
        /// </summary>
        public bool TomDaInclinacao { get; set; } = false;

        /// <summary>Ajuda: o pente nunca esvazia. Vem desligado.</summary>
        public bool MunicaoInfinita { get; set; } = false;

        /// <summary>Ajuda: nada fere o jogador. Vem desligado.</summary>
        public bool JogadorInvencivel { get; set; } = false;

        /// <summary>Ajuda: a polícia ignora o jogador e a estrela de procurado some assim que aparece. Vem desligado.</summary>
        public bool PoliciaIgnora { get; set; } = false;

        /// <summary>Volume dos sons do combate, de 0 a 1.</summary>
        public float Volume { get; set; } = 0.5f;
    }
}
