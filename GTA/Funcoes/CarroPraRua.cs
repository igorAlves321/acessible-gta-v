using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Põe o veículo do jogador na rua mais perto: na faixa da direita, virado no
    /// sentido do trânsito, parado e de pé. Serve pro carro preso, capotado num
    /// barranco ou caído num lago, quando nada mais tira ele de lá.
    /// </summary>
    internal static class CarroPraRua
    {
        /// <summary>Andando mais rápido que isso, em m/s, o jogador ainda está dirigindo: sumir com a rua debaixo dele assusta.</summary>
        private const float VelocidadeMaxima = 3f;

        /// <summary>Longe assim das pontas do trecho, em metros, o carro não fica em cima do cruzamento.</summary>
        private const float LongeDaPonta = 10f;

        /// <summary>Se o lugar escolhido estiver ocupado, tenta esses metros pra frente e pra trás no mesmo trecho.</summary>
        private static readonly float[] Deslocamentos = { 0f, 8f, -8f, 16f, -16f };

        /// <summary>Quantos nós de rua com trânsito tentar: dá umas duas ruas em volta.</summary>
        private const int NosPraTentar = 12;

        /// <summary>Folga em volta do carro, em metros, sem ninguém: nem outro carro nem pedestre.</summary>
        private const float FolgaEmVolta = 1.5f;

        /// <summary>A busca do asfalto começa esta altura acima do nó da rua.</summary>
        private const float BuscaDoAsfalto = 3f;

        /// <summary>Solta um pouco acima do asfalto, em metros, pra nenhuma roda nascer enterrada.</summary>
        private const float FolgaAoPor = 0.5f;

        /// <summary>O motivo pra não levar, pronto pra falar, ou null se dá.</summary>
        public static string MotivoPraNaoLevar(Ped eu)
        {
            string motivo = MomentoDoJogo.MotivoPraNaoAgir();
            if (motivo != null)
                return motivo;

            Vehicle veiculo = Veiculos.AtualDe(eu);
            if (veiculo == null)
                return Texto.De("Você está a pé. Entre num veículo primeiro.");
            if (veiculo.IsDead)
                return Texto.De("O veículo está destruído.");
            if (veiculo.Driver != eu)
                return Texto.De("Só dá pra levar o veículo pra rua estando ao volante.");
            if (Corpo.NoAr(eu))
                return Texto.De("O veículo está no ar. Pouse ou espere ele cair.");
            if (!Veiculos.EhDeRua(veiculo))
                return Texto.De("Só carro, moto ou caminhão vão pra rua.");
            if (Veiculos.ReboqueDe(veiculo) != 0)
                return Texto.De("Solte o reboque primeiro.");
            return veiculo.Speed > VelocidadeMaxima ? Texto.De("Pare o veículo primeiro.") : null;
        }

        /// <summary>Leva o veículo pra rua. False se não deu.</summary>
        /// <param name="fala">Onde ele ficou, ou por que não deu.</param>
        public static bool Tentar(Vehicle veiculo, out string fala)
        {
            Vector3 aqui = veiculo.Position;
            if (!LeitorDePista.TemDados(aqui))
            {
                fala = Texto.De("O jogo ainda não carregou as ruas daqui. Tente de novo em instantes.");
                return false;
            }

            if (!TentarRuas(veiculo, out TrechoDePista trecho, out Vector3 lugar))
            {
                fala = trecho == null
                    ? Texto.De("Não achei rua perto daqui.")
                    : Texto.De("A rua mais perto está ocupada agora. Tente de novo em instantes.");
                return false;
            }

            Por(veiculo, lugar, Geometria.HeadingDe(trecho.Rumo));
            Log.Info("Veículo levado pra rua: de " + aqui + " pra " + lugar + ", trecho de " + trecho + ".");

            string rua = ModPrincipal.NomeDaRua(lugar, out _) ?? Texto.De("Rua desconhecida");
            fala = Texto.De("Na rua: {0}, sentido {1}.", rua, Bussola.PontoCardeal(trecho.Rumo));
            return true;
        }

        /// <param name="trecho">O último tentado, ou null se não há rua nenhuma.</param>
        private static bool TentarRuas(Vehicle veiculo, out TrechoDePista trecho, out Vector3 lugar)
        {
            trecho = null;
            lugar = Vector3.Zero;
            foreach (TrechoDePista achado in RuasEmVolta(veiculo.Position, veiculo.ForwardVector))
            {
                trecho = NoSentidoDoTransito(achado);
                if (TentarLugarLivre(trecho, veiculo.Position, veiculo, out lugar))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Primeiro as ruas com trânsito. O trecho mais perto de todos vem no fim: ele pode ser
        /// só a entrada de uma garagem, mas numa estrada de terra é o que há.
        /// </summary>
        private static IEnumerable<TrechoDePista> RuasEmVolta(Vector3 aqui, Vector3 frente)
        {
            foreach (TrechoDePista trecho in LeitorDePista.TrechosComTransito(aqui, frente, NosPraTentar))
                yield return trecho;

            TrechoDePista maisPerto = LeitorDePista.TrechoMaisPerto(aqui, frente, false);
            if (maisPerto != null)
                yield return maisPerto;
        }

        /// <summary>O trecho virado pro lado em que o trânsito da faixa da direita anda.</summary>
        private static TrechoDePista NoSentidoDoTransito(TrechoDePista trecho)
        {
            LeitorDePista.Detalhar(trecho);
            if (trecho.Sentido != SentidoDaVia.Contra && trecho.FaixasNoSentido > 0)
                return trecho;

            // Mão única pro outro lado: o carro fica virado pro sentido dela, e não pro que ele estava.
            TrechoDePista invertido = trecho.Invertido();
            LeitorDePista.Detalhar(invertido);
            return invertido;
        }

        private static bool TentarLugarLivre(TrechoDePista trecho, Vector3 aqui, Vehicle veiculo, out Vector3 lugar)
        {
            float lateral = trecho.CentroDaFaixaMaisPerto(trecho.AteABeiraDireita);
            float avanco = AvancoLongeDasPontas(trecho, trecho.Avanco(aqui));
            foreach (float deslocamento in Deslocamentos)
            {
                float tentativa = avanco + deslocamento;
                if (tentativa < 0f || tentativa > trecho.Comprimento)
                    continue;

                lugar = NoAsfalto(trecho.Ponto(tentativa, lateral));
                // Canteiro largo ou medida errada poriam o carro dentro de uma casa.
                if (LeitorDePista.PontoNaRua(lugar, veiculo) && EspacoParaVeiculo.Livre(lugar, veiculo, FolgaEmVolta, true))
                    return true;
            }

            lugar = Vector3.Zero;
            return false;
        }

        private static float AvancoLongeDasPontas(TrechoDePista trecho, float avanco)
        {
            if (trecho.Comprimento <= 2f * LongeDaPonta)
                return trecho.Comprimento / 2f;
            return Numeros.Limitar(avanco, LongeDaPonta, trecho.Comprimento - LongeDaPonta);
        }

        /// <summary>A altura do nó é a do meio da pista: o asfalto da faixa pode estar um pouco acima ou abaixo.</summary>
        private static Vector3 NoAsfalto(Vector3 ponto)
        {
            if (Terreno.TentarChao(new Vector3(ponto.X, ponto.Y, ponto.Z + BuscaDoAsfalto), out float chao))
                ponto.Z = chao;
            return ponto;
        }

        private static void Por(Vehicle veiculo, Vector3 lugar, float rumo)
        {
            veiculo.Velocity = Vector3.Zero;
            veiculo.Rotation = new Vector3(0f, 0f, rumo);
            veiculo.PositionNoOffset = lugar + new Vector3(0f, 0f, FolgaAoPor);
            veiculo.PlaceOnGround();
        }
    }
}
