using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace RPTS.Infrastructure.Reports;

/// <summary>Small repairs applied after the ported generators run.</summary>
public static class DocxCleanup
{
    /// <summary>
    /// The MVC work-plan code inserts whole &lt;w:body&gt; elements inside the document body.
    /// Word tolerates that, but it is not valid Open XML and other readers (LibreOffice, previewers,
    /// PDF converters) show a blank page. This moves the content of any nested body up into the real one.
    /// </summary>
    public static byte[] UnwrapNestedBodies(byte[] docx)
    {
        using var ms = new MemoryStream();
        ms.Write(docx, 0, docx.Length);
        using (var doc = WordprocessingDocument.Open(ms, true))
        {
            var body = doc.MainDocumentPart?.Document?.Body;
            if (body is null) return docx;
            // Nested bodies load as unknown elements, so match on the element name.
            var nested = body.Descendants().Where(e => e.LocalName == "body" && e.NamespaceUri == body.NamespaceUri).ToList();
            if (nested.Count == 0) return docx;
            foreach (var inner in nested)
            {
                OpenXmlElement anchor = inner;
                foreach (var child in inner.ChildElements.ToList())
                {
                    if (child.LocalName == "sectPr") continue; // keep only the document's own section settings
                    child.Remove();
                    anchor.InsertAfterSelf(child);
                    anchor = child;
                }
                inner.Remove();
            }
            // Keep the real section properties last, as the schema requires.
            var sect = body.Elements<SectionProperties>().LastOrDefault();
            if (sect is not null && body.LastChild != sect)
            {
                sect.Remove();
                body.Append(sect);
            }
            doc.MainDocumentPart!.Document.Save();
        }
        return ms.ToArray();
    }
}
