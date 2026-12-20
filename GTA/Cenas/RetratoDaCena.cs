using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// O que os dados do jogo dizem de uma cena, sem ver a imagem: onde a câmera
    /// está e quem aparece na frente dela. Não diz o que acontece.
    /// </summary>
    internal sealed class RetratoDaCena
    {
        // Quem está mais longe que isso da câmera quase não aparece na imagem.
        private const float RaioDaCenaM = 30f;

        // Mais nomes que isso numa fala só cansa: o resto vira "mais 2 pessoas".
        private const int NomesNoMaximo = 4;

        private readonly List<string> _nomes = new List<string>();
        private int _outros;

        /// <summary>"Rockford Hills, num lugar fechado".</summary>
        public string Lugar { get; private set; }

        /// <summary>A câmera está dentro de um lugar fechado.</summary>
        public bool Fechado { get; private set; }

        public static Vector3 Camera() => Function.Call<Vector3>(Hash.GET_FINAL_RENDERED_CAM_COORD);

        /// <summary>Só o lugar, pra conferir a troca de lugar sem procurar as pessoas.</summary>
        public static string LugarDa(Vector3 camera) => DescreverLugar(camera, EhFechado(camera));

        public static RetratoDaCena Tirar()
        {
            Vector3 camera = Camera();
            bool fechado = EhFechado(camera);
            var retrato = new RetratoDaCena { Lugar = DescreverLugar(camera, fechado), Fechado = fechado };
            foreach (Ped pessoa in QuemAparece(camera))
                retrato.Contar(pessoa);
            return retrato;
        }

        /// <summary>"Michael, Amanda e mais 2 pessoas", ou null se ninguém aparece.</summary>
        public string Pessoas()
        {
            var partes = new List<string>(_nomes);
            if (_outros == 1)
                partes.Add(Texto.De("mais 1 pessoa"));
            else if (_outros > 1)
                partes.Add(Texto.De("mais {0} pessoas", _outros));

            if (partes.Count == 0)
                return null;
            if (partes.Count == 1)
                return partes[0];
            return Texto.De("{0} e {1}", string.Join(", ", partes.Take(partes.Count - 1)), partes[partes.Count - 1]);
        }

        private static bool EhFechado(Vector3 camera) =>
            Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, camera.X, camera.Y, camera.Z) != 0;

        private static string DescreverLugar(Vector3 camera, bool fechado)
        {
            string bairro = ModPrincipal.NomeDoBairro(camera) ?? Texto.De("Lugar desconhecido");
            return fechado ? Texto.De("{0}, num lugar fechado", bairro) : Texto.De("{0}, ao ar livre", bairro);
        }

        // Do mais perto da câmera pro mais longe: quem está na frente vem primeiro.
        private static IEnumerable<Ped> QuemAparece(Vector3 camera) =>
            World.GetNearbyPeds(camera, RaioDaCenaM)
                .Where(pessoa => pessoa.Exists() && pessoa.IsVisible && pessoa.IsOnScreen && !pessoa.IsDead)
                .OrderBy(pessoa => pessoa.Position.DistanceToSquared(camera));

        private void Contar(Ped pessoa)
        {
            string nome = NomeDePessoa.DaHistoriaOuNulo(pessoa);
            if (nome != null && _nomes.Contains(nome))
                return;

            if (nome != null && _nomes.Count < NomesNoMaximo)
                _nomes.Add(nome);
            else
                _outros++;
        }
    }
}
