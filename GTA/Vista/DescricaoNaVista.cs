using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Como dizer o que a câmera mostra: quem ou o que é, se o jogo marcou como
    /// alvo, a que distância e em que parte da tela. Usa as mesmas palavras das
    /// listas de perto (NumPad 4, 6 e 8), pra pessoa e veículo soarem igual.
    /// </summary>
    public partial class ModPrincipal
    {
        // Abaixo disso, em fração da metade da tela, o ponto conta como no meio daquele eixo.
        private const float FracaoDoMeioNoQuadro = 0.12f;

        // Acima disso, em fração da metade da tela, já é "à direita" e não "um pouco à direita".
        private const float FracaoDoLadoNoQuadro = 0.5f;

        /// <summary>"Homem, fumando, parado", "Sultan, parado, vazio", "Objeto de 2 metros".</summary>
        private string DescreverNaVista(Entity coisa)
        {
            switch (coisa)
            {
                case Ped pessoa:
                    return DescreverPessoaNaVista(pessoa);
                case Vehicle veiculo:
                    return Veiculos.Nome(veiculo) + SituacaoDoVeiculo(veiculo);
                case Prop objeto:
                    return TamanhoDoObjeto(objeto);
                default:
                    return Texto.De("Algo");
            }
        }

        private static string DescreverPessoaNaVista(Ped pessoa)
        {
            string quem = QuemEPessoa(pessoa);
            if (pessoa.IsDead)
            {
                bool feminina = pessoa.Model.IsFemalePed && !pessoa.Model.IsAnimalPed;
                return quem + ", " + (feminina ? Texto.De("morta") : Texto.De("morto"));
            }

            // O hábito vem antes: é por ele que se reconhece alguém de longe ("o que está fumando").
            string habito = HabitoDaPessoa.De(pessoa);
            return quem + ", " + (habito == null ? "" : habito + ", ") + DetalheDaPessoa(pessoa);
        }

        /// <summary>
        /// A cor do marcador que o jogo pôs na coisa, se for uma das cores de
        /// objetivo (amarelo, azul, vermelho, verde) e o jogador puder ver o marcador.
        /// </summary>
        private static CorDoObjetivo CorDoAlvo(Entity coisa)
        {
            Blip marcador = coisa.AttachedBlip;
            if (marcador == null || !marcador.Exists() || marcador.Alpha == 0 || ExibicaoDoMarcador.Escondido(marcador))
                return CorDoObjetivo.Nenhuma;
            return CorDoMarcador(marcador.Color);
        }

        /// <summary>"Alvo vermelho", pra pôr na frente da descrição.</summary>
        private static string NomeDaMarcaDeAlvo(CorDoObjetivo cor)
        {
            switch (cor)
            {
                case CorDoObjetivo.Amarelo: return Texto.De("Alvo amarelo");
                case CorDoObjetivo.Azul: return Texto.De("Alvo azul");
                case CorDoObjetivo.Vermelho: return Texto.De("Alvo vermelho");
                case CorDoObjetivo.Verde: return Texto.De("Alvo verde");
                default: return null;
            }
        }

        /// <summary>"Alvo vermelho: Homem, parado, 42 metros", ou sem a marca se não é alvo.</summary>
        private string FraseDaCoisaNaVista(Entity coisa, float distancia, string ondeNaTela)
        {
            string frase = DescreverNaVista(coisa) + ", " + TextoDeDistancia.MetrosOuQuilometros(distancia);
            if (ondeNaTela != null)
                frase += ", " + ondeNaTela;

            string marca = NomeDaMarcaDeAlvo(CorDoAlvo(coisa));
            return marca == null ? frase : marca + ": " + frase;
        }

        /// <summary>
        /// Em que parte da tela o ponto aparece: "um pouco à esquerda", "à direita,
        /// acima", ou null no centro. Pela fração da metade da tela, pra valer com zoom ou sem.
        /// </summary>
        private static string OndeNaTela(CameraDaTela camera, float grausADireita, float grausAcima)
        {
            string lado = ParteDoEixo(grausADireita / camera.MeioCampoHorizontal,
                Texto.De("um pouco à direita"), Texto.De("à direita"),
                Texto.De("um pouco à esquerda"), Texto.De("à esquerda"));
            string altura = ParteDoEixo(grausAcima / camera.MeioCampoVertical,
                Texto.De("um pouco acima"), Texto.De("acima"),
                Texto.De("um pouco abaixo"), Texto.De("abaixo"));

            if (lado == null)
                return altura;
            return altura == null ? lado : lado + ", " + altura;
        }

        private static string ParteDoEixo(float fracao, string poucoMais, string mais, string poucoMenos, string menos)
        {
            float tamanho = Math.Abs(fracao);
            if (tamanho < FracaoDoMeioNoQuadro)
                return null;
            if (fracao > 0f)
                return tamanho < FracaoDoLadoNoQuadro ? poucoMais : mais;
            return tamanho < FracaoDoLadoNoQuadro ? poucoMenos : menos;
        }

        /// <summary>A pessoa ou o veículo do próprio jogador, que nunca é "o que a câmera mostra".</summary>
        private static bool EhDoJogador(Entity coisa)
        {
            Ped eu = Game.Player.Character;
            return coisa.Handle == eu.Handle || coisa.Handle == Corpo.De(eu).Handle;
        }

        /// <summary>A distância da câmera até a coisa, que é o que quem olha a tela estima.</summary>
        private static float DistanciaDaCamera(CameraDaTela camera, Vector3 ponto) => camera.Posicao.DistanceTo(ponto);
    }
}
