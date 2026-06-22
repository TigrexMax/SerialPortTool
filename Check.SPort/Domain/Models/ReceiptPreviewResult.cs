using System.Collections.Generic;
using System.Linq;

namespace Check.SPort.Domain.Models
{
    public class ReceiptPreviewResult
    {
        public ReceiptPreviewResult(IEnumerable<string> lines, IEnumerable<string> diagnostics)
        {
            Lines = lines?.ToList() ?? [];
            Diagnostics = diagnostics?.ToList() ?? [];
        }

        public IReadOnlyList<string> Lines { get; }
        public IReadOnlyList<string> Diagnostics { get; }
    }
}
