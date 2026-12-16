---
name: usar-native
description: Chamar um native do GTA V ou uma API do Script Hook V .NET 3 no GTA Acessível. Use sempre que o código precisa perguntar algo ao jogo (posição, rua, entidades, veículo, hora) ou mudar algo nele.
---

# Usar um native

1. **Wrapper primeiro.** `Game.Player.Character`, `World`, `Vehicle`, `Entity` etc. já cobrem muita coisa no SHVDN 3.6. Só use `Function.Call` quando não houver wrapper.
2. **Nome exato.** `Function.Call<T>(Hash.NOME_DO_NATIVE, args)`. Se o `Hash` não existir no SHVDN 3.6, o build quebra: não invente, peça pro `pesquisador-natives`.
3. **Parâmetro de saída:** crie `new OutputArgument()`, passe na chamada e leia com `.GetResult<T>()` depois. Exemplo no repo: `NomeDaRua` em `Localizacao.cs`.
4. **Texto do jogo:** vários natives devolvem chave ou código, não texto. Traduza com `Game.GetLocalizedString(codigo)` e use o código como reserva se vier vazio.
5. **Thread:** só no tick ou em evento de tecla. Nunca de callback do NAudio, `Task` ou `Timer`.
6. **Entidades:** confira `Exists()` antes de ler. Elas somem entre frames.
7. **Custo:** varredura de entidades (`World.GetNearbyPeds`, `World.GetNearbyVehicles`) não roda todo frame. Use intervalo.
