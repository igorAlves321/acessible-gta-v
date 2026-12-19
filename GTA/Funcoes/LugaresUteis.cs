using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Um tipo de lugar do mapa, achado pelo ícone que o jogo mostra agora.</summary>
    public sealed class TipoDeLugar
    {
        private readonly string _nome;

        public TipoDeLugar(string nome, params BlipSprite[] icones)
        {
            _nome = nome;
            Icones = icones;
        }

        public string Nome => Texto.De(_nome);

        public BlipSprite[] Icones { get; }
    }

    /// <summary>Lugares do dia a dia, lidos dos marcadores do mapa do jogo. Nenhuma posição fica no mod.</summary>
    public static class LugaresUteis
    {
        public static readonly TipoDeLugar[] Tipos =
        {
            new TipoDeLugar("Casa", BlipSprite.Safehouse),
            new TipoDeLugar("Loja de armas", BlipSprite.AmmuNation, BlipSprite.AmmuNationShootingRange),
            new TipoDeLugar("Oficina", BlipSprite.LosSantosCustoms),
            new TipoDeLugar("Hospital", BlipSprite.Hospital),
            new TipoDeLugar("Delegacia", BlipSprite.PoliceStation, BlipSprite.PoliceStation2),
            new TipoDeLugar("Loja de conveniência", BlipSprite.Store),
            new TipoDeLugar("Loja de roupas", BlipSprite.Clothes),
            new TipoDeLugar("Barbearia", BlipSprite.Barber),
            new TipoDeLugar("Tatuador", BlipSprite.TattooParlor),
            new TipoDeLugar("Lava-rápido", BlipSprite.CarWash),
            new TipoDeLugar("Garagem", BlipSprite.Garage, BlipSprite.Garage2),
            new TipoDeLugar("Hangar", BlipSprite.Hangar),
            new TipoDeLugar("Heliponto", BlipSprite.Helipad),
            new TipoDeLugar("Marina", BlipSprite.Marina),
        };

        /// <summary>O marcador visível mais perto do jogador, ou null se o mapa não tem nenhum agora.</summary>
        public static Blip MaisPerto(TipoDeLugar tipo)
        {
            Vector3 aqui = Game.Player.Character.Position;
            Blip melhor = null;
            float menorDistancia = float.MaxValue;

            foreach (Blip marcador in World.GetAllBlips(tipo.Icones))
            {
                if (marcador == null || !marcador.Exists() || marcador.DisplayType == BlipDisplayType.NoDisplay)
                    continue;

                float distancia = Geometria.Distancia2D(aqui, marcador.Position);
                if (distancia >= menorDistancia)
                    continue;

                menorDistancia = distancia;
                melhor = marcador;
            }

            return melhor;
        }
    }
}
