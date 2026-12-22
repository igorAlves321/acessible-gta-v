using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Quando o destino é o próprio inimigo (os policiais de vermelho no Prólogo), chegar nele
    /// é morrer. O piloto para a distância de tiro, segura a posição enquanto há alguém à
    /// vista, e avança quando não há mais.
    /// </summary>
    public partial class ModPrincipal
    {
        /// <summary>Daqui o tiro já acerta bem, e o personagem não fica no meio deles.</summary>
        private const float DistanciaDeTiroM = 25f;

        /// <summary>Avançando com o inimigo ainda vivo, também não encosta nele.</summary>
        private const float NuncaMaisPertoM = 10f;

        /// <summary>Tão perto do veículo marcado, o inimigo é dele.</summary>
        private const float InimigoDoVeiculoM = 10f;

        // Em muita missão a polícia não para de chegar: uma hora tem que avançar.
        private const int SegurandoNoMaximoMs = 30000;
        private const int AvancandoNoMinimoMs = 8000;

        private const int IntervaloDaDistanciaMs = 200;
        private const int InimigosPraConferir = 5;

        private readonly Intervalo _checagemDaDistancia = new Intervalo(IntervaloDaDistanciaMs);
        private readonly Persistencia _semNinguemNoAlcance = new Persistencia();
        private int _segurandoDesde;
        private int _podeSegurarEm;

        /// <summary>O piloto parou a distância de tiro e volta a andar depois.</summary>
        private bool _seguraPosicao;

        private void TickDistanciaDoPiloto()
        {
            if (!_checagemDaDistancia.Passou(Game.GameTime) || IndoPraProtecao)
                return;

            if (_pilotoLigado)
            {
                _seguraPosicao = false;
                if (_jeitoDoPiloto is PilotoAPe && DestinoEhInimigo()
                    && TemInimigoNoAlcance(Game.GameTime >= _podeSegurarEm ? DistanciaDeTiroM : NuncaMaisPertoM))
                    SegurarPosicao();
                return;
            }

            if (_seguraPosicao)
                VerSeAvanca();
        }

        private bool DestinoEhInimigo()
        {
            if (!SeguindoMarcador())
                return false;

            Entity marcado = _marcadorSeguido.Entity;
            if (marcado is Ped pessoa)
                return InimigosVivos().Contains(pessoa);

            // O veículo amarelo ou azul é pra entrar nele: aí é melhor chegar logo.
            return marcado is Vehicle veiculo && veiculo.Exists() && CorDoMarcador(_marcadorSeguido) == CorDoObjetivo.Vermelho
                && InimigosVivos().Exists(i => i.Position.DistanceTo(veiculo.Position) <= InimigoDoVeiculoM);
        }

        private bool TemInimigoNoAlcance(float alcance)
        {
            Ped eu = Game.Player.Character;
            List<Ped> inimigos = InimigosVivos();
            for (int i = 0; i < inimigos.Count && i < InimigosPraConferir; i++)
            {
                // Agachado atrás da proteção ninguém é visto, mas eles continuam lá.
                if (inimigos[i].Position.DistanceTo(eu.Position) <= alcance
                    && (eu.IsInCover || Pessoas.TemLinhaDeVisao(eu, inimigos[i])))
                    return true;
            }

            return false;
        }

        private void SegurarPosicao()
        {
            _seguraPosicao = true;
            _segurandoDesde = Game.GameTime;
            _semNinguemNoAlcance.Zerar();
            DesligarPiloto(new FimDoPiloto(Texto.De("Inimigo perto, parei.")
                + (_config.Combate.MirarNoPiloto ? " " + QuemMiraEQuemAtira() : ""), PrioridadeDaFala.Importante), false);
        }

        private void VerSeAvanca()
        {
            Ped eu = Game.Player.Character;
            if (eu.IsDead)
            {
                _seguraPosicao = false;
                return;
            }

            if (MomentoDoJogo.JogoNoControle || MenuDePausaAberto || _passoDaProtecao != PassoDaProtecao.Nenhum)
                return;

            if (ControlesDoJogador.MexeuPraAndar())
            {
                SoltarPilotoNaProtecao();
                return;
            }

            int agora = Game.GameTime;
            bool livre = _semNinguemNoAlcance.Durou(InimigosEmDia && !TemInimigoNoAlcance(DistanciaDeTiroM), agora, CaminhoLivreMs);
            if (!livre && agora - _segurandoDesde < SegurandoNoMaximoMs)
                return;

            _seguraPosicao = false;
            _podeSegurarEm = livre ? agora : agora + AvancandoNoMinimoMs;
            RetomarCaminho();
        }
    }
}
