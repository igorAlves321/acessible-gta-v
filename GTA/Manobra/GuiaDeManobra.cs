using System;
using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Guia de manobra: leva você até um ponto exato, devagar, com bipe e fala,
    /// pras missões que pedem precisão no chão (entrar de ré num depósito, parar o
    /// carro debaixo de alguém, subir na rampa de um caminhão).
    ///
    /// - Ctrl+NumPad Mais, desligado: liga o guia no alvo da missão e diz onde ele está.
    /// - Ctrl+NumPad Mais, ligado: um toque diz de novo onde o alvo está, com a tecla
    ///   do que fazer; dois toques desligam.
    /// - Ctrl+NumPad Menos: passa pro próximo alvo possível (e liga o guia, se estava desligado).
    ///
    /// O alvo, em ordem: o marcador que o bipe do alvo segue, o marcador do
    /// objetivo da missão (pela cor), o waypoint, o trem mais perto e o veículo
    /// andando mais perto à sua frente. Se o marcador está num veículo,
    /// o guia mede pelo tamanho dele (MedidaDaManobra.DoVeiculo): a traseira pra
    /// subir na rampa ou entrar no baú, a lateral pra emparelhar, e o ângulo e a
    /// velocidade em relação a ele.
    ///
    /// Sozinho, ele fala quando a distância muda de faixa (50, 30, 20, 12, 8, 5,
    /// 3, 2 e 1 metro) ou quando o alvo troca de lado, e avisa ao chegar. O bipe
    /// está em TonsDaManobra.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int JanelaDoToqueDuploDoGuiaMs = 400;

        // Entre duas falas sozinhas, pra a fala não atropelar a manobra.
        private const int IntervaloEntreFalasDoGuiaMs = 1500;

        // Faixas de distância que viram fala ao mudar, em metros.
        private static readonly float[] FaixasDoGuiaM = { 1f, 2f, 3f, 5f, 8f, 12f, 20f, 30f, 50f, 100f };

        // Folga ao trocar de faixa, pra não falar sem parar parado em cima do limite.
        private const float FolgaDaFaixaM = 0.25f;

        // Lado: entra no centrado abaixo disso e sai acima do outro, pelo mesmo motivo.
        private const float EntraNoCentroM = 0.3f;
        private const float SaiDoCentroM = 0.6f;

        // Pra contar como saiu do ponto depois de chegar.
        private const float FolgaDaChegadaM = 0.6f;

        // Com um veículo alvo, o ângulo vira fala a cada tantos graus de diferença.
        private const float FaixaDoAnguloGraus = 10f;

        // Com ele andando, sai da "mesma velocidade" acima disso (uns 5 km/h).
        private const float SaiDaMesmaVelocidadeMs = 1.4f;

        private readonly TonsDaManobra _tonsDaManobra = new TonsDaManobra();
        private readonly Interrupcao _interrupcaoDaManobra = new Interrupcao();
        private AlvoDaManobra _alvoDaManobra;
        private int _ultimoToqueDoGuia;
        private bool _temToqueDoGuia;
        private int _faixaDoGuia;
        private int _ladoDoGuia;
        private int _anguloDoGuia;
        private int _velocidadeDoGuia;
        private bool _chegouNoGuia;
        private float _distanciaDaChegada;
        private int _proximaFalaDoGuia;

        private bool GuiaDeManobraLigado => _alvoDaManobra != null;

        /// <summary>Ctrl+NumPad Mais: liga, diz onde o alvo está, ou, com dois toques, desliga.</summary>
        private void AlternarGuiaDeManobra()
        {
            int agora = Relogio.Agora;
            if (!GuiaDeManobraLigado)
            {
                LigarGuiaDeManobra();
                return;
            }

            if (_temToqueDoGuia && agora - _ultimoToqueDoGuia <= JanelaDoToqueDuploDoGuiaMs)
            {
                _temToqueDoGuia = false;
                DesligarGuiaDeManobra(Texto.De("Guia de manobra desligado."));
                return;
            }

            _temToqueDoGuia = true;
            _ultimoToqueDoGuia = agora;
            FalarGuiaDeManobra();
        }

        /// <summary>Pelo menu: liga ou desliga, sem o toque duplo.</summary>
        private void LigarOuDesligarGuiaDeManobra()
        {
            if (GuiaDeManobraLigado)
                DesligarGuiaDeManobra(Texto.De("Guia de manobra desligado."));
            else
                LigarGuiaDeManobra();
        }

        private void LigarGuiaDeManobra()
        {
            string motivo = MomentoDoJogo.MotivoPraNaoAgir();
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            List<AlvoDaManobra> alvos = AlvosDaManobra();
            if (alvos.Count == 0)
            {
                Fala.Pedir(Texto.De("Nenhum marcador nem waypoint pra manobra."));
                return;
            }

            ComecarGuiaDeManobra(alvos[0], null);
        }

        /// <param name="posicao">"2 de 3." quando veio da troca de alvo, ou null.</param>
        private void ComecarGuiaDeManobra(AlvoDaManobra alvo, string posicao)
        {
            Tons.TentarDeNovo();
            _alvoDaManobra = alvo;
            _interrupcaoDaManobra.Comecar();
            _tonsDaManobra.Reiniciar();
            _temToqueDoGuia = false;

            MedidaDaManobra medida = MedirManobra();
            GuardarEstadoDoGuia(medida);
            _proximaFalaDoGuia = Relogio.Agora + IntervaloEntreFalasDoGuiaMs;
            Log.Info("Guia de manobra ligado: " + alvo.Nome + ".");
            string inicio = Texto.De("Guia de manobra: {0}.", alvo.Nome);
            if (posicao != null)
                inicio += " " + posicao;
            Fala.Pedir(inicio + " " + FalaDaManobra.ComDica(medida, alvo.Nome));
        }

        private void DesligarGuiaDeManobra(string fala)
        {
            _alvoDaManobra = null;
            _temToqueDoGuia = false;
            Fala.Pedir(fala);
        }

        /// <summary>Um toque com o guia ligado: o alvo, onde ele está e a tecla do que fazer.</summary>
        private void FalarGuiaDeManobra()
        {
            if (!_alvoDaManobra.Existe())
            {
                DesligarGuiaDeManobra(Texto.De("O alvo sumiu. Guia de manobra desligado."));
                return;
            }

            Fala.Pedir(_alvoDaManobra.Nome + ": " + FalaDaManobra.ComDica(MedirManobra(), _alvoDaManobra.Nome));
        }

        /// <summary>Os alvos possíveis, do que o jogador escolheu por último pro que o jogo mostra.</summary>
        private List<AlvoDaManobra> AlvosDaManobra()
        {
            var alvos = new List<AlvoDaManobra>();

            if (_alvo == TipoDeAlvo.Marcador && _marcadorSeguido != null && _marcadorSeguido.Exists())
                alvos.Add(AlvoDaManobra.DoMarcador(_marcadorSeguido, NomeDoAlvo(_marcadorSeguido)));

            foreach (Blip marcador in MarcadoresDoObjetivo())
            {
                if (_marcadorSeguido == null || marcador.Handle != _marcadorSeguido.Handle)
                    alvos.Add(AlvoDaManobra.DoMarcador(marcador, NomeDoAlvo(marcador)));
            }

            if (Game.IsWaypointActive)
                alvos.Add(AlvoDaManobra.DoWaypoint());

            Ped jogador = Game.Player.Character;
            AcrescentarVeiculo(alvos, VeiculosDaManobra.TremMaisPerto(jogador));
            AcrescentarVeiculo(alvos, VeiculosDaManobra.AndandoAFrente(jogador));
            return alvos;
        }

        /// <summary>Põe o veículo na lista, se ele não está lá pelo marcador dele.</summary>
        private static void AcrescentarVeiculo(List<AlvoDaManobra> alvos, Vehicle veiculo)
        {
            if (veiculo == null)
                return;

            AlvoDaManobra alvo = AlvoDaManobra.DoVeiculo(veiculo, Veiculos.Nome(veiculo));
            if (!alvos.Exists(outro => outro.MesmoQue(alvo)))
                alvos.Add(alvo);
        }

        /// <summary>Ctrl+NumPad Menos: o próximo alvo possível, a partir do que o guia segue agora.</summary>
        private void TrocarAlvoDaManobra()
        {
            string motivo = MomentoDoJogo.MotivoPraNaoAgir();
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            List<AlvoDaManobra> alvos = AlvosDaManobra();
            if (alvos.Count == 0)
            {
                Fala.Pedir(Texto.De("Nenhum alvo pra manobra."));
                return;
            }

            int atual = GuiaDeManobraLigado ? alvos.FindIndex(alvo => alvo.MesmoQue(_alvoDaManobra)) : -1;
            int proximo = atual < 0 ? 0 : Numeros.AndarEmCirculo(atual, 1, alvos.Count);
            ComecarGuiaDeManobra(alvos[proximo], Texto.De("{0} de {1}.", proximo + 1, alvos.Count));
        }

        /// <summary>Os marcadores da cor do objetivo lido; sem ele, os da primeira cor que tiver no mapa.</summary>
        private List<Blip> MarcadoresDoObjetivo()
        {
            if (_corDoObjetivo != CorDoObjetivo.Nenhuma)
            {
                List<Blip> daCor = MarcadoresDaCor(_corDoObjetivo);
                if (daCor.Count > 0)
                    return daCor;
            }

            foreach (CorDoObjetivo cor in new[] { CorDoObjetivo.Amarelo, CorDoObjetivo.Azul, CorDoObjetivo.Vermelho, CorDoObjetivo.Verde })
            {
                List<Blip> alvos = MarcadoresDaCor(cor);
                if (alvos.Count > 0)
                    return alvos;
            }

            return new List<Blip>();
        }

        private void TickGuiaDeManobra()
        {
            if (!GuiaDeManobraLigado || MenuDePausaAberto)
                return;

            string motivo = _interrupcaoDaManobra.MotivoForaDeMissao();
            if (motivo != null)
            {
                DesligarGuiaDeManobra(Texto.De("Guia de manobra desligado: {0}.", motivo));
                return;
            }

            if (!_alvoDaManobra.Existe())
            {
                DesligarGuiaDeManobra(Texto.De("O alvo sumiu. Guia de manobra desligado."));
                return;
            }

            if (MomentoDoJogo.JogoNoControle || Game.IsPaused)
                return;

            int agora = Relogio.Agora;
            MedidaDaManobra medida = MedirManobra();
            _tonsDaManobra.Tocar(medida, agora);
            AvisarMudancaDoGuia(medida, agora);
        }

        private MedidaDaManobra MedirManobra()
        {
            Ped jogador = Game.Player.Character;
            Vehicle veiculo = _alvoDaManobra.VeiculoDaMedida();
            return veiculo != null
                ? MedidaDaManobra.DoVeiculo(jogador, veiculo)
                : MedidaDaManobra.DoPonto(jogador, _alvoDaManobra.Posicao());
        }

        /// <summary>Fala sozinha quando chega, quando a distância muda de faixa ou quando o alvo troca de lado.</summary>
        private void AvisarMudancaDoGuia(MedidaDaManobra medida, int agora)
        {
            if (medida.Chegou && !_chegouNoGuia)
            {
                _chegouNoGuia = true;
                _distanciaDaChegada = medida.Distancia;
                Fala.Pedir(FalaDaManobra.Chegada(medida, _alvoDaManobra.Nome), PrioridadeDaFala.Critica);
                return;
            }

            if (_chegouNoGuia)
            {
                // Parado no ponto, o bipe já diz que está tudo certo: só volta a falar se sair.
                if (medida.Chegou || medida.Distancia < _distanciaDaChegada + FolgaDaChegadaM)
                    return;
                _chegouNoGuia = false;
            }

            int faixa = FaixaComFolga(medida.Distancia, _faixaDoGuia);
            int lado = LadoComFolga(medida.Lado, _ladoDoGuia);
            int angulo = FaixaDoAngulo(medida);
            int velocidade = VelocidadeComFolga(medida, _velocidadeDoGuia);
            bool mudou = faixa != _faixaDoGuia || lado != _ladoDoGuia || angulo != _anguloDoGuia || velocidade != _velocidadeDoGuia;
            if (!mudou || agora < _proximaFalaDoGuia)
                return;

            _faixaDoGuia = faixa;
            _ladoDoGuia = lado;
            _anguloDoGuia = angulo;
            _velocidadeDoGuia = velocidade;
            _proximaFalaDoGuia = agora + IntervaloEntreFalasDoGuiaMs;
            Fala.Pedir(FalaDaManobra.Curta(medida));
        }

        private void GuardarEstadoDoGuia(MedidaDaManobra medida)
        {
            _faixaDoGuia = FaixaDoGuia(medida.Distancia);
            _ladoDoGuia = LadoComFolga(medida.Lado, 0);
            _anguloDoGuia = FaixaDoAngulo(medida);
            _velocidadeDoGuia = VelocidadeComFolga(medida, 0);
            _chegouNoGuia = medida.Chegou;
            _distanciaDaChegada = medida.Distancia;
        }

        /// <summary>Quantas faixas a distância passou: 0 abaixo de 1 metro, 1 até 2 metros, e assim por diante.</summary>
        private static int FaixaDoGuia(float distancia)
        {
            int faixa = 0;
            while (faixa < FaixasDoGuiaM.Length && distancia >= FaixasDoGuiaM[faixa])
                faixa++;
            return faixa;
        }

        /// <summary>Só troca de faixa quando a distância passou do limite com folga.</summary>
        private static int FaixaComFolga(float distancia, int faixaAtual)
        {
            int acima = FaixaDoGuia(distancia + FolgaDaFaixaM);
            int abaixo = FaixaDoGuia(Math.Max(0f, distancia - FolgaDaFaixaM));
            return acima == abaixo ? acima : faixaAtual;
        }

        /// <summary>De quantas faixas de 10 graus você está torto em relação ao veículo alvo; 0 reto.</summary>
        private static int FaixaDoAngulo(MedidaDaManobra medida)
        {
            if (!medida.TemAngulo || Math.Abs(medida.Angulo) < FalaDaManobra.RetoGraus)
                return 0;
            return Math.Sign(medida.Angulo) * (1 + (int)(Math.Abs(medida.Angulo) / FaixaDoAnguloGraus));
        }

        /// <summary>Com o alvo andando: -1 mais devagar que ele, 1 mais rápido, 0 igual, com folga entre os três.</summary>
        private static int VelocidadeComFolga(MedidaDaManobra medida, int atual)
        {
            if (!medida.AlvoAndando)
                return 0;
            float tamanho = Math.Abs(medida.VelocidadeRelativa);
            if (tamanho < FalaDaManobra.MesmaVelocidadeMs)
                return 0;
            if (tamanho > SaiDaMesmaVelocidadeMs)
                return Math.Sign(medida.VelocidadeRelativa);
            return atual;
        }

        /// <summary>-1 com o alvo à esquerda, 1 à direita, 0 centrado, com folga entre os três.</summary>
        private static int LadoComFolga(float lado, int ladoAtual)
        {
            float tamanho = Math.Abs(lado);
            if (tamanho < EntraNoCentroM)
                return 0;
            if (tamanho > SaiDoCentroM)
                return Math.Sign(lado);
            return ladoAtual;
        }
    }
}
