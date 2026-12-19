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
| Tocar um bipe gerado / um `.wav` | `Tons.Tocar` / `Sons.Tocar` |
| Distância, lado, direção no chão | `Geometria` |
| Ponto cardeal, "à direita", "a nordeste" | `Bussola` |
| "12 metros", "2,4 quilômetros" | `TextoDeDistancia` |
| Veículo atual, nome dele, se é de rua | `Veiculos` |
| Jogador ou carro, altura dos pés e do peito | `Corpo` |
| Texto do jogo já conferido | `TextoDoJogo` |
| Rodar só a cada N ms no tick | `Intervalo` |
| Tempo real (nunca `Environment.TickCount`) | `Relogio.Agora` |
| Toque, toque duplo, segurar | `GestoDeTecla` |
| Achar parede | `Sonda` |
| Limitar valor, porcentagem, andar em círculo numa lista | `Numeros` |
| Nome e munição de uma arma | `Armas` |
| Policial ou não, linha de visão | `Pessoas` |
| Chão exato, rua mais perto | `Terreno` |
| Altura do terreno longe do jogador | `Relevo` |
| Altura da água | `Agua` |
| Saber se uma tarefa do jogo ainda está ativa | `TarefaDoJogo` |
| Saber se um espaço está livre | `TesteDeEspaco` |
| Saber se dá pra agir agora, ou o motivo falado | `MomentoDoJogo` |
| "12 metros, à direita, acima", ou sem a altura | `TextoDePosicao` |
| Carregar um modelo sem travar | `CargaDeModelo` |
| Apagar várias coisas sem um erro parar o resto | `Limpeza.Tentar` |
| Fazer uma pessoa dirigir até um ponto | `RotaDeCarro` (em `GTA/Piloto/`) |
| Saber quando desfazer o que o mod mudou (morte, prisão, troca, cena, missão) | `Interrupcao` |
| Rodar algo no tick sem que um erro cale o resto | `ParteDoTick` |
| Só acreditar numa condição que dura N ms | `Persistencia` |
| Ignorar tecla segurada | `FiltroDeRepeticao` |
| Menu só na fala, com valor lido na hora | `MenuFalado` (menu novo é uma linha em `CriarMenus`) |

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
- Se a pasta `scripts` do jogo existir, o build copia o mod pra lá (propriedade `PastaScriptsGta` no csproj, ou `-p:PastaScriptsGta="..."`).
- Não tem teste automatizado. Teste no jogo é feito pelo Igor e pelo amigo. Depois de mudar algo, sempre diga o que testar no jogo e com quais teclas.

## Arquitetura

- `GTA/ModPrincipal.cs`: o script. O Script Hook V .NET cria essa classe ao carregar `scripts\GtaAcessivel.dll`. Tem o ciclo de vida: construtor (log, config, teclas, Tolk), `AoTick` (a cada frame), `CriarPartesDoTick` (a lista do que roda no tick), `AoApertarTecla`, `LigarAcoes` (a tabela que liga cada ação ao método do recurso) e `AoEncerrar`.
- `ModPrincipal` é `partial`. **Cada recurso é um arquivo em `GTA/`** que continua a mesma classe (ex.: `Localizacao.cs`), ou uma pasta quando ele é grande (`Radar/`). Não aumente o `ModPrincipal.cs` com lógica de recurso.
- `GTA/Configuracao.cs`: `gtaAcessivel.json` em `Documentos\Rockstar Games\GTA V\ModSettings`, e a classe `Acoes` com o nome de cada ação.
- `GTA/Tolk.cs`: P/Invoke do `Tolk.dll`. Só a `Fala` usa.
- `GTA/Core/Fala.cs`: toda fala passa por `Fala.Pedir(texto, prioridade)`. O `ModPrincipal` chama `Fala.Despachar()` uma vez no fim de cada tick: a maior prioridade interrompe, o resto entra na fila, e `Ambiente` só fala com o leitor quieto.
- `GTA/Core/Sons.cs`: toca `.wav` de `scripts\GtaAcessivel\sons\` com NAudio.
- `GTA/Core/Tons.cs`: gera bipes na hora. É a única saída de som dos tons: não abra outra num recurso.
- `GTA/Core/Teclas.cs`: lê "Ctrl+NumPad0", acha a ação de uma tecla e a tecla de uma ação.
- `GTA/Core/Log.cs` e `Caminhos.cs`: log em `ModSettings\gtaAcessivel.log`, e as pastas.
- O resto do `GTA/Core/` está na tabela de "Como o código é escrito".
- `GTA/Radar/`: `Radar.cs` (ciclo), `RadarVarredura.cs`, `RadarBipes.cs` e `RadarConsulta.cs`, mais as classes que só o radar usa.
- `GTA/Piloto/`: `PilotoAutomatico.cs` (ligar, desligar, destino, motivo) e uma classe por jeito de ir, filhas de `JeitoDeIr`. Jeito novo é uma classe e uma linha em `_jeitosDeIr`.
- `GTA/Direcao/`: assistente de direção, um arquivo por assunto (a lista está no topo do `AssistenteDeDirecao.cs`).
- `GTA/Segurancas/`: seguranças e mordomo. `CentralDeSegurancas` recebe as ordens; serviço novo do mordomo é uma classe filha de `ServicoDoMordomo`.
- `GTA/Extras/`: tumulto, aviso de fogo e bebidas.
- `GTA/Combate/`, `GTA/Arredores/` (avisos a pé), `GTA/Funcoes/` (teleporte e criar veículo) e `GTA/Menu/` (menu do mod): um recurso por pasta.
- `GTA/ProtecaoOnline.cs`: percebe a troca pro GTA Online, fala o aviso e grava `ModSettings\gtaAcessivel-online.txt`.
- `Iniciador/`: o `IniciadorGtaAcessivel.exe`, um programa separado do mod que fica na pasta do `GTA5.exe`. Fala ao abrir o jogo (o mod só roda depois que o modo história carrega) e, quando o jogo fecha, explica por voz se foi por causa do Online (lendo a marca acima). Usa os mesmos `GTA/Tolk.cs` e `GTA/Core/Caminhos.cs`.
- `GTA/scripts/`: dados do mod, copiados pra `scripts\GtaAcessivel\`.
- `RecursosExternos/native/`: Tolk e clientes de leitor (fora do Git). `RecursosExternos/sons/`: os `.wav`.
- `docs/planos/`: um arquivo por plano ou etapa. `CHANGELOG.md`: toda mudança visível entra lá.

## Convenções

- Nomes em português (classes, métodos, variáveis, mensagens), sem acento em identificador.
- Fala curta, a informação mais importante primeiro ("Grove Street, Davis" e não "Você está na rua...").
- Teclas no teclado numérico, como no Revo, sempre configuráveis via `Configuracao.Teclas`. Antes de escolher uma, confira se o jogo já usa.
- Natives com `Function.Call(Hash.NOME, ...)`. Prefira a API gerenciada do SHVDN quando ela existir.
- Cada ação e cada tick de recurso protegidos por try/catch que loga e fala o erro (o `ModPrincipal` já faz isso pras ações).
- Mudou algo que o jogador nota? Anote no `CHANGELOG.md` e no README (teclas e configuração).

## Armadilhas

- **Thread:** natives e a `Fala` só na thread do script (tick e eventos de tecla). Callback do NAudio roda em outra thread: lá, nada de native nem `Fala.Pedir`.
- **Sonda (shape test) se perde** se passar um frame sem `Recolher()`. Lance com intervalo, mas recolha todo frame.
- **Tick pesado trava o jogo.** Nada de loop grande, leitura de arquivo ou alocação por frame. Use intervalo (só a cada N ms) pra varreduras.
- **Tolk** é 64 bits e fica na pasta do `GTA5.exe`, não em `scripts`. Sem ele, o mod roda mudo (o log diz).
- **SHVDN 3.6.0** é o do NuGet e é o alvo. O `ScriptHookVDotNet3.dll` nunca vai junto do mod.
- **GTA V Enhanced** não roda Script Hook V. Só Legacy.
- **Script Hook V** quebra a cada atualização do jogo até sair versão nova. "Parou de falar depois de atualizar o jogo" quase sempre é isso.
- **NumLock** desligado transforma NumPad0 em Insert: a tecla do mod não dispara.
- **Antes do modo história carregar, o mod não roda.** O Script Hook V só executa scripts dentro da partida. Tela inicial, escolha de modo e carregamento ficam com o iniciador.
- **No GTA Online o Script Hook V fecha o jogo.** O mod não impede isso e não deve tentar. Ele só avisa.
- `GET_NAME_OF_ZONE` devolve código ("DOWNT"); o nome vem de `Game.GetLocalizedString`.

## Agentes e skills

- `.claude/agents/`: `gta-implementador` (escreve recursos), `gta-revisor` (revisa diff contra estas regras), `pesquisador-natives` (descobre qual native ou API do SHVDN usar, sem escrever código).
- `.claude/skills/`: `novo-recurso`, `nova-tecla`, `usar-native`. Veja `.claude/skills/README.md`.
- `.claude/rules/`: lembretes que carregam quando arquivos específicos são abertos.
