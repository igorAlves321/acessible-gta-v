using System;
using System.Linq;
using GTA;
using GTA.Math;

namespace Simulador
{
    public static partial class Api
    {
        /// <summary>Um teste de forma (sonda): o caminho, a grossura e o que ignorar.</summary>
        private sealed class Sondagem
        {
            public Vector3 De, Ate;
            public float Raio;
            public IntersectFlags Camadas;
            public Coisa Ignorar;
        }

        /// <summary>
        /// As sondas e os raios do mod batem no chão (plano, na altura da região) e nas
        /// pessoas e veículos (como esferas). Parede não existe no mundo falso.
        /// </summary>
        public static void LigarSondas()
        {
            foreach (string n in new[] { "StartTestCapsule", "StartTestSweptSphere" })
                G("ShapeTest." + n, (s, a) => Sonda(new Sondagem { De = (Vector3)a[0], Ate = (Vector3)a[1], Raio = Convert.ToSingle(a[2]), Camadas = (IntersectFlags)a[3], Ignorar = Cn(a[4]) }));
            G("ShapeTest.StartTestLOSProbe", (s, a) => Sonda(new Sondagem { De = (Vector3)a[0], Ate = (Vector3)a[1], Camadas = (IntersectFlags)a[2], Ignorar = Cn(a[3]) }));
            G("ShapeTest.StartExpensiveSyncTestLOSProbe", (s, a) => Sonda(new Sondagem { De = (Vector3)a[0], Ate = (Vector3)a[1], Camadas = (IntersectFlags)a[2], Ignorar = Cn(a[3]) }));
            G("ShapeTestHandle.GetResult", (s, a) =>
            {
                var r = new ShapeTestResult(__Marca.Valor);
                if (((ShapeTestHandle)s).__Bag.TryGetValue("__sonda", out object sd))
                    Resolver((Sondagem)sd, r.__Bag);
                if (__Stub.Saidas != null && __Stub.Saidas.Length > 0)
                {
                    __Stub.Saidas[0] = r;
                    return ShapeTestStatus.Ready;
                }
                return (ShapeTestStatus.Ready, r);
            });
            G("ShapeTestResult.TryGetHitEntity", (s, a) =>
            {
                ((ShapeTestResult)s).__Bag.TryGetValue("__entidade", out object e);
                if (__Stub.Saidas != null) __Stub.Saidas[0] = (e as Coisa)?.Objeto;
                return e != null;
            });

            G("World.Raycast", (s, a) =>
            {
                var sd = new Sondagem { De = (Vector3)a[0] };
                if (a[1] is Vector3 alvo && a[2] is IntersectFlags f1) { sd.Ate = alvo; sd.Camadas = f1; sd.Ignorar = Cn(a.ElementAtOrDefault(3)); }
                else { sd.Ate = sd.De + Vector3.Normalize((Vector3)a[1]) * Convert.ToSingle(a[2]); sd.Camadas = (IntersectFlags)a[3]; sd.Ignorar = Cn(a.ElementAtOrDefault(4)); }
                var r = new RaycastResult(__Marca.Valor);
                Resolver(sd, r.__Bag);
                if (r.__Bag.TryGetValue("__entidade", out object e)) r.__Bag["HitEntity"] = ((Coisa)e).Objeto;
                return r;
            });
        }

        private static ShapeTestHandle Sonda(Sondagem s)
        {
            var h = new ShapeTestHandle(__Marca.Valor);
            h.__Bag["__sonda"] = s;
            h.__Bag["IsRequestFailed"] = false;
            return h;
        }

        private static void Resolver(Sondagem s, System.Collections.Generic.Dictionary<string, object> bag)
        {
            float melhor = float.MaxValue;
            Vector3 ponto = Vector3.Zero, normal = Vector3.WorldUp;
            Coisa bateu = null;
            Vector3 d = s.Ate - s.De;

            if ((s.Camadas & IntersectFlags.Map) != 0 && d.Z < 0)
            {
                float chao = ChaoEm(s.De) + s.Raio;
                if (s.De.Z >= chao && s.Ate.Z <= chao)
                {
                    float t = (s.De.Z - chao) / (s.De.Z - s.Ate.Z);
                    melhor = t;
                    ponto = s.De + d * t;
                    ponto.Z = ChaoEm(s.De);
                }
            }

            foreach (Coisa c in M.Coisas.Values.Where(c => c.Existe && c != s.Ignorar && c.Veiculo == null))
            {
                bool vale = c.Tipo == TipoDeCoisa.Veiculo ? (s.Camadas & IntersectFlags.Vehicles) != 0
                    : c.Tipo == TipoDeCoisa.Pessoa ? (s.Camadas & IntersectFlags.Peds) != 0
                    : (s.Camadas & IntersectFlags.Objects) != 0;
                if (!vale || (s.Ignorar != null && s.Ignorar.Veiculo == c)) continue;
                if (c == M.Eu || c == M.Eu.Veiculo) continue; // quem sonda é quase sempre o jogador
                float r = (c.Tipo == TipoDeCoisa.Veiculo ? 2.2f : 0.4f) + s.Raio;
                Vector3 centro = c.Posicao;
                float? t = Esfera(s.De, d, centro, r);
                if (t is float tt && tt < melhor)
                {
                    melhor = tt;
                    ponto = s.De + d * tt;
                    normal = Vector3.Normalize(ponto - centro);
                    bateu = c;
                }
            }

            bag["DidHit"] = melhor <= 1f;
            if (melhor > 1f) return;
            bag["HitPosition"] = ponto;
            bag["SurfaceNormal"] = normal;
            if (bateu != null) bag["__entidade"] = bateu;
        }

        /// <summary>De 0 a 1, onde o segmento entra na esfera; nulo se não entra.</summary>
        private static float? Esfera(Vector3 o, Vector3 d, Vector3 c, float r)
        {
            Vector3 m = o - c;
            float a = Vector3.Dot(d, d);
            if (a < 1e-6f) return m.Length() <= r ? 0f : (float?)null;
            float b = Vector3.Dot(m, d), cc = Vector3.Dot(m, m) - r * r;
            if (cc <= 0) return 0f;
            float disc = b * b - a * cc;
            if (disc < 0) return null;
            float t = (-b - (float)Math.Sqrt(disc)) / a;
            return t >= 0 && t <= 1 ? t : (float?)null;
        }
    }
}
