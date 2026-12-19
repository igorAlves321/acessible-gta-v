---
paths:
  - "GTA/**/*.cs"
---

# Natives e tick

- Native e `Fala.Pedir` só na thread do script (tick e eventos de tecla).
- Nada pesado por frame. Varredura de entidades ou de mundo roda a cada N milissegundos, guardando o último horário com `Game.GameTime`.
- Confira `Exists()` antes de usar uma entidade: ela pode sumir entre frames.
- Código de zona (`GET_NAME_OF_ZONE`) e nomes de veículo vêm como chave: traduza com `Game.GetLocalizedString`.
