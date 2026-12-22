# Resumo da simulação

Mod rodando de verdade (o código de GTA/), num GTA de mentira, com um jogador simulado que só decide pelo que o mod fala.

## Prologue (Prólogo)

- **Resultado:** chegou ao fim, em 2,6 min de jogo. Diário: [1-prologue.md](1-prologue.md).
- **Falas do mod:** 88, 29 cortadas por outra fala. **Tiros:** 49, 35 acertos.
  - Cena de abertura: ok, 11 s
  - Mirar nos três reféns: ok, 13 s
  - Detonar a porta do cofre pelo celular: ok, 3 s
  - Entrar no cofre: ok, 15 s
  - Troca pro Trevor e o tiro no segurança: ok, 8 s
  - Se proteger atrás da caixa: ok, 3 s
  - Tiroteio na saída do banco: ok, 19 s
  - Entrar no carro de fuga: ok, 9 s
  - A fuga de carro: ok, 47 s
  - A emboscada final: ok, 18 s
  - Cena final: ok, 4 s

## Franklin and Lamar (a corrida e levar o carro)

- **Resultado:** chegou ao fim, em 3,8 min de jogo. Diário: [2-franklin-and-lamar.md](2-franklin-and-lamar.md).
- **Falas do mod:** 57, 12 cortadas por outra fala. **Tiros:** 0, 0 acertos.
  - Cena de abertura: ok, 8 s
  - Escolher um dos carros: ok, 20 s
  - Seguir o Lamar (a corrida): ok, 51 s
  - Estacionar ao lado do Lamar: ok, 6 s
  - Despistar a polícia: ok, 39 s
  - Levar o carro pra concessionária: ok, 61 s
  - Entrar no carro do Franklin: ok, 9 s
  - Ir pra casa do Franklin: ok, 28 s

## Repossession (a missão seguinte)

- **Resultado:** chegou ao fim, em 4,1 min de jogo. Diário: [3-repossession.md](3-repossession.md).
- **Falas do mod:** 82, 25 cortadas por outra fala. **Tiros:** 33, 24 acertos.
  - Cena de abertura: ok, 8 s
  - Ir até Vespucci: ok, 94 s
  - Procurar a moto nas garagens: ok, 18 s
  - Tiroteio com os Vagos: ok, 23 s
  - Pegar a moto: ok, 12 s
  - Levar a moto pro lava-rápido: ok, 87 s

## O que o mod pediu e o jogo de mentira não imita

Membros da API e natives que o mod chamou e voltaram com um valor padrão (zero, falso, vazio). O que depende deles não foi testado de verdade.

- `Ped.IsSwimmingUnderWater`: 24973x
- `Ped.IsInParachuteFreeFall`: 14056x
- `Vehicle.IsSubmarine`: 13109x
- `Ped.ParachuteState`: 9620x
- `Ped.IsSwimming`: 8093x
- `Ped.IsFalling`: 8054x
- `Ped.IsRagdoll`: 8042x
- `EntityDamageRecordCollection.GetAllDamageRecords`: 7819x
- `Ped.IsClimbing`: 5765x
- `Ped.IsJumping`: 5756x
- `Ped.IsVaulting`: 5756x
- `Ped.IsSprinting`: 5416x
- `Ped.IsJumpingOutOfVehicle`: 2277x
- `Ped.IsGettingUp`: 2277x
- `Ped.IsProne`: 2277x
- `Vehicle.IsAmphibious`: 350x
- `Vehicle.IsSubmarineCar`: 350x
- `Ped.Killer`: 100x
- `Entity.HasBeenDamagedBy`: 59x
- `Entity.DamageRecords`: 29x
- `Ped.MaxHealth`: 5x
- native `IS_FIRST_PERSON_AIM_CAM_ACTIVE`: 19217x
- native `GET_CLOSEST_ROAD`: 936x
- native `DOES_BLIP_HAVE_GPS_ROUTE`: 88x

## Erros que o mod gravou no log

Nenhum.
