# Nomes das opções do menu de pausa

Hoje o leitor fala o nome das abas (vindo do texto do jogo, no idioma dele) e diz "Item desconhecido" nas opções dentro das abas. Este plano é pra trocar esse "Item desconhecido" pelo nome de verdade, em português.

## Como o nome tem que sair

A nossa tabela guarda só a chave do texto de cada opção (ex.: `PM_SCR_SET`), nunca o texto. O texto vem do jogo na hora, com `Game.GetLocalizedString`, e já sai no idioma em que o jogo está. Assim, com o jogo em português, tudo sai em português.

## De onde tirar as chaves

As chaves e a ordem das opções estão no `pausemenu.xml` do próprio jogo, dentro dos arquivos `.rpf` da pasta do GTA V (o mais novo deve estar no `update\update.rpf`, em `common\data\ui\pausemenu.xml`; falta confirmar na cópia do jogo).

O que não dá pra usar:

- **A tabela do gta11y-revo** (`gta11y-menulabels.json`): não tem licença.
- **O `pausemenu.xml` do repositório do FiveM**, que é de onde o Revo tira: é a versão modificada do FiveM (a lista de abas lá já é diferente da do modo história), e a licença é a da Rockstar pro FiveM, que não deixa reaproveitar.

O caminho é tirar o arquivo da cópia do jogo do Igor, uma vez, e rodar um gerador nosso que lê o XML e escreve a tabela de chaves em `GTA/scripts/`.

Pra tirar o arquivo do `.rpf`, as ferramentas conhecidas (OpenIV, CodeWalker) são visuais e ruins com NVDA. Por isso existe o `ExtratorGtaAcessivel.exe` (pasta `Extrator/`, uso no README). O código é nosso. Do `rage-rpf` (MIT) vieram só os hashes SHA-1 das chaves. O CodeWalker não serve de base porque o código dele não tem licença aberta (só as partes de terceiros têm).

## O que falta mesmo com o XML

- **Configurações:** cada linha de configuração chega pro mod como um número (`item=` no log). Esse número é a posição da preferência numa lista interna do jogo, que muda entre versões do jogo. Ligar número a chave exige testar no jogo: o log já anota `menu=` e `item=` de cada opção visitada, junto da aba.
- **Valores** (ligado, desligado, volume) ainda não são lidos.

## Próximos passos

1. Rodar o extrator na cópia do jogo e mandar o `pausemenu.xml`.
2. Escrever o gerador da tabela de chaves.
3. Uma sessão no jogo passando por cada aba e cada opção, pra ligar os números do log às chaves.
