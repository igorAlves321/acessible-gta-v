using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// O que está no centro da tela, do jeito que quem enxerga põe a mira ou o
    /// meio da câmera numa coisa e vê o que é: "Alvo vermelho: Homem, parado,
    /// 42 metros". Vale pra qualquer câmera: a de sempre, a do celular, a da
    /// luneta e a de uma missão.
    ///
    /// Primeiro lança um raio do centro da tela. Se ele bate numa pessoa, veículo
    /// ou objeto, é isso. Se não, procura a coisa mais perto do centro que o raio
    /// não deixou de fora (uma pessoa longe é fina demais pro raio acertar).
    /// </summary>
    public partial class ModPrincipal
    {
        // Mais longe que isso o jogo nem carrega os detalhes do cenário.
        private const float AlcanceDoCentroM = 600f;

        // Coisa um pouco atrás de onde o raio bateu ainda aparece no centro (encostada na parede, por exemplo).
        private const float FolgaAtrasDaBatidaM = 3f;

        // Fração da metade da tela, de cima a baixo, que ainda conta como centro: com zoom, o centro encolhe junto.
        private const float FracaoDoCentro = 0.06f;

        // Mesmo com muito zoom, a mira de quem enxerga não para mais firme que isso.
        private const float CentroMinimoGraus = 0.4f;

        // Se o raio bate no próprio jogador (sentado no carro, com a câmera atrás), recomeça um pouco depois dele.
        private const int TentativasDoRaio = 3;
        private const float PassoDepoisDoJogadorM = 0.5f;

        // Com a normal assim pra cima (ou pra baixo), a superfície é chão (ou teto), não parede.
        private const float NormalDeChao = 0.7f;

        // Diferença entre o fundo e a superfície da água que já conta como água no caminho.
        private const float AguaQueConta = 0.3f;

        private void FalarCentroDaCamera()
        {
            if (Game.IsLoading || Game.IsPaused)
            {
                Fala.Pedir(Texto.De("Espere o jogo voltar."));
                return;
            }

            CameraDaTela camera = CameraDaTela.Agora();
            RaycastResult raio = RaioDoCentro(camera);

            Entity batida = raio.DidHit ? raio.HitEntity : null;
            if (batida != null && batida.Exists() && !EhDoJogador(batida))
            {
                Fala.Pedir(FraseDaCoisaNaVista(batida, DistanciaDaCamera(camera, raio.HitPosition), null));
                return;
            }

            float ateABatida = raio.DidHit ? DistanciaDaCamera(camera, raio.HitPosition) : AlcanceDoCentroM;
            if (TentarMaisPertoDoCentro(camera, ateABatida, out CoisaNoQuadro achada))
            {
                Fala.Pedir(FraseDaCoisaNaVista(achada.Coisa, achada.Distancia,
                    OndeNaTela(camera, achada.GrausADireita, achada.GrausAcima)));
                return;
            }

            Fala.Pedir(raio.DidHit ? DescreverSuperficie(camera, raio) : Texto.De("Nada no centro até {0}.",
                TextoDeDistancia.MetrosOuQuilometros(AlcanceDoCentroM)));
        }

        /// <summary>O raio do centro da tela, passando pelo próprio jogador se ele estiver no caminho.</summary>
        private static RaycastResult RaioDoCentro(CameraDaTela camera)
        {
            Ped eu = Game.Player.Character;
            Entity ignorar = Corpo.De(eu);
            Vector3 de = camera.Posicao;
            Vector3 ate = camera.Posicao + camera.Frente * AlcanceDoCentroM;
            const IntersectFlags camadas = IntersectFlags.Map | IntersectFlags.Vehicles | IntersectFlags.Peds | IntersectFlags.Objects;

            RaycastResult raio = World.Raycast(de, ate, camadas, ignorar);
            for (int i = 1; i < TentativasDoRaio && raio.DidHit && raio.HitEntity != null && EhDoJogador(raio.HitEntity); i++)
            {
                de = raio.HitPosition + camera.Frente * PassoDepoisDoJogadorM;
                raio = World.Raycast(de, ate, camadas, ignorar);
            }

            return raio;
        }

        /// <summary>
        /// A coisa que mais cobre o centro da tela, contando o tamanho dela: um
        /// caminhão perto cobre muito mais que uma pessoa longe.
        /// </summary>
        private bool TentarMaisPertoDoCentro(CameraDaTela camera, float ateABatida, out CoisaNoQuadro achada)
        {
            achada = default;
            float centro = Math.Max(CentroMinimoGraus, camera.MeioCampoVertical * FracaoDoCentro);
            float melhor = float.MaxValue;
            bool achou = false;

            foreach (CoisaNoQuadro coisa in CoisasNoQuadro(camera, comObjetos: true))
            {
                float raioDaCoisa = RaioDoModelo(coisa.Coisa);
                if (coisa.Distancia - raioDaCoisa > ateABatida + FolgaAtrasDaBatidaM)
                    continue; // escondida atrás do que o raio acertou

                float tamanhoNaTela = (float)(Math.Atan2(raioDaCoisa, Math.Max(coisa.Distancia, 0.1f)) * 180.0 / Math.PI);
                float foraDoCentro = Math.Max(0f, coisa.GrausDoCentro - tamanhoNaTela);
                if (foraDoCentro > centro)
                    continue;

                // Empate (as duas cobrem o centro): a da frente é a que se vê.
                float nota = foraDoCentro * 1000f + coisa.Distancia;
                if (nota < melhor)
                {
                    melhor = nota;
                    achada = coisa;
                    achou = true;
                }
            }

            return achou;
        }

        /// <summary>Metade do maior lado do modelo, em metros.</summary>
        private static float RaioDoModelo(Entity coisa)
        {
            (Vector3 minimo, Vector3 maximo) = coisa.Model.Dimensions;
            Vector3 tamanho = maximo - minimo;
            return Math.Max(Math.Abs(tamanho.X), Math.Max(Math.Abs(tamanho.Y), Math.Abs(tamanho.Z))) / 2f;
        }

        /// <summary>"Parede, 12 metros", "Chão, 30 metros", "Água, 80 metros".</summary>
        private static string DescreverSuperficie(CameraDaTela camera, RaycastResult raio)
        {
            Vector3 batida = raio.HitPosition;

            // O raio não para na água: passa e bate no fundo. Quem olha vê a superfície.
            if (camera.Frente.Z < 0f && Agua.TentarSuperficie(batida, out float agua) && agua > batida.Z + AguaQueConta)
            {
                float ateAAgua = (agua - camera.Posicao.Z) / camera.Frente.Z;
                if (ateAAgua > 0f)
                    return Texto.De("Água, {0}.", TextoDeDistancia.MetrosOuQuilometros(ateAAgua));
            }

            string distancia = TextoDeDistancia.MetrosOuQuilometros(DistanciaDaCamera(camera, batida));
            float normal = raio.SurfaceNormal.Z;
            if (normal > NormalDeChao)
                return Texto.De("Chão, {0}.", distancia);
            if (normal < -NormalDeChao)
                return Texto.De("Teto, {0}.", distancia);
            return Texto.De("Parede, {0}.", distancia);
        }
    }
}
