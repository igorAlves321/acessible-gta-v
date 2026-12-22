using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Um veículo guardado numa garagem fechada: o portão das casas abre sozinho quando o
    /// jogador chega pela frente, mas por trás ou pelo lado só tem parede. Aqui o mod acha
    /// o portão a partir do veículo e diz onde parar na frente dele.
    /// </summary>
    public static class PortaoDaGaragem
    {
        // Um portão é largo, alto e fino; uma caixa ou uma prateleira não é as três coisas.
        private const float LarguraMinimaM = 2.5f;
        private const float AlturaMinimaM = 1.8f;
        private const float GrossuraMaximaM = 0.6f;

        private const float AteOndeProcuraM = 12f;

        /// <summary>Daqui o portão abre, e ele tem espaço pra subir sem encostar no jogador.</summary>
        private const float NaFrenteDoPortaoM = 4f;

        /// <summary>Acima do para-choque e do que fica no chão da garagem.</summary>
        private const float AlturaDoRaioM = 0.5f;

        /// <summary>Entre a pessoa e o veículo tem uma parede ou um portão fechado?</summary>
        public static bool TemParedeAte(Ped pessoa, Vehicle veiculo)
        {
            RaycastResult raio = World.Raycast(Corpo.Peito(pessoa), veiculo.Position + Vector3.WorldUp * AlturaDoRaioM,
                IntersectFlags.Map | IntersectFlags.Objects, pessoa);
            return raio.DidHit && (raio.HitEntity == null || EhPortao(raio.HitEntity));
        }

        /// <summary>Onde parar pra o portão abrir. False se o veículo não está atrás de um portão fechado.</summary>
        public static bool TentarFrente(Vehicle veiculo, out Vector3 frente)
        {
            Vector3 de = veiculo.Position + Vector3.WorldUp * AlturaDoRaioM;
            // Quase sempre se estaciona de frente ou de ré pro portão.
            foreach (Vector3 lado in new[] { -veiculo.ForwardVector, veiculo.ForwardVector, veiculo.RightVector, -veiculo.RightVector })
            {
                RaycastResult raio = World.Raycast(de, de + lado * AteOndeProcuraM,
                    IntersectFlags.Map | IntersectFlags.Objects, veiculo);
                if (!raio.DidHit || !EhPortao(raio.HitEntity))
                    continue;

                Vector3 portao = raio.HitEntity.Position;
                frente = portao + ParaFora(raio.HitEntity, lado) * NaFrenteDoPortaoM;
                if (Terreno.TentarChao(frente, out float chao))
                    frente.Z = chao;
                return true;
            }

            frente = Vector3.Zero;
            return false;
        }

        /// <summary>Reto pra fora do portão, mesmo com o carro torto lá dentro.</summary>
        private static Vector3 ParaFora(Entity portao, Vector3 lado)
        {
            var (minimo, maximo) = portao.Model.Dimensions;
            Vector3 reto = maximo.X - minimo.X >= maximo.Y - minimo.Y ? portao.ForwardVector : portao.RightVector;
            if (Vector3.Dot(reto, lado) < 0f)
                reto = -reto;
            reto.Z = 0f;
            return Vector3.Normalize(reto);
        }

        private static bool EhPortao(Entity coisa)
        {
            if (!(coisa is Prop) || !coisa.Exists())
                return false;

            var (minimo, maximo) = coisa.Model.Dimensions;
            Vector3 tamanho = maximo - minimo;
            return Math.Max(tamanho.X, tamanho.Y) >= LarguraMinimaM
                && Math.Min(tamanho.X, tamanho.Y) <= GrossuraMaximaM
                && tamanho.Z >= AlturaMinimaM;
        }
    }
}
