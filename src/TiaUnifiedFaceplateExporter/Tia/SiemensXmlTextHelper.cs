using System;
using System.Security;
using System.Xml;

namespace TiaUnifiedFaceplateExporter.Tia
{
    public static class SiemensXmlTextHelper
    {
        public static string ExtractPlainText(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return text;
            
            // Fast check to avoid unnecessary XML parsing
            if (text.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase) && text.Contains("ProjectText"))
            {
                try
                {
                    var doc = new XmlDocument();
                    doc.LoadXml(text);
                    
                    // Unified text is typically inside <body><p>Text</p></body>
                    // So returning InnerText of the document gives just the raw text
                    return doc.InnerText;
                }
                catch
                {
                    // Fallback to raw text if it's malformed XML
                    return text;
                }
            }
            
            return text;
        }

        public static string WrapOrUpdatePlainText(string originalText, string newPlainText)
        {
            if (string.IsNullOrWhiteSpace(originalText)) return newPlainText;
            
            if (originalText.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase) && originalText.Contains("ProjectText"))
            {
                try
                {
                    var doc = new XmlDocument();
                    doc.LoadXml(originalText);
                    
                    var nsmgr = new XmlNamespaceManager(doc.NameTable);
                    nsmgr.AddNamespace("ns", "http://www.siemens.com/Industry/2009/10/01/Automation/FormattedText");
                    
                    // Look for the <p> node
                    var pNode = doc.SelectSingleNode("//ns:p", nsmgr);
                    if (pNode != null)
                    {
                        pNode.InnerText = newPlainText;
                        return doc.OuterXml;
                    }
                    else
                    {
                        // Look for <body> node
                        var bodyNode = doc.SelectSingleNode("//ns:body", nsmgr);
                        if (bodyNode != null)
                        {
                            bodyNode.InnerText = newPlainText;
                            return doc.OuterXml;
                        }
                    }
                    
                    // Fallback to just wrapping it in standard Siemens format
                    return BuildStandardProjectText(newPlainText);
                }
                catch
                {
                    // If parsing failed, just build a new one
                    return BuildStandardProjectText(newPlainText);
                }
            }
            
            return newPlainText;
        }

        private static string BuildStandardProjectText(string text)
        {
            return $@"<?xml version=""1.0"" encoding=""utf-8""?><ProjectText xmlns=""http://www.siemens.com/Industry/2009/10/01/Automation/FormattedText""><body><p>{SecurityElement.Escape(text)}</p></body></ProjectText>";
        }
    }
}
