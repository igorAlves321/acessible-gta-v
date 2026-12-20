namespace GtaAcessivel
{
    /// <summary>Ajustes dos extras, dentro do gtaAcessivel.json. Tumulto e bebida só começam por comando.</summary>
    public class ConfiguracaoDosExtras
    {
        /// <summary>Avisa fogo por perto, e quando você ou o seu veículo está pegando fogo.</summary>
        public bool AvisarFogo { get; set; } = true;

        /// <summary>Até onde procura fogo, em metros.</summary>
        public float RaioDoFogo { get; set; } = 20f;

        /// <summary>Volume do tom de fogo, de 0 a 1. Zero deixa só a fala.</summary>
        public float VolumeDoTomDeFogo { get; set; } = 0.5f;

        /// <summary>De vez em quando começa um incêndio no mato, longe da cidade. Vem desligado.</summary>
        public bool IncendiosFlorestais { get; set; }

        /// <summary>Minutos entre o fim de um incêndio no mato e a procura do próximo, de 1 a 60.</summary>
        public int MinutosEntreIncendios { get; set; } = 5;

        /// <summary>Fogo de verdade a até 150 metros (molotov, carro, explosão) que pega no mato vira incêndio que se espalha. Vem desligado.</summary>
        public bool FogoPertoViraIncendio { get; set; }

        /// <summary>Quem entra nas brigas do tumulto. Gangue e polícia podem estar armadas.</summary>
        public QuemBriga QuemBrigaNoTumulto { get; set; } = QuemBriga.SoCivis;

        /// <summary>Empenhada: mais brigas ao mesmo tempo, e de perto.</summary>
        public IntensidadeDoTumulto IntensidadeDoTumulto { get; set; } = IntensidadeDoTumulto.Calma;

        /// <summary>Se a polícia vem às brigas, e se prende brigões.</summary>
        public PoliciaNoTumulto PoliciaNoTumulto { get; set; } = PoliciaNoTumulto.Nenhuma;

        /// <summary>O quanto o mod comenta o tumulto: fases, brigas e o boletim quando a situação muda.</summary>
        public ComentarioDoTumulto ComentarioDoTumulto { get; set; } = ComentarioDoTumulto.Breve;

        /// <summary>Durante o tumulto, alarmes disparam em carros parados entre 25 e 70 metros.</summary>
        public bool AlarmesNoTumulto { get; set; } = true;
    }
}
