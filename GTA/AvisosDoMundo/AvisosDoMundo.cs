using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Avisos sozinhos sobre onde você está e pra onde vai, a pé ou no veículo:
    /// rua, bairro, rumo, área restrita e nível de procurado.
    /// Este arquivo tem só o ciclo; cada aviso está no seu arquivo, e aviso novo é
    /// uma linha em AvisosDoMundo.
    /// </summary>
    public partial class ModPrincipal
    {
        /// <summary>Rápido o bastante pra o rumo acompanhar quem vira, leve o bastante pra ler a rua.</summary>
        private const int IntervaloDosAvisosDoMundoMs = 250;

        private readonly Intervalo _checagemDosAvisosDoMundo = new Intervalo(IntervaloDosAvisosDoMundoMs);
        private readonly AvisoDeRuaEBairro _avisoDeRuaEBairro = new AvisoDeRuaEBairro();
        private readonly AvisoDeRumo _avisoDeRumo = new AvisoDeRumo();
        private readonly AvisoDeAreaRestrita _avisoDeAreaRestrita = new AvisoDeAreaRestrita();
        private readonly AvisoDeProcurado _avisoDeProcurado = new AvisoDeProcurado();

        private ParteDoTick[] _avisosDoMundo;

        private ParteDoTick[] AvisosDoMundo => _avisosDoMundo ??= new[]
        {
            new ParteDoTick("no aviso de rua e bairro",
                () => _avisoDeRuaEBairro.Atualizar(Game.Player.Character, Game.GameTime, _config.AvisosDoMundo)),
            new ParteDoTick("no aviso de rumo",
                () => _avisoDeRumo.Atualizar(Game.Player.Character, Game.GameTime, _config.AvisosDoMundo.AvisarRumoNovo)),
            new ParteDoTick("no aviso de área restrita",
                () => _avisoDeAreaRestrita.Atualizar(Game.Player.Character, Game.GameTime, _config.AvisosDoMundo.AvisarAreaRestrita)),
            new ParteDoTick("no aviso de procurado",
                () => _avisoDeProcurado.Atualizar(Game.GameTime, _config.AvisosDoMundo.AvisarProcurado)),
        };

        /// <summary>Chamado a cada tick pelo ModPrincipal.</summary>
        private void TickAvisosDoMundo()
        {
            if (!PodeUsarRadarAgora() || MenuDePausaAberto)
            {
                // Morto ou trocando de personagem, as estrelas somem sem você ter despistado a polícia.
                _avisoDeProcurado.Esquecer();
                return;
            }

            if (!_checagemDosAvisosDoMundo.Passou(Game.GameTime))
                return;

            foreach (ParteDoTick aviso in AvisosDoMundo)
                aviso.Rodar();
        }
    }
}
