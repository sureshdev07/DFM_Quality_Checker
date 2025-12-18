using INFITF;

namespace DFM.MCP.Catia
{
    public static class CatiaHighlighter
    {
        public static void Highlight(Application catiaApp, AnyObject obj)
        {
            if (catiaApp == null || obj == null)
                return;

            var doc = catiaApp.ActiveDocument;
            if (doc == null)
                return;

            var sel = doc.Selection;
            sel.Clear();

            try
            {
                sel.Add(obj);

                // ✅ Only supported visual API
                sel.VisProperties.SetRealColor(255, 0, 0, 1); // Red
            }
            catch
            {
                // Never crash UI due to CATIA highlight
            }
        }
    }
}
