using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Um lugar pra parar e o trecho de rua em que ele fica, pra medir a beira na chegada.</summary>
    internal sealed class VagaNaRua
    {
        public VagaNaRua(Vector3 ponto, TrechoDePista trecho)
        {
            Ponto = ponto;
            Trecho = trecho;
        }

        public Vector3 Ponto { get; }

        public TrechoDePista Trecho { get; }

        /// <summary>
        /// Como o carro ficou, pronto pra falar. O piloto do jogo aceita parar a
        /// uns metros da vaga: mede a beira antes de dizer que encostou.
        /// </summary>
        public string DescreverParada(Vehicle veiculo)
        {
            float falta = Trecho.FaltaAteABeira(veiculo.Position, Veiculos.Largura(veiculo));
            Log.Info("Estacionei. Falta de lado: " + falta.ToString("F1") + " m.");

            if (falta > ParadaNaBeira.Encostado)
                return Texto.De("Carro parado, mas a {0} da beira da pista.", TextoDeDistancia.Metros(falta));
            if (falta < -ParadaNaBeira.Encostado)
                return Texto.De("Carro parado.");
            return Texto.De("Carro estacionado na beira da rua.");
        }
    }

    /// <summary>
    /// Procura, à frente do carro, um lugar pra parar na beira direita da rua:
    /// na mão em que ele já anda (sem cruzar a contramão), longe de cruzamento,
    /// fora de rodovia e sem outro veículo ocupando. Só pergunta e escolhe; quem
    /// dirige até lá é o EstacionarNaVaga.
    /// </summary>
    internal static class BuscaDeVaga
    {
        /// <summary>
        /// Onde olhar, em metros à frente do carro, do mais perto pro mais longe.
        /// Mais perto que o primeiro, o carro não teria espaço pra chegar na beira.
        /// </summary>
        private static readonly float[] DistanciasAFrente = { 25f, 40f, 55f, 70f, 90f };

        /// <summary>Metros entre a vaga e um cruzamento: parado ali, o carro atrapalha quem vira.</summary>
        private const float LongeDoCruzamento = 20f;

        /// <summary>Folga em volta do carro, em metros, sem outro veículo, pra caber e pra sair.</summary>
        private const float FolgaEmVolta = 1.5f;

        /// <summary>A vaga mais perto, já com a altura da rua, ou null com o motivo pronto pra falar.</summary>
        public static VagaNaRua Procurar(Vehicle veiculo, out string motivo)
        {
            motivo = null;
            if (!LeitorDePista.TemDados(veiculo.Position))
            {
                motivo = Texto.De("O jogo ainda não carregou as ruas daqui. Tente de novo em instantes.");
                return null;
            }

            Vector3 frente = Geometria.DirecaoNoChao(veiculo.ForwardVector);
            int rodovias = 0;
            int ruas = 0;
            foreach (float distancia in DistanciasAFrente)
            {
                VagaNaRua vaga = TentarEm(veiculo, veiculo.Position + frente * distancia, frente, ref rodovias, ref ruas);
                if (vaga != null)
                    return vaga;
            }

            motivo = rodovias > 0 && ruas == 0
                ? Texto.De("Na rodovia não estaciono. Saia dela e tente de novo.")
                : Texto.De("Não achei vaga segura à frente. Ande mais um pouco e tente de novo.");
            return null;
        }

        /// <summary>
        /// A vaga à frente mais perto do destino, a até tantos metros dele, ou null.
        /// Pro piloto que chega: melhor parar na beira um pouco antes ou depois do
        /// que no meio da rua em cima do destino.
        /// </summary>
        public static VagaNaRua ProcurarPerto(Vehicle veiculo, Vector3 destino, float distanciaMaxima)
        {
            if (!LeitorDePista.TemDados(veiculo.Position))
                return null;

            Vector3 frente = Geometria.DirecaoNoChao(veiculo.ForwardVector);
            int rodovias = 0;
            int ruas = 0;
            VagaNaRua melhor = null;
            float menor = distanciaMaxima;
            foreach (float distancia in DistanciasAFrente)
            {
                VagaNaRua vaga = TentarEm(veiculo, veiculo.Position + frente * distancia, frente, ref rodovias, ref ruas);
                float ateODestino = vaga == null ? float.MaxValue : Geometria.Distancia2D(vaga.Ponto, destino);
                if (ateODestino <= menor)
                {
                    melhor = vaga;
                    menor = ateODestino;
                }
            }

            return melhor;
        }

        /// <param name="rodovias">Quantos pontos caíram em rodovia, pra explicar a recusa.</param>
        /// <param name="ruas">Quantos pontos caíram em rua comum.</param>
        private static VagaNaRua TentarEm(Vehicle veiculo, Vector3 ponto, Vector3 frente, ref int rodovias, ref int ruas)
        {
            TrechoDePista trecho = LeitorDePista.TrechoMaisPerto(ponto, frente, false);
            if (trecho == null)
                return null;

            // A rua mais perto do ponto pode ser uma transversal: lá o carro pararia virando a esquina.
            if (Vector3.Dot(trecho.Rumo, frente) < TrechoDePista.AlinhamentoMinimo)
                return null;

            LeitorDePista.Detalhar(trecho);
            if (EhRodovia(trecho))
            {
                rodovias++;
                return null;
            }

            ruas++;
            float avanco = trecho.Avanco(ponto);
            if (trecho.Sentido != SentidoDaVia.AFavor || !LongeDosCruzamentos(trecho, avanco))
                return null;

            Vector3 vaga = trecho.Ponto(avanco, trecho.LateralDaBeiraPara(Veiculos.Largura(veiculo)));
            return Livre(vaga, veiculo) ? new VagaNaRua(vaga, trecho) : null;
        }

        private static bool EhRodovia(TrechoDePista trecho) =>
            trecho.NoInicio.HasFlag(PropriedadesDoNo.Rodovia) || trecho.NoFim.HasFlag(PropriedadesDoNo.Rodovia);

        /// <summary>O ponto cai dentro do trecho e longe das pontas que são cruzamento.</summary>
        private static bool LongeDosCruzamentos(TrechoDePista trecho, float avanco)
        {
            if (avanco < 0f || avanco > trecho.Comprimento)
                return false;

            bool pertoDoInicio = trecho.NoInicio.HasFlag(PropriedadesDoNo.Cruzamento) && avanco < LongeDoCruzamento;
            bool pertoDoFim = trecho.NoFim.HasFlag(PropriedadesDoNo.Cruzamento)
                && trecho.Comprimento - avanco < LongeDoCruzamento;
            return !pertoDoInicio && !pertoDoFim;
        }

        /// <summary>Nenhum outro veículo, nem carro estacionado, onde o carro vai ficar.</summary>
        private static bool Livre(Vector3 vaga, Vehicle veiculo)
        {
            (Vector3 minimo, Vector3 maximo) = veiculo.Model.Dimensions;
            float raio = (maximo.Y - minimo.Y) / 2f + FolgaEmVolta;
            foreach (Vehicle outro in World.GetNearbyVehicles(vaga, raio))
            {
                if (outro != veiculo)
                    return false;
            }

            return true;
        }
    }
}
