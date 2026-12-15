using System.IO.Compression;
using System.Xml.Linq;

namespace Workora.Workforce.Application;

public static class Workbook
{
    // Inline strings prevent department names from becoming spreadsheet formulas.
    public static byte[] Summary(DateOnly day, Dictionary<string, int> metrics, Dictionary<string, int> departments)
    {
        XNamespace sheet = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        XNamespace link = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        XNamespace rel = "http://schemas.openxmlformats.org/package/2006/relationships";
        XNamespace types = "http://schemas.openxmlformats.org/package/2006/content-types";
        XElement Text(string s) => new(sheet + "c", new XAttribute("t", "inlineStr"), new XElement(sheet + "is", new XElement(sheet + "t", s)));
        XElement Row(string group, KeyValuePair<string,int> pair) => new(sheet + "row",
            Text(day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)), Text(group), Text(pair.Key),
            new XElement(sheet + "c", new XElement(sheet + "v", pair.Value)));
        XElement Relationship(string type, string target) => new(rel + "Relationships",
            new XElement(rel + "Relationship", new XAttribute("Id","rId1"), new XAttribute("Type", link.NamespaceName + "/" + type), new XAttribute("Target",target)));
        XElement Part(string file, string type) => new(types + "Override", new XAttribute("PartName",file),
            new XAttribute("ContentType","application/vnd.openxmlformats-officedocument.spreadsheetml." + type + "+xml"));
        using var buffer = new MemoryStream();
        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, true))
        {
            void Write(string file, XElement content)
            {
                using var entry = archive.CreateEntry(file).Open();
                content.Save(entry);
            }
            Write("[Content_Types].xml",new XElement(types + "Types",
                new XElement(types+"Default",new XAttribute("Extension","rels"),new XAttribute("ContentType","application/vnd.openxmlformats-package.relationships+xml")),
                Part("/xl/workbook.xml","sheet.main"),Part("/xl/worksheets/sheet1.xml","worksheet")));
            Write("_rels/.rels",Relationship("officeDocument","xl/workbook.xml"));
            Write("xl/_rels/workbook.xml.rels",Relationship("worksheet","worksheets/sheet1.xml"));
            Write("xl/workbook.xml",new XElement(sheet+"workbook",new XElement(sheet+"sheets",
                new XElement(sheet+"sheet", new XAttribute("name","Workforce"), new XAttribute("sheetId",1),new XAttribute(link+"id","rId1")))));
            Write("xl/worksheets/sheet1.xml", new XElement(sheet+"worksheet",
                new XElement(sheet+"cols",new XElement(sheet+"col",new XAttribute("min",1),new XAttribute("max",4),new XAttribute("width",35),new XAttribute("customWidth",1))),
                new XElement(sheet+"sheetData",
                    new XElement(sheet+"row",Text("Reference date"), Text("Group"),Text("Measure"),Text("Value")),
                    metrics.Select(x=>Row("Summary",x)), departments.Select(x=>Row("Current department",x)))));
        }
        return buffer.ToArray();
    }
}
