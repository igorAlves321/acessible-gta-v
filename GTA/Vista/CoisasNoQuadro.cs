using System;
using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>Uma coisa que aparece na tela, com onde ela aparece.</summary>
    internal struct CoisaNoQuadro
    {
        public Entity Coisa;
        public float Distancia;
        public float GrausADireita;
        public float GrausAcima;
        public float GrausDoCentro;
    }

    /// <summary>
    /// Pessoas, veículos e objetos que a câmera mostra agora, sem olhar o que está
    /// na frente deles. Varre só quando o jogador pede, nunca no tick.
    /// </summary>
    public partial class ModPrincipal
    {
        // Longe assim uma pessoa vira um ponto na tela, mesmo com zoom de luneta.
        private const float RaioDasPessoasNaVistaM = 250f;

        // Veículo é maior: dá pra achar um carro de cima de um helicóptero.
        private const float RaioDosVeiculosNaVistaM = 400f;

        // Objeto é o que mais tem no mapa; longe, a lista seria só objeto sem nome.
        private const float RaioDosObjetosNaVistaM = 60f;

        /// <param name="comObjetos">Objetos entram só quando a pergunta é sobre um ponto: numa lista, eles abafam o resto.</param>
        private List<CoisaNoQuadro> CoisasNoQuadro(CameraDaTela camera, bool comObjetos)
        {
            var coisas = new List<CoisaNoQuadro>();
            Juntar(coisas, camera, World.GetNearbyPeds(camera.Posicao, RaioDasPessoasNaVistaM));
            Juntar(coisas, camera, World.GetNearbyVehicles(camera.Posicao, RaioDosVeiculosNaVistaM));
            if (comObjetos)
                Juntar(coisas, camera, World.GetNearbyProps(camera.Posicao, RaioDosObjetosNaVistaM));
            return coisas;
        }

        private static void Juntar<T>(List<CoisaNoQuadro> coisas, CameraDaTela camera, T[] achadas) where T : Entity
        {
            foreach (T coisa in achadas)
            {
                try
                {
                    if (coisa == null || !coisa.Exists() || !coisa.IsVisible || EhDoJogador(coisa))
                        continue;

                    // Arma na mão, cigarro, celular: vêm junto com quem segura.
                    if (coisa is Prop && coisa.IsAttached())
                        continue;

                    if (!camera.AnguloAte(coisa.Position, out float direita, out float acima) || !camera.NoQuadro(direita, acima))
                        continue;

                    coisas.Add(new CoisaNoQuadro
                    {
                        Coisa = coisa,
                        Distancia = DistanciaDaCamera(camera, coisa.Position),
                        GrausADireita = direita,
                        GrausAcima = acima,
                        GrausDoCentro = CameraDaTela.DistanciaDoCentro(direita, acima),
                    });
                }
                catch (Exception ex)
                {
                    // Uma coisa que some no meio da varredura não pode derrubar a resposta.
                    Log.Erro("Coisa ignorada na vista da câmera.", ex);
                }
            }
        }
    }
}
