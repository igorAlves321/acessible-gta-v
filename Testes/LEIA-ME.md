# Testes: simulador de missões

Roda o código do mod (a pasta `GTA/`, sem copiar nada) num GTA V de mentira, com um
jogador cego simulado que só decide pelo que o mod fala. Serve pra ver se o mod dá
conta de guiar alguém pelas missões sem enxergar a tela.

Nada daqui entra no build do mod: o `GtaAcessivel.sln` não lista estes projetos.

## Como rodar

Precisa do SDK do .NET 8. Da raiz do repositório:

```
dotnet run --project Testes/Simulador -c Release
```

Leva uns segundos. Os diários saem em `Testes/Simulador/saida`:

- `0-resumo.md`: o resultado de cada missão, etapa por etapa, e o que o mod pediu ao jogo que o simulador não imita.
- um diário por missão, com o tempo do jogo, tudo o que o mod falou (e se a fala foi cortada por outra), as teclas que o jogador apertou e por quê, e o que aconteceu no jogo.

A configuração e o log que o mod grava durante o teste ficam em
`Testes/Simulador/bin/.../ModSettings-simulador`, nunca na pasta de Documentos.

No fim, o console diz "Tudo certo" ou lista os problemas. O programa termina com 1
se uma etapa travou, se uma missão não chegou ao fim ou se o mod gravou erro no log.
Falha seguida de "tentar de novo" não conta, se a etapa acabou cumprida.

O build do GitHub (`.github/workflows/build.yml`) roda o simulador a cada push na main
e em todo PR, e guarda os diários por 7 dias no artefato `DiariosDoSimulador`.

## Missões

- **Prologue**: reféns, cofre, troca pro Trevor, cobertura, tiroteio, fuga de carro e emboscada.
- **Franklin and Lamar**: escolher o carro, a corrida seguindo o Lamar, estacionar, despistar a polícia e levar o carro pra concessionária.
- **Repossession**: ir até Vespucci, procurar a moto nas garagens, tiroteio com os Vagos e levar a moto pro lava-rápido.

As etapas foram montadas a partir dos guias das missões. As falas, as posições e a
força dos inimigos são aproximadas.

## Como funciona

- `FalsoShvdn`: um ScriptHookVDotNet de mentira. O `Gerador` lê a DLL de verdade (pacote
  NuGet ScriptHookVDotNet3) e escreve uma API igual, em que cada membro chama o simulador.
  Vetores, `Script` e `Model` são escritos à mão.
- `Simulador/Mundo`: o mundo de mentira (pessoas, veículos, marcadores, controles,
  sondas de chão e de mira) e as respostas às chamadas da API e dos natives.
- `Simulador/Missoes`: o roteiro de cada missão, em etapas.
- `Simulador/Jogador`: o jogador cego. Ele lê só o que o mod falou e aperta as teclas que o mod ensina.
- `Simulador/Falsos`: troca o que fala com o Windows (Tolk, som, memória do jogo), a internet do atualizador e os caminhos.

## O que isto não testa

O jogo não roda. O simulador testa a lógica do mod, não o GTA de verdade:

- O mundo é plano e sem paredes. Cobertura, escadas, quedas e faixas de rua não aparecem.
- Celular, roda de personagens e as leituras da memória do jogo não são imitados.
- A IA dos inimigos, o trânsito e as rotas do piloto são simples.
- Membros e natives que o simulador não imita voltam zero, falso ou vazio. O resumo lista quais o mod chamou.

Passar aqui não garante que funciona no jogo. Falhar aqui é um bom sinal de que algo vale olhar.
