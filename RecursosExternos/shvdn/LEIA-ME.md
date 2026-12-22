# Script Hook V .NET

O que o instalador leva dentro dele. A licença (zlib, no `ScriptHookVDotNet-LICENSE.txt`) deixa redistribuir. Coloque aqui, de uma versão [nightly](https://github.com/scripthookvdotnet/scripthookvdotnet-nightly/releases) já testada no jogo, sem modificar:

- `ScriptHookVDotNet-Loader.asi`
- `ScriptHookVDotNet.dll`
- `ScriptHookVDotNet2.dll`
- `ScriptHookVDotNet3.dll`

Esses quatro não vão pro Git. Sem eles, o instalador compila com um aviso e baixa o Script Hook V .NET da internet na hora de instalar; o `publicar-versao.ps1` se recusa a publicar.

O `ScriptHookVDotNet.ini` é a configuração de quem instala do zero, já com o F11 pra recarregar o mod.

O Script Hook V (`ScriptHookV.dll` e `dinput8.dll`) nunca entra aqui: o autor proíbe redistribuir.
