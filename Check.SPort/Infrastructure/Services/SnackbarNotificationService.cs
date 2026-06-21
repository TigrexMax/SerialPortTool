using Check.SPort.Infrastructure.Interfaces;
using Check.SPort.Utilities;
using System;

namespace Check.SPort.Infrastructure.Services
{
    public class SnackbarNotificationService : INotificationService
    {
        public void ShowMessage(string message) => SnackbarService.ShowMessage(message);
        public void ShowMessage(string message, string actionContent, Action action) => SnackbarService.ShowMessage(message, actionContent, action);
    }
}
