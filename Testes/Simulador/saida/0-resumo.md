# Resumo da simulação

Mod rodando de verdade (o código de GTA/), num GTA de mentira, com um jogador simulado que só decide pelo que o mod fala.

## Prologue (Prólogo)

- **Resultado:** chegou ao fim, em 3,4 min de jogo. Diário: [1-prologue.md](1-prologue.md).
- **Falas do mod:** 93, 37 cortadas por outra fala. **Tiros:** 51, 35 acertos.
  - Cena de abertura: ok, 11 s
  - Mirar nos três reféns: ok, 13 s
  - Detonar a porta do cofre pelo celular: ok, 3 s
  - Entrar no cofre: ok, 21 s
  - Troca pro Trevor e o tiro no segurança: ok, 7 s
  - Se proteger atrás da caixa: ok, 9 s
  - Tiroteio na saída do banco: ok, 19 s
  - Entrar no carro de fuga: ok, 41 s
  - A fuga de carro: ok, 50 s
  - A emboscada final: ok, 18 s
  - Cena final: ok, 4 s

## Franklin and Lamar (a corrida e levar o carro)

- **Resultado:** chegou ao fim, em 4,3 min de jogo. Diário: [2-franklin-and-lamar.md](2-franklin-and-lamar.md).
- **Falas do mod:** 64, 11 cortadas por outra fala. **Tiros:** 0, 0 acertos.
  - Cena de abertura: ok, 8 s
  - Escolher um dos carros: ok, 30 s
  - Seguir o Lamar (a corrida): ok, 57 s
  - Estacionar ao lado do Lamar: ok, 6 s
  - Despistar a polícia: ok, 39 s
  - Levar o carro pra concessionária: ok, 60 s
  - Entrar no carro do Franklin: ok, 21 s
  - Ir pra casa do Franklin: ok, 28 s

## Repossession (a missão seguinte)

- **Resultado:** chegou ao fim, em 4,9 min de jogo. Diário: [3-repossession.md](3-repossession.md).
- **Falas do mod:** 87, 24 cortadas por outra fala. **Tiros:** 33, 24 acertos.
  - Cena de abertura: ok, 8 s
  - Ir até Vespucci: ok, 94 s
  - Procurar a moto nas garagens: ok, 35 s
  - Tiroteio com os Vagos: ok, 27 s
  - Pegar a moto: ok, 38 s
  - Levar a moto pro lava-rápido: ok, 87 s

## O que o mod pediu e o jogo de mentira não imita

Membros da API e natives que o mod chamou e voltaram com um valor padrão (zero, falso, vazio). O que depende deles não foi testado de verdade.

- `Ped.IsSwimmingUnderWater`: 32274x
- `Ped.IsInParachuteFreeFall`: 20492x
- `Ped.ParachuteState`: 13840x
- `Vehicle.IsSubmarine`: 13344x
- `Ped.IsFalling`: 12152x
- `Ped.IsRagdoll`: 12152x
- `Ped.IsSwimming`: 11745x
- `EntityDamageRecordCollection.GetAllDamageRecords`: 9780x
- `Ped.IsClimbing`: 9406x
- `Ped.IsJumping`: 9397x
- `Ped.IsVaulting`: 9397x
- `Ped.IsSprinting`: 8841x
- `Ped.IsJumpingOutOfVehicle`: 2746x
- `Ped.IsGettingUp`: 2746x
- `Ped.IsProne`: 2746x
- `Vehicle.IsAmphibious`: 467x
- `Vehicle.IsSubmarineCar`: 467x
- `Ped.Killer`: 100x
- `Entity.HasBeenDamagedBy`: 59x
- `Entity.DamageRecords`: 29x
- native `IS_FIRST_PERSON_AIM_CAM_ACTIVE`: 22877x
- native `GET_CLOSEST_ROAD`: 1312x

## Erros que o mod gravou no log

Nenhum.
