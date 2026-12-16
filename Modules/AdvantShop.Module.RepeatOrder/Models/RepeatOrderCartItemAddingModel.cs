using System.Collections.Generic;

namespace AdvantShop.Module.RepeatOrder.Models
{
    public class RepeatOrderCartItemAddingModel
    {
        public int OfferId { get; set; }

        public int ProductId { get; set; }

        public float Amount { get; set; }

        public string AttributesXml { get; set; }

        public int Payment { get; set; }

        public string Mode { get; set; }
        
        public bool? HideShipping { get; set; }

        public List<int> OfferIds { get; set; }

        public string ModeFrom { get; set; }
    }
}