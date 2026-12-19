using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Botões do controle apertados juntos. Dispara uma vez e espera soltar.</summary>
    internal sealed class AtalhoDoControle
    {
        public const string Padrao = "R3+R1";

        private const int GrupoDosMenus = 2;

        private static readonly Dictionary<string, Control> Botoes =
            new Dictionary<string, Control>(StringComparer.OrdinalIgnoreCase)
            {
                ["R1"] = Control.FrontendRb, ["RB"] = Control.FrontendRb,
                ["R2"] = Control.FrontendRt, ["RT"] = Control.FrontendRt,
                ["R3"] = Control.FrontendRs, ["RS"] = Control.FrontendRs,
                ["L1"] = Control.FrontendLb, ["LB"] = Control.FrontendLb,
                ["L2"] = Control.FrontendLt, ["LT"] = Control.FrontendLt,
                ["L3"] = Control.FrontendLs, ["LS"] = Control.FrontendLs,
                ["A"] = Control.FrontendAccept, ["B"] = Control.FrontendCancel,
                ["X"] = Control.FrontendX, ["Y"] = Control.FrontendY,
            };

        // O que o botão faz no jogo e atrapalharia o atalho: o R1 encosta na parede, puxa o
        // freio de mão e atira do carro. Os outros não fazem nada que assuste.
        private static readonly Dictionary<Control, Control[]> NoJogo = new Dictionary<Control, Control[]>
        {
            [Control.FrontendRb] = new[]
            {
                Control.Cover, Control.VehicleHandbrake, Control.VehicleAttack,
                Control.VehiclePassengerAttack, Control.VehicleFlyAttack,
            },
        };

        private readonly Control[] _botoes;
        private bool _disparou;

        private AtalhoDoControle(Control[] botoes)
        {
            _botoes = botoes;
        }

        /// <summary>Null se o texto tem um botão desconhecido ou menos de dois: um botão só seria apertado sem querer.</summary>
        public static AtalhoDoControle Ler(string texto)
        {
            string[] nomes = (texto ?? string.Empty).Split('+').Select(nome => nome.Trim()).ToArray();
            if (!nomes.All(Botoes.ContainsKey))
                return null;

            Control[] botoes = nomes.Select(nome => Botoes[nome]).Distinct().ToArray();
            return botoes.Length < 2 ? null : new AtalhoDoControle(botoes);
        }

        public bool AlgumSegurado => _botoes.Any(Segurado);

        /// <summary>Chame a cada tick. True uma vez, quando o último botão desce.</summary>
        public bool Apertou()
        {
            bool todos = _botoes.All(Segurado);
            bool agora = todos && !_disparou;
            _disparou = todos;
            return agora;
        }

        /// <summary>
        /// Com o primeiro botão segurado, os outros são só do atalho. Vale por um frame. O
        /// resto do controle continua: L3 e R3 juntos são a habilidade especial do personagem.
        /// </summary>
        public void ReservarOsOutros()
        {
            if (!Segurado(_botoes[0]))
                return;

            foreach (Control botao in _botoes.Skip(1))
            {
                if (!NoJogo.TryGetValue(botao, out Control[] acoes))
                    continue;

                foreach (Control acao in acoes)
                    Game.DisableControlThisFrame(acao);
            }
        }

        // Um controle desligado só responde à segunda pergunta.
        private static bool Segurado(Control botao) =>
            Function.Call<bool>(Hash.IS_CONTROL_PRESSED, GrupoDosMenus, (int)botao)
            || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, GrupoDosMenus, (int)botao);
    }
}
