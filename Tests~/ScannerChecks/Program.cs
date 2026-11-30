using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using WhaleShark.SmartLocalization.Editor;

internal static class Program
{
    private static int Main()
    {
        Action[] checks =
        {
            MatchesPackagedSample,
            ReportsAttributesAtSourceLines,
            IgnoresBlankAndUnrelatedAttributes,
            KeepsOnlyValuesNotOverwrittenByBindings,
            DistinguishesBindingDirectionAndScope,
            RecognizesBothLocalizedStringForms,
            RejectsMalformedXml,
            RejectsDocumentType
        };

        int failures = 0;
        foreach (var check in checks)
        {
            try
            {
                check();
                Console.WriteLine($"PASS {check.Method.Name}");
            }
            catch (Exception error)
            {
                failures++;
                Console.Error.WriteLine($"FAIL {check.Method.Name}: {error.Message}");
            }
        }

        Console.WriteLine($"{checks.Length - failures}/{checks.Length} checks passed.");
        return failures == 0 ? 0 : 1;
    }

    private static List<TextFinding> Scan(string xml)
    {
        using var input = new StringReader(xml);
        return UxmlTextScanner.Scan(input);
    }

    private static void Expect(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static void ReportsAttributesAtSourceLines()
    {
        var found = Scan("""
            <ui:UXML xmlns:ui="UnityEngine.UIElements">
              <ui:Label
                text="  시작 &amp; 종료  "
                tooltip="단축키 {0}"/>
            </ui:UXML>
            """);

        Expect(found.Count == 2, "Expected text and tooltip.");
        Expect(found[0].Element == "Label" && found[0].Attribute == "text"
            && found[0].Value == "  시작 & 종료  " && found[0].Line == 3,
            "Expected decoded Korean text with surrounding whitespace on attribute line 3.");
        Expect(found[1].Attribute == "tooltip" && found[1].Value == "단축키 {0}"
            && found[1].Line == 4, "Expected literal format braces on line 4.");
    }

    private static void MatchesPackagedSample()
    {
        using var input = File.OpenText(Path.Combine(AppContext.BaseDirectory, "Menu.uxml"));
        var found = UxmlTextScanner.Scan(input);
        string[] locations = found.Select(hit => $"{hit.Line} {hit.Element}.{hit.Attribute} {hit.Value}").ToArray();
        Expect(locations.SequenceEqual(new[] { "3 Label.text 원정 준비", "5 Button.text 출항", "6 Button.tooltip 탐사를 시작합니다" }),
            "Expected the three sample findings documented in the README.");
    }

    private static void IgnoresBlankAndUnrelatedAttributes()
    {
        var found = Scan("""
            <UXML xmlns:custom="Game.Widgets" xmlns:editor="UnityEditor.UIElements">
              <Label name="Title" text="  " label="" custom:tooltip="metadata" />
              <custom:Badge text="custom schema"/>
              <editor:PropertyField label="난이도" />
            </UXML>
            """);

        Expect(found.Count == 1 && found[0].Element == "PropertyField"
            && found[0].Attribute == "label" && found[0].Value == "난이도",
            "Expected only the editor field's visible label.");
    }

    private static void KeepsOnlyValuesNotOverwrittenByBindings()
    {
        foreach (string mode in new[] { "", " binding-mode=\"ToTarget\"", " binding-mode=\"TwoWay\"", " binding-mode=\"ToTargetOnce\"" })
        {
            var found = Scan($"""
                <ui:UXML xmlns:ui="UnityEngine.UIElements">
                  <ui:Label text="Preview" tooltip="Settings">
                    <Bindings><ui:DataBinding property="text" data-source-path="title"{mode} /></Bindings>
                  </ui:Label>
                </ui:UXML>
                """);

            Expect(found.Count == 1 && found[0].Attribute == "tooltip",
                $"Expected only tooltip for target-writing binding '{mode}'.");
        }
    }

    private static void DistinguishesBindingDirectionAndScope()
    {
        var found = Scan("""
            <ui:VisualElement xmlns:ui="UnityEngine.UIElements" tooltip="Panel">
              <ui:Label tooltip="Child preview" text="Type here">
                <Bindings>
                  <ui:DataBinding property="text" data-source-path="input" binding-mode="ToSource" />
                  <ui:DataBinding property="tooltip" data-source-path="hint" />
                </Bindings>
              </ui:Label>
            </ui:VisualElement>
            """);

        Expect(found.Select(item => item.Value).SequenceEqual(new[] { "Panel", "Type here" }),
            "A child binding must not suppress its parent, and ToSource must preserve a literal.");
    }

    private static void RecognizesBothLocalizedStringForms()
    {
        var found = Scan("""
            <ui:UXML xmlns:ui="UnityEngine.UIElements" xmlns:loc="UnityEngine.Localization">
              <ui:Button text="Play" tooltip="Hint">
                <Bindings><UnityEngine.Localization.LocalizedString property="text" /></Bindings>
              </ui:Button>
              <ui:Label text="Options">
                <Bindings><loc:LocalizedString property="text" /></Bindings>
              </ui:Label>
            </ui:UXML>
            """);

        Expect(found.Count == 1 && found[0].Value == "Hint",
            "Expected both localized properties to be skipped while retaining the unbound tooltip.");
    }

    private static void RejectsMalformedXml() => ExpectXmlError("<UXML><Label></UXML>");

    private static void RejectsDocumentType() => ExpectXmlError("<!DOCTYPE UXML><UXML />");

    private static void ExpectXmlError(string xml)
    {
        try
        {
            Scan(xml);
        }
        catch (XmlException)
        {
            return;
        }

        throw new InvalidOperationException("Expected XmlException.");
    }
}
