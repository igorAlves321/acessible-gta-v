# acessible-gta-v

Mod para GTA V que torna o jogo acessível.

O objetivo é deixar o modo história do GTA V de PC jogável por pessoas cegas, com fala pelo leitor de tela (NVDA, JAWS etc.) e sons de orientação. O projeto ainda está no começo: por enquanto ele fala quando carrega, diz onde você está e diz a data e a hora do jogo.

## Aprender a jogar

Os arquivos de ajuda ensinam a usar o mod, do começo:

1. [Como funciona](docs/ajuda/1-como-funciona.md): ativar, teclas, controle e as opções.
2. [Cidade e mobilidade](docs/ajuda/2-cidade-e-mobilidade.md): andar, dirigir e achar lugares.
3. [Missões, combate e celular](docs/ajuda/3-missoes-combate-e-celular.md): a história, a luta, o celular e o menu de pausa.

## Aviso importante: só modo história

Não entre no GTA Online com este mod (nem com o Script Hook V) instalado. Mods no online podem dar banimento.

Se alguém entrar no Online por engano, o Script Hook V fecha o jogo sozinho. O mod não consegue impedir isso. O que ele faz é perceber o começo da troca e falar "Atenção: não é possível jogar online com o mod ligado". Se você abriu o jogo pelo iniciador, ele também explica por voz, depois que o jogo fecha, que foi por causa do Online.

Pra não cair na tela de escolha de modo, abra sempre pelo atalho "GTA Acessível": ele desliga essa tela nas configurações do jogo, que vai direto pro modo história.

## Sobre o código

A organização do projeto segue a do gta11y-revo, pra quem conhece ele se achar aqui. Mas todo o código deste repositório foi escrito do zero: ele não usa código do GTA11y nem do gta11y-revo, que só serviram de referência de ideias, de organização e de quais funções do jogo existem.

## Requisitos

- **GTA V Legacy de PC** (Steam, Epic ou Rockstar). A versão Enhanced ainda não é suportada pelo Script Hook V.
- **Script Hook V**, de Alexander Blade (`ScriptHookV.dll` e `dinput8.dll`), na versão que bate com a do seu jogo.
- **Script Hook V .NET (SHVDN) v3**, com a pasta `scripts` criada dentro da pasta do jogo.
- **.NET Framework 4.8** no Windows (já vem no Windows 10 e 11 atualizados).
- **Tolk**, na versão de 64 bits: `Tolk.dll` e `nvdaControllerClient64.dll` (e, se usar JAWS, `SAAPI64.dll`).

## Instalar pelo instalador

O jeito mais fácil: baixe o `InstaladorGtaAcessivel.exe` na [página de versões](https://github.com/igorAlves321/acessible-gta-v/releases) e abra ele. O Windows pergunta se ele pode fazer alterações (a pasta do jogo fica em Arquivos de Programas); responda Sim.

Ele fala tudo pelo console, que o leitor de tela lê:

1. Acha a pasta do GTA V sozinho: a da Steam (em qualquer biblioteca), a do launcher da Rockstar ou a da Epic. Se não achar, pede pra você digitar ou colar a pasta. Se só achar o GTA V Enhanced, avisa que o mod não funciona nele e não instala nada.
2. Copia o mod, o iniciador e o Tolk pra pasta do jogo, por cima de uma versão antiga. A sua configuração não é apagada.
3. Cria o atalho "GTA Acessível" na área de trabalho, que abre o jogo pelo iniciador.
4. Se faltar o Script Hook V .NET, instala a versão que vem dentro dele, sem precisar de internet, já com o F11 pra recarregar o mod.
5. Se faltar o Script Hook V, ou se o seu for mais antigo, instala o que vem dentro dele, com autorização do autor, Alexander Blade. Não abre página nenhuma nem precisa de internet.

Rodar o instalador de novo é seguro: ele troca o mod pela versão dele e só instala o que falta.

Se aparecer "o arquivo está em uso", feche o jogo e o iniciador e rode o instalador de novo.

Pra instalar à mão, o zip da mesma página tem os mesmos arquivos, e a seção "Onde colocar os arquivos" abaixo diz onde vai cada um.

## Atualizar o mod

Uns 30 segundos depois do jogo carregar, o mod procura versão nova no GitHub. Se tiver, ele fala "Tem versão nova do GTA Acessível" e o número. Pra instalar, no menu do mod, em **Configurações**, escolha **Atualizar o mod** (no foco ele diz a versão que você tem). Ele baixa e troca os arquivos com o jogo aberto, e no fim diz "Aperte F11 pra recarregar o mod" (ou, se o Script Hook V .NET não tiver tecla de recarregar, pra fechar e abrir o jogo). O atualizador é parte do mod, então ele se atualiza junto.

Se a pasta do jogo não deixar escrever (pode acontecer na Epic e na Rockstar, que instalam em Arquivos de Programas), ele avisa: aí é só rodar o instalador da versão nova. "Procurar versão nova ao carregar", no mesmo menu, desliga o aviso. Ele só pergunta a versão ao GitHub, sem mandar nada seu.

## Como compilar

Precisa do .NET SDK 8 ou mais novo. Compila no Windows e também no Linux.

```
dotnet build -c Release
```

O resultado fica em `GTA/bin/Release/`. O instalador fica em `Instalador/bin/Release/InstaladorGtaAcessivel.exe`, já com o mod, o iniciador e o Tolk dentro (o Tolk só entra se as DLLs estiverem em `RecursosExternos/native/`; sem elas, o build avisa). O Script Hook V .NET entra do mesmo jeito, de `RecursosExternos/shvdn/`, e o Script Hook V, de `RecursosExternos/scripthook/`.

Se a pasta `scripts` do seu jogo existir, o build já copia o mod pra lá. O caminho padrão é o da Steam. Se o seu for outro, passe ele assim:

```
dotnet build -c Release -p:PastaScriptsGta="D:\Jogos\Grand Theft Auto V\scripts"
```

Ou mude a propriedade `PastaScriptsGta` no `GTA/GtaAcessivel.csproj`.

### Publicar uma versão

A versão de todos os programas fica no `Directory.Build.props`. Pra publicar uma nova, com a árvore limpa e a main igual à do GitHub:

```
powershell -ExecutionPolicy Bypass -File ferramentas\publicar-versao.ps1 -Versao 0.2.0 -Teste
```

O script muda a versão, compila, monta o zip em `dist\`, faz o commit e a etiqueta, manda pro GitHub e cria a versão com o instalador e o zip. Sem `-Teste`, ela sai como versão normal. Com `-SoMontar`, só monta os arquivos, sem publicar. Precisa do `gh` logado e do Tolk em `RecursosExternos/native/` e do Script Hook V .NET em `RecursosExternos/shvdn/` e do Script Hook V em `RecursosExternos/scripthook/`. Os textos do leia-me e da página da versão ficam em `ferramentas/versao/`. É essa versão que o atualizador de dentro do mod acha.

## Onde colocar os arquivos

Na pasta do GTA V (onde fica o `GTA5.exe`):

- `Tolk.dll`
- `nvdaControllerClient64.dll`
- `SAAPI64.dll` (só se usar JAWS)

Se você colocar essas DLLs em `RecursosExternos/native/`, o build deixa uma cópia em `GTA/bin/Release/native/`, mas elas não vão pro Git.

Na pasta `scripts`, dentro da pasta do GTA V (o build faz isso sozinho se achar a pasta):

- `GtaAcessivel.dll`
- `Newtonsoft.Json.dll`
- todos os `NAudio*.dll`
- `Microsoft.Win32.Registry.dll`, `System.Security.AccessControl.dll` e `System.Security.Principal.Windows.dll`
- a pasta `GtaAcessivel`, quando tiver sons ou dados

Também na pasta do GTA V, se quiser o iniciador falando:

- `IniciadorGtaAcessivel.exe` e `IniciadorGtaAcessivel.exe.config`, de `Iniciador/bin/Release/`

Não copie o `ScriptHookVDotNet3.dll` do build: ele já vem com o SHVDN instalado no jogo.

A configuração e o log ficam em `Documentos\Rockstar Games\GTA V\ModSettings`:

- `gtaAcessivel.json`: a configuração e as teclas. É criado na primeira vez que o mod carrega.
- `gtaAcessivel.log`: o registro do que o mod fez, útil pra achar erros. Recomeça a cada vez que o jogo abre.
- `gtaAcessivel-piloto.log`: o diário do piloto automático: o que ele viu mudar (estrelas, objetivo, destino, alvo), o modo que escolheu e por quê. Quando o piloto fizer algo estranho numa missão, é o arquivo pra mandar. Recomeça a cada vez que o jogo abre.

## Abrir o jogo pelo iniciador

O mod só começa a rodar quando o modo história termina de carregar. Antes disso, na tela inicial e no carregamento, ele fica mudo, porque o Script Hook V ainda não está rodando scripts.

Pra cobrir essa parte existe o `IniciadorGtaAcessivel.exe`. Abra o jogo por ele, em vez do atalho normal:

1. Ele fala "Abrindo o GTA V" e abre o jogo (pela Steam, ou pelo `PlayGTAV.exe` na Epic e na Rockstar).
2. Ele espera o jogo fechar, sem janela.
3. Quando o jogo fecha, ele fala "O GTA V fechou". Se o mod tiver percebido a troca pro Online, ele explica que foi por isso.

Ele também abre o jogo sem o BattlEye, com a opção `-nobattleye` da própria Rockstar: com o BattlEye ligado, o Script Hook V não carrega e o mod fica mudo. Isso vale só pro jogo aberto pelo iniciador, e sem o BattlEye não dá pra entrar no GTA Online. Se o BattlEye abrir mesmo assim, ele avisa por voz.

Ele não lê a tela inicial do jogo: isso ninguém de fora do jogo consegue ler.

## Teclas

As teclas seguem o teclado numérico, como no gta11y-revo. O NumLock precisa estar ligado. Ctrl+NumPad 1, 8, 9 e Menos mudam com a situação: a ideia da tecla é a mesma, e o que ela faz depende de onde você está.

| Tecla | O que faz |
|---|---|
| NumPad 0 | Fala a rua, o cruzamento (se houver), o bairro e quanto dinheiro você tem |
| Ctrl+NumPad 0 | Fala a hora e a data do jogo |
| Ctrl+NumPad 2 | Liga e desliga todas as teclas do mod |
| Ctrl+Shift+NumPad 0 | Recarrega a configuração sem fechar o jogo |
| F11 | Recarrega o mod inteiro sem fechar o jogo (é do Script Hook V .NET, veja abaixo) |
| NumPad 4 | Lista os veículos por perto |
| NumPad 5 | Lista as portas e portões por perto |
| NumPad 6 | Lista as pessoas por perto |
| NumPad 8 | Lista os objetos por perto |
| Ctrl+NumPad 5 | Liga e desliga a leitura das legendas do jogo |
| Ctrl+NumPad ponto | Diz onde fica o alvo do objetivo da missão, pra que lado e com que tecla andar |
| Ctrl+NumPad 1 | Na tela de falha de missão, repete o motivo e as opções com a tecla de cada uma. Numa missão com minigame (ioga, tortura, hacking...), um toque explica como ele funciona, e dois toques ligam e desligam o eco dos analógicos (diz pra onde cada analógico aponta e quando os dois gatilhos são apertados) |
| Ctrl+NumPad 3 | Quanto tempo falta, pelo prazo escrito no objetivo ou na ajuda da missão |
| Ctrl+NumPad 4 | Leva o veículo em que você dirige pra rua mais perto, na faixa da direita, virado no sentido do trânsito e parado |
| Ctrl+NumPad 6 | Um toque: quem está te vendo ou desconfiando. Dois toques: o aviso de quem te vê fica ligado também de pé |
| Ctrl+NumPad 7 | Liga e desliga o piloto que segue de longe quem você escolheu com NumPad Mais (carro, a pé ou helicóptero) |
| Ctrl+NumPad 8 | O que tem por aí. Nas câmeras de olhar (celular, luneta, câmera da missão), a pé e no carro, a vista da câmera: um toque diz o que está no centro da tela, dois toques o que aparece na tela, segurar liga e desliga os tons de guia. Voando ou de paraquedas: um toque fala a altura do chão e onde está o alvo (distância, direção, lado, se está acima ou abaixo e, se ele anda, se você chega perto), dois toques ligam e desligam os tons de voo. Debaixo d'água: um toque diz profundidade, fundo, ar e onde fica o alvo, dois toques ligam o bipe até o alvo |
| Ctrl+NumPad 9 | Precisão. Pilotando avião ou helicóptero, ou de paraquedas: a manobra de precisão do momento, pairar sobre o alvo (helicóptero), engatar ou soltar a carga (Cargobob), encostar no avião alvo (avião) ou pouso guiado (paraquedas); aperte de novo pra cancelar. Fora disso, inclusive de passageiro: troca no que a mira presa segura, pessoas, veículos ou objetos |
| NumPad asterisco | Liga e desliga o piloto automático: a pé, de carro, helicóptero, avião ou barco |
| Seta direita / esquerda | Com o piloto ligado: mais rápido ou mais devagar (a pé: andar, correr ou correr no máximo) |
| Seta pra cima / pra baixo | Com o piloto de helicóptero ou avião ligado: mais alto ou mais baixo, 20 metros por toque |
| NumPad Mais | Vai pro próximo marcador do mapa (do mais perto pro mais longe): fala nome, distância e direção, marca o waypoint nele e liga o bipe até ele |
| NumPad Menos | Mesmo que o NumPad Mais, mas volta pro marcador anterior |
| Ctrl+NumPad Mais | Guia de manobra: liga no alvo da missão e diz onde ele está. Ligado, um toque repete onde ele está com a tecla do que fazer, e dois toques desligam |
| Ctrl+NumPad Menos | Num menu de loja (armas, roupas, máscaras, barbeiro, tatuagem, oficina), repete o título, a linha escolhida, a descrição e os botões. Fora da loja, guia de manobra: passa pro próximo alvo (marcador, waypoint, trem, veículo andando à frente) |
| NumPad ponto, um toque | Fala pra onde você está virado (norte, nordeste...) |
| NumPad ponto, dois toques | Liga ou desliga o bipe do alvo. Ao ligar, volta pro último marcador seguido; se ele sumiu ou você marcou outro waypoint, guia até o waypoint. Sem waypoint, guia até o marcador mais perto |
| Ctrl+NumPad asterisco | Troca o modo do assistente de direção: Desligado, Assistivo, Completo, Guiado |
| Esc, P ou Start do controle | Abre o menu de pausa, com o tempo do jogo quase parado e o mod lendo (com o celular na mão, não abre) |
| NumPad Barra (/) | Um toque: o que tem em volta. Dois toques: o que tem à frente. Segurar: onde estou |
| Ctrl+NumPad Barra | Liga e desliga o radar de bipes |
| NumPad 7 / 9 | Menu do mod: menu anterior ou próximo |
| NumPad 1 / 3 | Menu do mod: item anterior ou próximo |
| No controle, segurar R3 e apertar R1 | Abre e fecha o menu do mod: direcional anda, A escolhe, B fecha |
| NumPad 2 | Menu do mod: escolhe o item. Comando é executado; valor passa a ser acompanhado, ou para de ser |

Pra usar o F11, abra o `ScriptHookVDotNet.ini`, na pasta do GTA V, e troque `ReloadKeyBinding=None` por `ReloadKeyBinding=F11`. Serve pra testar uma versão nova do mod: copie o `GtaAcessivel.dll` pra pasta `scripts` com o jogo aberto, aperte F11 e espere o "GTA Acessível carregado".

As listas vão do mais perto pro mais longe. Cada item diz o que é, a distância em metros e a direção na bússola, e a altura quando está 2 metros ou mais acima ou abaixo de você. O nome do veículo vem do próprio jogo. Pessoas da história são ditas pelo nome (Michael, Lamar, Amanda...), e as outras pelo tipo (Homem, Mulher, Policial...). Objetos ainda não têm nome, só o tamanho. Se tiver mais itens que o limite, a lista termina com "e mais 3".

O bipe é um sininho, o mesmo pra pessoa, lugar, marcador e waypoint. Ele sai do lado em que o alvo está e fica mais rápido e mais agudo quanto mais perto: 1 por segundo a 60 metros ou mais, uns 5 por segundo a 3 metros. A pé, o lado segue a câmera: com o som no meio, ande pra frente. Abafado, sem o brilho, o alvo está atrás. A uns 10 metros do waypoint, ou 4 do marcador, toca o som de chegada, o mod fala que você chegou e o bipe desliga. Seguindo uma pessoa a pé, ele não desliga: cala enquanto você está junto dela e volta quando ela passa de 6 metros. Dirigindo, ele também fala as curvas da rota do GPS do jogo.

### Menu do mod

O menu do mod só existe na fala: não abre nada na tela, não pausa o jogo e funciona a qualquer hora. Cada item é lido na hora, e o menu lembra onde você parou.

- **Comandos:** o que no teclado tem tecla própria, como piloto automático, onde estou e listas. Serve pra quem joga pelo controle.
- **Jogador:** vida, colete, procurado (estrelas, se a polícia perdeu você de vista e se as estrelas estão quase sumindo), arma, munição, situação (a pé, nadando, caindo, em cobertura...), habilidade especial (em uso, cheia ou não) e dinheiro.
- **Veículo:** velocidade, nome, motor, lataria, tanque, pneus furados, posição (no chão, no ar, de cabeça pra baixo), faróis, passageiros, altura do chão e trem de pouso. A pé, diz "sem veículo".
- **Mundo:** lugar, pra onde você está virado, hora, data, clima, próximo clima e quadros por segundo.
- **Navegação:** destino (o marcador que o bipe segue ou o waypoint), distância pela rua, tempo até lá na velocidade de agora (de avião ou barco, em linha reta), próxima curva do GPS, rua, rumo em graus ("45 graus, nordeste") e altitude acima do mar.
- **Aeronave:** os instrumentos de voo. Altitude acima do mar, altura do chão, velocidade, subida ou descida por segundo, rumo em graus, nariz pra cima ou pra baixo, inclinação lateral, trem de pouso, motor, rotores (helicóptero), destino com o rumo até ele ("rumo 45 graus", pra comparar com o seu) e tempo até lá. Acompanhe a altura do chão na hora de pousar. Fora de avião ou helicóptero, cada item diz isso.
- **Combate**, **Avisos a pé** e **Direção:** consulta e liga ou desliga cada aviso (veja as partes deles abaixo).
- **Piloto:** estacionar na vaga mais perto, engatar o reboque mais perto, pousar o avião, o que o piloto resolve sozinho e por onde ele passa (veja a parte do piloto automático abaixo).
- **Voo de precisão:** situação, tons de voo e volume, pairar sobre o alvo e a altura dele, engatar com o gancho, soltar a carga, baixar ou recolher o gancho, encostar no avião alvo, pouso guiado de paraquedas, aviso pra abrir o paraquedas e a altura dele (veja a parte do voo de precisão abaixo).
- **Voos:** voo de avião até o waypoint ou entre as pistas, táxi de helicóptero, quem pilota, situação do voo e cancelar (veja a parte dos voos abaixo).
- **Teleporte:** leva você, com o veículo se estiver dirigindo, pro waypoint, pro marcador que está seguindo (ou o mais perto) e pro lugar mais perto de cada tipo, como casa, loja de armas, oficina e hospital. Se não achar chão seguro, volta pra onde você estava. Teleportar no meio de uma missão pode atrapalhar a missão.
- **Criar veículo:** escolha uma categoria com NumPad 2, ande nos modelos com NumPad 1 e 3 e crie com NumPad 2. O veículo aparece perto de você, e o mod diz de que lado. "Voltar às categorias" é o último item. O mod guarda até 5 veículos criados e apaga o mais antigo. Depois das categorias vêm duas opções: "Entrar no veículo criado" (vem ligada) põe você no banco do motorista assim que ele aparece ("Adder criado. Você está no banco do motorista."), e "Mordomo traz o veículo" (vem desligada) faz o modelo escolhido vir dirigido pelo mordomo até a rua mais perto, como no "Mordomo, traga um carro novo" (precisa do mordomo; só carro, moto ou caminhão).
- **Legendas:** liga e desliga a leitura das legendas, dos objetivos e das caixas de ajuda, e os avisos de fim de missão, morte e prisão, e repete a última legenda lida (veja a parte dela abaixo).
- **Configurações:** as opções gerais, que antes só mudavam no arquivo: leitor do menu de pausa e do celular, sons dos menus, anunciar ao carregar, voz do Windows sem leitor de tela, posição no menu de pausa, menu pelo controle, raio das listas (10 a 100 metros), limite das listas (5 a 30 itens), detalhes nas listas, detalhe do radar (1 a 3), radar só no caminho à frente, alcance do radar a pé (4 a 15 metros), volume geral dos bipes (25 a 100%), volume do radar (10 a 100%) e curva a curva. Numa opção de número, NumPad 2 passa pro próximo valor e, depois do maior, volta pro menor. Tudo é gravado na hora. "Menu pelo controle" só desliga pelo teclado: pelo próprio controle o mod recusa, porque depois ele não abriria mais o menu.
- **Seguranças:** chamar e comandar seguranças, e o mordomo, que traz um veículo ou dirige pra você (veja a parte deles abaixo).
- **Opções apelativas:** o que deixa o jogo fácil demais, tudo desligado de fábrica: munição infinita, veículo indestrutível (o veículo em que você está, de motorista ou passageiro, não perde vida com batida, golpe, tiro, fogo ou explosão, não fura pneu e não quebra roda (a lataria ainda pode amassar por fora); ao descer ou trocar de veículo, o anterior volta a ser como era, menos a roda, que volta sempre a poder quebrar; morte, prisão, troca de personagem, cena e missão põem a proteção em pausa, com aviso, e ela volta sozinha depois), jogador invencível e polícia ignora você. O piloto nunca liga nenhuma delas.
- **Extras:** começar e parar um tumulto, ver a situação dele, achar e apagar fogo, e ligar os incêndios florestais (veja a parte deles abaixo).
- **Comer, beber e fumar:** um cardápio por grupo, o nível da bebedeira e da cannabis, e cortar os efeitos (veja a parte dele abaixo).
- **Funções:** reparar e desvirar o veículo, levar o carro pra rua (o mesmo do Ctrl+NumPad 4: põe o carro, a moto ou o caminhão em que você dirige na faixa da direita da rua mais perto, a até uns 75 metros, virado no sentido do trânsito e parado, e diz a rua e o sentido; recusa no ar, andando, com reboque, de passageiro e com o piloto automático ligado), rádio sempre desligado (vem desligada: ligada, o mod desliga o rádio de todo veículo em que você está, mesmo de passageiro, nos primeiros segundos depois que o motor liga, toda vez que ele liga; depois disso, se você ligar o rádio, ele fica), encher vida e colete, subir e baixar o nível de procurado, marcar waypoint onde você está, explodir os veículos a até 30 metros (menos o seu, os dos seguranças, os de missão e os a menos de 10 metros de você, da sua equipe ou de um veículo que não explode; fora de missão).

Andar e escolher tocam os sons dos menus do jogo. Desligue em "Sons dos menus", no menu **Configurações**.

**No controle do Xbox,** segure o R3 (analógico direito) e aperte o R1 (RB) pra abrir. O direcional anda: cima e baixo nos itens, lados nos menus. A escolhe e B fecha. Com ele aberto, você continua andando, olhando, mirando, atirando e dirigindo, e os outros botões ficam pro menu.

Num item de valor, NumPad 2 **acompanha** o item: ele passa a ser falado sozinho quando muda, no máximo a cada 3 segundos. Dá pra acompanhar vários. Ex.: acompanhe Vida e ela é falada quando você se machuca; acompanhe Lugar e o mod fala cada rua nova. Aperte de novo no mesmo item pra parar. A lista de acompanhados zera quando o jogo fecha.

### Combate

O mod avisa quando aparece inimigo, quantos são e onde está o mais próximo, e diz quando o perigo acabou. Cada inimigo próximo bipa do lado dele: um som áspero que despenca, mais grave se ele está atrás de você. Com a arma apontada, o mod diz quem está na mira e se morreu.

Estalo agudo é acerto, estalo com uma nota mais aguda é tiro na cabeça, e três notas descendo é morte. Só tocam quando foi você.

Ao trocar de arma, ele fala o nome e a munição, e avisa pente baixo, pente vazio e fim da munição. Com a roda de armas aberta (segurando LB, ou Tab no teclado), diz cada arma em que você para. Em tiroteio de missão, troca sozinho pela arma melhor pra distância do inimigo, ou quando a munição acaba, mas respeita a que você escolheu.

No menu "Combate" você consulta os inimigos e liga ou desliga cada aviso. "Prender a mira no inimigo" vem ligado: segurar o botão de mirar vira a mira pro inimigo visível mais perto do centro. Desligue no menu se quiser mirar sozinho. Em missão, "Travar a mira no alvo da missão", também ligado, vale mesmo com esse desligado: a mira vai primeiro em quem está de vermelho no mapa e, sem pessoa pra mirar, no veículo ou objeto marcado. Se o alvo está atrás de você ou escondido, o mod diz onde ele está. Funciona com arma de fogo, a pé e sentado num veículo (veja abaixo). "Tom da inclinação da mira", que vem desligado, toca um bipe curto mirando a pé cada vez que a câmera sobe ou desce uns 10 graus: mais agudo pra cima, mais grave pra baixo, e a nota do meio no horizonte.

No menu "Opções apelativas" ficam três ajudas pra luta, desligadas de fábrica: "Munição infinita", "Jogador invencível" e "Polícia ignora você" (a estrela de procurado some assim que aparece). Elas continuam depois de morrer e de trocar de personagem, e são desfeitas ao desligar.

Com a mira presa, dê um puxão rápido no mouse (ou no analógico direito) pra trocar a parte do corpo mirada: pra esquerda sobe, pra direita desce, dando a volta. As partes são cabeça, peito, barriga e pernas, e o mod fala o nome com um bipe mais agudo quanto mais alto. Começa no peito, e a escolha vale pros próximos alvos. Se um carro esconde a parte escolhida, a mira vai pro peito ou pra cabeça até ela aparecer, e o mod diz onde está mirando ("Pernas, atrás de um veículo. Mirando: peito."). Dá pra desligar no menu com "Trocar a parte do corpo mirada".

**Mira presa em veículo e objeto.** **Ctrl+NumPad 9** troca no que a mira presa segura (pilotando avião ou helicóptero, ou de paraquedas, essa tecla é do voo de precisão), e o mod diz: "Mira presa em veículos." São três: pessoas (o de sempre), veículos e objetos. Também dá pra trocar em "Alvo da mira presa", no menu "Combate" e no "Comandos".

- **Veículos:** os que têm inimigo dentro, ou que a missão marcou de vermelho no mapa, até 250 metros, como o helicóptero da polícia. A mira começa no meio do veículo. O puxão pros lados troca a parte: motorista (piloto, na aeronave), rotor de trás (só helicóptero), meio do veículo, motor e pneus. Nos pneus, vai pro pneu inteiro mais perto de você. Com a mira presa, o mod avisa "Pneu furado.", "Piloto sem vida.", "Veículo com 50% de saúde." (a cada quarto que cai) e "Veículo destruído.".
- **Objetos:** o que a missão marcou no mapa até 80 metros (o alarme do banco, por exemplo), as vitrines da joalheria e pontos marcados de vermelho no chão até 50 metros, sem nada em cima. Diz "Acertou o objeto." no primeiro tiro que pega, e "O marcador do alvo sumiu." quando a missão tira o marcador.
- **Trocar de alvo:** com a mira presa num veículo ou objeto, um puxão pra cima vai pro próximo alvo à vista, pela distância, e pra baixo volta.
- **Sem alvo:** mirando sem nada à vista, o mod diz uma vez "Nenhum veículo inimigo à vista." (ou objeto). Na mira de pessoas, sem ninguém à vista e com veículo inimigo por perto, ele lembra de trocar o alvo (no máximo a cada 30 segundos).

**Mira presa de dentro do veículo.** Sentado num veículo, segure o botão de mirar do veículo: a mira presa vale pra arma pela janela (de motorista ou passageiro) e pra arma fixa, como a metralhadora da porta de um helicóptero ou a antiaérea. Pilotando avião ou helicóptero, não, porque ali a arma aponta pra onde a aeronave aponta. Se a arma tem uma câmera própria, o mod avisa uma vez por veículo que a mira presa não funciona nela. "Prender a mira de dentro do veículo", no menu "Combate", liga e desliga (vem ligado, mas só vale com "Prender a mira no inimigo" ligado).

Numa luta a pé, o mod aponta onde se proteger: uma parede, mureta ou carro que deixe o inimigo mais perto do outro lado e esconda o corpo inteiro (poste e ponta de muro estreita não contam). O mod diz "Proteção à esquerda, 6 metros." e repete quando ela muda de lugar ou enquanto você anda até ela. Chegando perto o bastante pra encostar, toca o som de chegada e diz o botão: "Proteção. Aperte RB." Ele fica quieto quando você já está numa cobertura ou num veículo. No menu "Combate", "Cobertura mais próxima" repete onde ela está, e "Aviso de cobertura" liga e desliga.

### Avisos a pé

Andando a pé, o mod avisa sozinho:

- **Queda ou barranco à frente**, com a altura aproximada da queda e um tom que despenca.
- **Água funda à frente**, com um tom grave.
- **Veículo vindo na sua direção**, com o lado e duas notas que sobem.
- **Lugar fechado e escada de mão**, quando você entra e sai.
- **Profundidade**, mergulhando: "4 metros de profundidade" a cada 2 metros, e "Na superfície" quando você volta.
- **Ladeira**, andando: "Subida", "Descida", "Subida íngreme", "Descida íngreme" e "Chão plano" quando volta ao plano. Escada também conta.
- **Portas e itens de pegar por perto.** Os itens vêm ligados; as portas, desligadas, porque na cidade elas não param de aparecer (o NumPad 5 lista as portas quando você quiser). Arma no chão é dita pelo nome; vida, colete, dinheiro, munição e pacote, pelo tipo ("Colete pra pegar, 4 metros, à esquerda"). Item que o mod não reconhece é "Item pra pegar".
- **Bipe até o item**, ligado de fábrica: um bipe curto, diferente do sininho do objetivo, guia até o item de pegar mais perto, a até 20 metros. Ele toca do lado do fone em que o item está, fica mais grave quando o item está atrás e repete mais rápido conforme você chega. A 2 metros, e na sua altura, o mod diz o item ("Colete aqui.") e o bipe para. Ele fica no mesmo item até você pegar ou se afastar, e só troca se outro estiver uns 3 metros mais perto. Enquanto o bipe do objetivo toca, o do item fica calado e o mod só diz o nome.
- **Lugares úteis**, ao passar a 40 metros: casa, loja de armas, hospital, delegacia, lojas, oficina, garagem e os outros do menu "Teleporte". Fala o nome, a distância e o lado, uma vez cada, sem interromper o leitor.

Dirigindo, ele avisa o veículo que vem rápido de lado ou de trás e vai bater no seu, com o lado: "Veículo vindo, à esquerda." O que vem pela frente fica com o assistente de direção, e quem freia a tempo de parar atrás de você não conta. Liga e desliga em "Trânsito dirigindo".

No veículo, ele avisa também quando a lataria, o motor ou o tanque cai abaixo de 75%, 50%, 25% e 10% ("Motor, 48%."). E, a pé ou no veículo, com estrela de procurado, diz quantos policiais e helicópteros da polícia estão por perto quando o número muda ("4 policiais por perto. 1 helicóptero da polícia.").

Ligue ou desligue cada um no menu "Avisos a pé".

### Seguranças e mordomo

No menu "Seguranças" você chama até 3 seguranças (dá pra mudar no item "Limite de seguranças", até 7, ou até 6 com "Ficar em missões" ligado). Eles seguem você, entram no carro e defendem você. O primeiro é o mordomo: ele traz seu último veículo ou um carro novo, avisa quando sai e quando chega, com a distância e o lado, e buzina. Com você num veículo parado, ele também pega o volante e leva você até o waypoint.

Com "Vão até o waypoint", eles correm até o waypoint, se ele estiver a até 300 metros, e ficam de guarda lá; cada um avisa quando chega. "Me sigam" chama de volta.

"Ataquem o alvo" manda todos atacarem quem você mirou por último (vale por 15 segundos depois de soltar a mira) ou, sem ninguém mirado, o inimigo mais perto. Policial só é atacado se você mirou nele. "Cessar fogo" faz todos pararem de atirar e voltarem a seguir você; eles voltam a defender na próxima ordem ou depois de uns 10 segundos sem inimigo, e o mod avisa.

No mesmo menu você escolhe a roupa, a arma, a formação em que eles andam atrás de você (solta, em círculo ou em linha) e o colete com que eles chegam. A arma e a formação mudam na hora; a roupa vale pra quem você chamar depois.

"Estilo de combate" muda o jeito de lutar, na hora: equilibrado (o de fábrica, o do próprio jogo), agressivo (avançam e chegam perto do inimigo), defensivo (ficam na cobertura), de longe (atiram sem se aproximar) ou colado em mim (lutam sem sair de perto de você, enquanto seguem você). "Seguranças invencíveis", desligada de fábrica, faz nada ferir nenhum deles.

Longe de um carro, escolha "Mordomo, venha me buscar de carro": ele vem com um carro novo até a rua mais perto de você, buzina e diz onde parou. Chegue a uns 6 metros e você entra sozinho, de passageiro. Com um waypoint marcado, ele leva você até lá.

Em lugar aberto, "Mordomo, venha me buscar de helicóptero" faz ele pousar perto de você, a pelo menos 15 metros; chegue a uns 12 metros e você entra. Com waypoint, ele voa até lá e pousa perto. Mandar parar no ar faz ele pousar antes.

Nadando, "Mordomo, venha me buscar de barco" traz um bote até você. Ele leva você até a água mais perto do waypoint ou, sem waypoint, da margem mais perto, e desce: o leme fica com você.

Pra achar o mordomo, use o "Bipe do mordomo" (vem ligado): um bipe curto, que sobe de nota, sai do lado em que ele está. Quanto mais perto, mais rápido; atrás de você, mais grave. Com você no mesmo veículo que ele, o bipe fica quieto.

Com ou sem seguranças, o mod avisa quem sacou arma de fogo a até 30 metros, antes de atirar: "Arma à vista: Homem, 12 metros, à direita". Companheiros de missão não contam, nem a polícia quando você está procurado. Desliga em "Avisar pessoa armada", no mesmo menu.

O item "Equipe" diz onde cada um está e quanta vida tem. Na luta, o mod avisa quando a vida de um deles cai pra três quartos, metade e um quarto ("Segurança 2, metade da vida"); desliga em "Avisar vida dos seguranças". Os seguranças vão embora se você morre, é preso, troca de personagem ou começa uma missão. A opção "Ficar em missões" muda o caso das missões. O carro novo que o mordomo trouxe some junto com ele, a não ser que você esteja dentro.

O radar bipa os seguranças como pessoas, porque eles ocupam espaço de verdade.

### Extras

**Tumulto:** as pessoas da rua brigam entre si, em quatro fases que sobem em cinco minutos. Você não é alvo. Se alguém se virar contra você, o mod avisa e tira essa pessoa da briga. Para sozinho se você morrer, for preso, trocar de personagem ou entrar numa cena ou missão.

Durante o tumulto, tiro a até 60 metros toca dois estalos agudos do lado de onde veio, no volume dos sons do combate, e o mod diz quem atirou e onde ("Tiros: Policial, 20 metros, à esquerda"). Antes do primeiro tiro, quem saca arma de fogo a até 25 metros também é avisado: "Alguém sacou arma: Homem, 12 metros, à esquerda." Quem já estava armado quando o tumulto começou não é avisado, e os policiais que vêm pelo tumulto também não (os tiros deles, sim).

"Alarmes de carro no tumulto", ligado de fábrica: a partir da fase das primeiras brigas, de 15 em 15 segundos no máximo, o alarme de um carro parado e vazio dispara entre 25 e 70 metros de você, nunca mais de 3 tocando ao mesmo tempo. Não é fala: é o som da rua em confusão, que diz pra que lado ela está. Carro de missão, de polícia e o último que você usou ficam de fora. Ao parar o tumulto ou desligar a opção, os alarmes que o mod disparou calam, e cada carro volta a ter o alarme armado ou não, como era.

"Comentário do tumulto": desligado, breve (o padrão) ou detalhado. Desligado, o mod não fala fases, brigas, novidades nem a polícia do tumulto (chamada, chegada e prisões); fica só o que é perigo pra você (tiros, arma sacada, quem se vira contra você, a proteção e "Você está procurado") e a falha da chamada da polícia. Breve fala as fases, as brigas novas e, quando os números mudam, uma novidade curta com o leitor quieto, com pelo menos 40 segundos entre uma e outra: "Novidade no tumulto: 2 pessoas no chão, 3 brigas em andamento." Detalhado põe na novidade quantos têm arma de fogo e onde está a briga mais próxima: "Novidade no tumulto: 2 pessoas no chão, 3 brigas em andamento, 1 com arma de fogo, a mais próxima: Homem, 12 metros, à esquerda."

"Quem briga", no menu "Extras", escolhe quem entra nas brigas: só civis (o padrão), civis e gangues, civis e polícia, ou todos. Gente comum armada nunca entra; gangue e polícia podem estar armadas, e policial não briga com policial.

"Intensidade do tumulto": mais calma (o padrão, como antes) ou multidão empenhada, com metade a mais de brigas em cada fase e cada um indo pra cima do outro, de perto. Em qualquer uma, quem está no tumulto não atira às cegas de trás de cobertura.

"Polícia no tumulto": nenhuma (o padrão), vem ao local ou prende brigões. A partir da fase das primeiras brigas, o mod chama viaturas pelo despacho do próprio jogo, pra perto da briga mais próxima, mas sempre a pelo menos 30 metros de você, e diz pra onde elas vão e quando a primeira chega. Em "prende brigões", um policial a pé por perto aborda um brigão de cada vez pra prender: o mod diz quem e onde ("Polícia abordando um brigão: ..."), e "Brigão preso." só quando o jogo confirma as algemas; se não der em 30 segundos, diz que a polícia desistiu.

Se você ganhar estrela durante o tumulto, a polícia é sua: as brigas contra policiais acabam, quem brigava com eles foge, nenhum policial entra em briga nova, e a chamada e as prisões do tumulto param. Se a polícia tem papel no tumulto, o mod avisa: "Você está procurado: a multidão recuou da polícia." Quando as estrelas somem, tudo volta.

"Situação do tumulto" diz a fase, quantas pessoas estão brigando, quanto falta pra próxima fase e o que a polícia está fazendo: "fase 2 de 4, primeiras brigas, 4 pessoas brigando, próxima fase em cerca de 2 minutos, polícia a caminho".

Proteção: o tumulto se desliga sozinho e diz por quê se gente dele atacar você 3 vezes em um minuto, se a sua vida cair pra 30% ou menos (e abaixo do que era no começo), ou se ele travar o jogo (3 engasgos em 30 segundos). Um erro no tumulto também desliga tudo e é falado.

**Fogo:** o mod avisa fogo por perto, com lado e distância, e quando você ou o seu veículo está queimando. Três estalos graves tocam do lado do fogo. "Apagar fogo em volta" apaga tudo em 30 metros. O aviso pode ser desligado no menu.

**Incêndios florestais:** vem desligado. Ligado no menu, de vez em quando começa um incêndio no mato, no campo e longe da cidade, e o mod diz onde: "Incêndio no mato, 250 metros a noroeste". Ele cresce aos poucos, nunca em cima de você, e se apaga sozinho depois de uns 4 minutos. "Incêndio mais perto" diz onde ele está. Perto dele, o aviso de fogo guia, e "Apagar fogo em volta" funciona nele. Some se você se afastar muito, morrer, for preso, trocar de personagem ou entrar numa cena ou missão.

"Fogo perto vira incêndio", também desligado de fábrica: um fogo de verdade a até 150 metros de você, que o mod não acendeu (um molotov, um carro pegando fogo, uma explosão) e que dure uns 3 segundos, vira um incêndio no mato se tiver mato a até 12 metros dele, no campo. O mod diz "O fogo pegou no mato, 80 metros a norte", e daí em diante é igual ao incêndio de cima: cresce, se apaga sozinho e nunca nasce a menos de 8 metros de você. Na cidade, no asfalto ou na areia, nada acontece. Liga sem precisar da outra opção.

### Comer, beber e fumar

Menu próprio, logo depois do Extras. Os primeiros itens são os grupos: comida, bebidas sem álcool, bebidas alcoólicas e fumo. NumPad 2 abre o grupo, NumPad 1 e 3 andam nas coisas dele, NumPad 2 consome. "Voltar aos grupos" é o último item. Cada coisa diz o que faz: "Cerveja: álcool", "Hambúrguer: recupera vida".

- **Comida e bebida sem álcool** devolvem um pouco da vida e dizem quanto ficou: "Hambúrguer. Vida: 85%". Com a vida cheia, o mod avisa e não consome.
- **Bebida alcoólica** sobe o medidor de álcool, que desce sozinho com o tempo. Ele tem os três estágios de bebedeira do próprio jogo: alegre, bêbado e muito bêbado, cada um com o andar cambaleante do jogo e a câmera balançando. Cada estágio vale 2 minutos: uma cerveja soma 1 minuto, vinho e champanhe 1 minuto e meio, e uísque, vodca e tequila 2 minutos. O máximo é 6 minutos. O mod fala ao beber ("Cerveja. Você está alegre"), a cada estágio que cai e quando passa. Não dá pra beber numa missão.
- **Fumo:** baseado e bong sobem o medidor de cannabis, separado do de álcool, com três estágios: relaxado, chapado e muito chapado. Cada estágio vale 2 minutos; o baseado soma 2 e o bong 4. Liga um efeito de tela de droga do jogo e fala igual ao álcool: ao fumar, a cada estágio que cai e quando passa. Não dá numa missão. Cigarro e charuto não têm efeito no jogo, e o mod diz isso.
- **Animação:** a pé e parado, bebidas e fumo fazem o personagem beber ou fumar com a animação do próprio jogo, por uns 8 segundos: cigarro e charuto com a de fumar cigarro, baseado e bong com a de fumar maconha. Andar corta na hora. Comida, e tudo dentro de veículo, nadando ou mirando, vai sem animação. O efeito vale do mesmo jeito.
- **Embriaguez** e **Efeito da cannabis** dizem o estágio de cada medidor e quanto falta pra passar. Escolha pra acompanhar.
- **Cortar os efeitos** acaba com tudo na hora. Morte, prisão, troca de personagem, cena e missão também cortam.

### Piloto automático

No banco do motorista de um carro, moto ou caminhão, o NumPad asterisco passa a direção pro jogo. Com waypoint marcado no mapa, ele leva você até lá, respeitando sinal e parando pra carros e pedestres, e avisa a distância ao sair. Sem waypoint, fica passeando pela cidade. Começa a 50 km/h.

- Marcar um waypoint no meio do caminho troca o destino.
- Chegando perto do waypoint (uns 70 metros), ele procura à frente uma vaga na beira direita da rua, a até uns 40 metros do waypoint, com as mesmas regras do "Estacionar na vaga mais perto": diz "Chegando. Vou encostar na beira da rua.", encosta devagar e termina com "Carro estacionado na beira da rua. Waypoint a 12 metros, à direita. Você está no controle." Sem vaga (rodovia, rua cheia), para como antes, na rua, e diz "Chegou ao destino".
- Se o carro ficar parado uns 8 segundos longe do destino, ele refaz a rota.
- Se o destino é um marcador escolhido com NumPad Mais, ele entra devagar no marcador, até dentro de garagem. Se não der, para e diz a que distância ficou.
- Se o marcador escolhido é de alguém dirigindo, ele persegue o carro da pessoa, sem esperar sinal: avisa quem está na frente, se ela está escapando e quando alcança. As setas mudam o limite de velocidade. Escolher outro marcador larga a perseguição e vai até ele.
- Em missão, se não há destino nem alvo que o piloto entenda, ele não liga e não chuta: diz "Não entendi o objetivo. Você está no controle." e as teclas pra escolher um marcador (NumPad Mais) ou seguir alguém de longe (Ctrl+NumPad 7). Fora de missão, sem destino, o carro continua passeando.
- Quem escolhe o que o piloto faz é um decisor, na ordem polícia, alvo andando, destino. Uma missão que foge da regra ganha uma ficha em `scripts\GtaAcessivel\fichas-de-missao.txt` (por exemplo, `policia=ignorar` pras estrelas que fazem parte da missão). O próprio arquivo explica as opções.
- Fugindo, quando as estrelas começam a piscar (a polícia perdeu você de vista), ele diz "A polícia perdeu você de vista. Indo pra um canto quieto, 250 metros, a leste.", vai com calma pra uma rua perto e longe dos policiais, para e diz "Escondido. Esperando as estrelas sumirem." Se a polícia achar você de novo, diz "A polícia achou você. Fugindo de novo." e volta a correr.
- Em missão, se o alvo foge num veículo e você está a pé, o piloto pega um carro vazio a até 120 metros e persegue. Quando a missão manda pegar a moto de quem foge, ele bate nela pra derrubar a pessoa, desce e monta. Sem carro por perto, avisa e vai a pé.
- O piloto de carro decide sozinho quando correr: vai no limite do carro na reta, freia antes da curva e do trânsito, ultrapassa pela contramão e não espera sinal. Pra encostar no destino, dirige com calma. Numa corrida da missão, tenta passar na frente. Preso numa parede ou num poste, ele dá ré e segue.
- Onde o carro não chega, ele faz como uma pessoa: para, desce e vai a pé. Vale quando o destino fica dentro de um prédio (aí ele encosta na rua antes), quando o carro bate e não chega mais perto, quando roda em volta sem achar a entrada e quando fica preso a até 500 metros do destino.
- Com a polícia atrás, o piloto de carro foge: diz "Fugindo da polícia, 2 estrelas.", corre pra ruas longe dos policiais e, quando as estrelas somem, diz "Despistei a polícia." e volta pro seu destino (sem destino, devolve o carro). Em missão, só foge se o objetivo manda despistar a polícia ou se não há destino. Opção "Fugir da polícia", no mesmo menu.
- No mesmo menu, "Evitar rodovias" faz o piloto fugir das rodovias quando dá pra chegar sem elas, e "Estradas de terra e estacionamentos" deixa ele passar por esses caminhos. Os dois vêm desligados. Valem a partir da próxima vez que você liga o piloto.
- "Estacionar na vaga mais perto", no menu "Piloto", procura à frente, até uns 90 metros, um lugar na beira direita da rua: na sua mão, longe de cruzamento e sem outro veículo. O jogo leva o carro devagar até lá (começa a 20 km/h; as setas mudam), diz "Carro estacionado na beira da rua" (ou, se parou longe dela, "Carro parado, mas a X da beira da pista") e devolve o controle. Não estaciona em rodovia. Se o piloto já estava ligado, a manobra toma o lugar dele. NumPad asterisco, ou escolher o mesmo item de novo, cancela ("Manobra cancelada").
- "Engatar o reboque mais perto", no mesmo menu, serve pra caminhão que puxa reboque. Acha o reboque parado mais perto, até uns 50 metros, e o jogo leva o caminhão até a frente dele, virado pro mesmo lado: se precisar, passa antes por trás do reboque. Lá, engata e diz "Reboque engatado". O piloto do jogo não sabe dar ré até um ponto, então, se ele parar torto ou longe, o mod diz "Não consegui engatar" e onde está o engate do reboque. Se o caminhão já estiver colado e alinhado, engata na hora.
- "Pousar o avião", no mesmo menu, serve no ar, no banco do piloto, sem precisar de waypoint: o piloto de avião assume e pousa na pista conferida mais perto do avião ("Pousando na pista mais perto, Sandy Shores, a 3 quilômetros, a nordeste"), com as mesmas fases e as mesmas 3 tentativas do NumPad asterisco. Se o piloto até o waypoint estava ligado, o pouso toma o lugar dele. Circulando depois das 3 tentativas, escolher de novo tenta a pista mais perto que ainda não foi tentada desde que o piloto ligou; quando acabam, diz "Não há outra pista conferida. Continuo circulando.". No chão, diz "O avião já está no chão".
- Preso numa parede, o piloto tenta sair de ré de quatro jeitos. Se nenhum resolve, fora de missão ele põe o carro na rua mais perto e segue; em missão, devolve o controle. Desligue em "Tirar o carro preso", no mesmo menu.
- Sair do banco do motorista ou o carro quebrar desliga o piloto, falando o motivo.
- A pé, ele corre. Quando a missão tem pressa (perseguir, fugir, apostar corrida, chegar antes de alguém, prazo correndo) ou tem gente atacando, corre no máximo, se o jogo deixar correr ali; se não deixar, diz "Aqui o jogo não deixa correr no máximo.". Seguindo alguém ("Siga o Lamar"), vai no passo da pessoa e corre no máximo pra alcançar quando fica muito pra trás. As setas escolhem andar, correr ou correr no máximo, e a escolha vale por cima da pressa da missão. Com arma de fogo na mão, a mira vai no inimigo mais perto: ouça "Mira presa" e atire. Ele só levanta a arma enquanto você atira, porque mirando anda devagar. Se o destino é o próprio inimigo, para a 25 metros, diz "Inimigo perto, parei." e avança quando não tem mais ninguém à vista. O tiro continua sendo seu. Agachado em modo furtivo, ele não corre nem mira. Opção "Mirar sozinho com o piloto", no menu Combate.
- A pé, ele também se protege: parado, assim que tem inimigo; andando, quando leva tiro e a vida fica abaixo de 85%. Na proteção, segure o gatilho pra sair, mirar e atirar. Ele segue o caminho quando o perigo passa ou depois de 15 segundos. Se dali não aparece nenhum inimigo por 3 segundos enquanto você atira, ele diz "Daqui não acerto. Mudando de lugar" e vai até um ponto de onde o tiro chega. Opção "Se proteger sozinho com o piloto", no menu Combate.
- A pé, ele pega no caminho armas, vida, colete, munição e dinheiro: até 10 metros, ou até 5 e só à frente quando está lutando ou com pressa. Diz "Pegando: Colete.", pega e volta pro destino. Não pega o que você já tem cheio, desiste em 5 segundos e, ferido na luta, vai pra proteção primeiro. Desligue em "Pegar itens no caminho".
- Com o piloto ligado, calam os avisos do que ele já resolve: bipes do radar, trânsito, queda, água, ladeira, cobertura e bipe até o item. Eles voltam quando ele desliga. Se você ligar um deles na mão com o piloto ligado, ele toca até o piloto desligar. Desligue em "Calar avisos com o piloto".
- As setas só mudam a velocidade com o piloto ligado. Fora dele, continuam sendo do jogo (celular).

O mesmo NumPad asterisco serve pros outros jeitos de ir:

- **A pé:** anda pelo caminho do jogo até o waypoint. Ande ou pule pra retomar o controle. Cuidado: ele atravessa a rua sem esperar os carros.
- **Helicóptero:** sobe, voa e pousa perto do destino, falando cada fase. No ar e sem waypoint, pousa ali perto.
- **Avião:** precisa de waypoint. O piloto pousa na pista conferida mais perto do waypoint (as mesmas do menu "Voos"). No chão, ele vai pelo chão até a cabeceira da pista mais perto, devagar, e decola; se você já está na pista, de nariz pro lado dela e com metade dela ou mais à frente, decola dali. Longe de toda pista (mais de 1,5 quilômetro da cabeceira), ele recusa e diz qual é a mais perto. No ar, voa acima dos morros até um ponto alinhado com a pista e pousa com a tarefa de pouso do jogo. Fala cada fase: "Decolou", "Aproximação de...", "Pousou em... Waypoint a...". Se o pouso não terminar, arremete, se afasta da pista e volta pra tentar de novo, até 3 vezes ("Tentativa 2 de 3"); depois fica circulando sobre a pista até você marcar outro waypoint ou assumir. As setas mudam velocidade e altitude só no voo e circulando; no chão, na decolagem e no pouso, o mod diz que agora não dá. Waypoint novo no meio do caminho troca a pista, se outra ficou mais perto. Se o avião não sair do lugar no chão ou não decolar, ele devolve o controle e diz por quê. Em avião de trem retrátil, o piloto sobe o trem de pouso depois de decolar (calado) e desce na aproximação ("Baixando o trem de pouso"); se o trem quebrar, avisa uma vez ("Atenção: o trem de pouso está quebrado."), e se ele não descer em 10 segundos, diz como ele está. Avião de trem fixo não ouve nada disso. Durante um voo do menu "Voos" ainda no chão, ele recusa.
- **Barco:** vai até a água mais perto do destino e diz quanto falta por terra.

No helicóptero e no avião, as setas pra cima e pra baixo mudam a altitude; nessa hora a seta pra cima não abre o celular. No ar, aperte a tecla do piloto duas vezes pra assumir o controle. Em qualquer jeito, o piloto desliga e avisa se você morrer, for preso ou o jogo assumir o controle.

### Voos

No menu "Voos", "Voar até o waypoint" leva você da pista mais perto até a pista mais perto do waypoint (o item diz quais). Depois do pouso, se o waypoint estiver a mais de 300 metros, o mod cria um carro do lado do avião, põe você ao volante e o piloto automático leva você até lá. Mais perto que isso, ele diz onde fica o waypoint e você desce a pé. Waypoint na água é recusado.

"Táxi de helicóptero até o waypoint" não depende de pista: um helicóptero com piloto aparece pousado num lugar livre perto de você, já com você a bordo, voa até o waypoint e pousa perto dele. Você desce sozinho e ele vai embora. Marcar outro waypoint no caminho muda o destino; "Cancelar voo" no ar faz ele pousar ali perto. Peça num lugar aberto, a pé. Não precisa do mordomo.

Ou escolha uma rota fixa, como "De Sandy Shores pra Aeroporto de Los Santos". As pistas são o Aeroporto de Los Santos, Sandy Shores e a Pista McKenzie, em Grapeseed. Cada rota diz a distância, ou "indisponível". Peça a pé, fora de missão.

- Longe da pista de saída, o mod leva você até ela, como no teleporte. Lá ele cria um avião pequeno com um piloto do jogo e põe você no banco do passageiro.
- O piloto decola, voa bem acima dos morros do caminho e pousa. O mod fala cada fase: "Decolamos", "Começando o pouso", "Pousamos em...". Na chegada, você desce sozinho e o avião some.
- Se o pouso não terminar, o piloto tenta de novo, até 3 vezes. Depois, fica circulando sobre a pista.
- "Quem pilota o avião" troca entre o piloto do jogo e você. Com você, o mod põe você no banco do piloto e o avião decola e voa sozinho, com as mesmas tarefas. Vale pro próximo voo.
- "Cancelar voo": no chão, para na hora. No ar, se você pilota, o controle passa a ser seu; se não, o piloto não para no ar e vai pousar na pista mais perto.
- "Situação do voo" diz a fase e quanto falta.
- Se você morrer, for preso, trocar de personagem ou começar uma cena ou missão, o voo acaba e o avião e o piloto somem. Com você a bordo no ar, nada some: o piloto continua voando.

As posições das pistas são uma estimativa nossa, ainda não medidas no jogo. Ao carregar, o mod confere cada pista no mapa de alturas do jogo (plana, seca e sem prédio) e, se não achar, a rota fica "indisponível". O log grava a linha que ele escolheu pra cada pista e onde o avião parou.

### Voo de precisão

Pro que o piloto automático não faz: chegar num ponto exato no ar. Tudo usa o mesmo alvo: o marcador que o bipe segue (NumPad Mais ou NumPad ponto duas vezes), o waypoint ou, sem nenhum dos dois, o marcador mais perto. Quando o marcador é de uma coisa (um carro, um avião), o alvo é a coisa, e anda com ela. Nada disso foi testado no jogo ainda.

- **Ctrl+NumPad 8, um toque:** "35 metros do chão. Objetivo azul, 120 metros a nordeste, à direita, 30 metros abaixo." Se o alvo anda, diz também "aproximando a 12 quilômetros por hora" ou "afastando". No Cargobob, diz o gancho e a carga; de paraquedas, se está aberto.
- **Ctrl+NumPad 8, dois toques: tons de voo.** Vêm ligados. Voando (no ar, em qualquer banco) ou caindo de paraquedas, tocam dois bipes. O primeiro, um tom limpo, é a altura do chão: mais agudo mais alto, e fica mais rápido abaixo de 50 e de 10 metros. Perto do chão, poucos metros já mudam a nota. O segundo, mais macio, vem do lado do alvo: desliza pra cima se o alvo está mais alto que você e pra baixo se está mais baixo; atrás, é mais grave. Bem em cima do alvo (a 3 metros), vira um bipe agudo e limpo no meio.
- **Ctrl+NumPad 9** escolhe a manobra pela situação. Com uma em andamento, cancela. As manobras usam o ciclo do piloto automático: NumPad asterisco também cancela (no ar, aperte duas vezes), e as setas mudam a altura e a velocidade.
- **Pairar sobre o alvo (helicóptero):** o jogo leva o helicóptero até o alvo e fica parado no ar, a 10 metros acima do teto dele (ou do chão), e diz "Em cima de...". Setas pra cima e pra baixo mudam a altura de 2 em 2 metros, e fica gravado. Se o alvo anda, vai junto. Sem alvo, para onde está. Serve pra descer de rapel, ficar sobre um buraco, ou antes de engatar. Só termina quando você cancela.
- **Engatar com o gancho (Cargobob):** se o gancho está recolhido, o mod baixa. A carga é a coisa do marcador seguido ou, sem ela, o veículo mais perto (até 80 metros). O helicóptero vai pra cima dela, desce de metro em metro até a ponta do gancho encostar, espera o jogo prender e sobe 20 metros: "Sedan engatado. Subindo." e "Carga presa. Você está no controle." Se a ponta encostou e o jogo não prendeu em 2 segundos, o mod prende. Com o ímã, ele é ligado em cima da carga. Desiste depois de 45 segundos descendo.
- **Soltar a carga:** Ctrl+NumPad 9 no Cargobob com carga presa solta e diz a que altura do chão ela estava.
- **Encostar no avião alvo (avião):** o jogo persegue o avião do marcador seguido (ou o voando mais perto, até 2 quilômetros), ficando atrás dele, e o mod encurta a distância por etapas: 120, 60, 30 e 12 metros da traseira, passando pra próxima só depois de 3 segundos alinhado. Depois, "Alinhado. Entrando em...", e, quando você está dentro, "Dentro de... Você está no controle." A velocidade é a do avião alvo. Feito pra entrar na rampa do avião de carga.
- **Paraquedas:** caindo com o paraquedas fechado, o mod diz "Abra o paraquedas agora" com a tecla do jogo a 200 metros do chão. Ctrl+NumPad 9 caindo liga o pouso guiado: o jogo abre o paraquedas nessa altura e plana até o alvo (num prédio, até o teto), e o mod diz "Pousou a 4 metros de...". Ctrl+NumPad 9 de novo devolve o paraquedas a você.

### Assistente de direção

Vem no Completo, pra você já sair dirigindo. Ctrl+NumPad asterisco passa pelos modos Desligado, Assistivo, Completo e Guiado, e guarda a escolha na configuração. No Assistivo, você dirige e o mod olha à frente do carro: calcula em quanto tempo você bate no que está lá (carro, pessoa, parede, objeto) e avisa ou freia conforme esse tempo. Quanto mais rápido você vai, mais cedo ele age. Com o piloto automático ligado, o assistente fica quieto.

Os três tons:

- **Tom limpo que sobe:** tem algo à frente, a uns 3 segundos ou menos. Quanto mais agudo e rápido, mais perto.
- **Zumbido fixo:** freia agora. Começa uns 1,8 segundo antes da batida e fica mais rápido e mais alto.
- **Ronco grave:** você está parado, colado num obstáculo, e tentando acelerar. O mod segura o acelerador até o caminho abrir. Dá pra dar ré normalmente.

Quando ele freia sozinho, fala "Freio automático".

No menu Direção, **Tons do assistente** liga e desliga os tons sem calar as falas (configuração `TonsDoAssistenteDeDirecao`), e **Volume dos tons do assistente** sobe de 25 em 25%, voltando a 25% depois de 100%, e toca um tom de exemplo no volume novo (configuração `VolumeDosTonsDoAssistente`).

No Assistivo e no Completo, o mod também avisa quando você sai da pista, entra na contramão, chega num cruzamento, vai rápido demais pra uma curva forte (só no Assistivo) ou acelera sem sair do lugar. No menu Direção, cada aviso de rua pode ser fala, tom ou desligado; o de carro preso liga e desliga.

**Água à frente:** dirigindo, em qualquer modo e velocidade, o mod olha o caminho que o carro vai fazer (atrás, de ré), seguindo a curva que você já está fazendo. Se o chão vira água funda, ele fala "Água à frente" (ou "Água atrás") e toca uma nota grave, que se repete enquanto o carro vai pra lá. No Assistivo e no Completo, também freia a tempo de parar e, parado na beira, não deixa acelerar pra dentro ("Água à frente. Dê ré."). Ponte, píer e túnel debaixo d'água não contam. Barco e veículo anfíbio ficam de fora. Liga e desliga em "Aviso de água à frente", no menu Direção (vem ligado).

**Queda à frente:** do mesmo jeito, se o caminho do carro passa por um barranco, a beira de um viaduto ou um penhasco (o chão desce mais de 2 metros de uma vez), o mod fala "Queda à frente" (ou "Queda atrás") com uma nota que despenca e, no Assistivo e no Completo, freia. Ladeira, rampa e meio-fio não contam, e a queda tem que aparecer por mais de meio segundo, pra uma curva de serra não virar alarme. O que está atrás de mureta, guarda-corpo ou muro não conta, e a queda só vale depois que o caminho sai do asfalto (acostamento, grama, terra): numa curva de viaduto, a reta à frente sairia da pista sem o carro ir pra lá. Cair na água de cima de um barranco conta como queda. Liga e desliga em "Aviso de queda à frente", no menu Direção (vem ligado).

**Vibração do controle**, no menu Direção (vem ligada), faz o controle vibrar junto com os três tons: toque leve pra algo à frente, toque firme pra frear agora, tremor longo pro acelerador segurado. Quanto mais perto da batida, mais forte. Só vibra se você está jogando no controle.

No **Completo**, você acelera e o mod segura o carro na faixa, reduz antes das curvas e mantém distância do carro da frente. Mexeu no volante, o controle é seu na hora. Se o mod não souber onde está a faixa, ele solta o volante e avisa. Nos cruzamentos, quem escolhe o caminho é você. Com o menu de pausa aberto, o tempo para e o carro também.

No **Guiado**, você só cuida dos pedais e o piloto do jogo vira o volante: segue a rua, faz as curvas e os cruzamentos e vai até o waypoint. Sem waypoint, ele segue a rua e escolhe o caminho nos cruzamentos. O acelerador diz a velocidade: no fundo são 110 km/h, e pela metade, metade disso. Soltar o acelerador ou frear faz o carro parar. Mexeu no volante, ou ficou parado segurando o freio (pra dar ré), o mod fala "Volante com você." e o carro é seu; largando os dois por 2 segundos, ele fala "Piloto no volante." e pega de novo. Marcar outro waypoint muda o caminho na hora, e perto dele o mod fala "Chegou no waypoint.". Sair do carro funciona normal, com uma tecla só. O piloto automático (NumPad asterisco) continua do mesmo jeito.

**Encostar o carro**, no menu Direção, reduz na sua faixa e depois para o carro na beira direita da pista. Freio ou volante cancela. Na contramão ele não encosta.

### Menu de pausa e celular

O pause de verdade do GTA V congela o mod, e aí ele não fala nada. Por isso o **Esc**, o **P** e o **Start** do controle abrem o mesmo menu, com tudo no mesmo lugar, mas quem para o tempo é o mod, que continua lendo. Só durante uma cena ou a troca de personagem o tempo não para.

- Dentro do menu, mexa com as setas ou WASD, Enter pra entrar e Backspace ou Esc pra voltar. Esc na barra de abas fecha o menu.
- Ao abrir ele diz "Menu de pausa. Mapa, aba". Na barra de abas, esquerda e direita dizem o nome da aba.
- Nas listas de categorias (Resumo, Configurações, Jogo) e nas Estatísticas, ele diz a posição junto do nome: "Áudio, 4 de 12". Se a linha que o jogo diz não bate com a lista do mod, ele fala só o nome. Nas opções de dentro de uma categoria, ainda não, porque o mod não conhece a lista inteira de cada uma com certeza. "Posição no menu de pausa", no menu **Configurações** do mod, desliga.
- Em **Configurações**, ele diz a categoria, o nome da opção e o valor: "Legendas: desligado", "Volume da música: 9 de 10". Esquerda e direita mudam e ele fala o valor novo. Cada toque muda um passo, mesmo segurando. Numa lista, Enter também avança.
- O jogo só grava ao fechar o menu. Nessa hora o mod confere e, se algum valor falado não bateu, diz o certo.
- Em **Configurar teclas**, ele diz o comando e a tecla principal: "Correr: Shift esquerdo". Enter troca: aperte a tecla nova e ele fala como ficou.
- Avisos do jogo que pedem resposta são lidos, no idioma do jogo.
- **Mapa:** na aba, diz onde você está. Com Enter você entra no mapa. As setas pulam de marcador em marcador, e ele diz o nome, o lugar e a distância de você. W, A, S e D movem o cursor: solte, e ele diz onde parou e o marcador mais perto. Enter marca o destino, e Enter de novo no mesmo lugar tira. No controle, o analógico esquerdo move o cursor e A marca. Ao fechar o mapa, o bipe já guia até o destino. Dentro de uma casa o jogo abre a planta dela, e ali não dá pra marcar: Caps Lock troca pro mapa da cidade. O tempo do jogo só anda enquanto você mexe no mapa, porque sem isso o jogo não move o cursor.
- **Resumo:** o objetivo da missão e os últimos diálogos e ajudas que apareceram na tela. O mod só conhece o que apareceu depois que ele carregou. Precisa do Script Hook V .NET 3.7.0-nightly de dezembro de 2026 ou mais novo; sem ele, o mod avisa.
- **Estatísticas:** os números principais de cada categoria. Esquerda e direita trocam de personagem.
- **Jogo:** o nome das missões pra repetir, e quantos jogos salvos existem e qual é o mais novo. Cuidado: Enter numa missão da lista começa ela na hora.
- O que ele ainda não lê: o texto das notificações, o nome de cada jogo salvo quando há mais de um (aí ele diz só o número), o valor das opções de salvamento, do Rockstar Editor e da estação de rádio, e a tecla secundária. Onde não sabe o nome, diz "Item desconhecido".
- Se você sair do jogo com Alt+Tab, ele abre o pause que congela o mod, e tudo fica mudo até você apertar Esc. Pra evitar, desligue em Configurações, Gráficos, "Pausar quando o jogo sai da frente".
- O celular diz "Celular" ao abrir e "Celular guardado" ao guardar. A tela inicial é uma grade de três por três e começa no meio, em Contatos: as setas andam pros quatro lados, e o mod diz o nome do app e quantas novidades tem ("E-mail, 1 novo").
- Dentro dos apps ele diz o nome de cada linha: o contato, quem mandou a mensagem, o remetente e o assunto do e-mail, o ajuste com o valor ("Ringtone: Ringtone 2") e os itens da checklist. Abrir uma mensagem ou um e-mail lê o texto inteiro. Os nomes de pessoas e empresas vêm do jogo, no idioma dele.
- Numa ligação, ele diz com quem é e lê as opções que aparecem. No serviço de emergência: "Qual serviço? Bombeiros", e as setas andam por ambulância e polícia. Nas perguntas de sim ou não, diz qual tecla responde o quê. Quando alguém liga, diz quem é. Também lê o menu que alguns contatos abrem: ligar, sair juntos ou cancelar o encontro.
- No celular, o mod ainda não lê as páginas da Internet, a câmera e os números do progresso na checklist. Numa versão do jogo que não seja a 3889, ele avisa e diz só os números.
- Com o menu de pausa aberto, o celular fica quieto. Com o celular na mão, o Esc é dele, e P e Start não abrem o menu de pausa.

Desligue tudo com `LeitorDeMenuECelular: false`. Aí o Esc volta a pausar normalmente. Ctrl+NumPad 2 (teclas do mod desligadas) também devolve o Esc pro jogo.

### Menus de loja

Na Ammu-Nation, nas lojas de roupa e de máscara, no barbeiro, no estúdio de tatuagem e na Los Santos Customs, o jogo mostra um menu com as setas. O mod lê esse menu:

- Ao abrir: o título, a linha escolhida com tudo o que ela mostra (nome, preço, e o sentido do ícone: "já tem", "novo", "bloqueado", "em promoção", "marcado"), a posição ("2 de 12"), a descrição embaixo e os botões com a tecla de cada um: "Comprar: Enter. Voltar: Backspace." No controle, diz só o nome do botão.
- Andando com as setas, diz cada linha nova. Quando a descrição muda (por exemplo, sem dinheiro), diz ela. Entrando numa parte nova do menu (o título muda), diz tudo de novo.
- Linha que o jogo mostra apagada vem com "indisponível". Linha com setas pros lados (cor, modelo) diz com que teclas o valor muda.
- **Ctrl+NumPad menos** repete tudo. Com o menu de loja aberto, o Esc é da loja e não abre o menu de pausa.
- Os textos são os do jogo, no idioma dele. Isso lê a memória do menu comum das lojas e só funciona na versão 3889 (a 1.0.3889). "Ler os menus de loja", no menu **Configurações** do mod, liga e desliga.
- Ainda não lê: o quadro de planejamento dos golpes (escolher o jeito e a equipe) e a escolha do final.

### Legendas

O mod fala as legendas do jogo assim que elas aparecem: os diálogos das missões, das cenas e das ligações, e os objetivos ("Vá até o carro"). Ele lê o texto que o jogo já mostra na tela, no idioma do jogo, e não tira nada dos arquivos dele.

- **Ctrl+NumPad 5** liga e desliga. Vem ligado.
- Os diálogos só aparecem com as legendas ligadas no próprio jogo: Esc, Configurações, Tela, Legendas. Se estiverem desligadas, o mod avisa na primeira conversa.
- A mesma linha não é lida duas vezes seguidas, a não ser que ela suma da tela e volte.
- Com o menu de pausa aberto, a leitura espera. Ao fechar, a legenda que estiver na tela é lida.
- O menu **Legendas** do mod liga e desliga os objetivos, as ajudas, os avisos de fim de missão, a descrição e a audiodescrição das cenas, e repete a última legenda lida.
- **Onde fica o objetivo:** o jogo pinta o alvo do objetivo com a cor do marcador dele no mapa ("Vá até Lamar", Lamar em amarelo). Logo depois de ler um objetivo novo, o mod procura os marcadores dessa cor e diz o mais perto, como quem enxerga vê: "Lamar, 12 metros, à frente pela direita. Ande com W e D." No veículo: "Vire com D.", "Acelere com W." ou "Dê meia-volta.". Com mais de um: "3 marcadores vermelhos. O mais perto: ...". Se o alvo é um veículo a até 30 metros e você está a pé, diz também a tecla de entrar ("Pra entrar, chegue perto e aperte F."). As teclas são as que estão no seu jogo agora; no controle, o mod não diz tecla. A pé, o lado segue a câmera, porque é pra onde ela olha que o W leva; no veículo, segue a frente dele. Se passar uma cena, a fala espera você voltar a mexer. **Ctrl+NumPad ponto** diz de novo na hora (sem objetivo lido, procura amarelo, azul, vermelho e verde, nessa ordem). "Dizer onde fica o objetivo", no menu **Legendas**, liga e desliga a fala sozinha.
- **Descrição das cenas:** quando uma cena começa, o mod diz quem aparece, onde e a hora: "Cena: Michael e Amanda. Rockford Hills, num lugar fechado. Noite." Quando a câmera corta pra outro bairro, ou de dentro pra fora, diz "Corta pra Vinewood, ao ar livre. Franklin e Lamar." Os personagens da história são ditos pelo nome, e os outros são contados ("mais 2 pessoas"). Isso vem dos dados do jogo: ele não diz o que acontece na cena.
- **Audiodescrição das cenas:** nas cenas que já têm audiodescrição escrita (por enquanto, as do Prólogo, de Franklin and Lamar, de Repossession, de Complications, de Father/Son, de Chop, de Marriage Counseling, de Daddy's Little Girl, de Friend Request, de Fame or Shame, de The Long Stretch, de Casing the Jewel Store e do fim de The Jewel Store Job), o mod diz o que acontece na imagem: "Brad é atingido e cai na neve." Só nas cenas: durante o jogo, nada. Cada trecho sai no segundo certo da cena, na primeira pausa das falas dos personagens; se elas não param, sai no máximo 4 segundos depois. Nessas cenas, a descrição pelos dados do jogo fica quieta. Os textos são nossos, ficam em `scripts\GtaAcessivel\cenas\pt.json` e só existem em português. "Audiodescrição das cenas", no menu **Legendas**, liga e desliga. Enquanto o trecho é falado e nenhum personagem fala, a cena anda bem devagar, pra imagem esperar a descrição; a voz dos personagens não muda. Isso precisa das legendas do jogo ligadas, e "Cena espera a audiodescrição", no mesmo menu, liga e desliga. Toda cena deixa no `gtaAcessivel.log` quando começa cada fala e quando cada trecho saiu, pra acertar os tempos.
- No fim de uma missão, o mod diz "Missão concluída". Ao morrer, diz "Morto"; ao ser preso, "Preso"; se foi no meio de uma missão, diz junto "Missão falhou". "Avisar fim de missão, morte e prisão", no menu **Legendas**, liga e desliga.
- **Tela de falha:** quando a missão falha, o mod lê o motivo assim que a tela aparece (o título do jogo e "Lamar morreu."), e junto as opções, cada uma com a tecla que está no seu jogo agora: "Tentar de novo: Enter. Sair: Backspace.". Quando elas aparecem na tela, uns segundos depois, o jogo se pausa e o mod fica mudo até você escolher. Depois de falhar algumas vezes, o jogo oferece pular o trecho, e o mod diz junto ("Pular este trecho: Espaço."). Por isso ele já diz também com que tecla confirmar se o jogo perguntar. No controle, diz os botões (A, B, X, Y). Os textos são os do jogo, no idioma dele. **Ctrl+NumPad 1** repete, enquanto o jogo não parou. Com a tela de falha aberta, o Esc é dela e não abre o menu de pausa. Isso lê a memória do jogo e só funciona na versão 3889 (a 1.0.3889); nas outras, o mod fica quieto e o Ctrl+NumPad 1 avisa. "Ler a tela de falha", no menu **Legendas**, liga e desliga.
- A caixa de ajuda do jogo ("Aperte E pra entrar") também é lida assim que aparece, uma vez só enquanto ela fica voltando. O botão do jogo é dito pelo nome da tecla que está nele agora ("Aperte E"), seguindo o que você mudou nas teclas do jogo. No controle, é o nome do botão ("Aperte RB"). Se o mod não sabe qual é, vira "uma tecla". "Ler ajuda", no mesmo menu, liga e desliga.
- Precisa do Script Hook V .NET 3.7.0-nightly de dezembro de 2026 ou mais novo, o mesmo do Resumo. Sem ele, o mod avisa.

### Vista da câmera

Pra achar coisas pela vista: fotos com o celular, a câmera do helicóptero, a luneta, alvo por pista, o carro certo. Vale pra qualquer câmera que o jogo estiver mostrando. Voando ou debaixo d'água, o Ctrl+NumPad 8 é do voo e do mergulho, a não ser numa câmera de olhar (celular, luneta, câmera da missão), onde ele continua sendo da vista.

- **Ctrl+NumPad 8, um toque:** o que está no centro da tela. "Homem, fumando, parado, 42 metros", "Sultan, parado, vazio, 30 metros", "Objeto de 2 metros, 8 metros", ou, sem nada, "Parede, 12 metros", "Chão", "Teto", "Água". Se o jogo marcou a coisa como alvo, vem antes: "Alvo vermelho: Homem...". Uma pessoa longe é fina demais pra acertar no meio exato, então o mod pega a coisa mais perto do centro que não está atrás do que o centro acertou, e diz se ela está "um pouco à esquerda", "acima" e assim por diante. A distância é contada da câmera.
- **Dois toques:** o que aparece na tela, com a parte dela ("à esquerda", "um pouco acima", "no centro"). Primeiro os alvos marcados, depois o resto, do mais perto pro mais longe. Quem está atrás de parede fica de fora, menos os alvos, que vêm com "escondido". Respeita o limite das listas.
- **Pessoas:** o mod diz o que o jogo deixa saber de longe: "fumando", "bebendo", "tirando foto", "no celular" (pelos cenários prontos dos pedestres; uma animação feita pela missão não aparece), e o resto que as listas de perto já dizem (armado, correndo, parado...). Barba, roupa e mão com que fuma o jogo não informa.
- **Guia até o alvo:** ao abrir a câmera do celular, mirar com luneta ou binóculo, ou quando a missão passa pra uma câmera dela com você no controle (helicóptero, óculos), o mod diz "Câmera da missão." (só nessa última) e, se o jogo marcou um alvo no mapa, onde ele está na tela: "Alvo vermelho à esquerda, abaixo." Depois, a cada 0,3 segundo, um bipe curto mostra o lado no fone e a altura pela nota (mais aguda com o alvo acima, mais grave abaixo); atrás da câmera, um zumbido grave. No centro, dois bipes agudos e "Alvo no centro: Homem, parado, 80 metros." (ou "atrás de algo", se tem parede no meio). Com a visão térmica, diz "Visão térmica." Só funciona pra alvo que o jogo marca no mapa.
- **Segurar Ctrl+NumPad 8** liga e desliga os tons de guia (a fala continua). No menu **Vista**: "Guiar até o alvo nas câmeras", "Tons de guia" e os dois comandos.
### Furtividade, água, tempo e seguir de longe

Pra missões furtivas, de mergulho, com tempo contando e de seguir alguém sem ser notado.

- **Quem te vê:** andando escondido (agachado), o mod avisa quando um inimigo, policial, armado ou alguém marcado no mapa piora o jeito de olhar pra você: "Homem desconfia, 30 metros, atrás." (ouviu algo), "procura você" (sabe de onde veio), "te vê" (você está à frente dele, sem parede no meio, a até 40 metros) e "te achou" (alerta total ou lutando com você, interrompendo). "Te vê" e "te achou" tocam um bipe do lado da pessoa. Quando ninguém mais te vê, diz "Ninguém te vendo.". Ao agachar e levantar, diz "Andando escondido." e "Andando normal.". **Ctrl+NumPad 6** diz agora quem te vê; dois toques deixam o aviso ligado também de pé, até recarregar o mod.
- **Debaixo d'água:** nadando ou de submarino. O mod avisa o ar em fração do que você tinha ao afundar ("Metade do ar.", "Um quarto do ar.", "Ar acabando. Suba agora."), porque o jogo não diz em que unidade dá o ar; com equipamento de mergulho o ar não cai e nada é dito. Avisa o fundo a menos de 4 metros. No submarino, fala a profundidade de 5 em 5 metros e avisa quando passa do limite dele. **Ctrl+NumPad 8** (debaixo d'água ele é do mergulho) diz profundidade, fundo, ar e onde fica o alvo, com a altura ("Lamar: 40 metros, à frente pela esquerda, 12 metros abaixo."). O alvo é o marcador seguido (NumPad Mais), o waypoint (sem altura) ou o marcador mais perto da cor do objetivo. Dois toques ligam o bipe até o alvo: sai do lado dele, sobe se ele está acima, desce se está abaixo, fica grave atrás e acelera chegando perto.
- **Tempo que falta:** o jogo não deixa ler a barra de tempo que ele desenha. O mod lê o prazo escrito no objetivo ou na caixa de ajuda ("2:00", "1 minuto e 30 segundos", "50 seconds") e conta a partir de quando o texto apareceu. Avisa com 1 minuto, 30 e 10 segundos, e quando acaba. **Ctrl+NumPad 3** diz quanto falta; sem prazo lido, diz há quanto tempo o objetivo de agora apareceu. O prazo lido vai pro log, pra conferir no jogo.
- **Seguir de longe:** escolha a pessoa ou o veículo com NumPad Mais e aperte **Ctrl+NumPad 7**. De carro, segue a 60 metros: acelera quando fica pra trás e freia quando chega perto demais, sem ultrapassar. A pé, anda atrás a 20 metros e corre só se ficar muito pra trás. De helicóptero, fica 80 metros atrás e 50 acima do alvo. Diz "Perto demais, 25 metros. Freando.", "Ficando pra trás, 110 metros. Acelerando." e "Na distância de novo.". Seta direita aproxima e esquerda afasta, 10 metros por toque (5 a pé); no helicóptero, seta pra cima e pra baixo mudam a altura. Escolher outra pessoa ou veículo com NumPad Mais troca o alvo. Se perder o alvo no ar, o helicóptero para no ar, ainda no piloto. Ctrl+NumPad 7 ou NumPad asterisco desligam.

Tudo isso também está no menu **Comandos**.

### Idioma

O mod fala em português, inglês ou espanhol. No automático, ele segue o idioma do jogo; se o mod não tem esse idioma, usa o do Windows, e se também não tem esse, fala em inglês. O iniciador, que fala antes do jogo abrir, usa o do Windows. Pra trocar, vá com NumPad 7 ou 9 até o menu **Idioma** e aperte NumPad 2: ele passa por automático, português, inglês e espanhol, e já confirma no idioma novo.

Os textos do próprio jogo seguem o idioma do jogo. Se o jogo está em outro idioma, o mod traduz as opções do celular e os marcadores comuns do mapa, e os nomes de pessoas e empresas ficam como são.

Cada idioma é um arquivo de texto em `scripts\GtaAcessivel\lang\`, com uma linha `texto em português=tradução` por fala. Pra fazer um novo, copie o `en.txt` com o código do idioma no nome (`fr.txt`) e traduza o lado direito. O que faltar sai em português e fica anotado no log.

### Minigames

Alguns trechos de missão são minigames só desenhados na tela, que o mod não consegue ler: ioga (Did Somebody Say Yoga?), tortura (By the Book), estúdio de tatuagem (Reuniting the Family), as janelas do computador (Friend Request), o hacking (The Bureau Raid, pelo telhado) e o controle dos semáforos (The Big Score, jeito sutil).

- **Aviso:** quando uma dessas missões começa, ou quando o jogo carrega no meio dela, o mod diz "Esta missão tem minigame: ioga. Ctrl+NumPad 1 explica." O jogo não diz quando o minigame começa, só que a missão está rodando, então o aviso vem no começo da missão.
- **Ctrl+NumPad 1** explica o minigame da missão de agora em poucas frases, contadas pelo mod a partir dos guias: o que fazer e o que o mod não consegue ler. As teclas de cada passo continuam vindo da caixa de ajuda do jogo, que o mod já lê. Fora dessas missões: "Nenhuma missão com minigame conhecido agora."
- **Eco dos analógicos (dois toques em Ctrl+NumPad 1, numa missão com minigame):** ligado, diz pra onde cada analógico aponta sempre que a posição muda e fica parada um instante ("Esquerdo: cima e direita", ou os dois juntos), em oito direções ou "centro", e quando os dois gatilhos são apertados juntos ou soltos. Ajuda a procurar as posições da ioga e a girar o analógico no alicate da tortura. Lê os controles que os scripts das missões usam, mesmo com os controles do jogador desligados pela missão; no teclado, segue as teclas que o jogo liga a esses controles. Vem desligado e não liga sozinho, porque fala a cada mexida. Com o menu de pausa aberto, fica quieto.
- Os dois também estão no menu **Comandos** ("Explicar o minigame" e "Eco dos analógicos").

### Trocar de personagem

Segure o **Alt esquerdo** (no controle, o direcional pra baixo) pra abrir a roda. O mod diz quem está destacado, quem é o atual e quem mais já está liberado na história.

- Escolha com as setas: esquerda Michael, cima Franklin, direita Trevor. O mouse e o analógico direito também escolhem. Solte pra trocar.
- Embaixo fica o GTA Online. As setas não vão pra lá, e se o mouse for, o mod avisa pra não soltar.
- Sem a roda: F5 é Michael, F6 é Franklin, F7 é Trevor. Não aperte F8, que é o Online.
- O lugar da roda na memória muda a cada versão do jogo. Numa versão que o mod não conhece, ele avisa e sobram as teclas F5 a F7.

### Radar de bipes

O radar bipa o que está no seu caminho: à frente, na largura do seu corpo ou do carro, e atrás quando você anda de ré. O que está só do lado não bipa. Funciona a pé e no carro. Pra bipar também os lados, como antes, desligue "Radar só no caminho à frente" no menu Configurações. Só a coisa mais urgente bipa de cada vez.

- **Ritmo:** é a distância. Bipe devagar, longe. Bipe rápido, perto. Quase encostando, vira um bipe quase contínuo.
- **Nota:** é o tipo da coisa. Pessoa: nota macia (440 Hz). Carro andando: nota áspera (620 Hz). Carro parado: 480 Hz, mais curta. Parede, poste ou cerca: 330 Hz. Obstáculo baixo, na altura do joelho: bem aguda (1320 Hz).
- **Lado do fone:** é o lado onde a coisa está. Atrás toca no meio, uma oitava abaixo e em dois toques.
- **Nota deslizando:** subindo, a coisa está chegando perto. Descendo, está se afastando.
- **Coisa parada:** depois de alguns bipes iguais, ela só lembra que está ali, mais devagar.

No carro, as distâncias contam a partir da lataria, e o radar olha mais longe quanto mais rápido você vai. Com o assistente de direção agindo e com os tons dele ligados, o radar só bipa quando a coisa já está perto, pra não tocar por cima. Quando o assistente não age (de passageiro, em barco, de ré), o radar avisa de longe normalmente. Com o menu de pausa aberto, ele fica quieto.

A tecla NumPad Barra pergunta em vez de ouvir:

- **Um toque:** a coisa mais perto em cada direção, começando pela frente. Ex.: "Frente: pessoa, 3 metros, se aproximando. Direita: livre...".
- **Dois toques:** a pé, varre a frente em leque e fala quanto está livre e onde tem passagem (porta, beco, vão entre carros). No carro, fala só a frente.
- **Segurar:** rua, bairro e pra onde você está virado.

Se o radar não tiver conseguido olhar, ele fala "O radar não conseguiu olhar agora. Tente de novo.", e não "livre".

## Extrator do menu de pausa

O `ExtratorGtaAcessivel.exe` tira o `pausemenu.xml` de dentro dos arquivos `.rpf` da sua cópia do jogo. O leitor do menu de pausa não precisa mais dele, e na versão 3889 do jogo ele não acha todas as chaves. Roda uma vez só, não vai junto do mod e não muda nada no jogo.

1. Pegue o `ExtratorGtaAcessivel.exe` e o `ExtratorGtaAcessivel.exe.config` em `Extrator/bin/Release/`, ou no artefato do build no GitHub.
2. Abra um prompt de comando e rode o extrator passando a pasta do jogo entre aspas:
   ```
   ExtratorGtaAcessivel.exe "C:\Program Files (x86)\Steam\steamapps\common\Grand Theft Auto V"
   ```
   Sem a pasta, ele procura na pasta atual e nos lugares padrão da Steam, Epic e Rockstar.
3. Ele fala cada passo em linhas de texto simples: procurar as chaves dentro do `GTA5.exe`, abrir o `update.rpf` e achar o arquivo. A busca das chaves pode levar alguns minutos.
4. No fim, o `pausemenu.xml` fica na pasta `extraidos`, ao lado do extrator, e o registro de tudo no `extrator-log.txt`.

As chaves de criptografia do jogo ficam só na memória enquanto ele roda. Elas não são salvas, nem vêm no repositório: o repositório só tem as impressões digitais (SHA-1) delas, da crate `rage-rpf` (licença MIT). O `pausemenu.xml` é arquivo da Rockstar: não coloque no repositório.

## Configuração

Na primeira vez que o mod roda, ele cria o `gtaAcessivel.json` com as assistências que ajudam a jogar já ligadas: assistente de direção no Completo, mira presa no inimigo, itens de pegar e o bipe até eles, tons de voo, bipe do mordomo, entrar no veículo criado e a vibração do controle. É só entrar e jogar, e mudar o que quiser nos menus depois. Ficam desligadas as ajudas que mudam a dificuldade (munição infinita, jogador, veículo e seguranças invencíveis, polícia ignora) e os avisos que falam demais (portas, rumo novo, tom da inclinação da mira).

Quem já tem o arquivo continua com o que escolheu: o mod não mexe em opção já gravada. Pra pegar os padrões novos, apague ou renomeie o `gtaAcessivel.json` (as teclas trocadas voltam ao padrão também).

O `gtaAcessivel.json` fica assim:

```json
{
  "Idioma": "Automatico",
  "UsarSapiSeNaoHouverLeitor": true,
  "AnunciarAoCarregar": true,
  "ProcurarAtualizacao": true,
  "VolumeGeralDosTons": 1.0,
  "RaioDasListasDeProximidade": 25.0,
  "LimiteDeItensNasListas": 10,
  "DetalharListasDeProximidade": false,
  "ModoDoAssistenteDeDirecao": "Completo",
  "TonsDoAssistenteDeDirecao": true,
  "VolumeDosTonsDoAssistente": 0.5,
  "SegurarAceleradorColadoEmObstaculo": true,
  "NavegacaoCurvaACurva": true,
  "LeitorDeMenuECelular": true,
  "PosicaoNoMenuDePausa": true,
  "LerMenusDeLoja": true,
  "Legendas": {
    "Ler": true,
    "LerObjetivos": true,
    "FalarOndeFicaOObjetivo": true,
    "BipeAteOObjetivo": true,
    "MarcarDestinoDoJogo": true,
    "LerAjudas": true,
    "AvisarFimDeMissao": true,
    "LerTelaDeFalha": true,
    "DescreverCenas": true,
    "Audiodescrever": true,
    "CenaEsperaAudiodescricao": true
  },
  "Vista": {
    "GuiarAteOAlvo": true,
    "TonsDeGuia": true,
    "VolumeDosTons": 0.35
  },
  "SonsDosMenus": true,
  "Controle": {
    "Ligado": true,
    "Atalho": "R3+R1"
  },
  "Teclas": {
    "FalarLocalizacao": "NumPad0",
    "FalarDataEHora": "Ctrl+NumPad0",
    "LigarDesligarTeclas": "Ctrl+NumPad2",
    "RecarregarConfiguracao": "Ctrl+Shift+NumPad0",
    "ListarVeiculos": "NumPad4",
    "ListarPortas": "NumPad5",
    "ListarPessoas": "NumPad6",
    "ListarObjetos": "NumPad8",
    "AlternarPilotoAutomatico": "Multiply",
    "AumentarVelocidadeDoPiloto": "Right",
    "DiminuirVelocidadeDoPiloto": "Left",
    "AumentarAltitudeDoPiloto": "Up",
    "DiminuirAltitudeDoPiloto": "Down",
    "ProximoMarcador": "Add",
    "MarcadorAnterior": "Subtract",
    "DirecaoERastreamento": "Decimal",
    "AlternarAssistenteDeDirecao": "Ctrl+Multiply",
    "AbrirMenuDePausa": "Escape",
    "ConsultarRadar": "Divide",
    "LigarDesligarRadar": "Ctrl+Divide",
    "MenuAnterior": "NumPad7",
    "ProximoMenu": "NumPad9",
    "ItemAnterior": "NumPad1",
    "ProximoItem": "NumPad3",
    "EscolherItem": "NumPad2",
    "AlternarLeituraDeLegendas": "Ctrl+NumPad5",
    "LevarCarroPraRua": "Ctrl+NumPad4",
    "OndeFicaOObjetivo": "Ctrl+Decimal",
    "RepetirTelaDeFalha": "Ctrl+NumPad1",
    "VistaOuSituacao": "Ctrl+NumPad8",
    "ManobraDeVooOuAlvoDaMira": "Ctrl+NumPad9",
    "MenuDaLojaOuAlvoDaManobra": "Ctrl+Subtract",
    "QuemTeVe": "Ctrl+NumPad6",
    "TempoQueFalta": "Ctrl+NumPad3",
    "SeguirDeLonge": "Ctrl+NumPad7",
    "GuiaDeManobra": "Ctrl+Add"
  },
  "Radar": {
    "Ligado": true,
    "Detalhe": 2,
    "SoNaFrente": true,
    "BiparParedesAPe": false,
    "AlcanceAPe": 8.0,
    "Volume": 0.5,
    "NotaPessoa": 440.0,
    "NotaCarroAndando": 620.0,
    "NotaCarroParado": 480.0,
    "NotaParede": 330.0,
    "NotaObstaculoBaixo": 1320.0
  },
  "Combate": {
    "AvisarInimigos": true,
    "BiparInimigos": true,
    "RaioDosInimigos": 80.0,
    "FalarNaMira": true,
    "PrenderMira": true,
    "TravarNoAlvoDaMissao": true,
    "NaoAtirarEmAmigo": true,
    "ProtegerSozinho": true,
    "MirarNoPiloto": true,
    "ProtegerNoPiloto": true,
    "EmpunharArma": true,
    "TrocarParteDoCorpo": true,
    "AvisarCobertura": true,
    "TonsDeAcerto": true,
    "AvisarMunicao": true,
    "TomDaInclinacao": false,
    "MunicaoInfinita": false,
    "JogadorInvencivel": false,
    "PoliciaIgnora": false,
    "Volume": 0.5
  },
  "Direcao": {
    "PilotoSegueObjetivos": true,
    "FugirDaPolicia": true,
    "CalarAvisosComPiloto": true,
    "PilotoPegaItens": true,
    "PilotoEntraNoVeiculo": true,
    "PilotoTerminaAPe": true,
    "PilotoTiraCarroPreso": true,
    "EvitarRodovias": false,
    "UsarEstradasDeTerra": false,
    "AvisoDeSaidaDaPista": "Fala",
    "AvisoDeContramao": "Fala",
    "AvisoDeCruzamento": "Fala",
    "AvisoDeCurvaForte": "Fala",
    "AvisarCarroPreso": true,
    "AvisarAguaAFrente": true,
    "AvisarQuedaAFrente": true,
    "VibracaoDoControle": true,
    "ForcaDoVolante": 1.0,
    "SegundosAteOCarroDaFrente": 1.6
  },
  "Veiculo": {
    "EntrarNoVeiculoCriado": true,
    "MordomoTrazOVeiculoCriado": false,
    "RadioSempreDesligado": false,
    "VeiculoIndestrutivel": false
  },
  "Arredores": {
    "AvisarQueda": true,
    "AvisarAgua": true,
    "AvisarVeiculoVindo": true,
    "AvisarTransito": true,
    "AvisarLugarFechado": true,
    "AvisarEscadaDeMao": true,
    "AvisarPortas": false,
    "AvisarItens": true,
    "GuiarAteItem": true,
    "AvisarLugaresUteis": true,
    "AvisarLadeira": true,
    "AvisarProfundidade": true,
    "AvisarDanoDoVeiculo": true,
    "AvisarPolicia": true,
    "QuedaMinima": 1.5,
    "VolumeDosTons": 0.5,
    "AnotarFolegoNoLog": true
  },
  "Segurancas": {
    "Limite": 3,
    "Modelo": "Terno",
    "Arma": "Fuzil",
    "Formacao": "Solta",
    "Colete": 100,
    "Defender": true,
    "Estilo": "Equilibrado",
    "Invenciveis": false,
    "AvisarVida": true,
    "AvisarDistancia": true,
    "VoltarSozinhos": false,
    "FicarEmMissoes": false,
    "AvisarArmados": true,
    "BipeDoMordomo": true,
    "VelocidadeDoMordomoKmh": 60
  },
  "AvisosDoMundo": {
    "AvisarRuaNova": true,
    "AvisarBairroNovo": true,
    "AvisarRumoNovo": false,
    "AvisarAreaRestrita": true,
    "AvisarProcurado": true
  },
  "Extras": {
    "AvisarFogo": true,
    "RaioDoFogo": 20.0,
    "VolumeDoTomDeFogo": 0.5,
    "IncendiosFlorestais": false,
    "MinutosEntreIncendios": 5,
    "FogoPertoViraIncendio": false,
    "QuemBrigaNoTumulto": "SoCivis",
    "IntensidadeDoTumulto": "Calma",
    "PoliciaNoTumulto": "Nenhuma",
    "ComentarioDoTumulto": "Breve",
    "AlarmesNoTumulto": true
  },
  "Voos": {
    "JogadorPilota": false,
    "Precisao": {
      "TonsDeVoo": true,
      "VolumeDosTons": 0.3,
      "AlturaDoPairar": 10,
      "AvisarPraAbrirOParaquedas": true,
      "AlturaPraAbrirOParaquedas": 200
    }
  }
}
```

- **Idioma:** `Automatico` usa o do jogo (ou o do Windows, se o mod não tem o do jogo). Ou `pt`, `en`, `es`, ou o nome de outro arquivo da pasta `lang`.
- **UsarSapiSeNaoHouverLeitor:** se nenhum leitor de tela estiver aberto, fala com a voz do Windows. Também no menu "Configurações". Se o leitor cair no meio do jogo, o mod tenta achar ele de novo sozinho.
- **AnunciarAoCarregar:** fala "GTA Acessível carregado" quando o jogo termina de carregar.
- **ProcurarAtualizacao:** uns 30 segundos depois de carregar, procura versão nova do mod no GitHub e avisa se tiver.
- **RaioDasListasDeProximidade:** até quantos metros as listas procuram.
- **LimiteDeItensNasListas:** quantos itens cada lista lê no máximo.
- **DetalharListasDeProximidade:** com `true`, as listas dizem o que pessoas e veículos estão fazendo (andando, dirigindo, parado, velocidade, quantas pessoas dentro, sirene), se a pessoa está com arma de fogo e qual, e se a porta está aberta, fechada ou trancada.
- **ModoDoAssistenteDeDirecao:** `Desligado`, `Assistivo`, `Completo` (o padrão) ou `Guiado`.
- **Direcao:** cada `AvisoDe...` pode ser `Fala`, `Tom` ou `Desligado`. `ForcaDoVolante` é o quanto o modo Completo corrige o volante, de 0 a 2. `SegundosAteOCarroDaFrente` é a distância que ele mantém, de 0,5 a 5 segundos. `VibracaoDoControle` faz o controle vibrar junto com os tons do assistente. `GravarDirecao` com `true` grava como você dirige (velocidade, pedais, volante, giro, tipo de rua, sentido, lado da pista, batidas e se o piloto estava ligado), quatro vezes por segundo, em `ModSettings\gtaAcessivel-direcao.csv`, pra ajustar o piloto automático. Vem desligado.
- **TonsDoAssistenteDeDirecao:** com `false`, os três tons do assistente param. A fala continua.
- **VolumeGeralDosTons:** de 0 a 1, o volume de todos os bipes do mod juntos. Multiplica o volume de cada recurso: com 0.85, tudo fica 15% mais baixo.
- **VolumeDosTonsDoAssistente:** de 0 a 1.
- **SegurarAceleradorColadoEmObstaculo:** com `false`, o assistente não segura o carro parado perto de um obstáculo.
- **NavegacaoCurvaACurva:** dirigindo com o bipe do alvo ligado, fala as curvas da rota do GPS do jogo ("Vire à esquerda em 120 metros", depois "Vire à esquerda agora"), mais cedo quanto mais rápido, e "Dê meia-volta" contra a rota. Com `false`, fica só o bipe.
- **LeitorDeMenuECelular:** com `false`, o mod não lê o menu de pausa nem o celular, e o Esc, o P e o Start voltam a pausar o jogo.
- **PosicaoNoMenuDePausa:** com `false`, o leitor do menu de pausa não diz a posição das categorias ("4 de 12").
- **LerMenusDeLoja:** com `false`, o mod não lê sozinho os menus das lojas (o Ctrl+NumPad menos continua).
- **Legendas:** `Ler` com `false` para a leitura das legendas. `LerObjetivos` com `false` deixa só os diálogos. `FalarOndeFicaOObjetivo` com `false` cala a fala de onde fica o alvo depois de cada objetivo (o Ctrl+NumPad ponto continua). `BipeAteOObjetivo` com `false` não liga sozinho o bipe até o alvo do objetivo. `MarcarDestinoDoJogo` com `false` não marca sozinho a próxima missão nem a rota da missão. `LerAjudas` com `false` para a leitura das caixas de ajuda. `AvisarFimDeMissao` com `false` cala "Missão concluída", "Morto", "Preso" e "Missão falhou". `LerTelaDeFalha` com `false` cala a leitura da tela de falha de missão (o Ctrl+NumPad 1 continua). `DescreverCenas` com `false` para a descrição das cenas. `Audiodescrever` com `false` para a audiodescrição escrita das cenas (aí a descrição pelos dados volta a valer nelas). `CenaEsperaAudiodescricao` com `false` para a cena seguir na velocidade normal durante a audiodescrição.
- **Vista:** `GuiarAteOAlvo` com `false` desliga o guia até o alvo nas câmeras de olhar (o Ctrl+NumPad 8 continua). `TonsDeGuia` com `false` deixa só a fala do guia. `VolumeDosTons` vai de 0 a 1.
- **SonsDosMenus:** com `false`, o menu do mod não toca os sons do jogo.
- **Controle:** `Ligado: false` desliga o menu pelo controle. `Atalho` são os botões que abrem o menu do mod. Segure o primeiro e aperte o outro. Valem R1, R2, R3, L1, L2, L3, A, B, X, Y e os nomes do Xbox (RB, RT, RS, LB, LT, LS).
- **Radar:** `Detalhe` 1 só bipa quando está quase encostando, 2 bipa a coisa mais perto, 3 bipa todas as zonas (as outras na metade do ritmo; só muda algo com `SoNaFrente` desligado). `SoNaFrente` bipa só o que está no caminho (ligado de fábrica). `BiparParedesAPe` com `true` bipa também parede, poste e mureta quando você está a pé. `AlcanceAPe` é até onde ele olha a pé, em metros (correndo, 25% a mais). `Volume` vai de 0 a 1. As `Nota...` são as notas de cada tipo, em Hz.
- **Combate:** `RaioDosInimigos` é até quantos metros procurar inimigo. `Volume` vai de 0 a 1. `TomDaInclinacao` toca um bipe mirando a pé quando a câmera sobe ou desce uma faixa (mais agudo pra cima). `MunicaoInfinita`, `JogadorInvencivel` e `PoliciaIgnora` são as ajudas do menu "Opções apelativas". `AlvoDaMira` é no que a mira presa segura: `"Pessoas"`, `"Veiculos"` ou `"Objetos"`. `RaioDosVeiculosNaMira` (250) e `RaioDosObjetosNaMira` (80) são até quantos metros ela procura veículos e objetos. `PrenderMiraNoVeiculo` com `false` deixa a mira presa só a pé. `TravarNoAlvoDaMissao` faz a mira presa valer em missão mesmo com `PrenderMira` desligado, e ir primeiro no que está marcado de vermelho. `NaoAtirarEmAmigo` segura o tiro, em missão, com um amigo na mira. `ProtegerSozinho` vai até o ponto e encosta na proteção quando a missão manda. `MirarNoPiloto` faz a mira ir sozinha pros inimigos com o piloto a pé ligado. `ProtegerNoPiloto` faz ele ir pra proteção mais perto na luta. `EmpunharArma` põe a sua arma na mão num tiroteio de missão, ou avisa que você não tem. O resto liga e desliga cada aviso, e também está no menu.
- **Arredores:** os avisos a pé. `QuedaMinima` é a altura, em metros, a partir da qual avisa. `GuiarAteItem` liga o bipe até o item. `VolumeDosTons` vai de 0 a 1 e vale também pra ele. `AnotarFolegoNoLog` grava no log os valores de fôlego do jogo, pra gente descobrir o que significam.
- **AvisosDoMundo:** `AvisarRuaNova` e `AvisarBairroNovo` falam sozinhos a rua e o bairro novos. `AvisarRumoNovo` fala o ponto cardeal quando você vira. `AvisarAreaRestrita` avisa quando Fort Zancudo ou a penitenciária aparecem perto (o aeroporto fica de fora), e quando você entra ou sai. Também estão no fim do menu "Mundo". `AvisarProcurado` fala quando o nível de procurado muda; está no menu "Jogador".
- **Segurancas:** `Limite` vai de 1 a 7 (até 6 com `FicarEmMissoes`). `Modelo` é a roupa: `Terno`, `LeaoDeChacara`, `Vigilante` ou `Executivo`. `Arma` é `Pistola`, `Submetralhadora`, `Fuzil` ou `Escopeta`. `Formacao` é `Solta`, `Circulo` ou `Linha`. `Colete` vai de 0 a 100. `Defender` desligado faz eles só acompanharem. `Estilo` é o jeito de lutar: `Equilibrado`, `Agressivo`, `Defensivo`, `DeLonge` ou `ColadoEmMim`. `Invenciveis` faz nada ferir os seguranças. `AvisarVida` fala quando a vida de um deles cai pra três quartos, metade e um quarto. `VoltarSozinhos` repõe quem morreu e traz quem ficou longe.
- **Extras:** `RaioDoFogo` é até quantos metros avisar fogo. `VolumeDoTomDeFogo` vai de 0 a 1. `MinutosEntreIncendios` é a espera entre um incêndio no mato e o próximo, de 1 a 60. `FogoPertoViraIncendio` liga o incêndio que nasce de fogo de verdade perto de você.
- **Voos:** `JogadorPilota` com `true` põe você no banco do piloto nos voos de avião. Em `Precisao`: `TonsDeVoo` liga os tons de altura e do alvo, `VolumeDosTons` vai de 0 a 1, `AlturaDoPairar` são os metros acima do alvo (2 a 150) em que o helicóptero fica parado, `AvisarPraAbrirOParaquedas` com `false` cala o "Abra o paraquedas agora" e `AlturaPraAbrirOParaquedas` são os metros do chão desse aviso e de onde o pouso guiado abre o paraquedas.
- **Extras, tumulto:** `QuemBrigaNoTumulto` é `SoCivis` (o padrão), `CivisEGangues`, `CivisEPolicia` ou `Todos`. Também está no menu "Extras". `IntensidadeDoTumulto` é `Calma` (o padrão) ou `Empenhada`. `PoliciaNoTumulto` é `Nenhuma` (o padrão), `VemAoLocal` ou `PrendeBrigoes`. `ComentarioDoTumulto` é `Desligado`, `Breve` (o padrão) ou `Detalhado`. `AlarmesNoTumulto` liga os alarmes de carro durante o tumulto.
- **Teclas:** cada ação recebe o nome de uma tecla do Windows Forms, como `NumPad0`, `F9` ou `L` (no teclado numérico, `Add` é o Mais, `Subtract` é o Menos e `Decimal` é o ponto). Dá pra juntar `Ctrl`, `Shift` e `Alt` com `+`. Cuidado com teclas que o jogo já usa. `VistaOuSituacao` (Ctrl+NumPad 8), `ManobraDeVooOuAlvoDaMira` (Ctrl+NumPad 9), `MenuDaLojaOuAlvoDaManobra` (Ctrl+NumPad Menos) e `RepetirTelaDeFalha` (Ctrl+NumPad 1) mudam com a situação. Quem quiser uma tecla só pra uma das coisas delas pode acrescentar a ação dela, que não tem tecla padrão: `OQueEstaNaVista`, `SituacaoOuTonsDeVoo`, `GuiaNaAgua`, `ManobraDeVooDePrecisao`, `TrocarAlvoDaMira`, `RepetirMenuDaLoja`, `TrocarAlvoDaManobra`, `ExplicarMinigame` ou `AlternarEcoDosAnalogicos`.

Depois de mudar o arquivo, aperte Ctrl+Shift+NumPad 0 no jogo.

## Estrutura do projeto

```
GTA/                      o projeto do mod
  GtaAcessivel.csproj
  ModPrincipal.cs         o script: iniciar, tick, teclas, encerrar
  Localizacao.cs          recurso: onde estou, data e hora
  Proximidades.cs         recurso: listas de veículos, portas, pessoas e objetos por perto
  Marcadores.cs           recurso: marcadores do mapa, waypoint e bipe até o alvo
  DestinoDoMapa.cs        recurso: segue sozinho o destino marcado no mapa
  CurvaACurva.cs          recurso: curvas da rota do GPS faladas ao dirigir
  MenuDePausa/            recurso: Esc, P e Start abrem o menu de pausa e o mod lê
  Personagens/            recurso: fala quem está destacado na roda de personagens
  Celular/                recurso: lê o celular, com uma classe por tela (início, contatos, ligação, mensagens, e-mail, ajustes, checklist)
  ProtecaoOnline.cs       recurso: aviso ao entrar no GTA Online
  Piloto/                 recurso: piloto automático, com uma classe por jeito de ir (carro, a pé, helicóptero, avião, barco)
  Radar/                  recurso: radar de bipes
    Radar.cs              o ciclo: varrer, bipar, ligar e desligar
    RadarVarredura.cs     acha o que tem em cada zona
    RadarBipes.cs         escolhe qual zona bipa, quando e com que som
    RadarConsulta.cs      a tecla de consulta (NumPad Barra)
    ConfiguracaoDoRadar.cs, ZonaDoRadar.cs, PosturaDoRadar.cs, LequeDeSondas.cs
  Direcao/                recurso: assistente de direção (freio, avisos, faixa, encostar)
  Combate/                recurso: inimigos, mira, acertos e munição
  Arredores/              recurso: avisos a pé (queda, água, veículo vindo, portas)
  AvisosDoMundo/          recurso: avisos sozinhos de rua, bairro e rumo novos, de área restrita e de procurado
  Segurancas/             recurso: seguranças e mordomo
  Extras/                 recurso: tumulto, aviso de fogo, incêndios florestais, e comer, beber e fumar
  Legendas/               recurso: lê as legendas e as ajudas do jogo na hora, e avisa o fim da missão, a morte e a prisão
  Cenas/                  recurso: descreve as cenas com os dados do jogo
  Lojas/                  recurso: lê o menu comum das lojas (armas, roupas, máscaras, barbeiro, tatuagem, oficina)
  Funcoes/                recurso: teleporte e criação de veículos
  Voos/                   recurso: voos de avião entre pistas e até o waypoint, e táxi de helicóptero
  VooDePrecisao/          recurso: tons de altura e do alvo, pairar, gancho do Cargobob, encostar em avião e pouso de paraquedas
  Menu/                   recurso: menu do mod
    MenuDoMod.cs          navegar e acompanhar itens
    MenuDoJogador.cs, MenuDoVeiculo.cs, MenuDoMundo.cs   os itens de cada menu
    Acompanhamento.cs     itens falados sozinhos quando mudam
  Controle/               recurso: o menu do mod pelo controle (R3 e R1)
  Configuracao.cs         gtaAcessivel.json e nomes das ações
  Tolk.cs                 ponte direta pro Tolk.dll
  Idiomas/                idioma da fala: Idioma.cs (qual é e as traduções), Texto.cs (traduz uma fala) e a troca pelo menu
  Core/                   peças que todo recurso usa
    Fala.cs               fala com prioridade (Ambiente, Informativa, Crítica), e recarrega o Tolk se o leitor cair
    Sons.cs               toca os .wav com o NAudio
    SonsDoJogo.cs         os sons de navegar dos menus do jogo
    Tons.cs               gera tons na hora (avisos que mudam de altura, nota que desliza, lado do fone)
    Sonda.cs              cápsula lançada no mundo pra achar parede, sem travar o tick
    Geometria.cs          distância, lado e direção no plano do chão
    Bussola.cs            direção em palavras (nordeste, à direita, atrás)
    TextoDeDistancia.cs   distância em palavras (12 metros, 2,4 quilômetros)
    TextoDoJogo.cs        textos do jogo, só quando servem pra ser falados
    Veiculos.cs           veículo atual, nome dele, se é de rua
    Corpo.cs              o jogador ou o carro dele, altura dos pés e do peito
    Intervalo.cs          roda algo só a cada N milissegundos
    EsperaCrescente.cs    tenta de novo com espera que dobra a cada falha
    Relogio.cs            tempo real desde que o mod carregou
    GestoDeTecla.cs       toque, toque duplo e segurar
    Numeros.cs            limitar valor, porcentagem, dar a volta numa lista
    MenuFalado.cs         menu que só existe na fala
    Armas.cs              nome e munição da arma
    Pessoas.cs            policial ou não, linha de visão
    NomeDePessoa.cs       nome de quem é da história, ou o tipo da pessoa
    TextoDoClima.cs       o clima em palavras
    Terreno.cs            chão e rua mais perto
    Relevo.cs             altura do terreno no mapa todo, pra voar
    Agua.cs               altura da água num ponto
    TarefaDoJogo.cs       diz se uma tarefa ainda está ativa
    TesteDeEspaco.cs      diz se um espaço está livre
    CargaDeModelo.cs      carrega um modelo do jogo sem travar
    Limpeza.cs            apaga várias coisas sem um erro parar o resto
    ParteDoTick.cs        parte do tick que não cala as outras se der erro
    Interrupcao.cs        diz quando desfazer o que o mod mudou no jogo
    TextoDePosicao.cs     "12 metros, à direita, acima"
    MomentoDoJogo.cs      diz se dá pra agir agora, ou o motivo
    FiltroDeRepeticao.cs  ignora tecla segurada
    TextosNaTela.cs       a legenda e a caixa de ajuda que estão na tela
    TextoCruDoJogo.cs     limpa a legenda e a ajuda, separa objetivo de diálogo
    Estatistica.cs        um número das estatísticas do jogo, por personagem
    MemoriaDoJogo.cs      ler a memória dos scripts do jogo
    Teclas.cs             converte "Ctrl+NumPad0" em tecla e acha a ação
    Log.cs                gtaAcessivel.log
    Caminhos.cs           pastas do mod
  scripts/                dados do mod (as traduções em lang/), vão pra scripts\GtaAcessivel\
Iniciador/                IniciadorGtaAcessivel.exe, fala ao abrir e ao fechar o jogo
Extrator/                 ExtratorGtaAcessivel.exe, tira o pausemenu.xml dos .rpf do jogo
RecursosExternos/
  native/                 Tolk e clientes de leitor de tela (fora do Git)
  sons/                   sons .wav do mod
docs/ajuda/               como jogar com o mod, pra quem joga
docs/planos/              planos e anotações de cada etapa
CHANGELOG.md              o que mudou em cada versão
```

O `ModPrincipal` é uma classe parcial: cada recurso fica no seu arquivo, mas continua sendo a mesma classe, então todos enxergam a configuração e o estado do mod.

### Como falar

Nunca chame o `Tolk` direto. Use `Fala.Pedir("texto")`. A fala sai no fim do frame, junto com as outras pedidas no mesmo frame, na ordem de prioridade:

- `PrioridadeDaFala.Critica`: perigo, chegada. Sempre interrompe.
- `PrioridadeDaFala.Informativa`: resposta a uma tecla. É o padrão.
- `PrioridadeDaFala.Ambiente`: informação de fundo. Só fala se o leitor estiver quieto.

### Como adicionar um recurso

1. Crie um arquivo em `GTA/`, por exemplo `Velocimetro.cs`, com `public partial class ModPrincipal` e os métodos do recurso.
2. Se ele usar uma tecla, adicione o nome da ação em `Acoes` e a tecla padrão em `Configuracao.Teclas`, no `Configuracao.cs`.
3. Ligue a ação ao método com uma linha em `LigarAcoes`, no `ModPrincipal.cs`.
4. Se ele precisar rodar todo frame, acrescente uma linha em `CriarPartesDoTick`, no `GTA/ModPrincipal.cs`.
5. Anote a mudança no `CHANGELOG.md`.

## Claude Code no repo

O repo já vem pronto pro Claude Code:

- `CLAUDE.md`: o contexto do projeto, as regras e as armadilhas. O `AGENTS.md` aponta pra ele.
- `.claude/agents/`: `gta-implementador`, `gta-revisor` e `pesquisador-natives`.
- `.claude/skills/`: `novo-recurso`, `nova-tecla` e `usar-native`. O `README.md` de lá explica como usar.
- `.claude/rules/`: lembretes que carregam ao abrir certos arquivos.
- `.claude/settings.json`: libera `dotnet build` e comandos de leitura do git sem perguntar.
- `.mcp.json` e `.serena/`: ligam a Serena, que deixa o Claude consultar e renomear o código por símbolo (quem usa, quem herda, onde está). Não é obrigatória. Pra usar, instale os dois programas abaixo, abra o Claude Code de novo na pasta e aprove o servidor `serena`. Na primeira vez ela baixa o leitor de C# e demora mais.

```
winget install --id astral-sh.uv -e
winget install --id Microsoft.DotNet.Runtime.10 -e
```

- O `.mcp.json` também liga o Context7, a documentação das bibliotecas (Script Hook V .NET, natives, NAudio). Não precisa instalar nada nem de conta: só aprove o servidor `context7`.

## Automações no GitHub

- **Build** (`.github/workflows/build.yml`): compila a cada push na main e em todo PR, e guarda o mod compilado por 7 dias na aba Actions. Roda no Linux, leva de 1 a 2 minutos e não roda quando só muda documentação.
- **Claude Code** (`.github/workflows/claude.yml`): escreva `@claude` numa issue, num comentário ou numa revisão de PR, e o Claude responde ou faz a mudança numa branch. Só roda quando tem `@claude`. Cada chamada costuma levar de 3 a 10 minutos de Actions no Linux e usa o limite do seu plano do Claude.
- **Modelos de issue**: "Problema" e "Novo recurso", em português.

Repo privado tem uma cota de minutos de Actions por mês, que depende do plano da conta do GitHub. Runner Linux conta 1 minuto por minuto, e Windows conta 2. Por isso os dois workflows usam Linux. A aba Actions das configurações da conta mostra o quanto já foi usado.

### O secret que falta

O workflow do Claude precisa de um secret chamado `CLAUDE_CODE_OAUTH_TOKEN`. Só o dono do repo pode colocar:

1. No computador, com o Claude Code instalado, rode `claude setup-token` e copie o token que ele mostrar.
2. No GitHub, abra o repo, vá em Settings, depois Secrets and variables, depois Actions, e aperte "New repository secret".
3. Nome: `CLAUDE_CODE_OAUTH_TOKEN`. Valor: o token. Salve.

O app do Claude no GitHub também precisa ter acesso a este repo.

Se preferir pagar por uso com uma chave da API em vez do plano, crie o secret `ANTHROPIC_API_KEY` e troque, no `claude.yml`, a linha `claude_code_oauth_token: ${{ secrets.CLAUDE_CODE_OAUTH_TOKEN }}` por `anthropic_api_key: ${{ secrets.ANTHROPIC_API_KEY }}`.

## Estado atual

O projeto compila, mas ainda não foi testado dentro do jogo.
