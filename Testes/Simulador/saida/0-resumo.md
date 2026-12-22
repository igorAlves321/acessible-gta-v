# Resumo da simulação

Mod rodando de verdade (o código de GTA/), num GTA de mentira, com um jogador simulado que só decide pelo que o mod fala.

## Prologue (Prólogo)

- **Resultado:** chegou ao fim, em 2,9 min de jogo. Diário: [1-prologue.md](1-prologue.md).
- **Falas do mod:** 93, 30 cortadas por outra fala. **Tiros:** 49, 35 acertos.
  - Cena de abertura: ok, 11 s
  - Mirar nos três reféns: ok, 13 s
  - Detonar a porta do cofre pelo celular: ok, 3 s
  - Entrar no cofre: ok, 15 s
  - Troca pro Trevor e o tiro no segurança: ok, 8 s
  - Se proteger atrás da caixa: ok, 3 s
  - Tiroteio na saída do banco: ok, 19 s
  - Entrar no carro de fuga: ok, 21 s
  - A fuga de carro: ok, 50 s
  - A emboscada final: ok, 18 s
  - Cena final: ok, 4 s

## Franklin and Lamar (a corrida e levar o carro)

- **Resultado:** chegou ao fim, em 4,0 min de jogo. Diário: [2-franklin-and-lamar.md](2-franklin-and-lamar.md).
- **Falas do mod:** 64, 14 cortadas por outra fala. **Tiros:** 0, 0 acertos.
  - Cena de abertura: ok, 8 s
  - Escolher um dos carros: ok, 24 s
  - Seguir o Lamar (a corrida): ok, 57 s
  - Estacionar ao lado do Lamar: ok, 6 s
  - Despistar a polícia: ok, 39 s
  - Levar o carro pra concessionária: ok, 61 s
  - Entrar no carro do Franklin: ok, 13 s
  - Ir pra casa do Franklin: ok, 28 s

## Repossession (a missão seguinte)

- **Resultado:** chegou ao fim, em 4,2 min de jogo. Diário: [3-repossession.md](3-repossession.md).
- **Falas do mod:** 82, 24 cortadas por outra fala. **Tiros:** 36, 24 acertos.
  - Cena de abertura: ok, 8 s
  - Ir até Vespucci: ok, 94 s
  - Procurar a moto nas garagens: ok, 17 s
  - Tiroteio com os Vagos: ok, 26 s
  - Pegar a moto: ok, 17 s
  - Levar a moto pro lava-rápido: ok, 87 s

## O que o mod pediu e o jogo de mentira não imita

Membros da API e natives que o mod chamou e voltaram com um valor padrão (zero, falso, vazio). O que depende deles não foi testado de verdade.

- `Ped.IsSwimmingUnderWater`: 26940x
- `Ped.IsInParachuteFreeFall`: 15696x
- `Vehicle.IsSubmarine`: 13371x
- `Ped.ParachuteState`: 10736x
- `Ped.IsFalling`: 9069x
- `Ped.IsRagdoll`: 9069x
- `Ped.IsSwimming`: 8817x
- `EntityDamageRecordCollection.GetAllDamageRecords`: 8490x
- `Ped.IsClimbing`: 6645x
- `Ped.IsJumping`: 6635x
- `Ped.IsVaulting`: 6635x
- `Ped.IsSprinting`: 6242x
- `Ped.IsJumpingOutOfVehicle`: 2424x
- `Ped.IsGettingUp`: 2424x
- `Ped.IsProne`: 2424x
- `Vehicle.IsAmphibious`: 469x
- `Vehicle.IsSubmarineCar`: 469x
- `Ped.Killer`: 100x
- `Entity.HasBeenDamagedBy`: 59x
- `Entity.DamageRecords`: 29x
- `Ped.MaxHealth`: 6x
- native `IS_FIRST_PERSON_AIM_CAM_ACTIVE`: 20305x
- native `GET_CLOSEST_ROAD`: 1320x

## Erros que o mod gravou no log

Nenhum.
