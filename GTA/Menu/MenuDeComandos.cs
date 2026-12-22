using System;

namespace GtaAcessivel
{
    /// <summary>
    /// Menu "Comandos": o que no teclado tem tecla própria, pra quem joga pelo controle
    /// ou não tem teclado numérico. Tecla nova é uma linha aqui também.
    /// </summary>
    public partial class ModPrincipal
    {
        private MenuFalado CriarMenuDeComandos() => new MenuFalado("Comandos",
            // Primeiro: no controle, é o que mais se usa em missão, e fica a um A do atalho.
            ItemDeMenu.Comando("Piloto automático", AlternarPilotoAutomatico,
                () => TextoDeEstado.LigadoOuDesligado(_pilotoLigado || _seguirDepoisDaProtecao || _seguraPosicao || (PilotoNaEspera && ObjetivoEhMirar()))),
            ItemDeMenu.Comando("Se proteger", SeProteger),
            ItemDeMenu.Comando("Onde estou", FalarLocalizacao),
            ItemDeMenu.Comando("O que tem em volta", () => FalarEmVolta(Relogio.Agora)),
            ItemDeMenu.Comando("O que tem à frente", () => FalarOQueTemAFrente(Relogio.Agora)),
            ItemDeMenu.Comando("Pra onde estou virado", FalarDirecao),
            // As teclas de marcador não entram aqui: no controle, marcar no mapa já basta (DestinoDoMapa.cs).
            ItemDeMenu.Comando("Onde fica o objetivo", FalarOndeFicaOObjetivo),
            ItemDeMenu.Comando("Repetir a tela de falha", RepetirTelaDeFalha),
            ItemDeMenu.Comando("Alvo da mira presa", TrocarAlvoDaMira, () => AlvosDaMira.Nome(_config.Combate.AlvoDaMira)),
            ItemDeMenu.Comando("Tempo que falta", FalarTempoQueFalta),
            ItemDeMenu.Comando("Quem está te vendo", FalarQuemTeVe),
            ItemDeMenu.Comando("Aviso de quem te vê também de pé", AlternarFurtividadeSempre, () => TextoDeEstado.LigadoOuDesligado(_furtividadeSempre)),
            ItemDeMenu.Comando("Como está o mergulho", FalarGuiaNaAgua),
            ItemDeMenu.Comando("Bipe na água", AlternarBipeNaAgua, () => TextoDeEstado.LigadoOuDesligado(_bipeNaAgua)),
            ItemDeMenu.Comando("Repetir o menu da loja", RepetirMenuDaLoja),
            ItemDeMenu.Comando("Explicar o minigame", ExplicarMinigame),
            ItemDeMenu.Comando("Eco dos analógicos", AlternarEcoDosAnalogicos, () => TextoDeEstado.LigadoOuDesligado(_ecoLigado)),
            ItemDeMenu.Comando("Bipe até o destino", AlternarRastreamento, () => TextoDeEstado.LigadoOuDesligado(_alvo != TipoDeAlvo.Nenhum)),
            ItemDeMenu.Comando("Guia de manobra", LigarOuDesligarGuiaDeManobra, () => TextoDeEstado.LigadoOuDesligado(GuiaDeManobraLigado)),
            ItemDeMenu.Comando("Próximo alvo da manobra", TrocarAlvoDaManobra),
            ItemDeMenu.Comando("Seguir de longe", AlternarSeguirDeLonge, () => TextoDeEstado.LigadoOuDesligado(SeguindoDeLonge)),
            ItemDeMenu.Comando("Piloto mais rápido", () => ComPilotoLigado(AumentarVelocidadeDoPiloto)),
            ItemDeMenu.Comando("Piloto mais devagar", () => ComPilotoLigado(DiminuirVelocidadeDoPiloto)),
            ItemDeMenu.Comando("Piloto mais alto", () => ComPilotoQueVoa(AumentarAltitudeDoPiloto)),
            ItemDeMenu.Comando("Piloto mais baixo", () => ComPilotoQueVoa(DiminuirAltitudeDoPiloto)),
            ItemDeMenu.Comando("Situação do voo de precisão", FalarSituacaoDoVoo),
            ItemDeMenu.Comando("Tons de voo", AlternarTonsDeVoo, () => TextoDeEstado.LigadoOuDesligado(Precisao.TonsDeVoo)),
            ItemDeMenu.Comando("Manobra de precisão", ManobraDeVooDePrecisao),
            ItemDeMenu.Comando("Levar o carro pra rua", LevarCarroPraRua),
            ItemDeMenu.Comando("Veículos por perto", ListarVeiculosProximos),
            ItemDeMenu.Comando("Pessoas por perto", ListarPessoasProximas),
            ItemDeMenu.Comando("Portas por perto", ListarPortasProximas),
            ItemDeMenu.Comando("Objetos por perto", ListarObjetosProximos),
            ItemDeMenu.Comando("O que está no centro da tela", FalarCentroDaCamera),
            ItemDeMenu.Comando("O que aparece na tela", FalarQuadroDaCamera),
            ItemDeMenu.Comando("Radar de bipes", LigarDesligarRadar, () => TextoDeEstado.LigadoOuDesligado(_config.Radar.Ligado)),
            ItemDeMenu.Comando("Ler legendas", AlternarLeituraDeLegendas, () => TextoDeEstado.LigadoOuDesligado(Legendas.Ler)),
            ItemDeMenu.Comando("Hora e data", FalarDataEHora),
            ItemDeMenu.Comando("Recarregar configuração", RecarregarConfiguracao));

        // No teclado estas teclas são setas, e ficam quietas sem o piloto. No menu, quem escolhe espera resposta.
        private void ComPilotoLigado(Action acao)
        {
            if (!_pilotoLigado)
                Fala.Pedir(Texto.De("O piloto automático está desligado."));
            else if (CelularNaMao())
                Fala.Pedir(Texto.De("Guarde o celular primeiro."));
            else
                acao();
        }

        private void ComPilotoQueVoa(Action acao) => ComPilotoLigado(() =>
        {
            if (_jeitoDoPiloto.TemAltitude)
                acao();
            else
                Fala.Pedir(Texto.De("Só muda a altura voando."));
        });
    }
}
