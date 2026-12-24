# CLAUDE.md

Guia para quem trabalha neste repositório, humano ou IA. O `AGENTS.md` aponta pra cá. Se algo precisa ser dito, diga aqui, num lugar só.

## O que é

GTA Acessível: mod para o modo história do GTA V de PC (versão Legacy) que deixa o jogo jogável por pessoas cegas. Fala pelo leitor de tela (NVDA, JAWS, ou a voz do Windows) e, mais pra frente, sons de orientação.

Projeto privado, feito pelo Igor e um amigo. Os dois são cegos e usam NVDA. Escreva respostas e comentários de PR em português. Mensagens de commit seguem a regra de commits abaixo, em inglês.

## Regras que não se quebram

1. **Nenhum código do GTA11y nem do gta11y-revo.** Nenhum dos dois tem licença, então o código é do autor. A organização do projeto segue a do Revo, e eles servem de referência de ideias e de quais natives existem. Mas não copie função, trecho, string, tabela, comentário, nome de variável peculiar ou arquivo de dados deles. Ao escrever, escreva do zero. Se um diff parecer tirado de lá, pare e avise.
2. **Tudo o que o mod faz é ouvido, não visto.** Um recurso que falha calado é igual a um que nunca existiu. Erro tem que virar fala (`Fala.Pedir(..., PrioridadeDaFala.Critica)`) e linha no log. Um texto errado é pior que nenhum texto.
3. **Só modo história.** Nunca escreva nada que funcione no GTA Online ou ajude a burlar o anti-cheat.
4. **Nada de dados pessoais** em log, config ou commit.
5. **Commits sem coautoria do Claude.** Não adicione a linha `Co-Authored-By` nem "Generated with Claude Code" em commits e PRs deste repo. O Igor pediu assim.

## Como o código é escrito

O código tem que ser legível pra gente e pra IA, seguindo boas práticas e os princípios SOLID. Antes de mexer, entenda o contexto (é um mod de acessibilidade) e o fluxo: tecla ou tick, recurso, `Fala` ou `Tons`.

1. **Uma responsabilidade por classe e por método.** Método que varre, decide e fala vira três. Recurso que cresceu demais vira uma pasta com um arquivo por assunto, como `GTA/Radar/`.
2. **Reaproveite antes de escrever.** Procure em `GTA/Core/` primeiro (tabela abaixo). Se dois recursos precisam da mesma coisa, ela sai do recurso e vai pro `Core`. Nada de copiar função com outro nome.
3. **Aberto pra crescer sem mexer no que funciona.** Ação nova é uma linha em `LigarAcoes`; lista nova é uma chamada de `ListarProximos`. Não encha de `if` o código que já existe.
4. **Classe do `Core` não conhece recurso.** Ela recebe o que precisa por parâmetro e não lê `_config` nem estado do `ModPrincipal`.
5. **Número solto vira constante com nome e unidade**, e comentário explica o porquê, não o que a linha faz.
6. **Refatorar não muda o que o jogador ouve.** Se mudar, anote no `CHANGELOG.md`.

| Preciso de... | Use |
|---|---|
| Falar | `Fala.Pedir` |
| Escrever um texto que vai ser falado | `Texto.De("...")`, ou `Texto.De("... {0}", x)`, na hora de falar (tradução em `GTA/scripts/lang/`) |
| Tocar um bipe gerado / um `.wav` | `Tons.Tocar` / `Sons.Tocar` |
| Tocar um sino gerado (várias notas que somem) / o som do alvo marcado | `Tons.Tocar` com `TomDeSino` / `BipeDoAlvo` |
| Tocar o bipe de um item no chão | `BipeDoItem` |
| Tocar o som de navegar dos menus do jogo | `SonsDoJogo` |
| Distância, lado, direção no chão | `Geometria` |
| Ponto cardeal, "à direita", "a nordeste" | `Bussola` |
| "12 metros", "2,4 quilômetros" | `TextoDeDistancia` |
| "50 km/h", "cerca de 3 minutos" | `TextoDeVelocidade`, `TextoDeTempo` |
| "chuva", "céu limpo" | `TextoDoClima` |
| Veículo atual, nome dele, se é de rua | `Veiculos` |
| Jogador ou carro, altura dos pés e do peito | `Corpo` |
| Texto do jogo já conferido | `TextoDoJogo` |
| Um número das estatísticas do jogo (missões concluídas, mortes), por personagem | `Estatistica` |
| Limpar a legenda ou a ajuda crua do jogo, saber se a legenda é objetivo | `TextoCruDoJogo` |
| Ler a memória dos scripts do jogo, saber a versão dele | `MemoriaDoJogo` |
| Rodar só a cada N ms no tick | `Intervalo` |
| Tentar de novo algo que falhou, com espera que dobra até um teto | `EsperaCrescente` |
| Tempo real (nunca `Environment.TickCount`) | `Relogio.Agora` |
| Toque, toque duplo, segurar | `GestoDeTecla` |
| Toque e toque duplo decididos ao apertar, sem esperar a tecla subir | `ToqueDuplo` |
| Uma tecla que faz coisas diferentes conforme a situação | `AcaoPorSituacao` (as teclas ficam em `GTA/TeclasPorSituacao.cs`) |
| Achar parede | `Sonda` |
| Mudar a velocidade do tempo do jogo e devolver a de antes | `EscalaDoTempo` |
| Limitar valor, porcentagem, andar em círculo numa lista | `Numeros` |
| Nome e munição de uma arma | `Armas` |
| Policial ou não, companheiro de missão, linha de visão, vida em fração, grupo do jogador cheio | `Pessoas` |
| Saber se o jogo mostra um marcador (mapa grande, só minimapa ou escondido) | `ExibicaoDoMarcador` |
| Como chamar uma pessoa: nome de quem é da história ("Lamar") ou o tipo ("Mulher") | `NomeDePessoa` |
| Chão exato, rua mais perto | `Terreno` |
| Altura do terreno longe do jogador | `Relevo` |
| Altura da água, ou se um ponto do mapa é água | `Agua` (`CobreOChao`) |
| Saber se uma tarefa do jogo ainda está ativa | `TarefaDoJogo` |
| Saber se um espaço está livre | `TesteDeEspaco` |
| Saber se um veículo cabe num lugar, sem outro veículo (nem pessoa) em cima | `EspacoParaVeiculo` |
| Saber se dá pra agir agora, ou o motivo falado | `MomentoDoJogo` |
| "12 metros, à direita, acima", ou sem a altura | `TextoDePosicao` |
| Carregar um modelo sem travar | `CargaDeModelo` |
| Saber se um ponto fica dentro de um prédio | `Corpo.EhInterior` |
| Saber se um marcador é de missão da história (a letra do Simeon, do Lester) | `IconesDaHistoria` |
| Parede entre o jogador e um veículo, ou o ponto na frente do portão da garagem | `PortaoDaGaragem` |
| Apagar várias coisas sem um erro parar o resto | `Limpeza.Tentar` |
| Apagar um veículo criado pelo mod, ou devolver ao jogo se o jogador está nele | `Descarte` |
| Fazer uma pessoa dirigir até um ponto | `RotaDeCarro` (em `GTA/Piloto/`) |
| Casa, loja de armas, hospital e outros lugares fixos | `LugaresUteis` |
| Saber quando desfazer o que o mod mudou (morte, prisão, troca, cena, missão) | `Interrupcao` |
| Rodar algo no tick sem que um erro cale o resto | `ParteDoTick` |
| Só acreditar numa condição que dura N ms | `Persistencia` |
| Só acreditar num valor novo (rua, zona) que dura N ms | `MudancaEstavel<T>` |
| Avisar uma vez quando uma fração (vida, dano) cai de faixa | `FaixasDeDano` |
| Ignorar tecla segurada | `FiltroDeRepeticao` |
| O nome da tecla ou do botão do controle que faz uma ação do jogo agora ("E", "Shift esquerdo", "RB") | `TeclaDoJogo` |
| Saber se o jogador mexeu pra andar | `ControlesDoJogador.MexeuPraAndar` |
| Vibrar o controle, e saber se o jogador está no controle ou no teclado | `VibracaoDoControle`, `ControlesDoJogador.NoTecladoEMouse` |
| Menu só na fala, com valor lido na hora | `MenuFalado` (menu novo é uma linha em `CriarMenus`) |
| Opção de ligar e desligar que diz o estado no foco | `ItemDeMenu.Opcao` (todo item com estado passa `lerValor`) |
| Opção de ligar e desligar gravada no `gtaAcessivel.json` | `OpcaoSalva.Criar` (em `GTA/Menu/`) |
| Opção de várias escolhas que diz o valor no foco | `ItemDeMenu.Escolha<T>` (de um enum, ou de uma lista de números em passos) |
| Menu com grupos e "voltar" no fim | `MenuDeGrupos` |
| Pra onde um analógico aponta, ou os dois gatilhos apertados, como os scripts das missões leem | `AlavancaDoJogo` |

## Como o trabalho anda

1. **Uma funcionalidade do Revo por vez.** A gente escolhe uma funcionalidade do gta11y-revo, entende o que ela faz pro jogador e reimplementa no nosso, do zero, na nossa estrutura. Depois que ela estiver no nosso, a gente ajusta ao nosso gosto.
2. **Reimplementar não é copiar.** Leia o Revo pra entender o comportamento (o que fala, quando, com que tecla, quais natives). Escreva o código sem colar nada dele (regra 1 acima).
3. **Um commit por funcionalidade**, já compilando. Ajuste posterior na mesma funcionalidade é outro commit.
4. **Conventional Commits, curto, objetivo, em inglês**, no imperativo e sem ponto final. Exemplos: `feat: add nearby vehicles scan`, `fix: speak zone name instead of code`, `docs: document numpad keys`, `refactor: move speech queue to core`, `chore: bump shvdn to 3.6.0`. Corpo só se precisar explicar o porquê.

## Comandos

```
dotnet build -c Release
```

- Compila no Windows e no Linux (usa os pacotes de referência do .NET Framework 4.8).
- Saída em `GTA/bin/Release/`.
- Com o jogo aberto também: a DLL não fica travada. Depois de copiar, F11 no jogo recarrega o mod (precisa de `ReloadKeyBinding=F11` no `ScriptHookVDotNet.ini`).
- Se a pasta `scripts` do jogo existir, o build copia o mod pra lá (propriedade `PastaScriptsGta` no csproj, ou `-p:PastaScriptsGta="..."`).
- `dotnet run --project Testes/Simulador -c Release` roda o simulador de missões (precisa do SDK do .NET 8; veja `Testes/LEIA-ME.md`). O build do GitHub também roda. Ele testa a lógica, não o jogo de verdade. Teste no jogo é feito pelo Igor e pelo amigo. Depois de mudar algo, sempre diga o que testar no jogo e com quais teclas.

## Arquitetura

- `GTA/ModPrincipal.cs`: o script. O Script Hook V .NET cria essa classe ao carregar `scripts\GtaAcessivel.dll`. Tem o ciclo de vida: construtor (log, config, teclas, Tolk), `AoTick` (a cada frame), `CriarPartesDoTick` (a lista do que roda no tick), `AoApertarTecla`, `LigarAcoes` (a tabela que liga cada ação ao método do recurso) e `AoEncerrar`.
- `ModPrincipal` é `partial`. **Cada recurso é um arquivo em `GTA/`** que continua a mesma classe (ex.: `Localizacao.cs`), ou uma pasta quando ele é grande (`Radar/`). Não aumente o `ModPrincipal.cs` com lógica de recurso.
- `GTA/Configuracao.cs`: `gtaAcessivel.json` em `Documentos\Rockstar Games\GTA V\ModSettings`, e a classe `Acoes` com o nome de cada ação.
- `GTA/Idiomas/`: `Idioma.cs` (escolhe o idioma e lê `scripts/lang/xx.txt`), `Texto.cs` (traduz uma fala) e a troca pelo menu. O código é escrito em português, que é a chave da tradução: mudou um texto, mude a chave em `en.txt` e `es.txt`. Linha `jogo:CHAVE=texto` traduz um rótulo do jogo quando ele está em outro idioma, e `marcador:Nome=texto`, um marcador do mapa.
- `GTA/Tolk.cs`: P/Invoke do `Tolk.dll`. Só a `Fala` usa.
- `GTA/Core/Fala.cs`: toda fala passa por `Fala.Pedir(texto, prioridade)`. O `ModPrincipal` chama `Fala.Despachar()` uma vez no fim de cada tick: a maior prioridade interrompe, o resto entra na fila, e `Ambiente` só fala com o leitor quieto.
- `GTA/Core/Sons.cs`: toca `.wav` de `scripts\GtaAcessivel\sons\` com NAudio.
- `GTA/Core/Tons.cs`: gera bipes na hora. É a única saída de som dos tons: não abra outra num recurso.
- `GTA/Core/Teclas.cs`: lê "Ctrl+NumPad0", acha a ação de uma tecla e a tecla de uma ação.
- `GTA/Core/Log.cs` e `Caminhos.cs`: log em `ModSettings\gtaAcessivel.log`, e as pastas.
- O resto do `GTA/Core/` está na tabela de "Como o código é escrito".
- `GTA/Radar/`: `Radar.cs` (ciclo), `RadarVarredura.cs`, `RadarBipes.cs` e `RadarConsulta.cs`, mais as classes que só o radar usa.
- `GTA/Piloto/`: `PilotoAutomatico.cs` (ligar, desligar, destino, motivo) e uma classe por jeito de ir, filhas de `JeitoDeIr`. Jeito novo é uma classe e uma linha em `_jeitosDeIr`. Manobra (estacionar, engatar reboque) é uma filha de `JeitoDeVeiculo` com `Destino => DestinoDoJeito.Proprio` e `Serve => false`, ligada por `LigarManobra` (`Manobras.cs`) e um item no `MenuDoPiloto`.
- `GTA/Piloto/Decisao/`: o piloto por eventos. `LeituraDoPiloto.cs` (quem olha: monta o `RetratoDoJogo`, só ele chama o jogo), `DetectorDeEventos` (o que mudou entre dois retratos), `DecisorDoPiloto` (quem decide: o `ModoDoPiloto`, na ordem polícia, alvo, destino, com a `FichaDaMissao`) e `PilotoPorEventos.cs` (o ciclo, a escolha do jeito pelo `Modo` dele e o plano B). Os três do meio não chamam o jogo. Quem faz são os jeitos de ir. Exceção de uma missão vai em `GTA/scripts/fichas-de-missao.txt`, nunca no código. Tudo vai pro `DiarioDoPiloto` (`ModSettings\gtaAcessivel-piloto.log`). Regra nova é uma linha no decisor; evento novo, um tipo e uma comparação no detector.
- `GTA/Piloto/PilotoPegaFugitivo.cs` percebe que o alvo da missão foge num veículo (`_alvoFugindo`), escolhe o carro pra perseguir e decide se é pra derrubar e pegar o veículo; quem dirige é o `PilotoDePerseguicao`.
- `GTA/Piloto/PilotoPegaVeiculo.cs` e `PilotoAteOVeiculo` levam o jogador a pé até o carro (o último que ele dirigiu, ou o dele; pelo portão, se está na garagem) e entram; `PilotoEsperaPassageiro.cs` espera quem vai junto na missão; `PilotoTerminaAPe.cs` desce do carro quando ele não chega no ponto exato e segue a pé; `PilotoTiraCarroPreso.cs` põe na rua o carro que nenhuma ré tirou do lugar (fora de missão).
- `GTA/Piloto/PilotoAPe` escolhe o passo (andar, correr, correr no máximo) pela escolha nas setas, pela pressa da missão (`MissaoTemPressa`, de `TextoCruDoJogo.PedePressa` e do prazo) e pela luta; `CorridaLiberada` diz se a missão deixa correr no máximo ali.
- `GTA/Piloto/PilotoAcompanhaPessoa` vai a pé atrás de quem anda ("Siga o Lamar"), no passo da pessoa; `PilotoComPessoa.cs` diz quem é e desce do carro pra isso. `GTA/Combate/CombateArmaNaMao.cs` empunha a arma no tiroteio.
- `GTA/Piloto/RitmoDoPiloto` diz a velocidade do piloto de carro a cada instante (não há estilo pra escolher; `RotaNoMapa` pede ao jogo a rota do marcador que não tem uma): `RuaAFrente` lê a rota do GPS, `VelocidadeSegura` faz a conta (curva e trânsito) e `SaidaDeRe` tira o carro preso. Quem vira o volante é o jogo.
- `GTA/Piloto/SilencioDoPiloto` cala os avisos do que o piloto já resolve: aviso assim pergunta `AvisoToca(AvisoCalavel.X, ligado)` em vez de ler só a configuração. `ColetaNoCaminho` escolhe o item que o piloto a pé pega de passagem.
- `GTA/Piloto/PilotoDeFuga` foge da polícia de carro; `RotaDeFuga` escolhe a rua e `FugaDaPolicia.cs` decide quando fugir (em missão, só se o objetivo manda) e o que vem depois.
- `GTA/Piloto/BuscaDeDesvio` acha por onde o piloto a pé dá a volta quando fica preso em algo que a malha de caminhos do jogo não conhece (a porta torta do cofre no Prólogo).
- `GTA/DestinoDaHistoria.cs`: marca sozinho o destino que o jogo mostra, a próxima missão no mapa ou a rota da missão.
- `GTA/Voos/`: voos de avião entre pistas e até o waypoint, e táxi de helicóptero. Pista nova é uma linha em `PistasConhecidas` (conferida no mapa de alturas ao carregar). O voo de helicóptero e o pouso comuns ficam em `GTA/Piloto/` (`VooDeHelicoptero`, `PousoDeHelicoptero`).
- `GTA/VooDePrecisao/`: o que pede chegar num ponto exato no ar. `VooDePrecisao.cs` (situação e tons do voo, e o tick), `AlvoDePrecisao` (o alvo de tudo: marcador seguido, waypoint ou marcador mais perto), `TonsDoVoo` e as manobras, filhas de `JeitoDeVeiculo` ligadas por `LigarManobra` (`PairarNoPonto`, `EngatarComOGancho`, `EncostarNoAviao`). A tecla Ctrl+NumPad 9 escolhe a manobra pela situação: opção nova é uma linha em `OpcoesDeManobra` (`ManobrasDePrecisao.cs`). O paraquedas não é veículo e tem o próprio ciclo (`Paraquedas.cs`, `PousoGuiadoDeParaquedas`).
- `GTA/Manobra/`: guia de manobra até um ponto exato (`GuiaDeManobra`: teclas, tick e falas sozinhas). `MedidaDaManobra` mede frente, lado, ângulo e velocidade em relação ao alvo (ponto ou veículo), `FalaDaManobra` e `TonsDaManobra` dizem a medida, e `VeiculosDaManobra` acha trem e veículo andando sem marcador.
- `GTA/Direcao/`: assistente de direção, um arquivo por assunto (a lista está no topo do `AssistenteDeDirecao.cs`).
- `GTA/Segurancas/`: seguranças e mordomo. `CentralDeSegurancas` recebe as ordens; serviço novo do mordomo é uma classe filha de `ServicoDoMordomo`.
- `GTA/MenuDePausa/`: `LeitorDeMenu.cs` (abrir, fechar, conferir), `LeituraDoMenuDePausa` (do aviso do jogo pro texto da linha), `AbasDoMenuDePausa`, `ValoresDoMenu` e as tabelas: `TelasDoMenu`, `ConfiguracoesDoJogo` e `TeclasDoJogo`. Opção nova é uma linha na tabela. O conteúdo de cada categoria é uma classe filha de `ConteudoDoMenu` e uma linha em `ConteudosDoMenu`; o mapa é o `MapaDoMenu`.
- `GTA/Celular/`: `LeitorDeCelular.cs` (abrir, guardar, app, linha focada), `MemoriaDoCelular` (os lugares da memória, por versão do jogo) e uma classe por tela, filhas de `ListaDoCelular`. Tela nova é uma classe e uma linha em `CriarListasDoCelular`.
- `GTA/Personagens/`: `TrocaDePersonagem.cs` (fala) e `RodaDePersonagens` (lê a memória do script da roda). Versão nova do jogo é uma linha em `InicioPorVersao`.
- `GTA/Controle/`: o menu do mod pelo controle (R3 e R1). Ação nova com tecla ganha também uma linha no `GTA/Menu/MenuDeComandos.cs`, senão quem joga no controle não chega nela.
- `docs/ajuda/`: ensina a jogar com o mod, em linguagem simples. Mudou uma tecla ou um menu, atualize lá.
- `GTA/AvisosDoMundo/`: falas sozinhas de rua, bairro e rumo novos, área restrita e nível de procurado.
- `GTA/Cenas/`: descreve as cenas. `RetratoDaCena` lê o lugar da câmera e quem aparece; `DescricaoDeCena` fala no começo e em cada corte. A audiodescrição escrita (`Audiodescricao.cs`) reconhece a cena pelo nome (`CenaDoJogo`), lê o roteiro dela em `GTA/scripts/cenas/pt.json` (`RoteirosDasCenas`) e fala cada trecho no segundo dele, na pausa das falas; `AudiodescricaoEspera.cs` decide quando a cena espera o trecho (só com ninguém falando) e `EsperaDaCena` a deixa devagar; `DiarioDaCena` anota no log os tempos de cada cena. Cena nova é um bloco no `pt.json`, com textos nossos.
- `GTA/Legendas/`: lê as legendas e a caixa de ajuda do jogo na hora em que aparecem, e avisa morte, prisão e missão concluída. `NovaLegenda` decide se a linha é nova; `TextoCruDoJogo` (no `Core`) limpa e separa objetivo de diálogo. `RumoDoObjetivo` guarda a cor do alvo do objetivo e diz onde fica o marcador dessa cor, com a tecla de andar. `PassoDoObjetivo` diz o que fazer com o alvo e liga o bipe até ele. `TelaDeFalha` lê a tela de falha de missão (motivo e opções com a tecla); os lugares da memória ficam em `MemoriaDaFalha`, só da versão 3889.
- `GTA/Furtividade/` (quem te vê), `GTA/Mergulho/` (guia debaixo d'água), `GTA/Cronometro/` (prazo escrito na missão) e, em `GTA/Piloto/`, os jeitos `SeguirDeLonge*` (fora de `_jeitosDeIr`: só a tecla Ctrl+NumPad 7 liga).
- `GTA/Vista/`: vista da câmera. `CentroDaCamera` e `QuadroDaCamera` dizem o que está no centro e o que aparece na tela, e `GuiaDaVista` guia até o alvo marcado nas câmeras de olhar (celular, luneta, câmera da missão).
- `GTA/TeclasPorSituacao.cs`: as teclas que mudam com a situação (Ctrl+NumPad 1, 8, 9 e Menos). Cada uma é uma lista de `AcaoPorSituacao` em ordem, e a primeira que vale decide; situação nova é uma linha. A ação de cada recurso continua em `Acoes`, sem tecla padrão.
- `GTA/Lojas/`: o menu comum das lojas (Ammu-Nation, roupas e máscaras, barbeiro, tatuagem, Los Santos Customs). `MemoriaDoMenuDaLoja` tem os lugares (só versão 3889); `LeituraDoMenuDaLoja` acha a linha escolhida andando pelas listas por tipo, como o jogo faz ao desenhar, e monta o texto com a descrição e os botões; `LeitorDeLojas` fala o que mudou.
- `GTA/Minigames/`: aviso e explicação dos minigames só de tela das missões (`MinigamesConhecidos`: minigame novo é uma linha lá, com o script da missão) e o eco dos analógicos.
- `GTA/Extras/`: tumulto (opções em `OpcoesDoTumulto`), aviso de fogo, incêndios florestais e comer, beber e fumar (item novo do cardápio é uma linha em `Cardapio.cs`).
- `GTA/Combate/CombateSeProteger.cs`: no ponto amarelo da missão encosta pelo botão (`PeloBotao`), porque com `TASK_PUT_PED_DIRECTLY_INTO_COVER` a missão tira o controle e espera pra sempre; `CombateDestravaProtecao.cs` percebe esse travamento e o desfaz.
- `GTA/Combate/DetectorDeQuemFazRefem.cs`: quem segura um personagem do jogador com uma arma. O jogo não o trata como inimigo, então a mira presa pega ele por aqui.
- `GTA/Combate/CombatePosicaoDeTiro.cs`: sem inimigo à vista, `BuscaDePosicaoDeTiro` acha de onde o tiro chega e `PilotoAtePosicaoDeTiro` leva até lá. `EscolhaDeArma` dá a nota de cada arma pela distância; `CombateRodaDeArmas.cs` fala a roda.
- `GTA/Combate/CombateDistanciaDoPiloto.cs`: o piloto a pé para a distância de tiro quando o destino é um inimigo.
- `GTA/Combate/`, `GTA/Arredores/` (avisos a pé), `GTA/Funcoes/` (teleporte, criar veículo, levar o carro pra rua, rádio desligado e veículo indestrutível) e `GTA/Menu/` (menu do mod; trapaça vai em `MenuDasApelativas`, desligada de fábrica): um recurso por pasta.
- `GTA/ProtecaoOnline.cs`: percebe a troca pro GTA Online, fala o aviso e grava `ModSettings\gtaAcessivel-online.txt`.
- `Iniciador/`: o `IniciadorGtaAcessivel.exe`, um programa separado do mod que fica na pasta do `GTA5.exe`. Fala ao abrir o jogo (o mod só roda depois que o modo história carrega) e, quando o jogo fecha, explica por voz se foi por causa do Online (lendo a marca acima). Antes de abrir, `TelaInicialDoJogo` desliga a tela inicial nas configurações do jogo (opção 811 do `pc_settings.bin`, achada por teste), que nenhum leitor lê. Abre o jogo com `-nobattleye` (`AberturaDoJogo`), porque o BattlEye impede o Script Hook V de carregar; é a opção da própria Rockstar e bloqueia o Online. Usa os mesmos `GTA/Tolk.cs` e `GTA/Core/Caminhos.cs`.
- `GTA/Atualizador/`: atualizador de dentro do jogo. `VersoesPublicadas` pergunta ao GitHub a versão mais nova (a etiqueta `vX.Y.Z` com o `GtaAcessivel-vX.Y.Z.zip`), `InstalacaoDoPacote` troca os arquivos com o jogo aberto (o que estiver preso vira `.antigo` e é apagado no próximo carregamento) e `Atualizador.cs` faz o ciclo. Internet e disco rodam numa tarefa à parte: lá, nada de native nem `Fala`; o resultado volta pro tick.
- `Directory.Build.props`: a versão de todos os programas. Quem muda é o `ferramentas/publicar-versao.ps1`, que também monta o zip e publica a versão no GitHub (textos em `ferramentas/versao/`).
- `Instalador/`: o `InstaladorGtaAcessivel.exe`, um arquivo só com o mod, o iniciador e o Tolk dentro (recursos embutidos, montados no build a partir das saídas dos outros projetos). Acha a pasta do jogo (`PastaDoJogo`), copia (`ArquivosDoMod`), cria o atalho, instala o Script Hook V .NET que vem dentro dele (`ShvdnEmbutido`, de `RecursosExternos/shvdn/`; `ShvdnDaInternet` só se foi compilado sem) e o Script Hook V (`ScriptHookEmbutido`, de `RecursosExternos/scripthook/`, com autorização do autor só pra este projeto), trocando o que for mais antigo. Fala só pelo console, porque o Tolk ainda não está instalado quando ele roda. Pede administrador; `-p:SemAdministrador=true` compila sem isso, pra testar com uma pasta falsa e `--sem-atalho --sem-pausa`.
- `GTA/scripts/`: dados do mod, copiados pra `scripts\GtaAcessivel\`.
- `RecursosExternos/native/`: Tolk e clientes de leitor (fora do Git). `RecursosExternos/shvdn/`: o Script Hook V .NET do instalador (DLLs fora do Git). `RecursosExternos/scripthook/`: o Script Hook V do instalador (DLLs fora do Git; jogo atualizou, troque e publique). `RecursosExternos/sons/`: os `.wav`.
- `docs/planos/`: um arquivo por plano ou etapa. `CHANGELOG.md`: toda mudança visível entra lá.

## Convenções

- Nomes em português (classes, métodos, variáveis, mensagens), sem acento em identificador.
- Fala curta, a informação mais importante primeiro ("Grove Street, Davis" e não "Você está na rua...").
- Teclas no teclado numérico, como no Revo, sempre configuráveis via `Configuracao.Teclas`. Antes de escolher uma, confira se o jogo já usa e se o mod já usa. Quando a tecla que faz sentido já é de outro recurso, mas os dois nunca valem ao mesmo tempo (voando, debaixo d'água, numa loja), divida a tecla em `TeclasPorSituacao` em vez de pegar uma combinação nova.
- Natives com `Function.Call(Hash.NOME, ...)`. Prefira a API gerenciada do SHVDN quando ela existir.
- Cada ação e cada tick de recurso protegidos por try/catch que loga e fala o erro (o `ModPrincipal` já faz isso pras ações).
- Mudou algo que o jogador nota? Anote no `CHANGELOG.md` e no README (teclas e configuração).

## Armadilhas

- **Thread:** natives e a `Fala` só na thread do script (tick e eventos de tecla). Callback do NAudio roda em outra thread: lá, nada de native nem `Fala.Pedir`.
- **Sonda (shape test) se perde** se passar um frame sem `Recolher()`. Lance com intervalo, mas recolha todo frame.
- **Tick pesado trava o jogo.** Nada de loop grande, leitura de arquivo ou alocação por frame. Use intervalo (só a cada N ms) pra varreduras.
- **Tolk** é 64 bits e fica na pasta do `GTA5.exe`, não em `scripts`. Sem ele, o mod roda mudo (o log diz).
- **SHVDN 3.6.0** é o do NuGet e é o alvo. O `ScriptHookVDotNet3.dll` nunca vai em `scripts` nem no zip do mod; só o instalador leva ele, pra raiz do jogo.
- **GTA V Enhanced** não roda Script Hook V. Só Legacy.
- **Script Hook V** quebra a cada atualização do jogo até sair versão nova. "Parou de falar depois de atualizar o jogo" quase sempre é isso.
- **NumLock** desligado transforma NumPad0 em Insert: a tecla do mod não dispara.
- **Antes do modo história carregar, o mod não roda.** O Script Hook V só executa scripts dentro da partida. Tela inicial, escolha de modo e carregamento ficam com o iniciador.
- **No GTA Online o Script Hook V fecha o jogo.** O mod não impede isso e não deve tentar. Ele só avisa.
- **O menu de pausa só grava as configurações ao fechar.** Com ele aberto, `Game.GetProfileSetting` devolve o valor antigo.
- **As opções da tela de falha congelam os scripts**: o `replay_controller` pausa o jogo quando elas aparecem. Tudo o que o jogador precisa ouvir sai antes, durante o aviso (`MemoriaDaFalha.DepoisDoAviso`).
- **Alt+Tab abre o pause que congela os scripts**, se "Pausar quando o jogo sai da frente" estiver ligado no jogo. O mod fica mudo até o Esc.
- **Com o menu de pausa do mod aberto, o tempo do jogo está quase parado** (`MundoParado`: o jogo não aceita escala zero e põe a menor que tem), e `Game.GameTime` quase não anda. O que roda dentro do menu usa `Relogio.Agora`. O mapa só se move com o tempo andando, então dentro dele o tempo volta enquanto o jogador mexe (`CursorDoMapa.Mexendo`). Mudar um valor também precisa do tempo: sem ele, o menu para de responder (`ControlesDoMenu.MudandoValor`).
- **Os globais dos scripts mudam de lugar a cada versão do jogo.** Antes de ler, confira a versão e o tamanho da lista. Errado, o mod falaria um nome trocado.
- `GET_NAME_OF_ZONE` devolve código ("DOWNT"); o nome vem de `Game.GetLocalizedString`.

## Serena (código por símbolo)

O `.mcp.json` liga a Serena, um servidor MCP que entende o C# do projeto.

- **Use a Serena** pra saber quem usa um símbolo, quem herda de uma classe, o esqueleto de um arquivo ou o corpo de um método só. Antes de mudar a assinatura de algo do `Core`, veja quem usa com `find_referencing_symbols` (ela olha também o `Testes/`).
- **Renomear e apagar é com ela**: `rename_symbol` troca todos os usos e `safe_delete_symbol` recusa se alguém ainda usa. Comentário e nome do arquivo ficam por sua conta. Mudança de poucas linhas é com Edit.
- **Use Grep** pra falas, chaves de tradução, JSON e Markdown.
- O jeito de escrever o caminho de um símbolo e os limites estão em `.serena/contexto.yml`. As ferramentas ligadas estão em `.serena/project.yml`.
- Precisa do `uv` e do .NET Runtime 10 (o build continua no SDK 8). Se ela não abrir, siga com Grep e Read e avise.

## Context7 (documentação das bibliotecas)

O `.mcp.json` também liga o Context7, que busca a documentação das bibliotecas na internet. Use quando não souber que classe ou native resolve o problema, não em toda tarefa: sem chave são umas 200 consultas por mês.

- **Ele descreve o SHVDN em desenvolvimento, não o 3.6.0 que a gente usa**, mesmo pedindo `version: "3.6.0"`. Já devolveu coisa que não existe no nosso: `Notification.PostTicker`, `FollowNavMeshTo`. Serve pra achar o nome; a assinatura quem confirma é o `dotnet build`.
- Vá direto no `query-docs` com o ID, sem o `resolve-library-id`, que gasta outra consulta: SHVDN `/scripthookvdotnet/scripthookvdotnet`, natives `/citizenfx/natives`, NAudio `/naudio/naudio` (`version: "2.2.1"`), Newtonsoft.Json `/jamesnk/newtonsoft.json`.
- Os exemplos em C# das natives são do FiveM: valem pelos parâmetros, não pra colar.
- A pergunta sai pra internet: só nome de biblioteca e dúvida de API, nunca código nosso nem dado pessoal.

## Agentes e skills

- `.claude/agents/`: `gta-implementador` (escreve recursos), `gta-revisor` (revisa diff contra estas regras), `pesquisador-natives` (descobre qual native ou API do SHVDN usar, sem escrever código).
- `.claude/skills/`: `novo-recurso`, `nova-tecla`, `usar-native`. Veja `.claude/skills/README.md`.
- `.claude/rules/`: lembretes que carregam quando arquivos específicos são abertos.
