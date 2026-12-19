# acessible-gta-v

Mod para GTA V que torna o jogo acessível.

O objetivo é deixar o modo história do GTA V de PC jogável por pessoas cegas, com fala pelo leitor de tela (NVDA, JAWS etc.) e sons de orientação. O projeto ainda está no começo: por enquanto ele fala quando carrega, diz onde você está e diz a data e a hora do jogo.

## Aviso importante: só modo história

Não entre no GTA Online com este mod (nem com o Script Hook V) instalado. Mods no online podem dar banimento.

Se alguém entrar no Online por engano, o Script Hook V fecha o jogo sozinho. O mod não consegue impedir isso. O que ele faz é perceber o começo da troca e falar "Atenção: não é possível jogar online com o mod ligado". Se você abriu o jogo pelo iniciador, ele também explica por voz, depois que o jogo fecha, que foi por causa do Online.

Pra não cair na tela de escolha de modo, deixe o jogo abrindo direto no modo história. Na Steam: botão direito no GTA V na biblioteca, Propriedades, e em Opções de inicialização escolha o modo história.

## Sobre o código

A organização do projeto segue a do gta11y-revo, pra quem conhece ele se achar aqui. Mas todo o código deste repositório foi escrito do zero: ele não usa código do GTA11y nem do gta11y-revo, que só serviram de referência de ideias, de organização e de quais funções do jogo existem.

## Requisitos

- **GTA V Legacy de PC** (Steam, Epic ou Rockstar). A versão Enhanced ainda não é suportada pelo Script Hook V.
- **Script Hook V**, de Alexander Blade (`ScriptHookV.dll` e `dinput8.dll`), na versão que bate com a do seu jogo.
- **Script Hook V .NET (SHVDN) v3**, com a pasta `scripts` criada dentro da pasta do jogo.
- **.NET Framework 4.8** no Windows (já vem no Windows 10 e 11 atualizados).
- **Tolk**, na versão de 64 bits: `Tolk.dll` e `nvdaControllerClient64.dll` (e, se usar JAWS, `SAAPI64.dll`).

## Como compilar

Precisa do .NET SDK 8 ou mais novo. Compila no Windows e também no Linux.

```
dotnet build -c Release
```

O resultado fica em `GTA/bin/Release/`.

Se a pasta `scripts` do seu jogo existir, o build já copia o mod pra lá. O caminho padrão é o da Steam. Se o seu for outro, passe ele assim:

```
dotnet build -c Release -p:PastaScriptsGta="D:\Jogos\Grand Theft Auto V\scripts"
```

Ou mude a propriedade `PastaScriptsGta` no `GTA/GtaAcessivel.csproj`.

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

## Abrir o jogo pelo iniciador

O mod só começa a rodar quando o modo história termina de carregar. Antes disso, na tela inicial e no carregamento, ele fica mudo, porque o Script Hook V ainda não está rodando scripts.

Pra cobrir essa parte existe o `IniciadorGtaAcessivel.exe`. Abra o jogo por ele, em vez do atalho normal:

1. Ele fala "Abrindo o GTA V" e abre o jogo (pela Steam, ou pelo `PlayGTAV.exe` na Epic e na Rockstar).
2. Ele espera o jogo fechar, sem janela.
3. Quando o jogo fecha, ele fala "O GTA V fechou". Se o mod tiver percebido a troca pro Online, ele explica que foi por isso.

Ele não lê a tela inicial do jogo: isso ninguém de fora do jogo consegue ler.

## Teclas

As teclas seguem o teclado numérico, como no gta11y-revo. O NumLock precisa estar ligado.

| Tecla | O que faz |
|---|---|
| NumPad 0 | Fala a rua, o cruzamento (se houver), o bairro e quanto dinheiro você tem |
| Ctrl+NumPad 0 | Fala a hora e a data do jogo |
| Ctrl+NumPad 2 | Liga e desliga todas as teclas do mod |
| Ctrl+Shift+NumPad 0 | Recarrega a configuração sem fechar o jogo |
| NumPad 4 | Lista os veículos por perto |
| NumPad 5 | Lista as portas e portões por perto |
| NumPad 6 | Lista as pessoas por perto |
| NumPad 8 | Lista os objetos por perto |
| NumPad asterisco | Liga e desliga o piloto automático: a pé, de carro, helicóptero, avião ou barco |
| Seta direita / esquerda | Com o piloto ligado: mais rápido ou mais devagar (a pé, correr ou andar) |
| Seta pra cima / pra baixo | Com o piloto de helicóptero ou avião ligado: mais alto ou mais baixo, 20 metros por toque |
| NumPad Mais | Vai pro próximo marcador do mapa (do mais perto pro mais longe): fala nome, distância e direção, marca o waypoint nele e liga o bipe até ele |
| NumPad Menos | Mesmo que o NumPad Mais, mas volta pro marcador anterior |
| NumPad ponto, um toque | Fala pra onde você está virado (norte, nordeste...) |
| NumPad ponto, dois toques | Liga ou desliga o bipe que guia até o waypoint. Sem waypoint, guia até o marcador mais perto |
| Ctrl+NumPad asterisco | Troca o modo do assistente de direção: Desligado, Assistivo, Completo |
| Esc | Abre o menu de pausa sem pausar, pro mod conseguir ler |
| NumPad Barra (/) | Um toque: o que tem em volta. Dois toques: o que tem à frente. Segurar: onde estou |
| Ctrl+NumPad Barra | Liga e desliga o radar de bipes |
| NumPad 7 / 9 | Menu do mod: menu anterior ou próximo |
| NumPad 1 / 3 | Menu do mod: item anterior ou próximo |
| NumPad 2 | Menu do mod: escolhe o item. Comando é executado; valor passa a ser acompanhado, ou para de ser |

As listas vão do mais perto pro mais longe. Cada item diz o que é, a distância em metros e a direção na bússola, e a altura quando está 2 metros ou mais acima ou abaixo de você. O nome do veículo vem do próprio jogo. Pessoas são ditas pelo tipo (Homem, Mulher, Policial, Michael...). Objetos ainda não têm nome, só o tamanho. Se tiver mais itens que o limite, a lista termina com "e mais 3".

O bipe sai do lado em que o alvo está, fica mais rápido quanto mais perto e mais grave quando o alvo está atrás de você. São sempre dois toques curtos e iguais: agudos e lisos no waypoint, mais graves no marcador. A uns 10 metros ele fala que você chegou e desliga. Dirigindo, ele também fala as curvas da rota do GPS do jogo.

### Menu do mod

O menu do mod só existe na fala: não abre nada na tela, não pausa o jogo e funciona a qualquer hora. Cada item é lido na hora, e o menu lembra onde você parou.

- **Jogador:** vida, colete, procurado (estrelas, e se a polícia perdeu você de vista), arma, munição, situação (a pé, nadando, caindo, em cobertura...) e dinheiro.
- **Veículo:** velocidade, nome, motor, lataria, tanque, pneus furados, posição (no chão, no ar, de cabeça pra baixo), faróis, passageiros, altura do chão e trem de pouso. A pé, diz "sem veículo".
- **Mundo:** lugar, pra onde você está virado, hora, data, clima e próximo clima.
- **Combate**, **Avisos a pé** e **Direção:** consulta e liga ou desliga cada aviso (veja as partes deles abaixo).
- **Teleporte:** leva você, com o veículo se estiver dirigindo, pro waypoint, pro marcador que está seguindo (ou o mais perto) e pro lugar mais perto de cada tipo, como casa, loja de armas, oficina e hospital. Se não achar chão seguro, volta pra onde você estava. Teleportar no meio de uma missão pode atrapalhar a missão.
- **Criar veículo:** escolha uma categoria com NumPad 2, ande nos modelos com NumPad 1 e 3 e crie com NumPad 2. O veículo aparece perto de você, e o mod diz de que lado. "Voltar às categorias" é o último item. O mod guarda até 5 veículos criados e apaga o mais antigo.
- **Seguranças:** chamar e comandar seguranças, e o mordomo, que traz um veículo ou dirige pra você (veja a parte deles abaixo).
- **Extras:** começar e parar um tumulto, ver a situação dele, achar e apagar fogo, e tomar refrigerante ou cerveja (veja a parte deles abaixo).
- **Funções:** reparar e desvirar o veículo, encher vida e colete, subir e baixar o nível de procurado, marcar waypoint onde você está.

Num item de valor, NumPad 2 **acompanha** o item: ele passa a ser falado sozinho quando muda, no máximo a cada 3 segundos. Dá pra acompanhar vários. Ex.: acompanhe Vida e ela é falada quando você se machuca; acompanhe Lugar e o mod fala cada rua nova. Aperte de novo no mesmo item pra parar. A lista de acompanhados zera quando o jogo fecha.

### Combate

O mod avisa quando aparece inimigo, quantos são e onde está o mais próximo, e diz quando o perigo acabou. Cada inimigo próximo bipa do lado dele: um som áspero que despenca, mais grave se ele está atrás de você. Com a arma apontada, o mod diz quem está na mira e se morreu.

Estalo agudo é acerto, estalo com uma nota mais aguda é tiro na cabeça, e três notas descendo é morte. Só tocam quando foi você.

Ao trocar de arma, ele fala o nome e a munição, e avisa pente baixo, pente vazio e fim da munição.

No menu "Combate" você consulta os inimigos e liga ou desliga cada aviso. "Prender a mira no inimigo" vem desligado: ligado, segurar o botão de mirar vira a mira pro inimigo visível mais perto do centro. Só funciona a pé e com arma de fogo.

### Avisos a pé

Andando a pé, o mod avisa sozinho:

- **Queda ou barranco à frente**, com a altura aproximada da queda e um tom que despenca.
- **Água funda à frente**, com um tom grave.
- **Veículo vindo na sua direção**, com o lado e duas notas que sobem.
- **Lugar fechado e escada de mão**, quando você entra e sai.
- **Portas e itens de pegar por perto**, desligados de fábrica.

Ligue ou desligue cada um no menu "Avisos a pé".

### Seguranças e mordomo

No menu "Seguranças" você chama até 3 seguranças (dá pra mudar, até 6). Eles seguem você, entram no carro e defendem você. O primeiro é o mordomo: ele traz seu último veículo ou um carro novo, avisa quando sai e quando chega, com a distância e o lado, e buzina. Com você num veículo parado, ele também pega o volante e leva você até o waypoint.

O item "Equipe" diz onde cada um está e quanta vida tem. Os seguranças vão embora se você morre, é preso, troca de personagem ou começa uma missão. A opção "Ficar em missões" muda o caso das missões. O carro novo que o mordomo trouxe some junto com ele, a não ser que você esteja dentro.

O radar bipa os seguranças como pessoas, porque eles ocupam espaço de verdade.

### Extras

**Tumulto:** as pessoas da rua brigam entre si, em quatro fases que sobem em cinco minutos. Você não é alvo. Se alguém se virar contra você, o mod avisa e tira essa pessoa da briga. Para sozinho se você morrer, for preso, trocar de personagem ou entrar numa cena ou missão.

**Fogo:** o mod avisa fogo por perto, com lado e distância, e quando você ou o seu veículo está queimando. Três estalos graves tocam do lado do fogo. "Apagar fogo em volta" apaga tudo em 30 metros. O aviso pode ser desligado no menu.

**Bebidas:** refrigerante recupera um pouco da vida. Cerveja faz o personagem cambalear por um minuto cada, até três. "Cortar efeito da bebida" acaba na hora.

### Piloto automático

No banco do motorista de um carro, moto ou caminhão, o NumPad asterisco passa a direção pro jogo. Com waypoint marcado no mapa, ele leva você até lá, respeitando sinal e parando pra carros e pedestres, e avisa a distância ao sair. Sem waypoint, fica passeando pela cidade. Começa a 50 km/h.

- Marcar um waypoint no meio do caminho troca o destino.
- Na chegada ele diz "Chegou ao destino" e devolve o controle.
- Se o carro ficar parado uns 8 segundos longe do destino, ele refaz a rota.
- Sair do banco do motorista ou o carro quebrar desliga o piloto, falando o motivo.
- As setas só mudam a velocidade com o piloto ligado. Fora dele, continuam sendo do jogo (celular).

O mesmo NumPad asterisco serve pros outros jeitos de ir:

- **A pé:** anda pelo caminho do jogo até o waypoint. Ande ou pule pra retomar o controle. Cuidado: ele atravessa a rua sem esperar os carros.
- **Helicóptero:** sobe, voa e pousa perto do destino, falando cada fase. No ar e sem waypoint, pousa ali perto.
- **Avião:** ligue já voando, a mais de 40 metros do chão. Ele vai até o destino e fica circulando; não decola nem pousa.
- **Barco:** vai até a água mais perto do destino e diz quanto falta por terra.

No helicóptero e no avião, as setas pra cima e pra baixo mudam a altitude; nessa hora a seta pra cima não abre o celular. No ar, aperte a tecla do piloto duas vezes pra assumir o controle. Em qualquer jeito, o piloto desliga e avisa se você morrer, for preso ou o jogo assumir o controle.

### Assistente de direção

Vem desligado. Ctrl+NumPad asterisco passa pelos modos Desligado, Assistivo e Completo, e guarda a escolha na configuração. No Assistivo, você dirige e o mod olha à frente do carro: calcula em quanto tempo você bate no que está lá (carro, pessoa, parede, objeto) e avisa ou freia conforme esse tempo. Quanto mais rápido você vai, mais cedo ele age. Com o piloto automático ligado, o assistente fica quieto.

Os três tons:

- **Tom limpo que sobe:** tem algo à frente, a uns 3 segundos ou menos. Quanto mais agudo e rápido, mais perto.
- **Zumbido fixo:** freia agora. Começa uns 1,8 segundo antes da batida e fica mais rápido e mais alto.
- **Ronco grave:** você está parado, colado num obstáculo, e tentando acelerar. O mod segura o acelerador até o caminho abrir. Dá pra dar ré normalmente.

Quando ele freia sozinho, fala "Freio automático".

No Assistivo e no Completo, o mod também avisa quando você sai da pista, entra na contramão, chega num cruzamento, vai rápido demais pra uma curva forte (só no Assistivo) ou acelera sem sair do lugar. No menu Direção, cada aviso de rua pode ser fala, tom ou desligado; o de carro preso liga e desliga.

No **Completo**, você acelera e o mod segura o carro na faixa, reduz antes das curvas e mantém distância do carro da frente. Mexeu no volante, o controle é seu na hora. Se o mod não souber onde está a faixa, ele solta o volante e avisa. Nos cruzamentos, quem escolhe o caminho é você. Com o menu de pausa aberto pelo mod, que não pausa o jogo, ele continua guiando.

**Encostar o carro**, no menu Direção, reduz na sua faixa e depois para o carro na beira direita da pista. Freio ou volante cancela. Na contramão ele não encosta.

### Menu de pausa e celular

O pause de verdade do GTA V congela o mod, e aí ele não fala nada. Por isso o **Esc** abre o mesmo menu de pausa sem pausar o jogo, e o mod lê. O **P** continua abrindo o pause normal, que fica mudo.

- Dentro do menu, mexa com as setas ou WASD, Enter pra entrar e Backspace ou Esc pra voltar. Esc na barra de abas fecha o menu.
- Ao abrir ele diz "Menu de pausa, Mapa, aba". Na barra de abas, esquerda e direita dizem o nome da aba. O nome vem do próprio jogo, no idioma em que ele está (em português, se o jogo estiver em português).
- Dentro de uma aba, cada opção nova diz "Item desconhecido". O jogo não entrega o texto da opção, e os nomes ainda não foram mapeados. O mod não chuta nome.
- O celular diz quando abre (com a marca do aparelho: iFruit, Badger ou Facade), quando fecha, qual app abriu (Contatos, Mensagens, E-mail, Internet, Câmera...) e o número da opção focada ("Item 3"). Ao voltar pra tela inicial, diz "Tela inicial".
- Com o menu de pausa aberto, o celular fica quieto.

Desligue tudo com `LeitorDeMenuECelular: false`. Aí o Esc volta a pausar normalmente. Ctrl+NumPad 2 (teclas do mod desligadas) também devolve o Esc pro jogo.

### Radar de bipes

O radar olha quatro zonas (esquerda, frente, direita, e atrás quando você anda de ré) e bipa o que tem lá. Funciona a pé e no carro. Só a coisa mais urgente bipa de cada vez.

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

O `ExtratorGtaAcessivel.exe` tira o `pausemenu.xml` de dentro dos arquivos `.rpf` da sua cópia do jogo. É dele que vão sair os nomes das opções do menu de pausa. Roda uma vez só, não vai junto do mod e não muda nada no jogo.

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

O `gtaAcessivel.json` fica assim:

```json
{
  "UsarSapiSeNaoHouverLeitor": true,
  "AnunciarAoCarregar": true,
  "RaioDasListasDeProximidade": 25.0,
  "LimiteDeItensNasListas": 10,
  "DetalharListasDeProximidade": false,
  "ModoDoAssistenteDeDirecao": "Desligado",
  "TonsDoAssistenteDeDirecao": true,
  "VolumeDosTonsDoAssistente": 0.5,
  "SegurarAceleradorColadoEmObstaculo": true,
  "NavegacaoCurvaACurva": true,
  "LeitorDeMenuECelular": true,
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
    "EscolherItem": "NumPad2"
  },
  "Radar": {
    "Ligado": true,
    "Detalhe": 2,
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
    "PrenderMira": false,
    "TonsDeAcerto": true,
    "AvisarMunicao": true,
    "Volume": 0.5
  },
  "Direcao": {
    "AvisoDeSaidaDaPista": "Fala",
    "AvisoDeContramao": "Fala",
    "AvisoDeCruzamento": "Fala",
    "AvisoDeCurvaForte": "Fala",
    "AvisarCarroPreso": true,
    "ForcaDoVolante": 1.0,
    "SegundosAteOCarroDaFrente": 1.6
  },
  "Arredores": {
    "AvisarQueda": true,
    "AvisarAgua": true,
    "AvisarVeiculoVindo": true,
    "AvisarLugarFechado": true,
    "AvisarEscadaDeMao": true,
    "AvisarPortas": false,
    "AvisarItens": false,
    "QuedaMinima": 1.5,
    "VolumeDosTons": 0.5,
    "AnotarFolegoNoLog": true
  },
  "Segurancas": {
    "Limite": 3,
    "Defender": true,
    "AvisarDistancia": true,
    "VoltarSozinhos": false,
    "FicarEmMissoes": false,
    "VelocidadeDoMordomoKmh": 60
  },
  "Extras": {
    "AvisarFogo": true,
    "RaioDoFogo": 20.0,
    "VolumeDoTomDeFogo": 0.5
  }
}
```

- **UsarSapiSeNaoHouverLeitor:** se nenhum leitor de tela estiver aberto, fala com a voz do Windows.
- **AnunciarAoCarregar:** fala "GTA Acessível carregado" quando o jogo termina de carregar.
- **RaioDasListasDeProximidade:** até quantos metros as listas procuram.
- **LimiteDeItensNasListas:** quantos itens cada lista lê no máximo.
- **DetalharListasDeProximidade:** com `true`, as listas dizem o que pessoas e veículos estão fazendo (andando, dirigindo, parado, velocidade, quantas pessoas dentro, sirene) e se a porta está aberta, fechada ou trancada.
- **ModoDoAssistenteDeDirecao:** `Desligado`, `Assistivo` ou `Completo`.
- **Direcao:** cada `AvisoDe...` pode ser `Fala`, `Tom` ou `Desligado`. `ForcaDoVolante` é o quanto o modo Completo corrige o volante, de 0 a 2. `SegundosAteOCarroDaFrente` é a distância que ele mantém, de 0,5 a 5 segundos.
- **TonsDoAssistenteDeDirecao:** com `false`, os três tons do assistente param. A fala continua.
- **VolumeDosTonsDoAssistente:** de 0 a 1.
- **SegurarAceleradorColadoEmObstaculo:** com `false`, o assistente não segura o carro parado perto de um obstáculo.
- **NavegacaoCurvaACurva:** dirigindo com o bipe do alvo ligado, fala as curvas da rota do GPS do jogo ("Vire à esquerda em 120 metros", depois "Vire à esquerda agora"). Com `false`, fica só o bipe.
- **LeitorDeMenuECelular:** com `false`, o mod não lê o menu de pausa nem o celular, e o Esc volta a pausar o jogo.
- **Radar:** `Detalhe` 1 só bipa quando está quase encostando, 2 bipa a coisa mais perto, 3 bipa todas as zonas (as outras na metade do ritmo). `AlcanceAPe` é até onde ele olha a pé, em metros (correndo, 25% a mais). `Volume` vai de 0 a 1. As `Nota...` são as notas de cada tipo, em Hz.
- **Combate:** `RaioDosInimigos` é até quantos metros procurar inimigo. `Volume` vai de 0 a 1. O resto liga e desliga cada aviso, e também está no menu.
- **Arredores:** os avisos a pé. `QuedaMinima` é a altura, em metros, a partir da qual avisa. `VolumeDosTons` vai de 0 a 1. `AnotarFolegoNoLog` grava no log os valores de fôlego do jogo, pra gente descobrir o que significam.
- **Segurancas:** `Limite` vai de 1 a 6. `Defender` desligado faz eles só acompanharem. `VoltarSozinhos` repõe quem morreu e traz quem ficou longe.
- **Extras:** `RaioDoFogo` é até quantos metros avisar fogo. `VolumeDoTomDeFogo` vai de 0 a 1.
- **Teclas:** cada ação recebe o nome de uma tecla do Windows Forms, como `NumPad0`, `F9` ou `L` (no teclado numérico, `Add` é o Mais, `Subtract` é o Menos e `Decimal` é o ponto). Dá pra juntar `Ctrl`, `Shift` e `Alt` com `+`. Cuidado com teclas que o jogo já usa.

Depois de mudar o arquivo, aperte Ctrl+Shift+NumPad 0 no jogo.

## Estrutura do projeto

```
GTA/                      o projeto do mod
  GtaAcessivel.csproj
  ModPrincipal.cs         o script: iniciar, tick, teclas, encerrar
  Localizacao.cs          recurso: onde estou, data e hora
  Proximidades.cs         recurso: listas de veículos, portas, pessoas e objetos por perto
  Marcadores.cs           recurso: marcadores do mapa, waypoint e bipe até o alvo
  CurvaACurva.cs          recurso: curvas da rota do GPS faladas ao dirigir
  LeitorDeMenu.cs         recurso: Esc abre o menu de pausa sem pausar e o mod lê
  LeitorDeCelular.cs      recurso: lê o celular (abrir, fechar, app, opção)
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
  Segurancas/             recurso: seguranças e mordomo
  Extras/                 recurso: tumulto, aviso de fogo e bebidas
  Funcoes/                recurso: teleporte e criação de veículos
  Menu/                   recurso: menu do mod
    MenuDoMod.cs          navegar e acompanhar itens
    MenuDoJogador.cs, MenuDoVeiculo.cs, MenuDoMundo.cs   os itens de cada menu
    Acompanhamento.cs     itens falados sozinhos quando mudam
  Configuracao.cs         gtaAcessivel.json e nomes das ações
  Tolk.cs                 ponte direta pro Tolk.dll
  Core/                   peças que todo recurso usa
    Fala.cs               fala com prioridade (Ambiente, Informativa, Crítica)
    Sons.cs               toca os .wav com o NAudio
    Tons.cs               gera tons na hora (avisos que mudam de altura, nota que desliza, lado do fone)
    Sonda.cs              cápsula lançada no mundo pra achar parede, sem travar o tick
    Geometria.cs          distância, lado e direção no plano do chão
    Bussola.cs            direção em palavras (nordeste, à direita, atrás)
    TextoDeDistancia.cs   distância em palavras (12 metros, 2,4 quilômetros)
    TextoDoJogo.cs        textos do jogo, só quando servem pra ser falados
    Veiculos.cs           veículo atual, nome dele, se é de rua
    Corpo.cs              o jogador ou o carro dele, altura dos pés e do peito
    Intervalo.cs          roda algo só a cada N milissegundos
    Relogio.cs            tempo real desde que o mod carregou
    GestoDeTecla.cs       toque, toque duplo e segurar
    Numeros.cs            limitar valor, porcentagem, dar a volta numa lista
    MenuFalado.cs         menu que só existe na fala
    Armas.cs              nome e munição da arma
    Pessoas.cs            policial ou não, linha de visão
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
    Idioma.cs             português do Brasil pra números e datas
    Teclas.cs             converte "Ctrl+NumPad0" em tecla e acha a ação
    Log.cs                gtaAcessivel.log
    Caminhos.cs           pastas do mod
  scripts/                dados do mod (mapas, tabelas), vão pra scripts\GtaAcessivel\
Iniciador/                IniciadorGtaAcessivel.exe, fala ao abrir e ao fechar o jogo
Extrator/                 ExtratorGtaAcessivel.exe, tira o pausemenu.xml dos .rpf do jogo
RecursosExternos/
  native/                 Tolk e clientes de leitor de tela (fora do Git)
  sons/                   sons .wav do mod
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
