using Check.SPort.Domain.Constants;
using Check.SPort.Domain.Models;
using Check.SPort.Domain.Preview;
using Check.SPort.Infrastructure.Interfaces;

namespace Check.SPort.Infrastructure.Services
{
    public class ReceiptPreviewService : IReceiptPreviewService
    {
        public ReceiptPreviewResult BuildPreview(string protocol, string commandPayload)
        {
            if (string.IsNullOrWhiteSpace(commandPayload))
            {
                return new ReceiptPreviewResult(["Nessun comando da visualizzare."], []);
            }

            return protocol switch
            {
                ProtocolConstants.XonXoff or ProtocolConstants.XonXoffNoEcho => new XonXoffPreviewParser().Parse(commandPayload),
                ProtocolConstants.Custom or ProtocolConstants.CustomDll => new CustomPreviewParser().Parse(commandPayload),
                _ => new ReceiptPreviewResult(["Protocollo non supportato per la preview."], [])
            };
        }
    }
}
