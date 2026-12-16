# acessible-gta-v

Mod para GTA V que torna o jogo acessível.

O objetivo é deixar o modo história do GTA V de PC jogável por pessoas cegas, com fala pelo leitor de tela (NVDA, JAWS etc.) e sons de orientação. O projeto ainda está no começo: por enquanto ele só fala quando carrega e diz onde você está.

## Aviso importante: só modo história

Não entre no GTA Online com este mod (nem com o Script Hook V) instalado. O Script Hook V se desliga sozinho no online, mas mods no online podem dar banimento. Antes de entrar no online, tire os arquivos do mod da pasta do jogo.

## Sobre o código

Todo o código deste repositório foi escrito do zero. Ele não usa código do GTA11y nem do gta11y-revo. Esses projetos serviram só como referência de ideias e de quais funções do jogo existem.

## Requisitos

- **GTA V Legacy de PC** (Steam, Epic ou Rockstar). A versão Enhanced ainda não é suportada pelo Script Hook V.
- **Script Hook V**, de Alexander Blade (`ScriptHookV.dll` e `dinput8.dll`), na versão que bate com a do seu jogo.
- **Script Hook V .NET (SHVDN) v3**, com a pasta `scripts` criada dentro da pasta do jogo.
- **.NET Framework 4.8** instalado no Windows (já vem no Windows 10 e 11 atualizados).
- **Tolk**, a biblioteca que fala no leitor de tela, na versão de 64 bits: `Tolk.dll` e `nvdaControllerClient64.dll` (e, se usar JAWS, `SAAPI64.dll`).

## Como compilar

Precisa do .NET SDK 8 ou mais novo. Funciona no Windows, e também compila no Linux, porque o projeto usa os pacotes de referência do .NET Framework.

```
dotnet build -c Release
```

O resultado fica em `src/GtaAcessivel/bin/Release/`.

## Onde colocar os arquivos

Na pasta do GTA V (onde fica o `GTA5.exe`):

- `Tolk.dll`
- `nvdaControllerClient64.dll`
- `SAAPI64.dll` (só se usar JAWS)

Na pasta `scripts`, dentro da pasta do GTA V:

- `GtaAcessivel.dll`
- `Newtonsoft.Json.dll`
- todos os `NAudio*.dll`
- `Microsoft.Win32.Registry.dll`, `System.Security.AccessControl.dll` e `System.Security.Principal.Windows.dll`

Não copie o `ScriptHookVDotNet3.dll` do build: ele já vem com o SHVDN instalado no jogo.

Na primeira vez que o jogo carrega o mod, ele cria a pasta `scripts/GtaAcessivel` com:

- `config.json`: a configuração e as teclas.
- `log.txt`: o registro do que o mod fez, útil pra achar erros. Ele é apagado a cada vez que o jogo abre.

## Teclas

| Tecla | O que faz |
|---|---|
| F9 | Fala a rua, o cruzamento (se houver) e o bairro onde você está |
| Shift+F9 | Recarrega o `config.json` sem fechar o jogo |

Os nomes de rua e bairro vêm do próprio jogo, no idioma em que ele está.

## Configuração

O `config.json` fica assim:

```json
{
  "UsarSapiSeNaoHouverLeitor": true,
  "AnunciarAoCarregar": true,
  "Teclas": {
    "FalarLocalizacao": "F9",
    "RecarregarConfiguracao": "Shift+F9"
  }
}
```

- **UsarSapiSeNaoHouverLeitor:** se nenhum leitor de tela estiver aberto, fala com a voz do Windows.
- **AnunciarAoCarregar:** fala "GTA Acessível carregado" quando o jogo termina de carregar.
- **Teclas:** cada ação recebe o nome de uma tecla do Windows Forms, como `F9`, `NumPad5` ou `L`. Dá pra juntar `Ctrl`, `Shift` e `Alt` com `+`, por exemplo `Ctrl+F9`. Cuidado com teclas que o jogo já usa.

Depois de mudar o arquivo, aperte Shift+F9 no jogo.

## Estrutura do projeto

```
src/GtaAcessivel/
  ModPrincipal.cs     ponto de entrada; registra os recursos e distribui as teclas
  Nucleo/             peças comuns
    Fala.cs           fala pelo leitor de tela (Tolk)
    Configuracao.cs   leitura e gravação do config.json
    Teclas.cs         converte "Shift+F9" em tecla e acha a ação
    Log.cs            log em scripts/GtaAcessivel/log.txt
    Caminhos.cs       pastas do mod
  Recursos/           um arquivo por recurso
    IRecurso.cs       o que todo recurso implementa
    Localizacao.cs    fala rua e bairro
```

### Como adicionar um recurso

1. Crie uma classe em `Recursos/` que implemente `IRecurso`.
2. Se ela usar uma tecla nova, adicione o nome da ação em `Acoes` e a tecla padrão em `Configuracao.Teclas`.
3. Registre o recurso no construtor do `ModPrincipal` com `_recursos.Add(...)`.

O NAudio já está no projeto para os sons de orientação que vierem depois.

## Estado atual

O projeto compila, mas ainda não foi testado dentro do jogo.
