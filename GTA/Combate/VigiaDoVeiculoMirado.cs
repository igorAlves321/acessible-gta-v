using System;
using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    public enum AvisoDoVeiculoMirado
    {
        /// <summary>A saúde do veículo caiu pra uma faixa pior.</summary>
        Dano,
        PneuFurado,
        QuemDirigeMorreu,
    }

    /// <summary>
    /// Acompanha o veículo da mira presa pra dizer o efeito dos tiros: o dano,
    /// o pneu que furou e quem dirigia que morreu. Começa do estado em que a mira
    /// pegou o veículo, pra estrago antigo não virar aviso.
    /// </summary>
    public sealed class VigiaDoVeiculoMirado
    {
        // A saúde do motor e da lataria vai de 1000 (inteira) pra baixo; abaixo de 0 já está pegando fogo.
        private const float SaudeInteira = 1000f;

        private readonly FaixasDeDano _faixas = new FaixasDeDano(0.75f, 0.5f, 0.25f);
        private int _veiculo;
        private int _furados;
        private bool _quemDiriaVivo;

        /// <summary>De 0 (acabado) a 1 (inteiro): a pior entre o veículo, o motor e a lataria.</summary>
        public static float Saude(Vehicle veiculo)
        {
            float geral = veiculo.MaxHealth > 0 ? (float)veiculo.Health / veiculo.MaxHealth : 1f;
            float pior = Math.Min(geral, Math.Min(veiculo.EngineHealth, veiculo.BodyHealth) / SaudeInteira);
            if (veiculo.IsHelicopter)
                pior = Math.Min(pior, veiculo.HeliEngineHealth / SaudeInteira);
            return Numeros.Limitar01(pior);
        }

        public List<AvisoDoVeiculoMirado> Atualizar(Vehicle veiculo)
        {
            var avisos = new List<AvisoDoVeiculoMirado>();
            if (veiculo.Handle != _veiculo)
            {
                Comecar(veiculo);
                return avisos;
            }

            if (_faixas.Piorou(Saude(veiculo)))
                avisos.Add(AvisoDoVeiculoMirado.Dano);

            int furados = PartesDoVeiculo.PneusFurados(veiculo);
            if (furados > _furados)
                avisos.Add(AvisoDoVeiculoMirado.PneuFurado);
            _furados = furados;

            bool vivo = QuemDirigeVivo(veiculo);
            if (_quemDiriaVivo && !vivo)
                avisos.Add(AvisoDoVeiculoMirado.QuemDirigeMorreu);
            _quemDiriaVivo = vivo;
            return avisos;
        }

        private void Comecar(Vehicle veiculo)
        {
            _veiculo = veiculo.Handle;
            _faixas.Comecar(Saude(veiculo));
            _furados = PartesDoVeiculo.PneusFurados(veiculo);
            _quemDiriaVivo = QuemDirigeVivo(veiculo);
        }

        // Quem saiu do veículo não está mais dirigindo, mas não morreu: só conta quem morreu no banco.
        private static bool QuemDirigeVivo(Vehicle veiculo)
        {
            Ped quem = veiculo.GetPedOnSeat(VehicleSeat.Driver);
            return quem == null || !quem.Exists() || !quem.IsDead;
        }
    }
}
