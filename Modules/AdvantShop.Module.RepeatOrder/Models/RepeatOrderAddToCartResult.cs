using Newtonsoft.Json;

namespace AdvantShop.Module.RepeatOrder.Models
{
    public class RepeatOrderAddToCartResult
    {
        [JsonProperty("status")]
        public string Status { get; set; }

        [JsonProperty("url")]
        public string Url { get; set; }

        [JsonProperty("cartId")]
        public int CartId { get; set; }

        public float TotalItems { get; set; }

        public float Amount { get; set; }

        public bool IsOffersExists { get; set; }

        public bool Enabled { get; set; }

        public RepeatOrderAddToCartResult(string status)
        {
            Status = status;
        }
    }
}