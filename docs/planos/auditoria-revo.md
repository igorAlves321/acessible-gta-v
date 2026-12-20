# Auditoria: o que o gta11y-revo tem e o nosso não

Feita em dezembro de 2026, depois das ondas 1 a 3, por cinco agentes, um por área. Cada linha diz o que o jogador nota, se o nosso **TEM**, tem em **PARCIAL**, **FALTA** ou se fica **FORA** (ferramenta de desenvolvedor, coisa só pra quem enxerga, ou que depende de dados do Revo ou dos scripts decompilados). Tudo descrito com palavras nossas: nenhum texto do Revo foi copiado (regra 1 do `CLAUDE.md`).

Placar (Revo): navegação e mundo 78 TEM, 20 PARCIAL, 37 FALTA, 5 FORA; veículos e voos 40, 16, 30, 4; combate e seguranças 51, 14, 20, 1; a pé, tumulto, fogo e consumo 42, 13, 29, 2; sistema e menus 39, 6, 18, 4.

O que entra na próxima onda está em `onda-4.md`.


## Auditoria 1: localização, navegação e mundo

Comparação do gta11y-revo (README, CHANGELOG inteiro, `GTA/GTA11Y.cs`: lista de ajustes em `idToName`, menu de status em `GetStatusMenuText`, menus "World Directory" e "Events and Services") com o GTA Acessível na `main`. Tudo descrito com palavras nossas; nenhum trecho do Revo copiado.

Legenda: **TEM** faz o essencial; **PARCIAL** existe mas falta algo; **FALTA** não existe; **FORA** não deve ser portado (ferramenta de desenvolvedor, diagnóstico, coisa só pra quem enxerga, ou depende de dados do Revo ou dos `.c` decompilados).

Observação: o Revo não tem recurso de Rockstar Editor nem de câmera livre. O Rockstar Editor só aparece lá como uma aba lida do menu de pausa, que é da área de sistema.

### Tabela

| Funcionalidade (o que o jogador nota) | Status | Onde no nosso / o que falta | Prioridade pra cegos |
|---|---|---|---|
| **Onde estou, direção e hora** | | | |
| NumPad 0: rua, bairro e dinheiro | TEM | `GTA/Localizacao.cs` (`FalarLocalizacao`). O nosso fala também o cruzamento | alta |
| Ctrl+NumPad 0: data e hora do jogo | TEM | `GTA/Localizacao.cs` (`FalarDataEHora`) | média |
| NumPad ponto, um toque: pra onde estou virado | TEM | `GTA/Marcadores.cs` (`FalarDirecao`), 8 pontos pela `Bussola` | alta |
| NumPad Barra segurado: rua, bairro e pra onde estou virado | TEM | `GTA/Radar/RadarConsulta.cs` (`FalarOndeEstou`) | alta |
| Direções faladas sem leste e oeste trocados (o bug que o Revo corrigiu do original) | TEM | `GTA/Core/Bussola.cs`, escrita do zero com a convenção do jogo | alta |
| Fala sozinha a rua nova ao trocar de rua (ligado de fábrica no Revo) | PARCIAL | Dá pra acompanhar "Lugar" no menu Mundo (`GTA/Menu/Acompanhamento.cs`), mas é manual, some ao fechar o jogo, não é opção do JSON e fala rua, esquina e bairro juntos a cada troca | alta |
| Fala sozinha o bairro novo ao trocar de bairro | PARCIAL | Mesmo caso: só acompanhando "Lugar"; não existe aviso só do bairro | alta |
| Fala sozinha a direção nova ao virar o corpo (8 fatias, calado caindo, entrando em carro ou no chão) | PARCIAL | Só acompanhando "Virado para" no menu Mundo, a cada 3 s, sem os filtros de queda e de entrar no carro, e sem opção persistente | média |
| Fala a hora do jogo de 3 em 3 horas (3h, 6h, 9h...) | FALTA | Acompanhar "Hora" falaria a cada minuto do jogo; precisa de aviso próprio | baixa |
| Indicador sonoro de altura: tom que sobe e desce com a altura do chão (pular, cair, paraquedas, voar) | FALTA | Só existe a fala, acompanhando "Altura do chão" no veículo ou na aeronave | média |
| **Listas do que tem por perto (NumPad 4, 5, 6 e 8)** | | | |
| NumPad 4: veículos por perto, nomeados pelo próprio jogo (inclui DLC, no idioma do jogo) | TEM | `GTA/Proximidades.cs` (`ListarVeiculosProximos`, `Veiculos.Nome`) | alta |
| NumPad 5: portas e portões que o sistema de portas do jogo conhece | TEM | `GTA/Proximidades.cs` (`PortaNoSistemaDoJogo`) | alta |
| Portas e portões que o sistema de portas não conhece, ditos com "estado desconhecido" | PARCIAL | O nosso só lista portas do sistema do jogo; as outras ficam fora da lista, caladas. O Revo acha essas pela tabela de nomes dele (FORA); a gente precisaria de outro critério nosso | média |
| NumPad 6: pessoas por perto | TEM | `GTA/Proximidades.cs` (`ListarPessoasProximas`) | alta |
| NumPad 8: objetos por perto | TEM | `GTA/Proximidades.cs` (`ListarObjetosProximos`), só com o tamanho | alta |
| Lista do mais perto pro mais longe, com distância e ponto cardeal | TEM | `GTA/Proximidades.cs` (`FalarLista`) | alta |
| Altura de cada item ("2 metros acima"), certa item a item | TEM | `GTA/Proximidades.cs`, a partir de 2 m de diferença | média |
| Distância no plano, que não encurta em ladeira | TEM | `Geometria.Distancia2D` em todas as listas | baixa |
| Nada some por falta de nome: o que não tem nome é descrito | TEM | Pessoa vira "Homem", "Mulher" ou "Pessoa"; objeto vira "Objeto de 2 metros" | alta |
| Limite de itens lidos e "e mais N" no fim | TEM | `LimiteDeItensNasListas` em `GTA/Configuracao.cs` | alta |
| Raio das listas configurável (o Revo vai de 10 a 1000 m) | TEM | `RaioDasListasDeProximidade` no JSON | média |
| Mudar raio, limite e modo detalhado pelo menu, dentro do jogo | PARCIAL | Só no `gtaAcessivel.json`. No Revo estão no menu de ajustes (raio em 13 passos, limite 3, 5, 10, 25 ou tudo). Vale também pro `Radar.Detalhe`, `AlcanceAPe` e `NavegacaoCurvaACurva` | média |
| Modo detalhado, veículos: velocidade, pra onde vai, quantas pessoas dentro, sirene | TEM | `SituacaoDoVeiculo` em `GTA/Proximidades.cs` | média |
| Modo detalhado, pessoas: o que está fazendo (andando ou correndo pra tal lado, brigando, atirando, fugindo, mirando, nadando, caindo, subindo, em cobertura, dirigindo tal carro) | TEM | `OQueAPessoaFaz` em `GTA/Proximidades.cs` | média |
| Modo detalhado, pessoas: se está armada e com qual arma de fogo (soco não conta) | FALTA | `OQueAPessoaFaz` não fala arma. `Armas.Nome` e o critério de "armado" do `GTA/Segurancas/VigiaDeArmados.cs` já existem | alta |
| Modo detalhado, pessoas: mergulhando, na escada de mão, deitada, agachada | PARCIAL | Esses quatro estados não aparecem; o resto aparece | baixa |
| Modo detalhado, portas: aberta, fechada ou trancada | TEM | `EstadoDaPorta` em `GTA/Proximidades.cs` | média |
| Modo detalhado, objetos: se está preso a outra coisa | FALTA | `TamanhoDoObjeto` só dá o tamanho | baixa |
| Nome de pessoa: personagens da história pelo nome, idade e sexo ("homem mais velho"), profissões (barman, fuzileiro) | PARCIAL | Temos os três protagonistas, os seguranças, policial, paramédico, bombeiro, soldado, homem, mulher e animal. Faltam os outros personagens e a idade. A tabela de nomes do Revo é dele (FORA); o nome teria de vir do jogo ou de lista nossa | média |
| Nome do animal ("gaivota", "cachorro") | FALTA | O nosso diz só "Animal" | baixa |
| Nome do objeto ("lixeira", "máquina de refrigerante", "banco") | FALTA | Objetos não têm nome. A tabela de 65 mil nomes do Revo é dele (FORA): seria uma lista nossa, pequena, dos objetos que importam | média |
| Pra que serve o objeto ("dá pra tocar música", "dá pra comprar refrigerante") e aviso ao chegar perto | FALTA | O Revo tira isso dos scripts `ob_*` da Rockstar (FORA). Só dá pra fazer com uma lista nossa de modelos | baixa |
| Ajuste "só o que está na tela" (filtra pela câmera) | FALTA | As listas filtram só `IsVisible`, não `IsOnScreen` | baixa |
| Log de modelos que ficaram sem nome, pra completar a tabela | FORA | Ferramenta de desenvolvedor do Revo, ligada à tabela de nomes dele | baixa |
| **Radar de bipes (obstáculos)** | | | |
| Radar com 4 zonas (esquerda, frente, direita, atrás só de ré), a pé e no carro | TEM | `GTA/Radar/` (`Radar.cs`, `RadarVarredura.cs`, `RadarBipes.cs`) | alta |
| Ritmo do bipe é a distância | TEM | `GTA/Radar/RadarBipes.cs` | alta |
| Nota do bipe é o tipo (pessoa, carro andando, carro parado, parede, obstáculo baixo) | TEM | Notas configuráveis em `GTA/Radar/ConfiguracaoDoRadar.cs` | alta |
| Lado do fone é o lado da coisa | TEM | `Tom.Lado` em `GTA/Core/Tons.cs` | alta |
| Atrás: no meio, uma oitava abaixo, em dois toques | TEM | `GTA/Radar/RadarBipes.cs` | alta |
| Nota desliza pra cima chegando e pra baixo se afastando | TEM | `Tom.FrequenciaFinal` | média |
| Sonda em cápsula, que pega poste, meio-fio e porta entreaberta; sonda baixa no joelho | TEM | `GTA/Core/Sonda.cs` (`StartTestCapsule`) e sonda baixa em `RadarVarredura.cs` | alta |
| Bipe com rampa curta, sem estalo | TEM | Rampa de 6 ms em `GTA/Core/Tons.cs` | baixa |
| Nível de detalhe: desligado, só alerta, a coisa mais perto, todas as zonas | TEM | `Radar.Ligado` e `Radar.Detalhe` (1 a 3) | média |
| Alcance a pé configurável | TEM | `Radar.AlcanceAPe` | média |
| Liga e desliga o radar por tecla | TEM | Ctrl+NumPad Barra (`LigarDesligarRadar`) | alta |
| Som em 3D: frente e trás diferentes pelo timbre, atraso entre os ouvidos, distância abafando o som; vale pra todos os bipes posicionados | PARCIAL | O nosso só faz pan esquerda e direita, e atrás usa nota mais grave. Algo 30 graus à frente e 150 graus atrás, do mesmo lado, soam iguais em lado | média |
| Pio de altura: duas notas subindo (coisa acima) ou descendo (abaixo), opcional | FALTA | Nada no radar indica altura | média |
| Referência da direção do som: o corpo, a câmera a pé e o veículo dirigindo, ou sempre a câmera | FALTA | O nosso usa sempre o corpo ou o veículo. Com a câmera, dá pra varrer um cômodo de ouvido virando o analógico direito | média |
| NumPad Barra, um toque: a coisa mais perto em cada direção, com o nome do veículo | TEM | `FalarEmVolta` em `GTA/Radar/RadarConsulta.cs` | alta |
| NumPad Barra, dois toques: leque de 8 direções à frente, com as passagens (porta, beco, vão) | TEM | `GTA/Radar/LequeDeSondas.cs` | alta |
| Varredura sonora depois da consulta: um bipe por zona (frente, direita, atrás, esquerda) e 8 bipes da esquerda pra direita no leque, a porta aparecendo como um buraco no som; opção só fala, fala e som, ou só som | FALTA | A consulta só fala | média |
| **Waypoint, marcadores e curva a curva** | | | |
| NumPad ponto, dois toques: bipe até o waypoint, mais rápido perto, do lado do alvo | TEM | `GTA/Marcadores.cs` (`AlternarRastreamento`, `BiparAlvo`) | alta |
| Sem waypoint, segue o marcador de missão mais perto | TEM | `GTA/Marcadores.cs` | alta |
| Aviso de chegada, de waypoint removido e de marcador sumido | TEM | `AvisarChegada` e `AlvoAindaExiste` em `GTA/Marcadores.cs` | alta |
| NumPad Mais e Menos: percorre os marcadores, marca waypoint em cima, fala "X de Y", tipo, distância e direção | TEM | `PercorrerMarcadores` em `GTA/Marcadores.cs` | alta |
| Nome do marcador no idioma do jogo | TEM | `NomeDoMarcador` (`GetAppropriateName` e `Idioma.DoMarcador`) | média |
| Tipos de marcador: destino, veículo, missão, estranhos, objetivo | TEM | `SpritesDeMarcador` em `GTA/Marcadores.cs` | alta |
| Tipos de marcador: ataque de gangue, equipe, chefe, membro da equipe, atividade | PARCIAL | Esses ícones não estão em `SpritesDeMarcador`, então não entram no NumPad Mais nem no bipe | média |
| Distância falada de tempos em tempos enquanto segue o alvo (o Revo faz a cada 15 s no Diretório do Mundo) | FALTA | Acompanhar "Destino" no menu Navegação falaria a cada 3 s, sem parar | média |
| Curva a curva dirigindo: "vire à esquerda em X metros" e "agora" | TEM | `GTA/CurvaACurva.cs`, pelo GPS do jogo (o Revo usa só a linha reta até o alvo) | alta |
| Curva a curva: momento do aviso pela velocidade (mais rápido, avisa antes) | PARCIAL | Distâncias fixas, 150 m e 30 m. A 120 km/h, 150 m dá uns 4 s | média |
| Curva a curva: "dê meia-volta" quando o carro vai contra a rota | FALTA | `AnunciarCurva` só trata esquerda e direita; os outros códigos do GPS ficam calados | média |
| Curva a curva: diferença entre curva leve ("mantenha à direita") e fechada | PARCIAL | O código de curva fechada é lido, mas a fala é igual à da curva comum | baixa |
| Liga e desliga curva a curva | TEM | `NavegacaoCurvaACurva` no JSON | baixa |
| Marcar waypoint onde estou | TEM | `GTA/Menu/MenuDeFuncoes.cs` ("Marcar waypoint aqui") | média |
| **Teleporte** | | | |
| Teleporte pra uma lista fixa de lugares conhecidos (casas dos três, aeroporto, Fort Zancudo, Monte Chiliad, letreiro de Vinewood, cassino, campos de pouso e outros 28) | FALTA | O nosso só leva pro waypoint, pro marcador e pro lugar mais perto de cada tipo pelos ícones do mapa. A lista do Revo é dele: teria que ser uma lista nossa, de pontos medidos no jogo | média |
| Teleporte leva o veículo junto | TEM | `GTA/Funcoes/Teleporte.cs` | média |
| Teleporte pro waypoint, pro marcador e pro lugar útil mais perto (casa, loja de armas, hospital...) | TEM | `GTA/Menu/MenuDeTeleporte.cs`. O Revo não tem | alta |
| Teleporte procura chão seguro e volta à origem se não achar | TEM | `GTA/Funcoes/Teleporte.cs` e `BuscaDePouso.cs`. O Revo só põe a posição | alta |
| **Mundo: diretório, áreas e eventos** | | | |
| Diretório de colecionáveis (cartas rasgadas, peças de nave, cofres no fundo do mar), com bipe até eles e filtro dos já pegos | FORA | As posições vêm de dados tirados dos scripts decompilados da Rockstar (`WorldDataDb` do Revo). Sem fonte nossa, não dá | média |
| Diretório de lugares: pontos de encontro de Estranhos e Malucos e atividades | PARCIAL | O nosso pega os que o mapa mostra agora (ícone de Estranhos e Malucos no NumPad Mais). A lista completa do Revo vem dos `.c` (FORA) | média |
| Aviso de área restrita (aeroporto, Fort Zancudo) ao chegar perto e ao entrar, antes de ganhar estrelas | FALTA | Nada parecido. Os polígonos do Revo vêm do `restrictedareas.c` (FORA); dá pra fazer pela zona do jogo | alta |
| Aviso de evento aleatório acontecendo por perto | PARCIAL | O marcador azul do evento entra no NumPad Mais, mas nada avisa sozinho. O Revo lê um global de memória que muda por versão | média |
| Chamar polícia, ambulância ou bombeiro sem abrir o celular | PARCIAL | Dá pelo celular lido (`GTA/Celular/LeitorDeChamada.cs`, serviços de emergência). Não tem atalho no menu do mod | baixa |
| Rockstar Editor e câmera livre | FORA | O Revo não tem recurso pra isso; só lê a aba do menu de pausa (área de sistema) | baixa |
| **Menu de status (os 88 itens do Revo)** | | | |
| Grupos de status: jogador, veículo, aeronave, mundo e navegação | TEM | `GTA/Menu/MenuDoJogador.cs`, `MenuDoVeiculo.cs`, `MenuDaAeronave.cs`, `MenuDoMundo.cs` e `MenuDaNavegacao.cs` | alta |
| Acompanhar um item: fala sozinho quando muda | TEM | `GTA/Menu/Acompanhamento.cs`, a cada 3 s no máximo | alta |
| "Item X de Y" ao andar | TEM | `MenuFalado.DescreverItemAtual` | média |
| Jogador: vida | TEM | `MenuDoJogador` | alta |
| Jogador: colete | TEM | `MenuDoJogador` | alta |
| Jogador: nível de procurado | TEM | `MenuDoJogador`, com "a polícia perdeu você de vista" e "quase sumindo" | alta |
| Jogador: dinheiro | TEM | `MenuDoJogador` | média |
| Jogador: fôlego da corrida, em porcentagem | FALTA | `GTA/Arredores/DiarioDeFolego.cs` só grava no log, pra descobrir o que o número significa | média |
| Jogador: ar que resta debaixo d'água, em segundos | FALTA | Mesmo caso: só no log (`RemainingUnderwaterTime`) | alta |
| Jogador: situação (a pé, nadando, caindo, escalando, em cobertura, morto) | TEM | "Situação" em `MenuDoJogador` | alta |
| Jogador: no veículo, na água, no ar, pegando fogo, em lugar fechado (5 itens do Revo) | TEM | Juntos em "Situação" | média |
| Jogador: rumo em graus e ponto cardeal | TEM | "Rumo" em `MenuDaNavegacao` | média |
| Jogador: posição X, Y, Z | FALTA | Útil pra relatar erro | baixa |
| Jogador: altura do chão a pé | PARCIAL | Só no veículo e na aeronave; a pé, "Altitude" dá a altura acima do mar | baixa |
| Jogador: velocidade a pé | PARCIAL | "Velocidade" só no menu Veículo | baixa |
| Jogador: arma atual | TEM | `MenuDoJogador` (`Armas.Nome`) | alta |
| Jogador: munição no pente e de reserva | TEM | `Armas.Municao` | alta |
| Jogador: quanto do corpo está submerso | FALTA | | baixa |
| Jogador: habilidade especial | TEM | `MenuDoJogador`, com "cheia" ou "ainda não está cheia" | média |
| Jogador: mirando ou não | FALTA | | baixa |
| Jogador: o que está na mira (pessoa, veículo) | PARCIAL | O combate fala quem está na mira (`GTA/Combate/CombateMira.cs`); não há item no menu | baixa |
| Veículo: nome | TEM | `MenuDoVeiculo` | alta |
| Veículo: tipo (carro, moto, barco, avião...) | FALTA | | média |
| Veículo: classe (esportivo, SUV, comercial...) | FALTA | | média |
| Veículo: velocidade em mph e em km/h | TEM | Só km/h, por escolha (`TextoDeVelocidade.Kmh`) | alta |
| Veículo: rotação do motor | FALTA | | baixa |
| Veículo: marcha atual, próxima e total | FALTA | | baixa |
| Veículo: acelerador, freio e embreagem em porcentagem | FALTA | | baixa |
| Veículo: turbo, aceleração e ângulo do volante | FALTA | | baixa |
| Veículo: saúde do motor | TEM | "Motor" em `MenuDoVeiculo` | alta |
| Veículo: lataria | TEM | `MenuDoVeiculo` | média |
| Veículo: saúde do tanque | TEM | `MenuDoVeiculo` | média |
| Veículo: temperatura do motor | FALTA | | baixa |
| Veículo: nível do óleo | FALTA | | baixa |
| Veículo: combustível | FALTA | No modo história o carro não fica sem gasolina | baixa |
| Veículo: motor ligado ou desligado | TEM | "Motor" diz ligado ou desligado (sem "ligando") | média |
| Veículo: rumo | TEM | "Rumo" em `MenuDaNavegacao` usa o veículo | média |
| Veículo: altitude | TEM | "Altitude" em `MenuDaNavegacao` | média |
| Veículo: altura do chão | TEM | `MenuDoVeiculo` (diz "acima da água" sobre a água) | média |
| Veículo: todas as rodas no chão | TEM | "Posição" em `MenuDoVeiculo` | média |
| Veículo: faróis, com farol alto | PARCIAL | Diz ligados ou desligados; não diz farol alto | baixa |
| Veículo: luz interna | FALTA | | baixa |
| Veículo: setas (pisca) | FALTA | | baixa |
| Veículo: sirene | FALTA | Só aparece no modo detalhado do NumPad 4, pros outros carros | média |
| Veículo: estação de rádio | FALTA | | média |
| Veículo: passageiros "de quantos lugares" | PARCIAL | Diz quantos, sem o total de lugares | baixa |
| Veículo: roubado ou não | FALTA | | baixa |
| Aeronave: saúde do motor do helicóptero | PARCIAL | "Motor" lê a saúde geral do motor, não a do motor do helicóptero | baixa |
| Aeronave: rotor principal e de cauda | TEM | "Rotores" em `MenuDaAeronave` | média |
| Aeronave: velocidade das pás | FALTA | Ajudaria a saber se o helicóptero já pode subir | baixa |
| Aeronave: trem de pouso | TEM | `MenuDoVeiculo.TremDePouso` | média |
| Mundo: hora do jogo | TEM | `MenuDoMundo` | média |
| Mundo: data e dia da semana | TEM | `MenuDoMundo` (sem o ano) | baixa |
| Mundo: clima agora e o próximo | TEM | `MenuDoMundo`, com o nome traduzido | baixa |
| Mundo: rua | TEM | "Rua" em `MenuDaNavegacao` | alta |
| Mundo: bairro | TEM | "Lugar" em `MenuDoMundo` | alta |
| Mundo: velocidade do tempo do jogo e gravidade | FORA | Número de diagnóstico | baixa |
| Mundo: quantas pessoas e veículos o jogo carregou | FALTA | Diria se a rua está cheia | baixa |
| Mundo: quadros por segundo | TEM | `MenuDoMundo`, de 5 em 5 | baixa |
| Mundo: tempo de quadro e cronômetro do jogo | FORA | Diagnóstico | baixa |
| Mundo: visão noturna e térmica ligadas | FALTA | | baixa |
| Navegação: waypoint marcado e a que distância | TEM | "Destino" em `MenuDaNavegacao` (também o marcador seguido) | alta |
| Navegação: bússola | TEM | "Virado para" em `MenuDoMundo` | média |
| Navegação: inimigos rastreados | TEM | "Inimigos" no menu Combate (`GTA/Combate/MenuDoCombate.cs`) | média |
| Navegação: rua e bairro juntos | TEM | "Lugar" em `MenuDoMundo` | alta |

Os itens 85 a 87 do status do Revo (tumulto, intoxicação, escalada do tumulto) são de outras áreas e ficaram fora. O nosso tem itens que o Revo não tem: distância pela rua, tempo até o destino, próxima curva, pneus furados, e na aeronave subida por segundo, nariz, inclinação lateral e destino com rumo.

Também não auditei, por não serem desta área nem das listadas pros outros: criar veículo (e "entrar no veículo criado") e as trapaças do menu de ajustes (modo deus, munição infinita, super pulo, correr e nadar mais rápido, munição explosiva, polícia ignora, nunca procurado, veículo indestrutível, anfíbio, desligar rádio).

### Contagem

- TEM: 78
- PARCIAL: 20
- FALTA: 37
- FORA: 5

### FALTA e PARCIAL de prioridade alta

1. **Aviso de troca de rua** (PARCIAL): uma parte do tick em `GTA/Arredores/` (ou `GTA/AvisoDeRua.cs`) que lê `NomeDaRua` com `Intervalo` e `MudancaEstavel`, fala só a rua nova em `Ambiente`, com opção `AvisarTrocaDeRua` no JSON e no menu "Avisos a pé".
2. **Aviso de troca de bairro** (PARCIAL): o mesmo aviso, com `NomeDoBairro` e opção própria, falando o bairro só quando ele muda.
3. **Pessoa armada no modo detalhado** (FALTA): em `OQueAPessoaFaz`, acrescentar "armada com {arma}" quando a arma for de fogo, reaproveitando `Armas.Nome` e levando pro `Core` o critério de armado que hoje está em `GTA/Segurancas/VigiaDeArmados.cs`.
4. **Ar que resta debaixo d'água** (FALTA): item "Fôlego debaixo d'água" no `MenuDoJogador` e aviso falado ao passar de metade e de poucos segundos; depende do teste no jogo pra confirmar o que o número do `DiarioDeFolego` significa.
5. **Aviso de área restrita** (FALTA): classe nova em `GTA/Arredores/` que confere a zona do jogo (`GET_NAME_OF_ZONE`) e uma margem medida por nós em volta do aeroporto e de Fort Zancudo, e fala "Área restrita à frente" ao chegar perto e "Você entrou em área restrita" ao entrar, sem nenhum dado do `restrictedareas.c`.

## Auditoria 2: veículos, direção, piloto automático e voos

Comparação entre o gta11y-revo (README, CHANGELOG, `GTA/GTA11Y.cs`, `setting.cs`, `VehicleSpawn.cs`, `VehicleAIHandling.cs`, `DRIVE-ASSIST-REVIEW-2026-08-29.md`) e o nosso código no ramo `claude/sharp-bardeen-gry8gq` (mesmo conteúdo da `main` mais as ondas 1 a 3).

As 55 chaves do assistente de direção do Revo estão agrupadas pelo que o jogador sente. Os nomes entre crases são os identificadores das chaves no Revo, só pra rastrear; nada do texto delas foi copiado.

Fora desta área (outros agentes): aviso de dano do veículo, trânsito vindo de lado, navegação curva a curva, entrega de veículo e resgates do mordomo, comida e bebida, tumulto, fogo.

### Tabela

| Funcionalidade (o que o jogador nota) | Status | Onde no nosso / o que falta | Prioridade pra cegos |
|---|---|---|---|
| **Assistente de direção** | | | |
| Três modos: desligado, assistivo (avisa e freia), completo (também dirige a faixa) (`steeringAssist`) | TEM | `GTA/Direcao/AssistenteDeDirecao.cs`, Ctrl+NumPad asterisco e "Modo do assistente" no menu Direção | alta |
| Freio automático por tempo até a batida (carro, pessoa, parede), freando mais cedo quanto mais rápido; sensor na largura do carro (`shapeTestV2`) | TEM | `DirecaoFrente.cs` e `DirecaoFreio.cs` | alta |
| Tom 1: nota limpa que sobe e acelera, "desvie de algo à frente" | TEM | `DirecaoFreio.cs` (avisa a 3,5 s) | alta |
| Tom 2: zumbido fixo, "freie agora", a partir de uns 1,8 s | TEM | `DirecaoFreio.cs` (`TempoParaZumbir` 1,8 s) | alta |
| Tom 3: ronco grave, "caminho bloqueado, estou segurando o carro" | TEM | `DirecaoFreio.cs` | alta |
| Chave que cala os três tons sem tirar a fala (`assistBeeps`) | PARCIAL | Existe `TonsDoAssistenteDeDirecao` e `VolumeDosTonsDoAssistente` no `gtaAcessivel.json`, mas não há item no menu Direção pra trocar no jogo | média |
| Segura o acelerador com o caminho bloqueado e diz o porquê (`assistVoiceV2`, `accStandstillRelease`) | TEM | `DirecaoFreio.cs`: "Caminho bloqueado à frente. Dê ré ou espere." | alta |
| Avisa quando o caminho liberou e volta a andar devagar sozinho (`autoResumeCreep`, `creepClearV2`) | PARCIAL | O ronco para, mas não há fala de "caminho livre" e o carro não anda sozinho | média |
| O jogador sempre vence: o assistente não freia contra o seu acelerador, solta freio parado atrás de carro, volante do jogador tem prioridade (`graceArbitrationV2`, `throttleAuthorityV2`, `accStandstillV2`, `steerFreezeAtStop`) | TEM | `VolanteDividido.cs`, `FreioDividido.cs`; "mexeu no volante, o controle é seu" | alta |
| Freio e volante do mod chegam de verdade ao carro (o bug de atuação do Revo; `actuationV2`, `brakeDeadzoneV2`, `brakePhysicsAssist`, `handbrakeBandV2`, `brakeWriteV2`, `steerBiasV2`, `watchdogV2`) | TEM | `FreioDividido.cs` e `VolanteDividido.cs` escrevem sem desabilitar o mesmo controle e conferem a leitura | alta |
| Avisa quando perde o volante ("tome o volante") | TEM | `DirecaoCompleta.cs`: "O assistente perdeu o volante. Dirija você." | alta |
| No modo assistivo, endireita o carro de leve | FALTA | Nosso Assistivo só avisa e freia; mexer no volante só no Completo | média |
| Centraliza na faixa, usando contagem e largura de faixa do jogo, sem pular pra entrada de garagem, esperando os nós de rua carregarem (`laneOffsetPolyline`, `laneTargetV2`, `laneStability`, `polyDistrustV2`, `roadModelV2`, `nodeQueryArgsV2`, `laneWidthV2`, `nodeStreamGuardV2`, `skewGateV2`) | TEM | `DirecaoCompleta.cs`, `CaminhoAFrente.cs`, `TrechoDePista.cs`, `LeitorDePista.cs` (modo Completo). Conferir no jogo em qual faixa ele mira em mão única de várias faixas | alta |
| Cruise adaptativo: segue o carro da frente e não acelera fora da faixa (`adaptiveCruise`, `accLateralInterlockV2`) | TEM | `DirecaoCompleta.cs` (`LimitarPeloCarroDaFrente`, `SegundosAteOCarroDaFrente`); o mod só tira acelerador e freia, nunca acelera | alta |
| Reduz antes das curvas | PARCIAL | Completo reduz ("Reduzindo. Curva à direita"); no Assistivo só avisa "Curva forte, reduza" | média |
| Aviso de cruzamento chegando | TEM | `DirecaoAvisos.cs` (fala, tom ou desligado) | alta |
| Reduz sozinho antes do cruzamento (`junctionAssist`) | FALTA | Só avisa | média |
| Avisa "dê a preferência", rua sem saída e semáforo em qualquer lugar do mapa (`nodeHazardV2`) | FALTA | `PropriedadesDoNo` só lê terra, rodovia e cruzamento | média |
| Aviso de contramão (`wrongWayAlert`) | TEM | `DirecaoAvisos.cs` | alta |
| Aviso de saída da pista, com o lado da pista | TEM | `DirecaoAvisos.cs`: "Fora da pista. A pista está à esquerda." | alta |
| Freia fora da pista, e não só longe dela (`offroadBrakeV2`) | FALTA | Só avisa | média |
| Volta sozinho pra pista (alinha e dirige de volta à rua, ou segura e diz que não achou rua; `recoveryTargetV2`, `recoveryHoldV2`) | PARCIAL | Aponta o lado da pista; o Completo devolve o volante ("Não sei onde está a faixa") | média |
| Se ajusta ao tamanho e peso do veículo, como caminhão (`vehicleGeometryV2`) | TEM | `CorrecaoDeFaixa.cs` lê a direção do `HandlingData`; o teste da frente usa a largura do carro | média |
| No cruzamento, segue pro lado do waypoint (`waypointDriveAssist`) | FALTA | `CaminhoAFrente` para no cruzamento; o Completo pede "Escolha o lado" | média |
| Limita a velocidade em rua estreita pelo número de faixas (`roadSpeedGovernorV2`) | FALTA | | baixa |
| Água à frente com o carro: freia e avisa em qualquer velocidade, e cancela ré pra dentro d'água | FALTA | O aviso de água de `GTA/Arredores/` é só a pé; nada em `GTA/Direcao/` | alta |
| Queda ou barranco à frente com o carro ("pare, queda à frente") | FALTA | O aviso de queda de `GTA/Arredores/` é só a pé | alta |
| Carro preso: percebe e diz o que prende, inclusive coisa baixa como meio-fio e cerca (`giveupHazardV2`, `recoverySuspendV2`, `stuckArmHysteresisV2`, `engineStuckArmV2`) | TEM | `DirecaoPreso.cs` ("O carro não sai do lugar. Na frente: ...", roda fora do chão, algo baixo) | alta |
| Resgate automático do carro preso: espera, ré, giro no lugar, manobras do próprio jogo, com limite de tentativas e devolução falada (`reverseV2`, `reverseRearV2`, `reverseEmergCorroborateV2`, `tempActionV2`, `stuckEscalationV2`, `stuckConvergeV2`) | FALTA | Por desenho, `DirecaoPreso` não mexe no carro; só sugere a saída | média |
| Leva o carro pra rua mais perto quando não há saída (`roadTeleport`) | FALTA | Não há comando nem automático | alta |
| Parado no trânsito, sai da rua pra liberar (`stuckLadderV2`) | FALTA | | baixa |
| Percebe dano raspando ou parado levando dano e age (`damageDrawdownV2`, `stuckDamageArm`, `distressFloor`) | FALTA | | baixa |
| Diz que o dano é tiro e não batida (`gunfireAttribV2`) | FALTA | | baixa |
| Freia contra veículo empurrando o carro parado (`standoffThreat`) | FALTA | | baixa |
| De ré, o assistente olha pra trás e freia | FALTA | `AssistenteDeDirecao.cs` larga tudo de ré; só o radar (outra área) avisa atrás | média |
| Pausa o assistente com o menu de interação aberto (`frontendSuspendV2`) | FALTA | Só o menu de pausa é tratado | baixa |
| Reduz pra fogo na pista (`wildfireDriveHazard`) | FALTA | Temos incêndios em `GTA/Extras/`, mas o assistente não sabe deles | baixa |
| Bebedeira na direção: assistente recusa, direção prejudicada, apagão assume o volante (`intoxDriveImpair`, `intoxBlackoutDrive`) | FALTA | O medidor de álcool existe em `GTA/Extras/`, sem ligação com a direção | baixa |
| Vibração do controle (`hapticFeedback`) | PARCIAL | `DirecaoVibracao.cs` vibra junto com os 3 tons. O Revo também diz o lado pelo padrão (1 pulso esquerda, 2 direita, zumbido longo na beira da pista); o nosso não diz lado nem beira | média |
| Uma chave por comportamento, pra desligar no jogo o que piorou | PARCIAL | Temos opção por aviso (fala, tom, desligado), carro preso e vibração; os comportamentos de controle não têm chave própria | baixa |
| Avisa as curvas da rota em todo o mapa (`junctionDirectionsV2`) | TEM | `GTA/CurvaACurva.cs` (navegação; só citado) | alta |
| Chaves que só medem e "não mudam nada que você sente" (`actuationFeedbackV2`, `wheelStateV2`, `roadBoundaryV2`, `groundNormalV2`, `roadFactsV2`, `nodePropsV2`, `kerbGeometryV2`, `engineStuckTelemetryV2`, `pathFindRuntimeV2`, `restrictionAwareWalk`) | FORA | Diagnóstico | — |
| Log de depuração, F1 marca falha, fotos de falha, chaves de comparação (`driveAssistDebugLog`, `snapshot*`, `driveAssistBaseline`, `iter71Experimental`), aviso de chaves mudadas desde a última viagem | FORA | Ferramentas de desenvolvedor | — |
| **Encostar** | | | |
| Encostar na beira da sua mão, sem cruzar a contramão; com você dirigindo, cancela ao tocar no freio ou volante (`pullOverAssist`) | TEM | `DirecaoEncostar.cs`, `ParadaNaBeira.cs`, item "Encostar o carro" no menu Direção. O nosso leva o carro até a beira; o do Revo só diz o lado e reduz | alta |
| Encostar com o piloto automático ligado (ele estaciona na beira) | PARCIAL | Recusa: "Desligue o piloto automático antes de encostar". "Estacionar na vaga mais perto" cobre parte | baixa |
| **Piloto automático e caminhar sozinho** | | | |
| NumPad asterisco liga e cancela, conforme o veículo; desliga e avisa ao morrer, ser preso ou o jogo assumir | TEM | `GTA/Piloto/PilotoAutomatico.cs` | alta |
| Carro: vai até o waypoint ou passeia sem waypoint, refaz a rota se travar | TEM | `PilotoDeCarro.cs`, `RotaDeCarro.cs` ("Recalculando a rota") | alta |
| Velocidade nas setas esquerda e direita (Revo: 5 mph por passo) | TEM | 10 km/h por passo | alta |
| Chegada do carro na beira da rua, estacionando, em vez de parar no meio (`driveSequenceV2`) | PARCIAL | A tarefa para uns 20 m antes, na rua; só o marcador de missão tem a entrada devagar. Não encosta na beira ao chegar no waypoint | alta |
| Helicóptero: sobe, voa ao waypoint, procura pouso e pousa | TEM | `PilotoDeHelicoptero.cs`, `PousoDeHelicoptero.cs`. Sem waypoint, pousa perto (o Revo paira) | alta |
| Avião: decola do chão, voa e pousa na pista mais perto do waypoint, com 3 tentativas | PARCIAL | `PilotoDeAviao.cs` só liga já no ar e circula sobre o destino; decolagem e pouso só existem no menu Voos, com avião criado pelo mod | alta |
| Altitude nas setas cima e baixo | TEM | `JeitoDeVoar.cs` | média |
| Caminhar sozinho até o waypoint | TEM | `PilotoAPe.cs` | alta |
| "Refazer a tarefa de dirigir" | TEM | Automático (`VigiaDeAvanco`, `Tentativas`, "Recalculando a rota"); não há item manual | baixa |
| "Pousar" agora | PARCIAL | Helicóptero: ligar o piloto sem waypoint pousa perto; mordomo: parar o serviço pousa. Avião: não pousa | média |
| Estacionar na vaga segura mais perto | TEM | `EstacionarNaVaga.cs`, `BuscaDeVaga.cs`, menu Piloto | alta |
| Engatar o reboque mais perto | TEM | `EngatarReboque.cs`, `BuscaDeReboque.cs` | média |
| As 32 bandeiras de direção no menu, uma por uma | PARCIAL | `EstilosDoPiloto.cs`: 3 estilos (calmo, ágil, corrida) mais "Evitar rodovias" e "Estradas de terra e estacionamentos". Faltam, por exemplo, seguir o limite da rua, evitar áreas restritas, entrar na rua no sentido certo, permitir contramão | baixa |
| As bandeiras que nem o jogo nomeia ("desconhecida, bit N") | FORA | Sem efeito conhecido; um texto errado é pior que nenhum | — |
| Estilo de táxi da Rockstar pro piloto (`autodriveStyleV2`) | TEM | Equivalente: estilo ágil com "Estradas de terra e estacionamentos" | baixa |
| **Voos** | | | |
| Rotas fixas entre pistas | PARCIAL | `GTA/Voos/PistasConhecidas.cs`: 3 pistas (6 rotas). O Revo tem 4 (12 rotas); falta Fort Zancudo | baixa |
| Voar até o waypoint, terminando de carro criado pelo mod | TEM | `VooAteOWaypoint.cs`, `CarroNaPista.cs` | alta |
| Táxi de helicóptero até o waypoint | TEM | `TaxiDeHelicoptero.cs` | alta |
| Quem pilota: piloto do jogo ou você | TEM | "Quem pilota o avião", `Voos.JogadorPilota` | média |
| Recusas faladas: waypoint na água, mesma pista nas duas pontas, pista inválida | TEM | `Voos.cs`, `MenuDeVoos.cs`, `PistasDoMapa.cs` | alta |
| Piloto sobe e desce o trem de pouso, e avisa se ele quebrou (`planeGearControl`) | FALTA | Só lemos o trem no menu Aeronave; o voo não mexe nele | média |
| Taxiar até a cabeceira antes de decolar (`planeTaxiAssist`) | TEM | Por desenho: o avião nasce logo depois da cabeceira (`VooDeAviao.cs`) | baixa |
| Modo de pouso de helicóptero da Rockstar (`heliLandModeV2`) | FORA | Ajuste interno sem efeito audível; nosso pouso é próprio | — |
| Some com o avião e o carro depois, sem deixar lixo | TEM | `VooDeAviao.cs`, `CarroNaPista.cs` | baixa |
| **Criar veículo e funções** | | | |
| Criar qualquer veículo do jogo, com o nome do jogo (DLC inclusive) | TEM | `GTA/Menu/MenuDeCriarVeiculo.cs` (por categoria), `CriadorDeVeiculos.cs`, `VagaPraVeiculo.cs` | alta |
| Pôr o jogador dentro do veículo criado (`warpInsideVehicle`) | FALTA | O nosso diz lado e distância do veículo criado; você tem que andar até ele | alta |
| Reparar e desvirar | TEM | `MenuDeFuncoes.cs` (o Revo só desvira dentro do resgate do assistente) | alta |
| Veículo indestrutível (`vehicleGodMode`) | FALTA | | média |
| Veículo anfíbio, anda debaixo d'água (`amphibiousMode`) | FALTA | | baixa |
| Rádio sempre desligado no veículo (`radioOff`) | FALTA | Só o volume do rádio no menu de pausa do jogo | média |
| Explodir carros por perto | TEM | `GTA/Funcoes/ExplosaoDeVeiculos.cs`, com mais proteções que o Revo | baixa |
| **Informações do veículo e da aeronave** | | | |
| Fala a velocidade sozinha a cada 2,5 s dirigindo (`speed`) | PARCIAL | Acompanhar "Velocidade" (NumPad 2 no menu Veículo) fala quando muda; não há fala periódica | média |
| Nome, velocidade, motor, lataria, tanque, passageiros, altura do chão, rodas no chão, faróis, trem de pouso | TEM | `GTA/Menu/MenuDoVeiculo.cs` (mais pneus, que o Revo não tem) | alta |
| Tipo e classe do veículo | FALTA | | baixa |
| Instrumentos: rotação, marcha atual, próxima e total, acelerador, freio, embreagem, turbo, aceleração, ângulo do volante | FALTA | | baixa |
| Temperatura do motor, óleo, combustível | FALTA | | baixa |
| Farol alto e luz interna | PARCIAL | "Faróis" diz só ligados ou desligados | baixa |
| Setas (pisca-pisca) | FALTA | | baixa |
| Sirene | FALTA | | média |
| Estação de rádio | FALTA | | média |
| Veículo roubado ou não | FALTA | | baixa |
| Rumo do veículo em graus e ponto cardeal | TEM | `MenuDaAeronave.cs` e `MenuDaNavegacao.cs` ("Rumo") | média |
| Aeronave: motor do helicóptero, rotor principal e de cauda, trem, velocidade das pás | PARCIAL | `MenuDaAeronave.cs` tem motor, rotores e trem (e mais: nariz, inclinação, subida); falta velocidade das pás | baixa |
| Acompanhar qualquer item, falado quando muda | TEM | `GTA/Menu/Acompanhamento.cs` | alta |
| Tom de altitude: bipe que sobe de nota com a altura do chão (`altitudeIndicator`) | PARCIAL | Acompanhar "Altura do chão" fala; não há tom | média |

### Contagem

90 linhas: 40 TEM, 16 PARCIAL, 30 FALTA, 4 FORA.

### FALTA e PARCIAL de prioridade alta, e como faríamos

1. **Água à frente com o carro (FALTA).** Uma peça nova em `GTA/Direcao/` que, com `Intervalo`, olha pontos à frente na distância de parada, usa `Agua` e `Terreno` pra só contar água na altura das rodas e fora da rua (ponte e píer quietos), e freia com o `FreioDividido` e fala crítica; de ré, larga a ré. A lógica de água que hoje está em `GTA/Arredores/` sobe pro `Core` pros dois usarem.
2. **Queda à frente com o carro (FALTA).** Na mesma peça, comparar com `Relevo`/`Terreno` o chão à frente com o das rodas; acima de um degrau com nome e unidade, tom de freio e "Pare. Queda à frente", e freio até parar.
3. **Levar o carro pra rua mais perto (FALTA).** Item "Levar o carro pra rua" no menu Funções, e sugerido pela fala do `DirecaoPreso` quando nada resolve: rua e rumo pelo `Terreno`, vaga livre pelo `TesteDeEspaco`, põe o carro no chão de pé e diz rua e lado.
4. **Chegada do piloto na beira da rua (PARCIAL).** No `PilotoDeCarro`, ao entrar no raio de chegada do waypoint, trocar pra `BuscaDeVaga`/`EstacionarNaVaga` (já existem) em vez de parar no meio da rua, e terminar com "Estacionado na beira. Waypoint a X, à direita."
5. **Avião decola e pousa pelo NumPad asterisco (PARCIAL).** `PilotoDeAviao` reaproveita `PistasDoMapa`, `Pista` e as fases do `VooDeAviao`: parado numa pista conferida, decola com a mesma tarefa; com waypoint, escolhe a pista mais perto dele, pousa com a tarefa do jogo, tenta 3 vezes e circula, falando cada fase.
6. **Entrar no veículo criado (FALTA).** Opção no menu Criar veículo (e na configuração), ligada ou desligada, que o `CriadorDeVeiculos.Colocar` lê pra pôr o jogador no banco do motorista e dizer "Você está no X", com a mesma recusa no ar e dentro de prédio que já existe.

## Auditoria 3: combate, seguranças e mordomo

Comparação entre o que o jogador nota no gta11y-revo (README, CHANGELOG e o menu Bodyguard do `GTA11Y.cs`) e o que o GTA Acessível tem hoje (`main` local, depois da onda 3). Só leitura: nada foi mudado no repositório. Tudo descrito com palavras nossas.

Legenda: **TEM** faz o essencial · **PARCIAL** existe mas falta algo · **FALTA** não existe · **FORA** não deve ser portado.

### Combate

| Funcionalidade (o que o jogador nota) | Status | Onde no nosso / o que falta | Prioridade pra cegos |
|---|---|---|---|
| Varredura de inimigos de tempos em tempos, falando quantos são | TEM | `GTA/Combate/CombateInimigos.cs`, `DetectorDeInimigos.cs`, `VigiaDeInimigos.cs`. Raio configurável (`RaioDosInimigos`, 80 m de fábrica; o Revo usa 100 m) | alta |
| Bipe "áspero" na direção de cada inimigo, mais grave quando está atrás | TEM | `CombateInimigos.cs` (`TocarBipeDoInimigo`), `SonsDoCombate.Inimigo`, `RondaDeBipes.cs`. Opção "Bipe dos inimigos" | alta |
| Dizer quem são e onde estão os inimigos mais próximos | PARCIAL | Falamos o tipo e a posição só do mais próximo ("3 inimigos. Policial, 20 metros, à direita"). O Revo nomeia os dois mais próximos e conta o resto | média |
| Níveis de detecção (só quem já luta contra você / mais grupos hostis e polícia / mais gente armada) | TEM | No nosso não são níveis, são opções: `DetectorDeInimigos` já pega combate, ódio e polícia com estrela; gente armada é o "Avisar pessoa armada" | média |
| Aviso de fim do perigo ("área limpa") | TEM | `VigiaDeInimigos` + `CombateInimigos.cs`: "O perigo acabou" e "Nenhum inimigo por perto, mas a polícia ainda procura você" | alta |
| Mira presa: segura o alvo enquanto o botão de mirar está apertado | TEM | `Combate/MiraPresa.cs`, `CombateMira.cs`. Opção "Prender a mira no inimigo" (desligada de fábrica) | alta |
| Tempo de graça: soltar a mira um instante e voltar pro mesmo alvo, com som próprio | TEM | `CombateMira.cs` (`LembrancaDoAlvoPresoMs`, fala "Presa de novo") | média |
| Escolher sozinho a ameaça quando o jogo não selecionou ninguém | TEM | `MiraPresa` escolhe o inimigo visível mais perto do centro da câmera (o Revo escolhe por "prioridade de ameaça") | média |
| Trocar a parte do corpo mirada, com som | TEM | `ParteDoCorpo.cs`, `PuxaoDaCamera.cs`, `SonsDoCombate.ParteDoCorpo`. Puxão do mouse ou do analógico: cabeça, peito, barriga, pernas, dando a volta. O Revo tem 6 partes (com os braços) e troca pra esquerda/direita | média |
| Parte escondida: avisar e mirar em outra visível | TEM | `MiraPresa` usa a parte de reserva e fala "Cabeça, atrás de um veículo. Mirando: peito" | média |
| Mira presa em veículo (motor, tanque, os 4 pneus), dizendo quantos ocupantes | FALTA | A mira presa só pega pessoas. Atirar no pneu numa perseguição não tem ajuda | média |
| Dizer por que não dá pra prender (fora do alcance da arma, sem munição, parede no meio) | PARCIAL | Temos "Perdi o alvo de vista" e "Não vejo o alvo agora"; não falamos alcance da arma nem "sem munição" na hora de prender | baixa |
| Lança-mísseis teleguiado fica fora da mira presa | TEM | `CombateMira.cs` (exclui `HomingLauncher`) | baixa |
| Aviso de alvo perdido e de alvo morto | TEM | `CombateMira.cs`: "Mira solta", "Perdi o alvo de vista", "Alvo morto" | alta |
| Dizer quem está na mira (mira livre ou a do jogo), inclusive quem está num veículo | TEM | `CombateMira.cs`, `VigiaDaMira.cs`. Opção "Falar quem está na mira" | alta |
| Indicador de inclinação da mira: bipe que sobe ou desce de tom conforme a câmera sobe ou desce mirando | FALTA | Nada toca com a altura da mira. Útil pra mirar em quem está em cima de prédio ou embaixo | média |
| Som de acerto | TEM | `RetornoDeTiro.cs`, `SonsDoCombate.Acerto`. Opção "Som de acerto" | alta |
| Som de tiro na cabeça | TEM | `SonsDoCombate.TiroNaCabeca` | alta |
| Som de morte causada por você | TEM | `SonsDoCombate.Morte` e `MorteComTiroNaCabeca` | alta |
| Arma e munição faladas ao trocar de arma | TEM | `VigiaDeMunicao.cs`, `CombateTiros.cs`. Opção "Aviso de munição" | alta |
| Aviso de pente baixo (menos de 25%) e vazio | TEM | `CombateTiros.cs`: "Pente baixo, N", "Pente vazio", "Acabou a munição" | alta |
| Cobertura mais próxima durante a luta, com som direcional | TEM | `CombateCobertura.cs`, `BuscaDeCobertura.cs`, `ConfirmacaoDeCobertura.cs`, `VigiaDeCobertura.cs`, item "Cobertura mais próxima" e opção "Aviso de cobertura" | alta |
| Munição infinita (opção) | FALTA | Não existe. Ajuda quem erra muito tiro por não ver | média |
| Munição explosiva, munição incendiária e soco explosivo (opções) | FALTA | Não existem. Trapaças de modo história | baixa |

### Polícia e ameaças

| Funcionalidade (o que o jogador nota) | Status | Onde no nosso / o que falta | Prioridade pra cegos |
|---|---|---|---|
| Polícia conta como inimiga enquanto você está procurado | TEM | `DetectorDeInimigos.cs` | alta |
| Aviso falado quando o nível de procurado muda ("procurado: 2 estrelas") | PARCIAL | Só no menu Jogador > Procurado (`Menu/MenuDoJogador.cs`), e só falado sozinho se o jogador "acompanhar" esse item com o NumPad 2. Não há aviso automático ao ganhar ou perder estrela | alta |
| Quantos policiais e helicópteros da polícia estão por perto, com estrela | TEM | `Arredores/AvisoDaPolicia.cs`, `ContagemDaPolicia.cs`. Opção "Polícia por perto" | alta |
| Subir e baixar o nível de procurado | TEM | `Menu/MenuDeFuncoes.cs` | baixa |
| Polícia ignora você (opção) | FALTA | Não existe | baixa |
| Nunca ficar procurado (opção) | FALTA | Não existe | baixa |
| Detecção proativa: avisar quem é hostil antes de atacar | TEM | `DetectorDeInimigos.cs` (relação de ódio com o jogador) | alta |
| Aviso de pessoa armada ("alguém perto de você tem uma arma") | TEM | `Segurancas/AvisoDeArmados.cs`, `VigiaDeArmados.cs`: "Arma à vista: Homem, 12 metros, à direita". Vale sem seguranças | alta |

### Menu dos seguranças do Revo, item por item (0 a 36)

| Funcionalidade (o que o jogador nota) | Status | Onde no nosso / o que falta | Prioridade pra cegos |
|---|---|---|---|
| 0. Ligar e desligar o sistema de seguranças | TEM | Não precisa ligar: chamar cria, "Mandar todos embora" desfaz (`Segurancas/MenuDosSegurancas.cs`) | baixa |
| 1. Chamar o segurança principal (o mordomo) | TEM | "Chamar segurança": o primeiro é o mordomo (`Seguranca.NumeroDoMordomo`) | alta |
| 2. Chamar mais um, dizendo "N de 7" | TEM | "Chamar segurança" lê "N de limite"; "Limite de seguranças" de 1 a 7 | alta |
| 3. Dispensar o último | TEM | "Mandar um embora" (o mordomo sai por último) | média |
| 4. Dispensar todos | TEM | "Mandar todos embora" | média |
| 5. Chamar todos de volta | TEM | "Trazer todos pra perto" (`ReuniaoDaEquipe.cs`) | alta |
| 6. Resgate por terra | TEM | "Mordomo, venha me buscar de carro" (`ResgateDeCarro.cs`) | alta |
| 7. Resgate de helicóptero | TEM | "Mordomo, venha me buscar de helicóptero" (`ResgateDeHelicoptero.cs`) | alta |
| 8. Modelo do segurança | PARCIAL | "Roupa dos seguranças" com 4 (terno, leão de chácara, vigilante, executivo). O Revo tem 24, com bichos (cachorros, puma, vaca, cervo). Policial e soldado ficam fora de propósito | baixa |
| 9. Arma de todos os seguranças | PARCIAL | "Arma dos seguranças" com 4 (pistola, submetralhadora, fuzil, escopeta). O Revo tem 20 (sniper, RPG, minigun, faca, taco...) | baixa |
| 10. Recarregar a configuração de armas | TEM | Equivalente: "Recarregar configuração" (Ctrl+Shift+NumPad0) relê o `gtaAcessivel.json` | baixa |
| 11. Estilo de combate (agressivo, equilibrado, defensivo, atirador de longe, proteção colada, flanqueador) | FALTA | Só temos "Defender" ligado ou desligado | média |
| 12. Formação | PARCIAL | "Formação": solta, círculo, linha (`FormacaoDaEquipe.cs`). Faltam pares alternados, cunha em V, diamante, escolta frente e trás | baixa |
| 13. Espaçamento da formação | FALTA | Não existe | baixa |
| 14. Seguranças invencíveis | FALTA | Não existe. "Curar todos" ajuda, mas só por ordem | média |
| 15. Reaparecer sozinho depois de morrer | TEM | "Voltar sozinhos" (`CentralDeSegurancas.ReporQuemMorreu`) | média |
| 16. Colete | TEM | "Colete dos seguranças": sem, 50%, 100% (o Revo tem 4 níveis, até 200) | média |
| 17. Patrulha automática (você parado 30 s, eles rondam; você anda, eles voltam) | FALTA | Não existe | baixa |
| 18. Falas dos seguranças em luta ("contato, à esquerda, 30 metros, flanqueando", "área limpa"), com liga e desliga | PARCIAL | Contato, direção e fim do perigo vêm do "Aviso de inimigos" do combate; não há falas táticas da equipe. "Avisar quem fica pra trás" é o liga e desliga das falas de distância | baixa |
| 19. Bipe pra achar o mordomo | TEM | "Bipe do mordomo" (`BipeDoMordomo.cs`) | alta |
| 20. Mordomo narra os lugares por onde passa dirigindo | FALTA | `Arredores/AvisoDeLugaresUteis.cs` só roda a pé; com o mordomo dirigindo, nada é dito | média |
| 21. Mandar ao waypoint | TEM | "Vão até o waypoint" (a pé, com limite de distância) | média |
| 22. Segurar posição | TEM | "Fiquem aqui" (`Seguranca.Ficar` e `ManterPosto`) | média |
| 23. Me seguir | TEM | "Me sigam" | média |
| 24. Atacar o meu alvo | TEM | "Ataquem o alvo" (`AlvoDoJogador.cs`) | alta |
| 25. Cessar fogo | PARCIAL | Não há ordem própria. "Me sigam" tira a tarefa de luta e desligar "Defender" para quem luta, mas a segunda muda a opção de vez | média |
| 26. Situação dos seguranças | TEM | "Equipe": vida, lugar e se está em combate de cada um (`Seguranca.Descrever`) | alta |
| 27. Distância de onde sai o resgate por terra | FALTA | Fixa (`PontoDePartida.cs`, 50 a 200 m). O Revo deixa escolher de "na hora" até 1500 m | baixa |
| 28. Distância de onde sai o helicóptero | FALTA | Fixa em 500 m (`ResgateDeHelicoptero.cs`). O Revo vai de "na hora" a 3000 m | baixa |
| 29. Pousar (helicóptero com o mordomo pilotando) | TEM | "Parar o serviço do mordomo" no ar faz ele pousar perto; com waypoint ele pousa lá (`ResgateDeHelicoptero.cs`, `Piloto/PousoDeHelicoptero.cs`) | média |
| 30. Estacionar na vaga segura mais perto | TEM | `Piloto/EstacionarNaVaga.cs`, `BuscaDeVaga.cs` (no piloto automático; com o mordomo dirigindo, a viagem para no destino) | média |
| 31. Detecção proativa (liga e desliga) | TEM | "Aviso de inimigos" no menu Combate | alta |
| 32. Aviso de pessoa armada (liga e desliga) | TEM | "Avisar pessoa armada" no menu Seguranças | alta |
| 33. Escolher qual segurança configurar | FALTA | Tudo vale pra equipe inteira | baixa |
| 34. Arma de cada segurança | FALTA | Tudo vale pra equipe inteira | baixa |
| 35. Entrega de veículo pelo mordomo | PARCIAL | "Mordomo, traga meu último veículo" e "Mordomo, traga um carro novo" (modelo fixo, `EntregaDeVeiculo.cs`). O menu "Criar veículo" não tem a opção de o mordomo trazer o veículo escolhido | média |
| 36. Bichos atacam direto, corpo a corpo | FALTA | Não há bicho como segurança | baixa |

### Seguranças e mordomo fora do menu

| Funcionalidade (o que o jogador nota) | Status | Onde no nosso / o que falta | Prioridade pra cegos |
|---|---|---|---|
| Até 21 seguranças (três grupos encadeados) | PARCIAL | Limite 7 (6 com "Ficar em missões"), que é o grupo do jogador | baixa |
| Defesa automática: seguranças atacam quem ataca você, dividindo os alvos | TEM | `DefesaDaEquipe.cs`, opção "Defender" | alta |
| Seguranças enfrentam a polícia quando você está procurado | PARCIAL | Por decisão nossa, a defesa deixa a polícia de fora (pra não subir estrela). Fica registrado como diferença, não como erro | baixa |
| Seguranças nunca brigam entre si nem viram alvo do jogador | TEM | `CombateInimigos.ProcurarInimigos` e `CentralDeSegurancas.PodeSerAtacado` excluem seguranças | baixa |
| Aviso de vida de cada segurança caindo (75%, 50%, 25%) | FALTA | Só a morte é falada | média |
| Aviso de morte de segurança | TEM | "{nome} morreu" com prioridade crítica (`CentralDeSegurancas.AvisarPerdidos`) | alta |
| Aviso quando um segurança reaparece | TEM | "{nome} com você, {posição}" (`CriadorDeSegurancas.cs`) | média |
| Segurança que ficou longe demais volta pra perto | TEM | "Voltar sozinhos" + `ReuniaoDaEquipe`; falas "ficou pra trás" e "alcançou você" | média |
| Mordomo morto ou sumido no volante: aviso e o controle volta pro jogador | TEM | "O mordomo perdeu o volante", "O veículo está parando, sem motorista", "O volante é seu" | alta |
| Mordomo assume o volante sozinho quando você entra num carro, e passeia se não há waypoint | PARCIAL | Só por ordem ("Mordomo, dirija até o waypoint", `ViagemComMordomo.cs`) e só com waypoint marcado | média |
| Seguranças entram no carro com você | TEM | Comportamento do grupo do jogo (`Seguranca.Seguir`) | alta |
| Comboio: quem não cabe no seu carro vem atrás em outro veículo | FALTA | Quem não cabe fica a pé e é avisado que ficou pra trás | média |
| Comboio por terra até o waypoint enquanto você voa | FALTA | Não existe | baixa |
| Seguranças nadam atrás de você | PARCIAL | Fica por conta do grupo do jogo, sem reforço quando ele trava na beira da água | baixa |
| Mordomo traz um barco sozinho depois de uns 15 s nadando | PARCIAL | Só por pedido: "Mordomo, venha me buscar de barco" (`ResgateDeBarco.cs`) | média |
| Direção de fuga do mordomo sob ataque ("fugindo", "livre") | FALTA | A viagem com o mordomo segue o trajeto normal mesmo sob tiro | média |
| Log próprio dos seguranças (arquivo de diagnóstico) | FORA | Ferramenta de desenvolvedor | baixa |

### FALTA e PARCIAL de prioridade alta

1. **Aviso automático do nível de procurado (PARCIAL).** Uma parte nova em `AvisosEmQualquerLugar` (`GTA/Arredores/`), com `Persistencia` pra não falar a estrela que pisca, que diz "Procurado: 2 estrelas" e "Sem estrelas" quando o número muda, reaproveitando `MenuDoJogador.Estrelas`, com opção no menu "Avisos a pé" e linha em `docs/ajuda/`.

Só esse item é de prioridade alta. Os de prioridade média que mais valem a pena depois dele: mira presa em veículo e pneus (`ParteDoCorpo` ganha partes de veículo e `MiraPresa` aceita `Vehicle`); indicador de inclinação da mira (bipe em `Tons` com a nota pela `GameplayCamera.RelativePitch`, numa `ParteDoTick` do combate); aviso de vida dos seguranças (faixas como em `Arredores/FaixasDeDano.cs`, na `CentralDeSegurancas.Vigiar`); seguranças invencíveis (opção em `ConfiguracaoDosSegurancas` aplicada no `CriadorDeSegurancas` e ao mudar); narração de lugares com o mordomo dirigindo (deixar `TickLugaresUteis` rodar quando o mordomo está dirigindo o jogador); entrega do veículo escolhido no menu "Criar veículo" (`EntregaDeVeiculo` recebe o modelo); estilo de combate (enum com atributos de combate, aplicado como `AplicarDefesa`); ordem "Cessar fogo"; barco automático; direção evasiva; comboio; e munição infinita.

## Auditoria 4: avisos a pé, tumulto, fogo e incêndios, comer, beber e fumar

Comparação do gta11y-revo (README, CHANGELOG inteiro, `GTA/GTA11Y.cs`, `GTA/Wildfires.cs`) com o nosso `main` (`GTA/Arredores/`, `GTA/Extras/`, `GTA/Core/LugaresUteis.cs`, `GTA/Menu/MenuDosExtras.cs`, `GTA/Menu/MenuDeConsumo.cs`, README e CHANGELOG). Só leitura: nada do Revo foi copiado aqui, só descrito.

Observações gerais:
- No Revo, portas, escadas, lugar fechado, profundidade e casa não têm opção: estão sempre ligados. No nosso, cada aviso a pé tem opção no menu "Avisos a pé" (`MenuDosArredores.cs`). Portas e itens vêm desligados.
- Os avisos de lugares do Revo também falam dentro do veículo. Os nossos (`TickArredores`) só falam a pé, menos dano do veículo e polícia.
- Água à frente e queda no veículo, no Revo, ficam junto do assistente de direção. Isso é de outra auditoria. Aqui entra só o lado a pé.

### Tabela

| Funcionalidade (o que o jogador nota) | Status | Onde no nosso / o que falta | Prioridade pra cegos |
|---|---|---|---|
| **Avisos a pé** | | | |
| Água à frente, com tom grave | TEM | `Arredores/AvisoDeChao.cs`, `PerigoNoChao.cs`, `TonsDosArredores.cs`. Fala "Água à frente, N abaixo" e toca o tom; o Revo só toca o tom. | alta |
| Queda e beirada à frente, com tom que desce e fala | TEM | `AvisoDeChao.cs`, `CaminhadaNoChao.cs`. Separa queda, barranco e "mais de N metros". A altura mínima é configurável (`QuedaMinima`). O Revo só fala acima de 15 m. | alta |
| Porta perto, com lado | TEM | `AvisoDePortasEItens.cs`. Fala a porta com o estado (aberta ou trancada) e o lado. Vem desligado; no Revo, um som com lado sempre ligado a até 5 m. | média |
| Escada de mão perto (som ao chegar perto) | PARCIAL | `AvisoDeLugar.cs` só fala ao subir ou sair da escada. Falta avisar a escada a uns 5 m, antes de chegar. | média |
| Entrar e sair de lugar fechado | TEM | `AvisoDeLugar.cs` ("Entrou em lugar fechado" / "Saiu do lugar fechado"), com filtro de 800 ms. | média |
| Profundidade nadando | TEM | `AvisoDeProfundidade.cs`: fala a cada 2 m e avisa "Na superfície". O Revo repete a cada 2 s. | média |
| Ladeira (subida, descida, plano) | TEM | `AvisoDeLadeira.cs`, `MedidorDeLadeira.cs`. | média |
| Item no chão: arma, pelo nome | TEM | `ArmasNoChao.cs`: o nome vem do jogo (todas as armas, e não só as 11 do Revo). | média |
| Item no chão: vida, colete, dinheiro, bolsa, maleta, munição (cada tipo) | PARCIAL | `AvisoDePortasEItens.cs` diz só "Item pra pegar" quando não é arma. Falta saber o tipo. | média |
| Bipe que guia até o item, repetindo com o lado até chegar, e "item aqui" a 2 m | FALTA | O nosso fala uma vez, com distância e lado, e não guia. | média |
| Casa do personagem atual | TEM | `Core/LugaresUteis.cs` (ícone de casa do mapa, então já é a casa do personagem atual) e `AvisoDeLugaresUteis.cs`. | alta |
| Loja de armas (Ammu-Nation) | TEM | `LugaresUteis.cs` (loja e estande de tiro). | alta |
| Hospital | TEM | `LugaresUteis.cs`. | alta |
| Loja de roupas | TEM | `LugaresUteis.cs`. | média |
| Oficina (Los Santos Customs) | TEM | `LugaresUteis.cs`. | média |
| Barbearia | TEM | `LugaresUteis.cs`. | baixa |
| Tatuador | TEM | `LugaresUteis.cs`. | baixa |
| Garagens | TEM | `LugaresUteis.cs` (dois ícones de garagem). O nosso também tem delegacia, lava-rápido, hangar, heliponto e marina, que o Revo não tem. | média |
| Loja de conveniência (o "Shop" do Revo) | TEM | `LugaresUteis.cs`. | média |
| Cinema | FALTA | O Revo avisa o cinema pelo ícone. O SHVDN tem `BlipSprite.Cinema`: é uma linha na tabela do `LugaresUteis`. | baixa |
| Caixa eletrônico | FALTA | O Revo procura por um ícone do mapa. No modo história, os caixas não têm ícone, e o SHVDN não tem esse ícone; provavelmente o do Revo não acha nada. Outro jeito: o modelo do objeto (as máquinas `prop_atm_*` e `prop_fleeca_atm` do jogo) com `World.GetNearbyProps`. No modo história o caixa quase não tem uso. | baixa |
| Posto de gasolina | FALTA / jeito do Revo FORA | O Revo tira os postos do `gta11y-map.json`, que é arquivo de dados dele, sem licença: FORA. Não há ícone de posto no modo história. Outro jeito: o modelo da bomba de combustível do jogo, perto do jogador. No modo história não se gasta combustível, então o posto só serve de referência. | baixa |
| Raio de busca configurável (alcance a pé) | PARCIAL | Os raios são fixos: 40 m pros lugares, 4 m pras portas e 8 m pros itens. Falta uma opção no JSON e no menu. | baixa |
| Lugares úteis falados também dentro do veículo | PARCIAL | `Arredores.cs` corta todos os avisos a pé no veículo. Falta decidir se o aviso de lugares vai pra `AvisosEmQualquerLugar` (talvez só abaixo de uma velocidade). | baixa |
| Ponto de missão ou personagem de missão ao passar perto (detecção de interativos) | FALTA | O nosso não avisa ícone de missão ao passar perto. Andar pelos marcadores é de outra auditoria. Seria um tipo novo em `LugaresUteis` com os ícones de missão e de estranhos (o SHVDN tem os de `Stranger`). | média |
| Objeto que dá pra usar perto ("máquina de refrigerante, dá pra comprar") | FALTA / dados do Revo FORA | O Revo usa um catálogo que ele tirou dos scripts decompilados: FORA. Outro jeito: uma tabela nossa com os modelos do jogo (máquina de bebida, caixa, cadeira, telefone) e o verbo, em `Arredores/`. | média |
| Veículo vindo rápido pra cima de quem está a pé | TEM | `AvisoDeVeiculoVindo.cs`, `DetectorDeVeiculoVindo.cs`: calcula o tempo até o atropelamento, diz o lado e toca dois tons. | alta |
| Veículo vindo rápido de lado ou de trás com você dirigindo | FALTA | O nosso só avisa a pé. No Revo, é a opção "Traffic Awareness", no carro. | média |
| Dano do veículo: lataria, motor e tanque em 75, 50, 25 e 10% | TEM | `AvisoDeDanoDoVeiculo.cs`, `VigiaDeDanoDoVeiculo.cs`, `FaixasDeDano.cs`. Fala em porcentagem, sem as frases "vazando" e "crítico". | alta |
| Estamina correndo ("fôlego baixo") | PARCIAL | `DiarioDeFolego.cs` só grava no log, porque a unidade não é conhecida. Ainda não fala. | média |
| Polícia interessada: quantos policiais e se tem helicóptero | TEM | `AvisoDaPolicia.cs`, `ContagemDaPolicia.cs`. Fala só quando muda; o Revo repete a cada 5 s. | alta |
| **Tumulto** | | | |
| Começar e parar pelo menu | TEM | `Extras/Tumulto.cs`, `Menu/MenuDosExtras.cs`. | média |
| Fases que sobem com o tempo, cada uma falada | TEM | `FaseDoTumulto.cs`: 4 fases em 5 minutos. O Revo tem 5 fases em uns 6 minutos no ritmo normal. | média |
| Ritmo do tumulto (devagar, normal, rápido) | FALTA | As fases têm tempo fixo. Seria um multiplicador em `FaseDoTumulto` e uma `Escolha` no menu. | baixa |
| Escalada dinâmica (mortes, brigas novas e os seus tiros adiantam a fase; nunca volta) | FALTA | Só por tempo. | baixa |
| Quem briga: civis, civis e gangues, civis e polícia, todos | TEM | `OpcoesDoTumulto.cs`, `EscolhaDeBrigoes.cs`. | média |
| Distribuir armas brancas aos brigões | FALTA | Não existe. Vem desligado no Revo. | baixa |
| Distribuir armas de fogo aos brigões | FALTA | Não existe, e de propósito (`EscolhaDeBrigoes` deixa de fora quem anda armado). Pra cego, é tiro de quem ele não acha. Se for portar, só com o aviso de tiros e desligado. | baixa |
| Nível de comentário: desligado, breve ou detalhado | PARCIAL | A narração é fixa: fase, primeira briga de cada fase, briga a até 10 m, falta de brigas. Não dá pra calar nem pedir mais detalhe. | média |
| Boletim automático quando muda: "N brigando, M caídos, K armados, briga mais perto a X m" | PARCIAL | "Situação do tumulto" e "Briga mais perto" existem, mas só pelo menu. Faltam o boletim automático e a contagem de caídos e de armados. | média |
| "Alguém caiu" na primeira vítima, e resumo no fim ("N envolvidos, M caídos") | FALTA | Ao parar, diz só "Tumulto parado". | baixa |
| "Alguém perto de você tem arma", antes do primeiro tiro | PARCIAL | `TirosNoTumulto.cs` avisa o tiro, com quem atirou e onde, e toca estalos com o lado. Não avisa quem só sacou a arma. | média |
| Proteção: quem ataca você é avisado e tirado da briga; se repetir, desliga | TEM | `Tumulto.TirarAgressor`, `GuardaDoTumulto.cs`. Também desliga com vida baixa e se travar o jogo. | alta |
| Com estrela, a multidão recua da polícia, e o mod avisa | TEM | `Tumulto.AfastarDaPoliciaSeProcurado`, `BrigasDeRua.SoltarPolicia`. | alta |
| Intensidade: normal, brutal, selvagem | PARCIAL | Só 2 níveis (`Calma`, `Empenhada`). Falta o terceiro (flanquear, multidão mais rápida). O tiro às cegas de trás de cobertura já vem desligado. | baixa |
| Ambiente: gritos e xingamentos com a voz do jogo, sem cobrir o leitor | TEM | `Tumulto.AlguemXinga`, que espera a `Fala` ficar livre. | média |
| Ambiente: gente assustada em volta e rua mais cheia | FALTA | Só os brigões xingam. | baixa |
| Ambiente "cidade": alarmes de carro disparando a 12–50 m | FALTA | Não existe. É um som que orienta. | média |
| Polícia: a multidão ataca policiais comuns | TEM | Por "Quem briga: civis e polícia / todos". | baixa |
| Polícia: viaturas chamadas pra perto, nunca em cima de você | TEM | `ChamadaDaPolicia.cs`, `PoliciaDoTumulto.cs` (no mínimo a 30 m, avisa a chegada). | média |
| Polícia: prende brigão na rua | TEM | `PrisaoDeBrigao.cs`, com o desfecho falado. | baixa |
| Polícia: taser ou tiro em vez de prisão, mais comum nas fases altas, cada tiro falado com direção | FALTA | Só prende. | baixa |
| Polícia: resposta pesada (SWAT e exército) | FALTA | Não existe. | baixa |
| Trânsito agressivo ou imprudente (imprudente exige o aviso de veículo vindo; carro a 10 m de você volta ao normal) | FALTA | Não existe. Se for feito, precisa da mesma trava: só com `AvisarVeiculoVindo` ligado. | média |
| Fogo na rua na fase final (a 25 m ou mais de você, no máximo 2, cada um falado com direção) | FALTA | Não existe. O `AvisoDeFogo` já guiaria até ele. | baixa |
| Ler a situação: fase, tempo até a próxima, polícia, trânsito | TEM | `Tumulto.Situacao()` (o trânsito não entra porque não existe). | média |
| **Fogo e incêndios florestais** | | | |
| Aviso de fogo por perto, em você e no seu veículo, com lado e tom | TEM | `AvisoDeFogo.cs`, `VigiaDeFogo.cs`, `LeitorDeFogo.cs`. É nosso: no Revo o fogo só aparece no menu de status. Tem também "Apagar fogo em volta" (`ApagadorDeFogo.cs`). | alta |
| Incêndios florestais, opção desligada de fábrica | TEM | `IncendiosFlorestais.cs`, `IncendioNoMato.cs`, `LugarDeIncendio.cs`. | média |
| Gatilho: qualquer fogo até 150 m que não foi o mod (molotov, carro ou pessoa queimando, explosão) vira incêndio | FALTA | O nosso nasce sozinho no mato, de tempos em tempos, a 150–350 m. Falta pegar o fogo que o jogador ou o jogo causou. | média |
| Fogo que se espalha com o vento, morro acima e mais devagar na chuva | FALTA | O nosso cresce pra fora, por sorteio, sem vento, ladeira nem chuva. | baixa |
| Fagulhas que acendem focos a favor do vento | FALTA | Não existe. | baixa |
| Chão queimado não volta a pegar fogo | TEM | `IncendioNoMato.cs`. | baixa |
| O fogo fica perto do jogador (apaga o lado mais longe primeiro) | PARCIAL | O nosso tem centro fixo, no máximo 20 focos, e apaga do mais antigo pro mais novo. É outro desenho; só importa se o gatilho for o fogo perto do jogador. | baixa |
| Bombeiros chamados (até 2 equipes), que descem e apagam com extintor e canhão d'água, desligam a sirene e vão embora | FALTA | Não existe. Sirene e caminhão chegando são orientação sonora. | média |
| Pessoas e motoristas fogem das chamas | FALTA | Não existe. | baixa |
| Fogo longe some; desligar a opção apaga tudo | TEM | `IncendiosFlorestais` (some a 700 m; desligar chama `Desfazer`). | média |
| Avisa quando o jogo não acende o fogo | TEM | `IncendiosFlorestais.cs` ("o jogo não acendeu o fogo", e "nenhum mato por perto"). | média |
| Onde está o incêndio (falado ao começar, e "Incêndio mais perto") | TEM | É nosso; o Revo não fala onde o incêndio está. | média |
| Assistente de direção desacelera pra fogo na pista à frente e fala "fogo na pista, N metros" | FALTA | O `AvisoDeFogo` vale no carro, mas é a até 20 m e por perto, não na pista à frente. | média |
| **Comer, beber e fumar** | | | |
| Menu próprio, por tipo | TEM | `Menu/MenuDeConsumo.cs`, `Extras/Cardapio.cs` (comida, sem álcool, alcoólicas, fumo). | média |
| Os 31 itens do Revo | PARCIAL | Temos 22, numa lista nossa e sem marca. Faltam os de casa de cada personagem (gás do Trevor, suco de grama de trigo do Michael, o boneco do Trevor), dose e cerveja de balada, latas de máquina, frutas, sanduíche, salgadinho e as barras. Vodca, champanhe, tequila, pizza, energético, suco e água são só nossos. | baixa |
| Itens de casa com animação, objeto e som de verdade (isqueiro do bong, tampinha da cerveja, servir o uísque) | PARCIAL | `GestoDeConsumo.cs` usa cenários genéricos do jogo, sem o objeto na mão e sem o som de abrir, servir e acender. Pra cego, o que conta é o som. | média |
| Comida sem efeito, e o menu diz isso | TEM (diferente) | No nosso, comida e bebida sem álcool devolvem vida, e o menu diz "recupera vida". Tabaco diz "sem efeito no jogo". | baixa |
| Medidores separados de álcool e cannabis | TEM | `Intoxicacao.cs`, `Medidor.cs`, `Consumo.cs`. | média |
| Três estágios de bebedeira do jogo, com andar cambaleante | TEM | `EfeitoDoAlcool.cs`, `AndarDeBebado.cs`. Medido por tempo, 2 min por estágio, perto da conta do Revo (1 cerveja, 3 e 6 doses). | média |
| Fala ao subir e ao descer de estágio, e ao ficar sóbrio | TEM | `Intoxicacao.cs`, `Consumo.Intoxicar`. | média |
| Ler o estado de cada medidor | TEM | "Embriaguez" e "Efeito da cannabis" no `MenuDeConsumo`, com o tempo que falta. | média |
| Lembrete de tempos em tempos enquanto muito bêbado | FALTA | Não existe. | baixa |
| A dose só conta quando a animação termina; cancelar antes não conta | PARCIAL | No nosso, a dose conta na hora e a animação é só enfeite. | baixa |
| Opção de desligar o efeito de tela | FORA | Só serve pra quem enxerga. Os efeitos de tela ficam ligados (câmera e tela da cannabis). | baixa |
| Efeito de áudio de bêbado do jogo (abafa motor, trânsito e sirenes) | FALTA | Não existe. Atrapalha quem joga pelo som; se for feito, vem desligado. | baixa |
| Usar a embriaguez do próprio jogo | FORA | O próprio Revo desativou, porque escrevia em memória do jogo que ele não sabia identificar. | baixa |
| Assistente de direção recusa quando você está bêbado demais, e avisa | FALTA | Nenhum ponto da direção ou do piloto lê o `Consumo`. Hoje a bebida não mexe na direção, então não há risco, mas é a regra do Revo. | média |
| Direção prejudicada bêbado (o carro puxa pros lados) | FALTA | Não existe. | baixa |
| Apagão no nível máximo: avisa antes, cai ou perde o carro, avisa ao voltar; na água só avisa e não derruba | FALTA | Não existe. | baixa |
| Tudo desfeito na morte, prisão, troca de personagem, cena ou missão | TEM | `Consumo` com `Interrupcao`, e "Cortar os efeitos". | alta |

### Contagem

86 linhas:

- TEM: 42 (inclui "comida sem efeito", que é TEM com outro comportamento)
- PARCIAL: 13
- FALTA: 29 (inclui posto de gasolina e objeto utilizável, em que o jeito do Revo é FORA mas há outro jeito)
- FORA: 2

### FALTA e PARCIAL de prioridade alta

Nenhuma linha FALTA ou PARCIAL ficou com prioridade alta: o que é alto pra quem não enxerga (água, queda, carro vindo, casa, hospital, loja de armas, dano do veículo, polícia, proteção do tumulto, fogo) já existe. As de prioridade média que mais ajudam, em ordem:

1. **Estamina correndo (PARCIAL).** Depois do teste no jogo, quando o log do `DiarioDeFolego` mostrar a unidade, criar `AvisoDeFolego.cs` em `Arredores/`, com `Persistencia` pra só falar "fôlego acabando" correndo, e uma linha em `AvisosDosArredores` e no `MenuDosArredores`. O mesmo vale pro ar debaixo d'água, que é o que mais mata um cego nadando.
2. **Tipo do item no chão (PARCIAL) e bipe que guia até ele (FALTA).** Uma classe `ItensNoChao`, ao lado de `ArmasNoChao`, que pergunta ao jogo o hash dos modelos de vida, colete, dinheiro e munição (nomes do jogo, não do Revo) e devolve o nome. O guia seria um `Tons.Tocar` com `Lado`, num `Intervalo`, até 2 m.
3. **Escada de mão perto (PARCIAL).** Em `AvisoDePortasEItens`, uma terceira busca com `CoisasAvisadas` de 5 m pelos modelos de escada do jogo, falando "Escada de mão, 3 metros, à esquerda".
4. **Veículo vindo de lado com você dirigindo (FALTA).** Reaproveitar o `DetectorDeVeiculoVindo` com o veículo do jogador como referência, e pôr `TickVeiculoVindo` em `AvisosEmQualquerLugar`, sem avisar o que vem pela frente (isso é do assistente).
5. **Ponto de missão e objeto utilizável perto (FALTA).** Um `TipoDeLugar` com os ícones de missão e de estranhos em `LugaresUteis`. Pros objetos, uma tabela nossa de modelos do jogo com o verbo ("dá pra comprar bebida"), avisada pelo mesmo `CoisasAvisadas`.
6. **Tumulto: nível de comentário e boletim automático (PARCIAL).** Uma `Escolha` "Comentário do tumulto" (desligado, breve, detalhado) em `OpcoesDoTumulto`. O `Narrar` passa a soltar, só quando o número muda e com o leitor quieto, um boletim com quem briga, quantos caíram, quantos estão armados e onde está a briga mais perto.
7. **Alarmes de carro e trânsito agressivo no tumulto (FALTA).** Classes novas, `AlarmesDoTumulto` e `TransitoDoTumulto`, ligadas no `TickAtivo`. O trânsito só com `AvisarVeiculoVindo` ligado, e devolvendo ao normal todo carro a 10 m do jogador.
8. **Incêndios: gatilho por fogo real, bombeiros e fogo na pista (FALTA).** No `IncendiosFlorestais`, uma `Escolha` de gatilho ("de tempos em tempos" ou "quando algo pega fogo perto"), reaproveitando o `LeitorDeFogo`. Os bombeiros sairiam pelo despacho do jogo, como a `ChamadaDaPolicia`. Pro fogo na pista, o assistente de direção perguntaria ao `LeitorDeFogo` sobre o ponto do `CaminhoAFrente`.
9. **Consumo: som de verdade nos itens de casa (PARCIAL) e recusa do assistente quando bêbado (FALTA).** Uma classe filha de gesto por item, com o objeto na mão e o banco de áudio do jogo (escrita do zero, a partir dos nomes de animação do jogo). Na direção, ler `Consumo.Alcool.Estagio` no `MomentoDoJogo` ou no ligar do assistente e falar o motivo.

## Auditoria 5: sistema e leitura do jogo

Comparação entre o gta11y-revo (README, CHANGELOG inteiro, `GTA11Y.cs` nas regiões MENU/PHONE PROBE e MENU READER v1, `setting.cs`, `Phone*.cs`, `Menu*.cs`, `SettingsXmlDb.cs`, `Core/SpeechQueue.cs`, `Core/Spatializer3D.cs`) e o nosso repo na branch atual (`5a43e90`). Só leitura, nada mudado no repo.

Áreas de fora deste relatório (outros agentes): navegação e mundo (listas, NumPad 0, anúncio de hora, rua e rumo, diretório do mundo, eventos), veículos e voos, combate e seguranças, avisos a pé, tumulto, fogo e comer e beber.

### 1. Funcionalidades do Revo nesta área

| # | Funcionalidade (o que o jogador nota) | Status | Onde no nosso / o que falta | Prioridade pra cegos |
|---|---|---|---|---|
| **Menu de pausa** | | | | |
| 1 | Esc abre o menu de pausa do jogo e o mod continua lendo (o pause de verdade congela os scripts) | TEM | `GTA/MenuDePausa/LeitorDeMenu.cs`, `MundoParado.cs`. No nosso, Esc, P e Start abrem, e o mod para o tempo do jogo (no Revo o jogo segue rodando por trás). | alta |
| 2 | Andar com setas ou WASD, Enter entra, Backspace ou Esc volta | TEM | `GTA/MenuDePausa/ControlesDoMenu.cs` | alta |
| 3 | Ao abrir, fala uma vez só ("Menu de pausa, aba Mapa"); ao fechar, "Menu fechado" | TEM | `LeitorDeMenu.cs` | alta |
| 4 | Nome da aba ao andar na barra de abas | TEM | `AbasDoMenuDePausa.cs` | alta |
| 5 | Nome de cada opção vindo do jogo e, sem certeza, "opção desconhecida" em vez de chutar | TEM | `ConfiguracoesDoJogo.cs`, `TelasDoMenu.cs`, `LeituraDoMenuDePausa.cs` ("Item desconhecido"). O Revo usa uma tabela gerada dele (`gta11y-menulabels.json`, FORA). O nosso usa tabela própria, anotada na versão 3889, e o `Extrator/` pra tirar o `pausemenu.xml` da cópia do jogador. | alta |
| 6 | Valor da opção ao passar por ela ("Legendas: desligado") | TEM | `ValoresDoMenu.cs`, `OpcaoDoJogo.cs` | alta |
| 7 | Valor novo ao mudar com esquerda e direita | TEM | `ValoresDoMenu.cs`, `ControlesDoMenu.cs`; um passo por toque | alta |
| 8 | Valores de Gráficos e Gráficos avançados (lidos do `settings.xml`) | TEM | `ArquivoDeGraficos.cs`, `OpcoesDeGraficos.cs`, `TelaDoComputador.cs`, `OpcaoSoLida.cs` (diz o gravado e avisa que o novo só vale ao fechar, como o Revo) | média |
| 9 | Sistema de medidas com valor | TEM | `ConfiguracoesDoJogo.cs` (perfil 227) | baixa |
| 10 | Estação de rádio com valor | FALTA | `ConfiguracoesDoJogo.cs` tem como `OpcaoSoLida`, sem valor. O Revo pergunta ao jogo o nome da estação do jogador (native de nome da estação, traduzido pelo texto do jogo). | baixa |
| 11 | Aprender sozinho qual número do perfil cada opção muda, e lembrar nas próximas sessões | PARCIAL | `MudancasNoPerfil.cs` só grava no log o que mudou ao fechar. Faltam 10 opções sem valor: rádio, salvar sozinho, tela inicial, frequência das mensagens, suavização do mouse e 5 do Rockstar Editor. Depende do teste no jogo. | média |
| 12 | Posição na lista ("Brilho, 4 de 11") | FALTA | Nada no `MenuDePausa/`. O Revo só fala a posição nas telas que já viu inteiras. | média |
| 13 | Ao fechar, resumo do que mudou | TEM (outro jeito) | `LeitorDeMenu.cs` confere o gravado e só fala quando algum valor dito estava errado ("Atenção, o jogo gravou..."). Como o nosso já fala cada valor ao mudar, não repete tudo. | média |
| 14 | Setas rápidas: só a última linha sai inteira | TEM | `LeitorDeMenu.FalarDoMenu` usa `Fala.ResponderTecla`: cada linha nova corta a anterior | média |
| 15 | Som ao confirmar com Enter | TEM | O menu é o do jogo, que toca os sons dele. Conferir no teste se tocam com o tempo parado pelo mod. | baixa |
| 16 | Chave pra ligar e desligar o leitor de menu e celular | TEM | `LeitorDeMenuECelular` no json (no Revo fica no menu de Configurações; ver item 40) | média |
| 17 | Celular e menu de pausa juntos: o menu fala, o celular fica quieto | TEM | README e `LeitorDeCelular.cs` | baixa |
| 18 | Teclas do mod desligadas devolvem o Esc ao jogo | TEM | `ModPrincipal.cs`, README | baixa |
| 19 | Log de depuração do menu, com capturas de tela das linhas sem nome | FORA | Ferramenta de desenvolvedor. O nosso log já grava cada fala e cada erro. | baixa |
| **Celular** | | | | |
| 20 | Fala ao pegar e ao guardar o celular | TEM | `GTA/Celular/LeitorDeCelular.cs` ("Celular", "Celular guardado") | alta |
| 21 | Diz a marca do aparelho ao abrir (iFruit, Badger, Facade) | PARCIAL | O nosso diz só "Celular". Detalhe sem efeito no jogo. | baixa |
| 22 | Nome do app em cada lugar da tela inicial | TEM | `TelaInicialDoCelular.cs`, e ainda diz quantas mensagens e e-mails novos | alta |
| 23 | Aviso de app indisponível (ícone apagado numa missão) | FALTA | `TelaInicialDoCelular.cs` só diz "Vazio" pro lugar sem app. Hoje o jogador aperta Enter e nada acontece. | média |
| 24 | "Tela inicial, Contatos" ao sair de um app | TEM | `LeitorDeCelular.cs` (`_introducaoDaLinha`) | média |
| 25 | Nome do app ao entrar | TEM | `LeitorDeCelular.cs` | alta |
| 26 | Contatos com o nome de verdade, nunca o código interno (CELL_...) | TEM | `ContatosDoCelular.cs` | alta |
| 27 | Linhas dentro dos apps: ajustes, checklist, mensagens, e-mail | TEM | `AjustesDoCelular.cs`, `ChecklistDoCelular.cs`, `MensagensDoCelular.cs`, `EmailsDoCelular.cs` (o nosso ainda lê o texto inteiro, que o Revo não lê) | alta |
| 28 | Linha sem nome diz o número em vez do código | TEM | `LeitorDeCelular.cs` ("Item {0}") | média |
| 29 | Funciona em outra versão do jogo | PARCIAL | `MemoriaDoCelular.cs` só conhece a 3889; nas outras o mod avisa e diz só números. O Revo cai numa tabela fixa da tela inicial quando a leitura da memória falha. | média |
| **Fala e sons** | | | | |
| 30 | Fila de fala com três prioridades (crítica corta, comum entra na fila, ambiente só com o leitor quieto) | TEM | `GTA/Core/Fala.cs` | alta |
| 31 | Se o leitor de tela cair no meio do jogo, tenta carregar o Tolk de novo e cai pra voz do Windows | FALTA | `Fala.cs` carrega o Tolk só ao iniciar. Se o NVDA reiniciar, o mod pode ficar mudo até o F11. | média |
| 32 | Toda fala vai pro log | TEM | `Fala.cs` ("Fala: ...") | baixa |
| 33 | Bipes com entrada e saída suaves, sem estalo | TEM | `GTA/Core/Tons.cs` (rampa) | média |
| 34 | Som em 3D: frente e trás diferentes, um ouvido escuta antes do outro, atrás soa abafado, longe soa mais macio | PARCIAL | `Tons.cs` só tem pan estéreo de potência constante. O radar marca o "atrás" com uma oitava abaixo e dois toques, mas os outros sons (alvo, inimigos, mordomo, cobertura) não separam frente de trás. | média |
| 35 | Duas notas curtas pra dizer se o som está acima ou abaixo (desligado no Revo) | FALTA | As listas e `TextoDePosicao` dizem "acima"/"abaixo" na fala; o som não marca a altura | baixa |
| 36 | Escolher a referência do "à frente" dos sons: corpo, câmera a pé e veículo dirigindo, ou sempre câmera | FALTA | `Geometria`/`Bussola` usam sempre o corpo ou o veículo. Com a câmera, o jogador varreria o lugar girando o analógico direito. | média |
| 37 | Sons `.wav` (pegar item, cobertura, interação, acerto, tiro na cabeça, morte, porta, escada, alvo pessoa, veículo e objeto) | TEM (outro jeito) | O nosso gera tudo em `Tons.cs`; `Core/Sons.cs` existe, mas nenhum `.wav` é usado hoje. Os equivalentes estão nas áreas de combate e avisos a pé. | baixa |
| 38 | Aviso falado ao carregar quando falta arquivo do mod | TEM | O nosso não depende de arquivo de dados. Idioma que não existe é falado (`ModPrincipal.cs`); erro ao ler o arquivo de idioma só vai pro log (`Idiomas/Idioma.cs`). | baixa |
| **Menus do mod** | | | | |
| 39 | Menus só na fala: NumPad 7 e 9 trocam de menu, 1 e 3 andam, 2 escolhe | TEM | `GTA/Core/MenuFalado.cs`, `GTA/Menu/MenuDoMod.cs` | alta |
| 40 | Menu "Configurações" com todas as opções do mod mudáveis no jogo e gravadas no arquivo | PARCIAL | Cada assunto tem as dele (Combate, Avisos a pé, Direção, Piloto, Voos, Seguranças, Extras, Idioma), gravando com `Configuracao.Salvar`. Só no json, sem menu: `LeitorDeMenuECelular`, `SonsDosMenus`, `AnunciarAoCarregar`, `UsarSapiSeNaoHouverLeitor`, `Radar` (Detalhe, AlcanceAPe, Volume; só liga e desliga com Ctrl+NumPad Barra), raio, limite e detalhe das listas, `NavegacaoCurvaACurva`, tons e volume do assistente, `Controle`. | alta |
| 41 | Status acompanhado: o item escolhido volta a ser falado quando muda | TEM | `GTA/Menu/Acompanhamento.cs` (vários ao mesmo tempo) | alta |
| 42 | Status do jogador: vida, colete, procurado, dinheiro, arma, munição, situação, habilidade especial | TEM | `GTA/Menu/MenuDoJogador.cs` | alta |
| 43 | Status do jogador: fôlego de corrida e tempo de ar que resta debaixo d'água | PARCIAL | Só o diagnóstico no log (`Arredores/DiarioDeFolego.cs`); falta o item no menu "Jogador" | média |
| 44 | Status do jogador: altura do chão a pé, velocidade a pé, posição em coordenadas, se está mirando | FALTA | Altura do chão só no "Veículo" e no "Aeronave"; quem está na mira é falado pelo combate | baixa |
| 45 | Status do mundo: clima, próximo clima, hora, data com dia da semana, quadros por segundo | TEM | `GTA/Menu/MenuDoMundo.cs` | média |
| 46 | Status do mundo: visão noturna e térmica ligadas, gente e veículos carregados, velocidade do tempo, gravidade, tempo do quadro, relógio do jogo | FALTA | Só visão noturna e térmica servem pra cego (missões com óculos); o resto é número de desenvolvedor | baixa |
| 47 | Opção de ligar e desligar diz o estado ao passar por ela | TEM | `MenuFalado` (CHANGELOG: "Aviso de cobertura: ligado. 3 de 8.") | alta |
| **Teclas e configuração** | | | | |
| 48 | Ctrl+NumPad 2 desliga e liga todas as teclas do mod | TEM | `ModPrincipal.cs` | alta |
| 49 | Configuração em json na pasta ModSettings, padrões num lugar só, chave nova ganha valor padrão | TEM | `GTA/Configuracao.cs` | alta |
| 50 | Arquivo de configuração com erro não derruba o mod | TEM | `Configuracao.Carregar`: fala o erro, guarda cópia `.erro`, segue com o padrão ou com a de antes | alta |
| 51 | Fala quando não dá pra salvar a configuração | TEM | `Configuracao.Salvar` | média |
| 52 | Aviso ao carregar de que opções mudaram desde a sessão anterior | FORA | No Revo é dos experimentos do assistente de direção; o nosso não tem chaves experimentais | baixa |
| 53 | F1 marca uma falha no log do assistente | FORA | Ferramenta de teste do Revo | baixa |
| 54 | Ponte de diagnóstico, MCP, `tools/`, capturas de tela, `MenuLabelDb`, `MenuBindDb` como arquivo do Revo | FORA | Desenvolvedor ou dados sem licença. Pro que o `MenuLabelDb` dá, o nosso tem tabela própria e o `Extrator/`; pro `MenuBindDb`, o item 11. | baixa |
| **Opções globais do Settings do Revo (as trapaças do mod original)** | | | | |
| 55 | Jogador invencível | FALTA | Não existe. Pra quem está aprendendo, evita morrer por não ver. | média |
| 56 | A polícia ignora o jogador / o procurado nunca sobe | FALTA | O nosso só sobe e baixa o procurado no menu "Funções" | média |
| 57 | Munição infinita | FALTA | | média |
| 58 | Munição explosiva, munição de fogo, soco explosivo | FALTA | | baixa |
| 59 | Super pulo, correr mais rápido, nadar mais rápido | FALTA | | baixa |
| 60 | Veículo atual indestrutível | FALTA | O nosso só repara pelo menu "Funções" | média |
| 61 | Veículo anfíbio (dirige debaixo d'água) | FALTA | | baixa |
| 62 | Sempre desligar o rádio dos veículos | FALTA | O rádio do carro liga sozinho e cobre os tons e a fala | média |
| 63 | Entrar sozinho no veículo criado | FALTA | `Funcoes/CriadorDeVeiculos.cs` cria ao lado e diz de que lado. Pode ser da área de veículos. | média |
| 64 | Matar na hora todas as pessoas por perto (menu "Funções") | FALTA | | baixa |
| **Sistema** | | | | |
| 65 | Cada parte protegida: um erro não derruba o resto | TEM | `GTA/Core/ParteDoTick.cs`, try/catch das ações em `ModPrincipal.cs` | alta |
| 66 | Relógio que não conta o tempo de pausa ou Alt+Tab | TEM (outro jeito) | Tempos do jogo usam `Game.GameTime`; tempo real usa `Relogio` | baixa |
| 67 | "Mod pronto" ao carregar | TEM | `ModPrincipal.cs` ("GTA Acessível carregado. Modo história."), opção `AnunciarAoCarregar` | alta |

### 2. Itens desta área que o Revo não tem (estado do nosso)

O Revo não lê troca de personagem, legendas, ajudas, objetivos, fim de missão, lojas, notificações, nem protege contra o Online. Fica aqui o que o nosso já tem e o que falta pro mod ficar completo.

| Funcionalidade | Status no nosso | Onde / o que falta | Prioridade |
|---|---|---|---|
| Aviso e explicação do GTA Online | TEM | `GTA/ProtecaoOnline.cs`, `Iniciador/Programa.cs` | alta |
| Iniciador que fala ao abrir e ao fechar o jogo | TEM | `Iniciador/` | alta |
| Idiomas (pt, en, es) e tradução de textos do jogo | TEM | `GTA/Idiomas/`, `GTA/scripts/idiomas/` | alta |
| Menu do mod pelo controle | TEM | `GTA/Controle/` | alta |
| Recarregar a configuração sem fechar | TEM | Ctrl+Shift+NumPad 0 | média |
| Roda de personagens e F5 a F7 | TEM | `GTA/Personagens/` (só na 3889; nas outras avisa) | alta |
| Mapa do menu de pausa: cursor, marcadores, marcar destino | TEM | `MapaDoMenu.cs`, `CursorDoMapa.cs` | alta |
| Resumo: objetivo, diálogos e ajudas | TEM | `MissaoDoResumo.cs`, `HistoricoDoResumo.cs` (precisa do SHVDN nightly; sem ele avisa) | alta |
| Estatísticas, missões pra repetir, jogos salvos | PARCIAL | `EstatisticasDoMenu.cs`, `MissoesPraRepetir.cs`, `JogosSalvosDoMenu.cs`. Falta o nome de cada jogo salvo quando há mais de um. | média |
| Configurar teclas | PARCIAL | `TeclasDoJogo.cs`. Falta a tecla secundária. | média |
| Avisos do jogo que pedem resposta | TEM | `AvisoDoJogo.cs` | alta |
| Ligações, serviço de emergência, perguntas de sim ou não, texto inteiro de mensagem e e-mail | TEM | `ChamadaDoCelular.cs`, `LeitorDeChamada.cs`, `MenuDoContato.cs`, `MensagensDoCelular.cs`, `EmailsDoCelular.cs` | alta |
| Internet do celular (sites, bolsa, compra de carros e imóveis), câmera, números da checklist | FALTA | README, parte do celular | média |
| Falar a ajuda do jogo ("Aperte E pra...") e o objetivo novo assim que aparecem, sem abrir o menu | FALTA | `Core/TextosNaTela.cs` já lê os dois, mas só guarda pro Resumo | alta |
| Missão concluída ou falhou, com o motivo ("Lamar morreu"), e "Morto"/"Preso" | FALTA | O motivo da falha só aparece escrito na tela | alta |
| Notificações do canto da tela | FALTA | README: "o texto das notificações" não é lido | média |
| Legenda falada ao vivo | FALTA | Os diálogos têm voz; serve pra legenda sem voz e pra quem joga em outro idioma | baixa |
| Menus de loja (Ammu-Nation, roupas, oficina, barbearia, tatuagem) | FALTA | O Revo também não lê. Os itens vêm dos scripts das lojas; cada versão do jogo muda a memória. | média |
| Cenas: avisar que começou e que dá pra pular | FALTA | `MomentoDoJogo` já sabe quando há cena | baixa |

### 3. Contagem (tabela 1)

- TEM: 39 (3 deles de outro jeito: itens 13, 37 e 66)
- PARCIAL: 6 (itens 11, 21, 29, 34, 40, 43)
- FALTA: 18 (itens 10, 12, 23, 31, 35, 36, 44, 46 e 55 a 64)
- FORA: 4 (itens 19, 52, 53, 54)

Tabela 2 (fora do Revo): 10 TEM, 2 PARCIAL, 7 FALTA.

### 4. Prioridade alta: o que falta e como faríamos

1. **Menu "Opções" do mod (item 40, PARCIAL).** Um `MenuFalado` novo em `CriarMenus`, com uma linha por opção global hoje só no json (leitor de menu e celular, sons dos menus, anunciar ao carregar, voz do Windows, radar: detalhe, alcance e volume, raio, limite e detalhe das listas, curva a curva, tons e volume do assistente, controle), usando os itens de ligar e desligar e de lista que já dizem o estado e gravando com `Configuracao.Salvar`.
2. **Falar a ajuda e o objetivo na hora (tabela 2).** Uma parte do tick com `Intervalo` que compara o texto de `TextosNaTela` com o último dito e pede `Fala.Pedir` em `Informativa` quando muda, limpando os códigos de cor, com opção de desligar no menu "Opções"; o Resumo continua guardando como hoje.
3. **Missão concluída, missão falhou com o motivo, morto e preso (tabela 2).** Um recurso que percebe a troca de estado (morte e prisão pelo `Interrupcao`, fim de missão pelo `Game.IsMissionActive` virando falso e pela mensagem grande na tela) e fala uma frase curta com o motivo lido do texto do jogo via `TextoDoJogo`; se não conseguir ler o motivo, diz só "Missão falhou" e grava no log.

Médias que valem entrar logo depois: recarregar o Tolk se o leitor cair (31), posição na lista do menu de pausa (12), app indisponível no celular (23), referência do som pela câmera (36), fôlego no menu "Jogador" (43) e as trapaças mais pedidas (invencível, polícia ignora, munição infinita, rádio desligado), cada uma como uma opção de ligar e desligar no menu "Funções" ou "Opções", reaplicada no tick com `Intervalo` e desfeita pelo `Interrupcao` ao trocar de personagem.

### Notas

- Nada foi copiado do Revo: só li o comportamento.
- Nada veio da memória do usuário; ela está vazia neste repo.
