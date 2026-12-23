using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Pegar uma arma do chão nem sempre põe ela na mão, e a roda de armas é só visual. Num
    /// tiroteio com a mão vazia, o mod empunha a arma que o jogador já tem, ou avisa que não tem.
    /// Também troca pela que serve melhor na distância do inimigo, ou quando a munição acaba.
    /// A arma que o jogador escolheu na roda fica na mão dele até acabar a munição.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDaArmaMs = 500;

        /// <summary>A troca de arma é uma animação, e no meio dela a mão ainda está vazia.</summary>
        private const int MaoVaziaMs = 1000;
        private const int EntreAvisosSemArmaMs = 30000;

        /// <summary>O inimigo mais perto muda a toda hora: a troca espera a distância se firmar.</summary>
        private const int OutraArmaMelhorMs = 1500;
        private const int EscolhaDoJogadorValeMs = 120000;

        private readonly Intervalo _checagemDaArma = new Intervalo(IntervaloDaArmaMs);
        private readonly Persistencia _maoVazia = new Persistencia();
        private readonly Persistencia _outraArmaMelhor = new Persistencia();
        private WeaponHash? _armaVista;
        private WeaponHash? _armaDoMod;
        private WeaponHash? _armaDoJogador;
        private int _jogadorEscolheuEm;
        private int _avisouSemArmaEm = -EntreAvisosSemArmaMs;

        private void TickArmaNaMao()
        {
            if (!_config.Combate.EmpunharArma || !_checagemDaArma.Passou(Game.GameTime))
                return;

            Ped eu = Game.Player.Character;
            NotarEscolhaDoJogador(eu.Weapons.Current);
            TrocarPorArmaMelhor(eu);
            if (!_maoVazia.Durou(PrecisaDeArma(eu), Game.GameTime, MaoVaziaMs))
                return;

            _maoVazia.Zerar();
            Weapon arma = EscolhaDeArma.Melhor(eu, DistanciaDoInimigo(eu)) ?? ArmaDeFogoQueTem(eu);
            if (arma != null)
            {
                Empunhar(eu, arma);
                return;
            }

            if (Game.GameTime - _avisouSemArmaEm < EntreAvisosSemArmaMs)
                return;

            _avisouSemArmaEm = Game.GameTime;
            Log.Info("Arma: nenhuma de fogo com munição.");
            Fala.Pedir(Texto.De("Você está sem arma de fogo."), PrioridadeDaFala.Importante);
        }

        private void Empunhar(Ped eu, Weapon arma)
        {
            _armaDoMod = arma.Hash;
            eu.Weapons.Select(arma.Hash, true);
            Log.Info("Arma: empunhei " + arma.Hash + ".");
            Fala.Pedir(Texto.De("Arma na mão: {0}.", Armas.Nome(arma)), PrioridadeDaFala.Importante);
        }

        /// <summary>Arma que apareceu na mão sem o mod ter posto: foi o jogador, ou a missão, e os dois sabem o que querem.</summary>
        private void NotarEscolhaDoJogador(Weapon atual)
        {
            WeaponHash hash = atual.Hash;
            if (hash == _armaVista)
                return;

            bool primeiraLeitura = _armaVista == null;
            _armaVista = hash;
            if (primeiraLeitura || hash == _armaDoMod || !Armas.EhDeFogo(atual))
                return;

            _armaDoJogador = hash;
            _jogadorEscolheuEm = Game.GameTime;
        }

        private void TrocarPorArmaMelhor(Ped eu)
        {
            Weapon atual = eu.Weapons.Current;
            bool semMunicao = atual.Ammo <= 0;
            bool escolhaDele = atual.Hash == _armaDoJogador && Game.GameTime - _jogadorEscolheuEm < EscolhaDoJogadorValeMs;

            // Granada e faca na mão são escolha, e trocar no meio do tiro ou da recarga o atrapalharia.
            if (!Armas.EhDeFogo(atual) || !EmTiroteio(eu) || BotaoApertado(Control.SelectWeapon)
                || (!semMunicao && (escolhaDele || eu.IsReloading || BotaoApertado(Control.Attack))))
            {
                _outraArmaMelhor.Zerar();
                return;
            }

            float distancia = DistanciaDoInimigo(eu);
            Weapon melhor = EscolhaDeArma.Melhor(eu, distancia);
            bool vale = melhor != null && EscolhaDeArma.ValeTrocar(atual, melhor, distancia);
            if (!_outraArmaMelhor.Durou(vale, Game.GameTime, semMunicao ? 0 : OutraArmaMelhorMs))
                return;

            _outraArmaMelhor.Zerar();
            Empunhar(eu, melhor);
        }

        private float DistanciaDoInimigo(Ped eu)
        {
            List<Ped> inimigos = InimigosVivos();
            return inimigos.Count > 0 ? inimigos[0].Position.DistanceTo(eu.Position) : 0f;
        }

        /// <summary>De mão vazia num tiroteio.</summary>
        private bool PrecisaDeArma(Ped eu) => eu.Weapons.Current.Group == WeaponGroup.Unarmed && EmTiroteio(eu);

        /// <summary>A pé, em missão, com inimigo armado. Numa briga de soco, sacar uma arma estragaria a missão.</summary>
        private bool EmTiroteio(Ped eu)
        {
            if (eu.IsDead || eu.IsInVehicle() || eu.IsSwimming || Corpo.NoAr(eu) || Furtivo(eu)
                || MenuDePausaAberto || MomentoDoJogo.JogoNoControle || !Game.IsMissionActive)
                return false;

            List<Ped> inimigos = InimigosVivos();
            return inimigos.Count > 0 && (_objetivoDeAtirar || inimigos.Exists(Pessoas.ArmadaPraAtirar));
        }

        private static Weapon ArmaDeFogoQueTem(Ped eu)
        {
            Weapon melhor = eu.Weapons.BestWeapon;
            return melhor != null && Armas.EhDeFogo(melhor) && melhor.Ammo > 0 ? melhor : null;
        }

        /// <summary>A missão manda pegar uma arma no meio do tiroteio: encostar antes disso só atrasa.</summary>
        private bool FaltaPegarArma() =>
            _corDoObjetivo == CorDoObjetivo.Verde && ArmaDeFogoQueTem(Game.Player.Character) == null;
    }
}
