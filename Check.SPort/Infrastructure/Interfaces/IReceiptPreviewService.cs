using Check.SPort.Domain.Models;

namespace Check.SPort.Infrastructure.Interfaces
{
    public interface IReceiptPreviewService
    {
        ReceiptPreviewResult BuildPreview(string protocol, string commandPayload);
    }
}
