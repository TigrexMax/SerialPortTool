using Check.SPort.Domain.Models;
using Check.SPort.Infrastructure.Interfaces;
using static Check.SPort.Domain.Helper.ClasseBaseEstensione;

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
                Costanti.XonXoff or Costanti.XonXoff_NoEcho => new XonXoffPreviewParser().Parse(commandPayload),
                Costanti.Custom or Costanti.Custom_DLL => new CustomPreviewParser().Parse(commandPayload),
                _ => new ReceiptPreviewResult(["Protocollo non supportato per la preview."], [])
            };
        }
    }
}
