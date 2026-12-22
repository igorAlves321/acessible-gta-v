using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// O item que o piloto a pé pega de passagem, como quem joga: arma, vida, colete, munição
    /// e dinheiro. Com calma, desvia um pouco; na luta ou com pressa, só o que está quase no
    /// caminho. Só escolhe o item: quem anda é o piloto.
    /// </summary>
    internal sealed class ColetaNoCaminho
    {
        private const float AlcanceM = 10f;
        private const float AlcanceComPressaM = 5f;

        /// <summary>Com pressa, uns 60 graus pra cada lado do caminho.</summary>
        private const float CossenoDoCaminho = 0.5f;

        /// <summary>Ferido, quem luta procura proteção, não item.</summary>
        private const float VidaPraSeArriscar = 0.85f;

        /// <summary>Em cima ou embaixo disso, o item é de outro andar.</summary>
        private const float MesmoAndarM = 1.5f;

        /// <summary>O item encosta no chão: mirando direto nele, o próprio chão pareceria parede.</summary>
        private const float AcimaDoChaoM = 0.5f;

        private const int IntervaloMs = 300;
        private const int DesisteMs = 5000;

        /// <summary>Quem já foi tentado fica anotado; passando disso, a lista recomeça.</summary>
        private const int MaximoDeTentados = 100;

        private readonly Func<bool> _ligada;
        private readonly Intervalo _busca = new Intervalo(IntervaloMs);
        private readonly HashSet<int> _tentados = new HashSet<int>();
        private Prop _item;
        private Vector3 _lugar;
        private int _desisteEm;

        /// <param name="ligada">A opção "Pegar itens no caminho".</param>
        public ColetaNoCaminho(Func<bool> ligada)
        {
            _ligada = ligada;
        }

        /// <summary>Onde está o item que ele vai pegar agora, ou null.</summary>
        public Vector3? Lugar => _item == null ? (Vector3?)null : _lugar;

        public void Largar() => _item = null;

        /// <summary>True se começou ou terminou de ir atrás de um item: o piloto precisa andar pra outro lugar.</summary>
        /// <param name="destino">Pra onde o piloto está indo.</param>
        /// <param name="emLuta">Tem gente atacando o jogador.</param>
        /// <param name="podeDesviar">False quando ele está contornando um obstáculo ou agachado.</param>
        public bool Mudou(Ped eu, Vector3 destino, bool emLuta, bool comPressa, bool podeDesviar)
        {
            bool feridoNaLuta = emLuta && Pessoas.FracaoDaVida(eu) < VidaPraSeArriscar;
            bool pode = _ligada() && podeDesviar && !feridoNaLuta;
            if (_item != null)
            {
                if (pode && _item.Exists() && Game.GameTime < _desisteEm)
                    return false;

                if (pode && _item.Exists())
                    Log.Info("Piloto a pé: não consegui pegar o item, seguindo.");
                Largar();
                return true;
            }

            if (!pode || !_busca.Passou(Game.GameTime))
                return false;

            _item = Escolher(eu, destino, emLuta || comPressa);
            if (_item == null)
                return false;

            if (_tentados.Count >= MaximoDeTentados)
                _tentados.Clear();
            _tentados.Add(_item.Handle);
            _lugar = _item.Position;
            _desisteEm = Game.GameTime + DesisteMs;
            Fala.Pedir(Texto.De("Pegando: {0}.", ArmasNoChao.Nome(_item) ?? ItensNoChao.Nome(_item) ?? Texto.De("Item")));
            return true;
        }

        private Prop Escolher(Ped eu, Vector3 destino, bool soNoCaminho)
        {
            Vector3 aqui = eu.Position;
            Vector3 rumo = Geometria.DirecaoNoChao(destino - aqui);
            Prop melhor = null;
            float menor = soNoCaminho ? AlcanceComPressaM : AlcanceM;
            foreach (Prop item in ItensNoChao.Perto(aqui, menor))
            {
                float distancia = Geometria.Distancia2D(aqui, item.Position);
                bool noCaminho = Vector3.Dot(rumo, Geometria.DirecaoNoChao(item.Position - aqui)) >= CossenoDoCaminho;
                if (distancia > menor || (soNoCaminho && !noCaminho) || _tentados.Contains(item.Handle)
                    || Math.Abs(item.Position.Z - Corpo.AlturaDosPes(eu)) > MesmoAndarM
                    || !Serve(item, eu) || TemParedeNoMeio(eu, item))
                    continue;

                menor = distancia;
                melhor = item;
            }

            return melhor;
        }

        private static bool Serve(Prop item, Ped eu) => ArmasNoChao.Falta(item, eu) || ItensNoChao.Falta(item, eu);

        private static bool TemParedeNoMeio(Ped eu, Prop item) =>
            World.Raycast(eu.Position, item.Position + Vector3.WorldUp * AcimaDoChaoM, IntersectFlags.Map, eu).DidHit;
    }
}
