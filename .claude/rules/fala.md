---
paths:
  - "GTA/Core/Fala.cs"
  - "GTA/Tolk.cs"
---

# Fala

Toda fala sai pela `Fala`, nunca pelo `Tolk` direto. Os recursos chamam `Fala.Pedir` e o `ModPrincipal` chama `Fala.Despachar` uma vez no fim do tick. Não mude essa ordem sem ver o efeito em todos os recursos: duas falas no mesmo frame não podem se cortar.

O `Tolk.dll` é nativo, 64 bits, e é carregado da pasta do `GTA5.exe`. `DllNotFoundException` tem que virar linha no log com a instrução de onde colocar o arquivo.
