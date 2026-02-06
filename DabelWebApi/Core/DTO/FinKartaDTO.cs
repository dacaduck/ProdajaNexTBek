namespace DabelWebApi.Core.DTO
{
    public class FinKartaDTO
    {
        public string idPartnera { get; set; } = string.Empty;
        //public double Nerealizovano { get; set; }
        public double RaspolozivoStanje { get; set; }
        //public double Kredit { get; set; }
        //public double NijeDospelo { get; set; }
        public double PristigloNaNaplatu { get; internal set; }
        public double DozvoljenoZaduzenje { get; internal set; }
        public double TrenutnoZaduzenje { get; internal set; }
    }
}
