using Dadata.Model;

namespace AdvantShop.Module.DaData.Models
{
    public class SuggestCompanyNameModel
    {
        public string Value { get; set; }
        public CompanyInfoModel CompanyData { get; set; }
        public BankInfoModel BankData { get; set; }
    }

    public class CompanyInfoModel
    {
        public string CompanyName { get; set; }
        public string INN { get; set; }
        public string KPP { get; set; }
        public string OGRN { get; set; }
        public string LegalAddress { get; set; }
        public string OKPO{ get; set; }

    }
    public class BankInfoModel
    {
        public string BIK { get; set; }
        public string BankName { get; set; }
        public string CorrespondentAccount { get; set; }

    }
}
