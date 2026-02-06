namespace DabelWebApi.Core.DTO.NoviModeli
{
    public class Artikal
    {
        public string Id { get; set; } = string.Empty;
        public string Naziv { get; set; } = string.Empty;
        public string Barkod { get; set; } = string.Empty;
        public string RobnaMarka { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string DrzavaPorekla { get; set; } = string.Empty;
        public string Deklaracija { get; set; } = string.Empty;
        public string Materijal { get; set; } = string.Empty;
        public string ZavrsnaObrada { get; set; } = string.Empty;
        public string JM { get; set; } = string.Empty;
        public string Kategorija { get; set; } = string.Empty;
        public string Podkategorija { get; set; } = string.Empty;
        public double KolicinaZaIzdavanje { get; set; }
        public double KolicinaNaStanju { get; set; }
        public double Pakovanje { get; set; }
        public double NetoTezina { get; set; }
        public double BrutoTezinaProcenat { get; set; }
        public string Namena { get; set; } = string.Empty;
        public string URLSlikeS { get; set; } = string.Empty;
        public string URLSlikeT { get; set; } = string.Empty;
        public string URLSlikeK { get; set; } = string.Empty;
        public string Marketing { get; set; } = string.Empty;
        public double Cena { get; set; }
        public double AkcijskaCena { get; set; }
        public double AkcijskaKolicina { get; set; }
        public DateTime DatumPristizanja { get; set; }
    }
}
