using System;
using System.Collections.Generic;
using System.Text;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// O que aparece na tela agora, como quem enxerga passa o olho pela imagem:
    /// "No quadro: Alvo vermelho: Homem, parado, 80 metros, à esquerda. Sultan,
    /// parado, vazio, 40 metros, no centro." Serve pra achar o carro ou a pessoa
    /// certa pela vista, com qualquer câmera.
    ///
    /// Primeiro os alvos marcados pelo jogo, depois o resto, do mais perto pro
    /// mais longe. Quem está atrás de parede fica de fora, menos os alvos, que
    /// são ditos com "escondido".
    /// </summary>
    public partial class ModPrincipal
    {
        // Cada conferência de parede no caminho é um raio: com muita gente na tela, só as mais perto.
        private const int ConferidasNoQuadro = 30;

        // Objeto de missão marcado no mapa entra na lista mesmo longe, até aqui.
        private const float RaioDosAlvosNaVistaM = 400f;

        // Batida do raio a menos que isso antes da coisa ainda é a própria coisa (ou o chão em que ela pisa).
        private const float FolgaDaParedeNoCaminhoM = 1.5f;

        private void FalarQuadroDaCamera()
        {
            if (Game.IsLoading || Game.IsPaused)
            {
                Fala.Pedir(Texto.De("Espere o jogo voltar."));
                return;
            }

            CameraDaTela camera = CameraDaTela.Agora();
            List<CoisaNoQuadro> coisas = CoisasNoQuadro(camera, comObjetos: false);
            JuntarObjetosMarcados(coisas, camera);
            coisas.Sort((a, b) => a.Distancia.CompareTo(b.Distancia));

            var alvos = new List<string>();
            var resto = new List<string>();
            int conferidas = 0;
            foreach (CoisaNoQuadro coisa in coisas)
            {
                if (conferidas++ >= ConferidasNoQuadro)
                    break;

                bool alvo = CorDoAlvo(coisa.Coisa) != CorDoObjetivo.Nenhuma;
                bool escondida = TemParedeNoCaminho(camera, coisa);
                if (escondida && !alvo)
                    continue;

                string onde = OndeNaTela(camera, coisa.GrausADireita, coisa.GrausAcima) ?? Texto.De("no centro");
                if (escondida)
                    onde += ", " + Texto.De("escondido");
                (alvo ? alvos : resto).Add(FraseDaCoisaNaVista(coisa.Coisa, coisa.Distancia, onde));
            }

            alvos.AddRange(resto);
            FalarQuadro(alvos);
        }

        /// <summary>Objetos marcados como alvo (uma bomba, uma caixa), que a varredura de pessoas e veículos não pega.</summary>
        private static void JuntarObjetosMarcados(List<CoisaNoQuadro> coisas, CameraDaTela camera)
        {
            var marcados = new List<Prop>();
            foreach (Blip marcador in World.GetAllBlips())
            {
                if (marcador != null && marcador.Exists() && marcador.Entity is Prop objeto && objeto.Exists()
                    && DistanciaDaCamera(camera, objeto.Position) <= RaioDosAlvosNaVistaM)
                    marcados.Add(objeto);
            }

            Juntar(coisas, camera, marcados.ToArray());
        }

        /// <summary>Se o mapa ou um objeto fica entre a câmera e a coisa.</summary>
        private static bool TemParedeNoCaminho(CameraDaTela camera, CoisaNoQuadro coisa)
        {
            Vector3 alvo = coisa.Coisa.Position;
            RaycastResult raio = World.Raycast(camera.Posicao, alvo, IntersectFlags.Map | IntersectFlags.Objects, Corpo.De(Game.Player.Character));
            if (!raio.DidHit)
                return false;

            Entity batida = raio.HitEntity;
            if (batida != null && batida.Handle == coisa.Coisa.Handle)
                return false;

            return DistanciaDaCamera(camera, raio.HitPosition) < coisa.Distancia - RaioDoModelo(coisa.Coisa) - FolgaDaParedeNoCaminhoM;
        }

        private void FalarQuadro(List<string> frases)
        {
            if (frases.Count == 0)
            {
                Fala.Pedir(Texto.De("Ninguém nem nenhum veículo no quadro."));
                return;
            }

            int limite = _config.LimiteDeItensNasListas < 1 ? 10 : _config.LimiteDeItensNasListas;
            int lidas = Math.Min(limite, frases.Count);

            var texto = new StringBuilder(Texto.De("No quadro")).Append(": ");
            for (int i = 0; i < lidas; i++)
                texto.Append(frases[i]).Append(". ");

            // O que não foi lido é contado em voz alta, nunca some calado.
            if (frases.Count > lidas)
                texto.Append(Texto.De("E mais {0}.", frases.Count - lidas));

            Fala.Pedir(texto.ToString().TrimEnd());
        }
    }
}
