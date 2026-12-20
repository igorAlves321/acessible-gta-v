using System.Collections.Generic;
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

        /// <summary>O que a busca viu nos pontos à frente, pra explicar a recusa.</summary>
        private sealed class ContagemDaBusca
        {
            /// <summary>Pontos que caíram em rodovia.</summary>
            public int Rodovias;

            /// <summary>Pontos que caíram em rua comum.</summary>
            public int Ruas;
        }

        /// <summary>A vaga mais perto, já com a altura da rua, ou null com o motivo pronto pra falar.</summary>
        public static VagaNaRua Procurar(Vehicle veiculo, out string motivo)
        {
            motivo = null;
            if (!LeitorDePista.TemDados(veiculo.Position))
            {
                motivo = Texto.De("O jogo ainda não carregou as ruas daqui. Tente de novo em instantes.");
                return null;
            }

            var contagem = new ContagemDaBusca();
            foreach (VagaNaRua vaga in VagasAFrente(veiculo, contagem))
                return vaga;

            motivo = contagem.Rodovias > 0 && contagem.Ruas == 0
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

            VagaNaRua melhor = null;
            float menor = distanciaMaxima;
            foreach (VagaNaRua vaga in VagasAFrente(veiculo, new ContagemDaBusca()))
            {
                float ateODestino = Geometria.Distancia2D(vaga.Ponto, destino);
                if (ateODestino <= menor)
                {
                    melhor = vaga;
                    menor = ateODestino;
                }
            }

            return melhor;
        }

        /// <summary>As vagas livres nos pontos à frente, da mais perto pra mais longe. Lidas só quando pedidas.</summary>
        private static IEnumerable<VagaNaRua> VagasAFrente(Vehicle veiculo, ContagemDaBusca contagem)
        {
            Vector3 frente = Geometria.DirecaoNoChao(veiculo.ForwardVector);
            foreach (float distancia in DistanciasAFrente)
            {
                VagaNaRua vaga = TentarEm(veiculo, veiculo.Position + frente * distancia, frente, contagem);
                if (vaga != null)
                    yield return vaga;
            }
        }

        /// <summary>A vaga no ponto, ou null. Conta rodovia e rua comum pra explicar a recusa.</summary>
        private static VagaNaRua TentarEm(Vehicle veiculo, Vector3 ponto, Vector3 frente, ContagemDaBusca contagem)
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
                contagem.Rodovias++;
                return null;
            }

            contagem.Ruas++;
            float avanco = trecho.Avanco(ponto);
            if (trecho.Sentido != SentidoDaVia.AFavor || !LongeDosCruzamentos(trecho, avanco))
                return null;

            Vector3 vaga = trecho.Ponto(avanco, trecho.LateralDaBeiraPara(Veiculos.Largura(veiculo)));
            return EspacoParaVeiculo.Livre(vaga, veiculo, FolgaEmVolta, false) ? new VagaNaRua(vaga, trecho) : null;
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
    }
}
