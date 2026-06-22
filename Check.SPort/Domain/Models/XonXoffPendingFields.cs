using Check.SPort.Domain.Enumerators;

namespace Check.SPort.Domain.Models
{
    public sealed class XonXoffPendingFields
    {
        public decimal? QuantityOrPercent { get; set; }
        public decimal? Value { get; set; }
        public string Description { get; set; }
        public bool ReverseNext { get; set; }
        public PendingDocumentReferenceTarget DocumentReferenceTarget { get; set; }

        public void Reset()
        {
            QuantityOrPercent = null;
            Value = null;
            Description = null;
            ReverseNext = false;
            DocumentReferenceTarget = PendingDocumentReferenceTarget.None;
        }
    }
}
