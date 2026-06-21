using System;

namespace Check.SPort.Infrastructure.Interfaces
{
    public interface INotificationService
    {
        void ShowMessage(string message);
        void ShowMessage(string message, string actionContent, Action action);
    }
}
