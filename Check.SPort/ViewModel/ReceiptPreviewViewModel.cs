using Check.SPort.Domain.Helper;
using Check.SPort.Infrastructure.Interfaces;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Check.SPort.ViewModel
{
    public class ReceiptPreviewViewModel : BaseViewModel
    {
        private readonly IReceiptPreviewService _receiptPreviewService;

        public ReceiptPreviewViewModel()
        {
            ShowEmptyPreview();
        }

        public ReceiptPreviewViewModel(IReceiptPreviewService receiptPreviewService)
        {
            _receiptPreviewService = receiptPreviewService;
            ShowEmptyPreview();
        }

        public ObservableCollection<string> Lines { get; } = [];
        public ObservableCollection<string> Diagnostics { get; } = [];
        public bool HasDiagnostics => Diagnostics.Any();

        public void UpdatePreview(string protocol, string commandPayload)
        {
            if (_receiptPreviewService == null)
            {
                ShowEmptyPreview();
                return;
            }

            var result = _receiptPreviewService.BuildPreview(protocol, commandPayload);
            ReplaceCollection(Lines, result.Lines);
            ReplaceCollection(Diagnostics, result.Diagnostics);
            OnPropertyChanged(nameof(HasDiagnostics));
        }

        public void Clear()
        {
            ShowEmptyPreview();
        }

        private void ShowEmptyPreview()
        {
            ReplaceCollection(Lines, ["Nessun comando da visualizzare."]);
            ReplaceCollection(Diagnostics, []);
            OnPropertyChanged(nameof(HasDiagnostics));
        }

        private static void ReplaceCollection(ObservableCollection<string> target, IEnumerable<string> values)
        {
            target.Clear();

            foreach (var value in values ?? [])
            {
                target.Add(value);
            }
        }
    }
}
