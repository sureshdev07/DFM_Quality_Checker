using System;
using System.Runtime.InteropServices;
using INFITF;

namespace DFM.MCP.Catia
{
    public class CatiaConnector
    {
        public Application GetRunningCatia()
        {
            try
            {
                return (Application)Marshal.GetActiveObject("CATIA.Application");
            }
            catch
            {
                throw new InvalidOperationException("CATIA is not running.");
            }
        }
    }
}
