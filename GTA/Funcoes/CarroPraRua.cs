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

        /// <summary>Leva o veículo e devolve o que falar: onde ele ficou, ou por que não deu.</summary>
        public static string Levar(Vehicle veiculo)
        {
            Vector3 aqui = veiculo.Position;
            if (!LeitorDePista.TemDados(aqui))
                return Texto.De("O jogo ainda não carregou as ruas daqui. Tente de novo em instantes.");

            TrechoDePista trecho = TrechoNoSentidoDoTransito(aqui, veiculo.ForwardVector);
            if (trecho == null)
                return Texto.De("Não achei rua perto daqui.");

            if (!TentarLugarLivre(trecho, aqui, veiculo, out Vector3 lugar))
                return Texto.De("A rua mais perto está ocupada agora. Tente de novo em instantes.");

            Por(veiculo, lugar, Geometria.HeadingDe(trecho.Rumo));
            Log.Info("Veículo levado pra rua: de " + aqui + " pra " + lugar + ", trecho de " + trecho + ".");

            string rua = ModPrincipal.NomeDaRua(lugar, out _) ?? Texto.De("Rua desconhecida");
            return Texto.De("Na rua: {0}, sentido {1}.", rua, Bussola.PontoCardeal(trecho.Rumo));
        }

        /// <summary>O trecho de rua mais perto, virado pro lado em que o trânsito da faixa da direita anda.</summary>
        private static TrechoDePista TrechoNoSentidoDoTransito(Vector3 aqui, Vector3 frente)
        {
            TrechoDePista trecho = LeitorDePista.TrechoMaisPerto(aqui, frente, false);
            if (trecho == null)
                return null;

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
                if (Livre(lugar, veiculo))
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

        /// <summary>Nenhum outro veículo nem pessoa onde o carro vai aparecer: ele cairia em cima.</summary>
        private static bool Livre(Vector3 lugar, Vehicle veiculo)
        {
            (Vector3 minimo, Vector3 maximo) = veiculo.Model.Dimensions;
            float raio = (maximo.Y - minimo.Y) / 2f + FolgaEmVolta;

            foreach (Vehicle outro in World.GetNearbyVehicles(lugar, raio))
            {
                if (outro != veiculo)
                    return false;
            }

            foreach (Ped pessoa in World.GetNearbyPeds(lugar, raio))
            {
                if (!pessoa.IsInVehicle(veiculo))
                    return false;
            }

            return true;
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
