# Resumo da simulação

Mod rodando de verdade (o código de GTA/), num GTA de mentira, com um jogador simulado que só decide pelo que o mod fala.

## Prologue (Prólogo)

- **Resultado:** chegou ao fim, em 2,9 min de jogo. Diário: [1-prologue.md](1-prologue.md).
- **Falas do mod:** 94, 27 cortadas por outra fala. **Tiros:** 48, 35 acertos.
  - Cena de abertura: ok, 11 s
  - Mirar nos três reféns: ok, 13 s
  - Detonar a porta do cofre pelo celular: ok, 3 s
  - Entrar no cofre: ok, 15 s
  - Troca pro Trevor e o tiro no segurança: ok, 8 s
  - Se proteger atrás da caixa: ok, 3 s
  - Tiroteio na saída do banco: ok, 19 s
  - Entrar no carro de fuga: ok, 17 s
  - A fuga de carro: ok, 50 s
  - A emboscada final: ok, 22 s
  - Cena final: ok, 4 s

## Franklin and Lamar (a corrida e levar o carro)

- **Resultado:** chegou ao fim, em 3,8 min de jogo. Diário: [2-franklin-and-lamar.md](2-franklin-and-lamar.md).
- **Falas do mod:** 58, 13 cortadas por outra fala. **Tiros:** 0, 0 acertos.
  - Cena de abertura: ok, 8 s
  - Escolher um dos carros: ok, 20 s
  - Seguir o Lamar (a corrida): ok, 51 s
  - Estacionar ao lado do Lamar: ok, 6 s
  - Despistar a polícia: ok, 39 s
  - Levar o carro pra concessionária: ok, 60 s
  - Entrar no carro do Franklin: ok, 9 s
  - Ir pra casa do Franklin: ok, 28 s

## Repossession (a missão seguinte)

- **Resultado:** chegou ao fim, em 4,1 min de jogo. Diário: [3-repossession.md](3-repossession.md).
- **Falas do mod:** 82, 25 cortadas por outra fala. **Tiros:** 33, 24 acertos.
  - Cena de abertura: ok, 8 s
  - Ir até Vespucci: ok, 94 s
  - Procurar a moto nas garagens: ok, 17 s
  - Tiroteio com os Vagos: ok, 23 s
  - Pegar a moto: ok, 12 s
  - Levar a moto pro lava-rápido: ok, 87 s

## O que o mod pediu e o jogo de mentira não imita

Membros da API e natives que o mod chamou e voltaram com um valor padrão (zero, falso, vazio). O que depende deles não foi testado de verdade.

- `Ped.IsSwimmingUnderWater`: 25690x
- `Ped.IsInParachuteFreeFall`: 14619x
- `Vehicle.IsSubmarine`: 13157x
- `Ped.ParachuteState`: 9918x
- `Ped.IsSwimming`: 8604x
- `Ped.IsFalling`: 8446x
- `Ped.IsRagdoll`: 8436x
- `EntityDamageRecordCollection.GetAllDamageRecords`: 8200x
- `Ped.IsClimbing`: 6111x
- `Ped.IsJumping`: 6101x
- `Ped.IsVaulting`: 6101x
- `Ped.IsSprinting`: 5740x
- `Ped.IsJumpingOutOfVehicle`: 2325x
- `Ped.IsGettingUp`: 2325x
- `Ped.IsProne`: 2325x
- `Vehicle.IsAmphibious`: 369x
- `Vehicle.IsSubmarineCar`: 369x
- `Ped.Killer`: 100x
- `Entity.HasBeenDamagedBy`: 59x
- `Entity.DamageRecords`: 29x
- native `IS_FIRST_PERSON_AIM_CAM_ACTIVE`: 19589x
- native `GET_CLOSEST_ROAD`: 996x
- native `DOES_BLIP_HAVE_GPS_ROUTE`: 79x

## Erros que o mod gravou no log

Nenhum.
