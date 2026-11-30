using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace WhaleShark.SmartLocalization.Editor
{
    internal sealed class TextFinding
    {
        internal readonly string Element;
        internal readonly string Attribute;
        internal readonly string Value;
        internal readonly int Line;

        internal TextFinding(string element, string attribute, string value, int line)
        {
            Element = element;
            Attribute = attribute;
            Value = value;
            Line = line;
        }
    }

    internal static class UxmlTextScanner
    {
        internal static List<TextFinding> Scan(TextReader input)
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null
            };

            XDocument document;
            using (var reader = XmlReader.Create(input, settings))
            {
                document = XDocument.Load(reader, LoadOptions.SetLineInfo);
            }

            var findings = new List<TextFinding>();
            foreach (var element in document.Descendants())
            {
                if (!IsUiNamespace(element.Name.NamespaceName))
                    continue;

                foreach (var attribute in element.Attributes())
                {
                    if (!IsVisibleText(attribute) || HasTargetBinding(element, attribute.Name.LocalName))
                        continue;

                    int line = ((IXmlLineInfo)attribute).LineNumber;
                    findings.Add(new TextFinding(element.Name.LocalName, attribute.Name.LocalName, attribute.Value, line));
                }
            }

            return findings;
        }

        private static bool IsVisibleText(XAttribute attribute)
        {
            if (attribute.Name.Namespace != XNamespace.None || attribute.IsNamespaceDeclaration)
                return false;

            string name = attribute.Name.LocalName;
            return (name == "text" || name == "label" || name == "tooltip")
                && !string.IsNullOrWhiteSpace(attribute.Value);
        }

        private static bool IsUiNamespace(string name)
        {
            return name == "" || name == "UnityEngine.UIElements" || name == "UnityEditor.UIElements";
        }

        private static bool HasTargetBinding(XElement element, string property)
        {
            // A nested control has its own bindings. Only read this element's direct Bindings block.
            return element.Elements()
                .Where(child => child.Name.LocalName == "Bindings" && IsUiNamespace(child.Name.NamespaceName))
                .SelectMany(block => block.Elements())
                .Any(binding => (string)binding.Attribute("property") == property && WritesToTarget(binding));
        }

        private static bool WritesToTarget(XElement binding)
        {
            string type = binding.Name.LocalName;
            string ns = binding.Name.NamespaceName;
            if (type == "DataBinding" && IsUiNamespace(ns))
                return (string)binding.Attribute("binding-mode") != "ToSource";

            // UI Builder can serialize LocalizedString as a dotted tag or with an XML namespace.
            return (type == "UnityEngine.Localization.LocalizedString" && IsUiNamespace(ns))
                || (type == "LocalizedString" && ns == "UnityEngine.Localization");
        }
    }
}
