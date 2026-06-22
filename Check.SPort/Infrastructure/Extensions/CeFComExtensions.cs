using Custom.CeFCom;

namespace Check.SPort.Infrastructure.Extensions
{
    public static class CeFComExtensions
    {
        public static int EseguiComando(this CeFCom ceFCom, string command, out string cmdResponse)
        {
            var response = ceFCom.CEFWriteRead(command, out cmdResponse);
            if (cmdResponse.Contains("ERR99"))
            {
                response = ceFCom.CEFWriteRead("1015", out cmdResponse);
            }

            return response;
        }
    }
}
